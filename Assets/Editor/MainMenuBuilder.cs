using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Menu item that builds the MainMenu scene: the title screen UI over a small
/// diorama of the game built from the Kenney kit, with a slowly circling camera.
/// Safe to run more than once: it rebuilds the scene from scratch.
/// </summary>
public static class MainMenuBuilder
{
    // The diorama covers this many tiles out from the center in each direction.
    private const int GridRadius = 3;

    private const float SceneryChance = 0.3f;
    private const int RandomSeed = 7;

    private static readonly string[] SceneryModels =
    {
        "detail-tree", "detail-tree-large", "detail-tree-large", "detail-rocks", "detail-crystal",
    };

    [MenuItem("Tower Defense/Build Main Menu")]
    private static void BuildMainMenu()
    {
        if (TowerDefenseSetup.LoadModel("tile") == null)
        {
            return; // LoadModel already explained what's missing.
        }

        for (int i = 0; i < SceneManager.sceneCount; i++)
        {
            if (SceneManager.GetSceneAt(i).path == BuildScenes.MainMenuPath)
            {
                Debug.LogError("Open Level-1 (not the MainMenu scene) and run this again, since it rebuilds MainMenu from scratch.");
                return;
            }
        }

        // Building the menu briefly opens a second scene, so save any changes first.
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
        {
            return;
        }

        Scene previousScene = SceneManager.GetActiveScene();
        Scene menu = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
        SceneManager.SetActiveScene(menu);

        CreateCamera();
        CreateLight();
        new GameObject("Main Menu").AddComponent<MainMenu>();
        BuildDiorama();

        EditorSceneManager.SaveScene(menu, BuildScenes.MainMenuPath);
        SceneManager.SetActiveScene(previousScene);
        EditorSceneManager.CloseScene(menu, true);

        BuildScenes.Update();
        Debug.Log($"Main menu saved to {BuildScenes.MainMenuPath}. Open it and press Play to try it.");
    }

    private static void CreateCamera()
    {
        GameObject cameraObject = new GameObject("Main Camera") { tag = "MainCamera" };
        Camera camera = cameraObject.AddComponent<Camera>();
        camera.clearFlags = CameraClearFlags.Skybox;
        camera.fieldOfView = 50f;
        cameraObject.AddComponent<AudioListener>();
        cameraObject.AddComponent<MenuCamera>();

        // Start where the camera will be on its first frame, so the Scene view preview matches.
        cameraObject.transform.position = new Vector3(0f, 12f, 22f);
        cameraObject.transform.LookAt(Vector3.zero);
    }

    private static void CreateLight()
    {
        GameObject lightObject = new GameObject("Directional Light");
        Light light = lightObject.AddComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = 1.2f;
        light.shadows = LightShadows.Soft;
        lightObject.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
    }

    private static void BuildDiorama()
    {
        Transform diorama = new GameObject("Diorama").transform;
        float kitScale = LevelDecorator.TileSize / LevelDecorator.MeasureTileWidth();
        var random = new System.Random(RandomSeed);

        // A road straight across the middle, from a spawn portal to an exit portal.
        for (int x = -GridRadius; x <= GridRadius; x++)
        {
            bool[] needOpen = { false, x < GridRadius, false, x > -GridRadius }; // North, east, south, west.

            string modelName = x == -GridRadius ? "tile-spawn-end"
                : x == GridRadius ? "tile-spawn-end-round"
                : "tile-straight";

            GameObject tile = LevelDecorator.PlaceTile(modelName, new Vector2Int(x, 0), diorama, kitScale);
            LevelDecorator.RotateToFit(tile, modelName, needOpen);
        }

        // Grass everywhere else, with one of each tower and scenery scattered on others.
        Vector2Int rapidCell = new Vector2Int(-1, 1);
        Vector2Int cannonCell = new Vector2Int(1, -1);
        Vector2Int sniperCell = new Vector2Int(2, 1);

        for (int x = -GridRadius; x <= GridRadius; x++)
        {
            for (int z = -GridRadius; z <= GridRadius; z++)
            {
                Vector2Int cell = new Vector2Int(x, z);

                if (z == 0)
                {
                    continue; // Road.
                }

                LevelDecorator.PlaceTile("tile", cell, diorama, kitScale);

                if (cell == rapidCell)
                {
                    PlaceTower("RapidTower", cell, diorama);
                }
                else if (cell == cannonCell)
                {
                    PlaceTower("CannonTower", cell, diorama);
                }
                else if (cell == sniperCell)
                {
                    PlaceTower("SniperTower", cell, diorama);
                }
                else if (random.NextDouble() < SceneryChance)
                {
                    string modelName = SceneryModels[random.Next(SceneryModels.Length)];
                    LevelDecorator.PlaceScenery(modelName, cell, diorama, kitScale, random);
                }
            }
        }

        // A few UFOs flying down the road.
        PlaceUfo("enemy-ufo-a", 2f, new Vector3(-6f, 1.5f, 0f), diorama);
        PlaceUfo("enemy-ufo-b", 1.3f, new Vector3(-1f, 1f, 0f), diorama);
        PlaceUfo("enemy-ufo-c", 3f, new Vector3(5f, 2.25f, 0f), diorama);
    }

    private static void PlaceTower(string prefabName, Vector2Int cell, Transform parent)
    {
        string path = $"Assets/Prefabs/{prefabName}.prefab";
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);

        if (prefab == null)
        {
            Debug.LogWarning($"Couldn't find {path}, so the menu has no {prefabName}. Run Tower Defense > Set Up Level first.");
            return;
        }

        GameObject tower = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        tower.transform.position = new Vector3(cell.x * LevelDecorator.TileSize, 0f, cell.y * LevelDecorator.TileSize);
        tower.transform.rotation = Quaternion.Euler(0f, 200f, 0f);
    }

    // Just the model, without the Enemy script, so it sits still instead of looking for a path.
    private static void PlaceUfo(string modelName, float size, Vector3 position, Transform parent)
    {
        GameObject ufo = new GameObject(modelName);
        ufo.transform.SetParent(parent);

        GameObject model = TowerDefenseSetup.InstantiateModel(modelName, ufo.transform);
        TowerDefenseSetup.FitAndCenter(model, size);

        ufo.transform.position = position;
        ufo.transform.rotation = Quaternion.Euler(0f, 90f, 0f); // Heading toward the exit.
    }
}
