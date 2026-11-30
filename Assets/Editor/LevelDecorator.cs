using System.Collections.Generic;
using System.Linq;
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
    internal const float TileSize = 4f;

    // The ground tiles cover this many tiles out from the center in each direction.
    private const int GridRadius = 6;

    private const float SceneryChance = 0.22f;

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

        SnapWaypointsToGrid(path);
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
        BuildGroundAndScenery(pathSet, tiles, scenery, kitScale, SeedFor(environment.scene.name));

        Transform border = new GameObject("Border").transform;
        border.SetParent(environment.transform);
        BuildBorder(border, kitScale, new System.Random(SeedFor(environment.scene.name) + 1));

        HideOldGround();
        BuildScenes.Update();

        EditorSceneManager.MarkSceneDirty(environment.scene);
        Debug.Log("Environment built. Save the scene (Cmd+S), then press Play.");
    }

    // Every grid cell the path passes through, in order from start to end.
    private static List<Vector2Int> GetPathCells(WaypointPath path)
    {
        var cells = new List<Vector2Int>();

        for (int i = 0; i < path.Count; i++)
        {
            Vector3 point = path.GetPosition(i);
            Vector2Int cell = new Vector2Int(Mathf.RoundToInt(point.x / TileSize), Mathf.RoundToInt(point.z / TileSize));

            if (Mathf.Abs(cell.x) > GridRadius || Mathf.Abs(cell.y) > GridRadius)
            {
                Debug.LogWarning($"Waypoint {i} at {point} is off the edge of the map. Keep X and Z between {-GridRadius * TileSize} and {GridRadius * TileSize}.");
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
        // Which sides each cell's road comes out of. A cell the path passes through
        // more than once (where it crosses itself) collects the openings from every
        // pass, so it gets one crossroads or T-junction tile instead of overlapping pieces.
        var openings = new Dictionary<Vector2Int, bool[]>();
        var cellOrder = new List<Vector2Int>();

        for (int i = 0; i < pathCells.Count; i++)
        {
            Vector2Int cell = pathCells[i];

            if (!openings.TryGetValue(cell, out bool[] needOpen))
            {
                needOpen = new bool[4];
                openings[cell] = needOpen;
                cellOrder.Add(cell);
            }

            if (i > 0)
            {
                needOpen[DirectionIndex(pathCells[i - 1] - cell)] = true;
            }

            if (i < pathCells.Count - 1)
            {
                needOpen[DirectionIndex(pathCells[i + 1] - cell)] = true;
            }
        }

        Vector2Int start = pathCells[0];
        Vector2Int end = pathCells[pathCells.Count - 1];

        foreach (Vector2Int cell in cellOrder)
        {
            bool[] needOpen = openings[cell];
            int openCount = needOpen.Count(open => open);
            string modelName;

            if (openCount == 1 && cell == start)
            {
                modelName = "tile-spawn-end"; // Where the UFOs come out.
            }
            else if (openCount == 1 && cell == end)
            {
                modelName = "tile-spawn-end-round"; // Exit portal where the UFOs escape.
            }
            else if (openCount == 4)
            {
                modelName = "tile-crossing";
            }
            else if (openCount == 3)
            {
                modelName = "tile-split";
            }
            else if (openCount == 2)
            {
                bool straight = (needOpen[0] && needOpen[2]) || (needOpen[1] && needOpen[3]);
                modelName = straight ? "tile-straight" : "tile-corner-square";
            }
            else
            {
                modelName = "tile-end";
            }

            GameObject tile = PlaceTile(modelName, cell, parent, kitScale);

            // A crossroads is open on every side, so any rotation fits.
            if (openCount < 4)
            {
                RotateToFit(tile, modelName, needOpen);
            }
        }
    }

    // Moves each waypoint to the nearest tile center, so the road and the UFOs'
    // flight line match exactly. Undo (Cmd+Z) puts them back.
    private static void SnapWaypointsToGrid(WaypointPath path)
    {
        int moved = 0;

        foreach (Transform waypoint in path.transform)
        {
            Vector3 position = waypoint.position;
            Vector3 snapped = new Vector3(SnapToGrid(position.x), position.y, SnapToGrid(position.z));

            if ((snapped - position).sqrMagnitude > 0.0001f)
            {
                Undo.RecordObject(waypoint, "Snap waypoints to grid");
                waypoint.position = snapped;
                Debug.Log($"Moved {waypoint.name} from ({position.x}, {position.z}) to ({snapped.x}, {snapped.z}) to line up with the tiles.", waypoint);
                moved++;
            }
        }

        if (moved > 0)
        {
            Debug.Log($"Snapped {moved} waypoint(s) onto the {TileSize}-unit tile grid.");
        }
    }

    // Halfway values round away from zero, so -10 becomes -12 and 10 becomes 12, symmetrically.
    private static float SnapToGrid(float value)
    {
        return (float)System.Math.Round(value / TileSize, System.MidpointRounding.AwayFromZero) * TileSize;
    }

    // A seed made from the scene name: each level gets its own scenery layout,
    // and rebuilding the same level gives the same layout again.
    private static int SeedFor(string sceneName)
    {
        int seed = 381;

        foreach (char c in sceneName)
        {
            seed = seed * 31 + c;
        }

        return seed;
    }

    private static void BuildGroundAndScenery(HashSet<Vector2Int> pathSet, Transform tiles, Transform scenery, float kitScale, int seed)
    {
        var random = new System.Random(seed);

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

    // Tiles for the raised ridge along the top of the border, picked at random.
    // Repeats make the forest tiles more common.
    private static readonly string[] RidgeModels =
    {
        "tile-tree-quad", "tile-tree-quad", "tile-tree-double", "tile-tree-double", "tile-tree",
        "tile-hill", "tile-hill", "tile-rock", "tile-crystal", "tile",
    };

    // A wall of hills around the map: a ring of grass slopes rising away from the
    // play area, then a ring of raised forest and hill tiles along the top.
    private static void BuildBorder(Transform parent, float kitScale, System.Random random)
    {
        // How thick a flat tile is, and how much higher the top of a slope is than that.
        float tileThickness = MeasureModelHeight("tile", kitScale);
        float rise = MeasureModelHeight("tile-slope", kitScale) - tileThickness;

        int slopeRing = GridRadius + 1;
        int ridgeRing = GridRadius + 2;

        for (int x = -ridgeRing; x <= ridgeRing; x++)
        {
            for (int z = -ridgeRing; z <= ridgeRing; z++)
            {
                int ring = Mathf.Max(Mathf.Abs(x), Mathf.Abs(z));
                Vector2Int cell = new Vector2Int(x, z);

                if (ring == slopeRing)
                {
                    // The slope rises toward the outside: north on the top row, east on the right, and so on.
                    bool[] highSides = { z == slopeRing, x == slopeRing, z == -slopeRing, x == -slopeRing };
                    bool isCorner = Mathf.Abs(x) == slopeRing && Mathf.Abs(z) == slopeRing;
                    string modelName = isCorner ? "tile-corner-inner" : "tile-slope";

                    GameObject tile = PlaceTileOnBase(modelName, cell, parent, kitScale, -tileThickness);
                    RotateHighSidesToward(tile, modelName, highSides);
                }
                else if (ring == ridgeRing)
                {
                    string modelName = RidgeModels[random.Next(RidgeModels.Length)];
                    GameObject tile = PlaceTileOnBase(modelName, cell, parent, kitScale, -tileThickness + rise);
                    RotateAroundCenter(tile, 90f * random.Next(4));
                }
            }
        }
    }

    // Puts a tile in a grid cell with its bottom at baseY. Unlike PlaceTile, this
    // works for tiles with trees or hills on top, whose highest point isn't the ground.
    private static GameObject PlaceTileOnBase(string modelName, Vector2Int cell, Transform parent, float kitScale, float baseY)
    {
        GameObject tile = TowerDefenseSetup.InstantiateModel(modelName, parent);
        tile.name = $"{modelName} ({cell.x}, {cell.y})";
        tile.transform.localScale *= kitScale;

        Bounds bounds = TowerDefenseSetup.GetBounds(tile);
        Vector3 cellCenter = new Vector3(cell.x * TileSize, 0f, cell.y * TileSize);
        tile.transform.position += new Vector3(cellCenter.x - bounds.center.x, baseY - bounds.min.y, cellCenter.z - bounds.center.z);

        return tile;
    }

    private static float MeasureModelHeight(string modelName, float kitScale)
    {
        GameObject probe = TowerDefenseSetup.InstantiateModel(modelName, null);
        probe.transform.localScale *= kitScale;
        float height = TowerDefenseSetup.GetBounds(probe).size.y;
        Object.DestroyImmediate(probe);
        return height;
    }

    // Puts a tile in a grid cell with its top surface at y = 0, level with the ground collider.
    internal static GameObject PlaceTile(string modelName, Vector2Int cell, Transform parent, float kitScale)
    {
        GameObject tile = TowerDefenseSetup.InstantiateModel(modelName, parent);
        tile.name = $"{modelName} ({cell.x}, {cell.y})";
        tile.transform.localScale *= kitScale;

        Bounds bounds = TowerDefenseSetup.GetBounds(tile);
        Vector3 cellCenter = new Vector3(cell.x * TileSize, 0f, cell.y * TileSize);
        tile.transform.position += new Vector3(cellCenter.x - bounds.center.x, -bounds.max.y, cellCenter.z - bounds.center.z);

        return tile;
    }

    internal static void PlaceScenery(string modelName, Vector2Int cell, Transform parent, float kitScale, System.Random random)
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
    internal static void RotateToFit(GameObject tile, string modelName, bool[] needOpen)
    {
        RotateToMatch(tile, modelName, FindOpenSides(tile), needOpen);
    }

    // Spins a slope tile until its raised sides face the given directions.
    private static void RotateHighSidesToward(GameObject tile, string modelName, bool[] needHigh)
    {
        RotateToMatch(tile, modelName, FindHighSides(tile), needHigh);
    }

    // Tries each 90 degree turn until the tile's measured sides line up with the wanted ones.
    private static void RotateToMatch(GameObject tile, string modelName, bool[] has, bool[] want)
    {
        for (int turns = 0; turns < 4; turns++)
        {
            bool matches = true;

            for (int side = 0; side < 4; side++)
            {
                if (has[side] != want[(side + turns) % 4])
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

        Debug.LogWarning($"Couldn't work out how to turn {modelName} to fit. It may face the wrong way.", tile);
    }

    // Measures the tile: a side is open where the road meets the edge, which is
    // lower than the raised grass border on closed sides.
    private static bool[] FindOpenSides(GameObject tile)
    {
        float[] heights = MeasureSideHeights(tile);
        float lowest = Mathf.Min(heights);
        float highest = Mathf.Max(heights);
        bool[] open = new bool[4];

        for (int side = 0; side < 4; side++)
        {
            open[side] = highest - lowest > 0.01f && heights[side] < (lowest + highest) / 2f;
        }

        return open;
    }

    // Measures a slope: its raised sides are near the top of its height range.
    // (A slope has one; an inside corner has two, next to its one low corner.)
    private static bool[] FindHighSides(GameObject tile)
    {
        float[] heights = MeasureSideHeights(tile);
        float lowest = Mathf.Min(heights);
        float highest = Mathf.Max(heights);
        bool[] high = new bool[4];

        for (int side = 0; side < 4; side++)
        {
            high[side] = highest - lowest > 0.01f && heights[side] > lowest + (highest - lowest) * 0.75f;
        }

        return high;
    }

    // Surface height just inside the middle of each edge: north, east, south, west.
    private static float[] MeasureSideHeights(GameObject tile)
    {
        Bounds bounds = TowerDefenseSetup.GetBounds(tile);
        float[] heights = new float[4];

        for (int side = 0; side < 4; side++)
        {
            Vector2 offset = new Vector2(Directions[side].x * bounds.extents.x, Directions[side].y * bounds.extents.z) * 0.85f;
            heights[side] = SampleHeight(tile, new Vector2(bounds.center.x, bounds.center.z) + offset);
        }

        return heights;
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
    internal static float MeasureTileWidth()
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
