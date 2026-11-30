using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Menu item that covers the ground in Kenney tiles, lays a dirt road along the
/// WaypointPath, and scatters trees and rocks. Safe to run more than once: it
/// replaces the "Environment" object it made before.
/// </summary>
public static class LevelDecorator
{
    private const string EnvironmentName = "Environment";

    // Width of one tile in world units. Waypoints must sit on multiples of this.
    private const float TileSize = 4f;

    // The ground tiles cover this many tiles out from the center in each direction.
    private const int GridRadius = 6;

    private const float SceneryChance = 0.22f;
    private const int RandomSeed = 381; // Same seed, same layout every run.

    private static readonly string[] SceneryModels =
    {
        "detail-tree", "detail-tree-large", "detail-tree", "detail-tree-large",
        "detail-rocks", "detail-rocks-large", "detail-crystal", "detail-dirt",
    };

    // Directions in the order north, east, south, west. A 90 degree turn
    // around Y moves each one to the next.
    private static readonly Vector2Int[] Directions =
    {
        new Vector2Int(0, 1), new Vector2Int(1, 0), new Vector2Int(0, -1), new Vector2Int(-1, 0),
    };

    [MenuItem("Tower Defense/Build Path Tiles and Scenery")]
    private static void BuildEnvironment()
    {
        WaypointPath path = Object.FindAnyObjectByType<WaypointPath>();

        if (path == null || path.Count < 2)
        {
            Debug.LogError("Open Level-1 first: it needs a WaypointPath with at least 2 waypoints.");
            return;
        }

        if (TowerDefenseSetup.LoadModel("tile") == null)
        {
            return; // LoadModel already explained what's missing.
        }

        List<Vector2Int> pathCells = GetPathCells(path);

        if (pathCells == null)
        {
            return; // GetPathCells already explained why.
        }

        GameObject oldEnvironment = GameObject.Find(EnvironmentName);

        if (oldEnvironment != null)
        {
            Undo.DestroyObjectImmediate(oldEnvironment);
        }

        GameObject environment = new GameObject(EnvironmentName);
        Undo.RegisterCreatedObjectUndo(environment, "Build Environment");

        float kitScale = TileSize / MeasureTileWidth();

        Transform tiles = new GameObject("Tiles").transform;
        tiles.SetParent(environment.transform);

        Transform scenery = new GameObject("Scenery").transform;
        scenery.SetParent(environment.transform);

        var pathSet = new HashSet<Vector2Int>(pathCells);
        BuildPathTiles(pathCells, tiles, kitScale);
        BuildGroundAndScenery(pathSet, tiles, scenery, kitScale);
        HideOldGround();
        MakeFirstBuildScene(environment.scene.path);

        EditorSceneManager.MarkSceneDirty(environment.scene);
        Debug.Log("Environment built. Save the scene (Cmd+S), then press Play.");
    }

    // Puts this level first in File > Build Profiles so a build starts on it,
    // and turns off any other scenes (like Unity's unused SampleScene).
    private static void MakeFirstBuildScene(string scenePath)
    {
        if (string.IsNullOrEmpty(scenePath))
        {
            Debug.LogWarning("Save the scene first, then run this again to add it to the build.");
            return;
        }

        var scenes = new List<EditorBuildSettingsScene> { new EditorBuildSettingsScene(scenePath, true) };

        foreach (EditorBuildSettingsScene existing in EditorBuildSettings.scenes)
        {
            if (existing.path != scenePath)
            {
                scenes.Add(new EditorBuildSettingsScene(existing.path, false));
            }
        }

        EditorBuildSettings.scenes = scenes.ToArray();
        Debug.Log($"{scenePath} is now the first scene in the build.");
    }

    // Every grid cell the path passes through, in order from start to end.
    private static List<Vector2Int> GetPathCells(WaypointPath path)
    {
        var cells = new List<Vector2Int>();

        for (int i = 0; i < path.Count; i++)
        {
            Vector3 point = path.GetPosition(i);
            Vector2Int cell = new Vector2Int(Mathf.RoundToInt(point.x / TileSize), Mathf.RoundToInt(point.z / TileSize));

            if (Mathf.Abs(point.x - cell.x * TileSize) > 0.5f || Mathf.Abs(point.z - cell.y * TileSize) > 0.5f)
            {
                Debug.LogWarning($"Waypoint {i} at {point} isn't on the {TileSize}-unit tile grid, so the road may not line up with it.");
            }

            if (cells.Count == 0)
            {
                cells.Add(cell);
                continue;
            }

            Vector2Int from = cells[cells.Count - 1];

            if (from.x != cell.x && from.y != cell.y)
            {
                Debug.LogError($"The path from waypoint {i - 1} to {i} is diagonal. Tiles only support straight lines and right-angle turns.");
                return null;
            }

            Vector2Int step = new Vector2Int(System.Math.Sign(cell.x - from.x), System.Math.Sign(cell.y - from.y));

            while (from != cell)
            {
                from += step;
                cells.Add(from);
            }
        }

        return cells;
    }

