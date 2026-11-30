using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Menu item that builds the tower and projectile prefabs and wires them into
/// the open scene. Safe to run more than once: it overwrites what it made before.
/// </summary>
public static class TowerDefenseSetup
{
    private const string PrefabFolder = "Assets/Prefabs";
    private const string MaterialFolder = "Assets/Materials";

    [MenuItem("Tower Defense/Set Up Towers")]
    private static void SetUpTowers()
    {
        EnsureFolder(PrefabFolder);
        EnsureFolder(MaterialFolder);

        // Two tower types that differ in rate of fire, projectile speed, and height (rubric, B grade).
        Projectile rapidShot = BuildProjectilePrefab("RapidProjectile", 0.25f, new Color(1f, 0.85f, 0.2f));
        Projectile cannonShot = BuildProjectilePrefab("CannonProjectile", 0.6f, new Color(0.15f, 0.15f, 0.15f));

        Tower rapidTower = BuildTowerPrefab(new TowerStats
        {
            prefabName = "RapidTower",
            displayName = "Rapid Tower",
            description = "short, fires fast, light damage",
            height = 2f,
            width = 1f,
            color = new Color(0.25f, 0.75f, 0.35f),
            projectile = rapidShot,
            fireRate = 3f,
            projectileSpeed = 30f,
            damage = 2f,
            range = 7f,
        });

        Tower cannonTower = BuildTowerPrefab(new TowerStats
        {
            prefabName = "CannonTower",
            displayName = "Cannon Tower",
            description = "tall, fires slowly, heavy damage, long range",
            height = 5f,
            width = 1.4f,
            color = new Color(0.8f, 0.3f, 0.25f),
            projectile = cannonShot,
            fireRate = 0.5f,
            projectileSpeed = 12f,
            damage = 10f,
            range = 12f,
        });

        SetUpScene(new[] { rapidTower, cannonTower });
        DeleteOldAssets();

        Debug.Log("Tower setup done. Save the scene (Cmd+S), then press Play.");
    }

    private struct TowerStats
    {
        public string prefabName;
        public string displayName;
        public string description;
        public float height;
        public float width;
        public Color color;
        public Projectile projectile;
        public float fireRate;
        public float projectileSpeed;
        public float damage;
        public float range;
    }

    private static Projectile BuildProjectilePrefab(string name, float size, Color color)
    {
        GameObject projectile = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        projectile.name = name;
        projectile.transform.localScale = Vector3.one * size;

        // Projectiles hit by reaching their target, so they don't need a collider.
        Object.DestroyImmediate(projectile.GetComponent<Collider>());

        projectile.GetComponent<Renderer>().sharedMaterial = GetMaterial(name, color);
        projectile.AddComponent<Projectile>();

        return SavePrefab(projectile, name).GetComponent<Projectile>();
    }

    private static Tower BuildTowerPrefab(TowerStats stats)
    {
        // The root sits on the ground, so placing it at a click point works.
        GameObject tower = new GameObject(stats.prefabName);

        GameObject body = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        body.name = "Body";
        body.transform.SetParent(tower.transform);
        body.transform.localPosition = new Vector3(0f, stats.height / 2f, 0f);
        body.transform.localScale = new Vector3(stats.width, stats.height / 2f, stats.width); // A unit cylinder is 2 tall.
        body.GetComponent<Renderer>().sharedMaterial = GetMaterial(stats.prefabName, stats.color);

        GameObject firePoint = new GameObject("FirePoint");
        firePoint.transform.SetParent(tower.transform);
        firePoint.transform.localPosition = new Vector3(0f, stats.height + 0.2f, 0f);

        Tower towerComponent = tower.AddComponent<Tower>();
        SerializedObject serialized = new SerializedObject(towerComponent);
        serialized.FindProperty("displayName").stringValue = stats.displayName;
        serialized.FindProperty("description").stringValue = stats.description;
        serialized.FindProperty("projectilePrefab").objectReferenceValue = stats.projectile;
        serialized.FindProperty("firePoint").objectReferenceValue = firePoint.transform;
        serialized.FindProperty("fireRate").floatValue = stats.fireRate;
        serialized.FindProperty("projectileSpeed").floatValue = stats.projectileSpeed;
        serialized.FindProperty("damage").floatValue = stats.damage;
        serialized.FindProperty("range").floatValue = stats.range;
        serialized.ApplyModifiedPropertiesWithoutUndo();

        return SavePrefab(tower, stats.prefabName).GetComponent<Tower>();
    }

    // Removes the single tower type that an earlier version of this menu item made.
    private static void DeleteOldAssets()
    {
        string[] oldPaths =
        {
            $"{PrefabFolder}/Tower.prefab",
            $"{PrefabFolder}/Projectile.prefab",
            $"{MaterialFolder}/Tower.mat",
            $"{MaterialFolder}/Projectile.mat",
        };

        foreach (string path in oldPaths)
        {
            AssetDatabase.DeleteAsset(path); // Does nothing if the file isn't there.
        }
    }

    private static void SetUpScene(Tower[] towerPrefabs)
    {
        TowerPlacer placer = Object.FindAnyObjectByType<TowerPlacer>();

        if (placer == null)
        {
            placer = new GameObject("TowerPlacer").AddComponent<TowerPlacer>();
            Undo.RegisterCreatedObjectUndo(placer.gameObject, "Add TowerPlacer");
        }

        SerializedObject serializedPlacer = new SerializedObject(placer);
        SerializedProperty prefabList = serializedPlacer.FindProperty("towerPrefabs");
        prefabList.arraySize = towerPrefabs.Length;

        for (int i = 0; i < towerPrefabs.Length; i++)
        {
            prefabList.GetArrayElementAtIndex(i).objectReferenceValue = towerPrefabs[i];
        }

        serializedPlacer.ApplyModifiedProperties();

        // The rubric says the game ends as soon as one enemy gets through.
        GameManager gameManager = Object.FindAnyObjectByType<GameManager>();

        if (gameManager != null)
        {
            SerializedObject serializedManager = new SerializedObject(gameManager);
            serializedManager.FindProperty("startingLives").intValue = 1;
            serializedManager.ApplyModifiedProperties();
        }
        else
        {
            Debug.LogWarning("No GameManager in the open scene. Open Level-1 and run this again.");
        }

        EditorSceneManager.MarkSceneDirty(placer.gameObject.scene);
    }

    private static GameObject SavePrefab(GameObject instance, string name)
    {
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(instance, $"{PrefabFolder}/{name}.prefab");
        Object.DestroyImmediate(instance);
        return prefab;
    }

    private static Material GetMaterial(string name, Color color)
    {
        string assetPath = $"{MaterialFolder}/{name}.mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(assetPath);

        if (material == null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            material = new Material(shader);
            AssetDatabase.CreateAsset(material, assetPath);
        }

        material.color = color; // Sets the shader's main color (_BaseColor in URP).
        EditorUtility.SetDirty(material);
        return material;
    }

    private static void EnsureFolder(string path)
    {
        if (!AssetDatabase.IsValidFolder(path))
        {
            string parent = System.IO.Path.GetDirectoryName(path);
            string folder = System.IO.Path.GetFileName(path);
            AssetDatabase.CreateFolder(parent, folder);
        }
    }
}