    private static void BuildPathTiles(List<Vector2Int> pathCells, Transform parent, float kitScale)
    {
        for (int i = 0; i < pathCells.Count; i++)
        {
            // Which sides of this tile the road needs to come out of.
            bool[] needOpen = new bool[4];

            if (i > 0)
            {
                needOpen[DirectionIndex(pathCells[i - 1] - pathCells[i])] = true;
            }

            if (i < pathCells.Count - 1)
            {
                needOpen[DirectionIndex(pathCells[i + 1] - pathCells[i])] = true;
            }

            string modelName;

            if (i == 0)
            {
                modelName = "tile-spawn-end"; // Where the UFOs come out.
            }
            else if (i == pathCells.Count - 1)
            {
                modelName = "tile-spawn-end-round"; // Exit portal where the UFOs escape.
            }
            else
            {
                bool straight = (needOpen[0] && needOpen[2]) || (needOpen[1] && needOpen[3]);
                modelName = straight ? "tile-straight" : "tile-corner-square";
            }

            GameObject tile = PlaceTile(modelName, pathCells[i], parent, kitScale);
            RotateToFit(tile, modelName, needOpen);
        }
    }

    private static void BuildGroundAndScenery(HashSet<Vector2Int> pathSet, Transform tiles, Transform scenery, float kitScale)
    {
        var random = new System.Random(RandomSeed);

        for (int x = -GridRadius; x <= GridRadius; x++)
        {
            for (int z = -GridRadius; z <= GridRadius; z++)
            {
                Vector2Int cell = new Vector2Int(x, z);

                if (pathSet.Contains(cell))
                {
                    continue;
                }

                GameObject tile = PlaceTile("tile", cell, tiles, kitScale);
                RotateAroundCenter(tile, 90f * random.Next(4)); // Varies the grass so it doesn't look tiled.

                if (random.NextDouble() < SceneryChance)
                {
                    string modelName = SceneryModels[random.Next(SceneryModels.Length)];
                    PlaceScenery(modelName, cell, scenery, kitScale, random);
                }
            }
        }
    }

    // Puts a tile in a grid cell with its top surface at y = 0, level with the ground collider.
    private static GameObject PlaceTile(string modelName, Vector2Int cell, Transform parent, float kitScale)
    {
        GameObject tile = TowerDefenseSetup.InstantiateModel(modelName, parent);
        tile.name = $"{modelName} ({cell.x}, {cell.y})";
        tile.transform.localScale *= kitScale;

        Bounds bounds = TowerDefenseSetup.GetBounds(tile);
        Vector3 cellCenter = new Vector3(cell.x * TileSize, 0f, cell.y * TileSize);
        tile.transform.position += new Vector3(cellCenter.x - bounds.center.x, -bounds.max.y, cellCenter.z - bounds.center.z);

        return tile;
    }

    private static void PlaceScenery(string modelName, Vector2Int cell, Transform parent, float kitScale, System.Random random)
    {
        GameObject root = new GameObject($"{modelName} ({cell.x}, {cell.y})");
        root.transform.SetParent(parent);
        root.AddComponent<Scenery>();

        GameObject model = TowerDefenseSetup.InstantiateModel(modelName, root.transform);
        model.transform.localScale *= kitScale;

        // Stand it on the ground, a little off-center and turned at random so it doesn't look gridded.
        Bounds bounds = TowerDefenseSetup.GetBounds(model);
        model.transform.position -= new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);

        // A collider so the tower placer can tell a click landed on scenery.
        // Measured before moving the root, while its local and world space match.
        bounds = TowerDefenseSetup.GetBounds(model);
        BoxCollider collider = root.AddComponent<BoxCollider>();
        collider.center = bounds.center;
        collider.size = bounds.size;

        float jitter = TileSize * 0.2f;
        root.transform.position = new Vector3(
            cell.x * TileSize + (float)(random.NextDouble() * 2 - 1) * jitter,
            0f,
            cell.y * TileSize + (float)(random.NextDouble() * 2 - 1) * jitter);
        root.transform.rotation = Quaternion.Euler(0f, (float)random.NextDouble() * 360f, 0f);
    }

    // Spins a road tile in 90 degree steps until its open sides match the ones the path needs.
    private static void RotateToFit(GameObject tile, string modelName, bool[] needOpen)
    {
        bool[] isOpen = FindOpenSides(tile);

        for (int turns = 0; turns < 4; turns++)
        {
            bool matches = true;

            for (int side = 0; side < 4; side++)
            {
                if (isOpen[side] != needOpen[(side + turns) % 4])
                {
                    matches = false;
                    break;
                }
            }

            if (matches)
            {
                RotateAroundCenter(tile, 90f * turns);
                return;
            }
        }

        Debug.LogWarning($"Couldn't work out how to turn {modelName} to fit the path. It may face the wrong way.", tile);
    }

    // Measures the tile: a side is open where the road meets the edge, which is
    // lower than the raised grass border on closed sides.
    private static bool[] FindOpenSides(GameObject tile)
    {
        Bounds bounds = TowerDefenseSetup.GetBounds(tile);
        float[] heights = new float[4];

        for (int side = 0; side < 4; side++)
        {
            Vector2 offset = new Vector2(Directions[side].x * bounds.extents.x, Directions[side].y * bounds.extents.z) * 0.85f;
            heights[side] = SampleHeight(tile, new Vector2(bounds.center.x, bounds.center.z) + offset);
        }

        float lowest = Mathf.Min(heights);
        float highest = Mathf.Max(heights);
        float threshold = (lowest + highest) / 2f;
        bool[] open = new bool[4];

        for (int side = 0; side < 4; side++)
        {
            open[side] = highest - lowest > 0.01f && heights[side] < threshold;
        }

        return open;
    }

    // The highest point of the tile's surface straight above or below a spot.
    private static float SampleHeight(GameObject root, Vector2 point)
    {
        float highest = float.NegativeInfinity;

        foreach (MeshFilter filter in root.GetComponentsInChildren<MeshFilter>())
        {
            Mesh mesh = filter.sharedMesh;

            if (mesh == null)
            {
                continue;
            }

            Vector3[] vertices = mesh.vertices;
            int[] triangles = mesh.triangles;
            Matrix4x4 toWorld = filter.transform.localToWorldMatrix;

            for (int i = 0; i < triangles.Length; i += 3)
            {
                Vector3 a = toWorld.MultiplyPoint3x4(vertices[triangles[i]]);
                Vector3 b = toWorld.MultiplyPoint3x4(vertices[triangles[i + 1]]);
                Vector3 c = toWorld.MultiplyPoint3x4(vertices[triangles[i + 2]]);

                if (TryHeightInTriangle(point, a, b, c, out float height))
                {
                    highest = Mathf.Max(highest, height);
                }
            }
        }

        return highest;
    }

    // If the point lies inside the triangle when seen from above, gives the triangle's height there.
    private static bool TryHeightInTriangle(Vector2 p, Vector3 a, Vector3 b, Vector3 c, out float height)
    {
        height = 0f;

        float denominator = (b.z - c.z) * (a.x - c.x) + (c.x - b.x) * (a.z - c.z);

        if (Mathf.Abs(denominator) < 1e-6f)
        {
            return false; // A vertical face, seen edge-on from above.
        }

        float wa = ((b.z - c.z) * (p.x - c.x) + (c.x - b.x) * (p.y - c.z)) / denominator;
        float wb = ((c.z - a.z) * (p.x - c.x) + (a.x - c.x) * (p.y - c.z)) / denominator;
        float wc = 1f - wa - wb;

        if (wa < 0f || wb < 0f || wc < 0f)
        {
            return false;
        }

        height = wa * a.y + wb * b.y + wc * c.y;
        return true;
    }

    private static void RotateAroundCenter(GameObject tile, float degrees)
    {
        Bounds bounds = TowerDefenseSetup.GetBounds(tile);
        tile.transform.RotateAround(bounds.center, Vector3.up, degrees);
    }

    private static int DirectionIndex(Vector2Int direction)
    {
        return System.Array.IndexOf(Directions, direction);
    }

    // How wide the plain grass tile model is at its imported size.
    private static float MeasureTileWidth()
    {
        GameObject probe = TowerDefenseSetup.InstantiateModel("tile", null);
        Bounds bounds = TowerDefenseSetup.GetBounds(probe);
        Object.DestroyImmediate(probe);
        return Mathf.Max(bounds.size.x, bounds.size.z);
    }

    // The tiles replace the grey plane visually, but its collider stays so
    // clicks for tower placement still hit the ground.
    private static void HideOldGround()
    {
        GameObject plane = GameObject.Find("Plane");

        if (plane != null && plane.TryGetComponent(out MeshRenderer renderer))
        {
            Undo.RecordObject(renderer, "Hide ground plane");
            renderer.enabled = false;
        }
    }
}
