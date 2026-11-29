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

        Projectile projectilePrefab = BuildProjectilePrefab();
        Tower towerPrefab = BuildTowerPrefab(projectilePrefab);
        SetUpScene(towerPrefab);

        Debug.Log("Tower setup done. Save the scene (Cmd+S), then press Play.");
    }

    private static Projectile BuildProjectilePrefab()
    {
        GameObject projectile = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        projectile.name = "Projectile";
        projectile.transform.localScale = Vector3.one * 0.3f;

        // Projectiles hit by reaching their target, so they don't need a collider.
        Object.DestroyImmediate(projectile.GetComponent<Collider>());

        projectile.GetComponent<Renderer>().sharedMaterial = GetMaterial("Projectile", new Color(1f, 0.85f, 0.2f));
        projectile.AddComponent<Projectile>();

        return SavePrefab(projectile, "Projectile").GetComponent<Projectile>();
    }

    private static Tower BuildTowerPrefab(Projectile projectilePrefab)
    {
        const float height = 3f;

        // The root sits on the ground, so placing it at a click point works.
        GameObject tower = new GameObject("Tower");

        GameObject body = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        body.name = "Body";
        body.transform.SetParent(tower.transform);
        body.transform.localPosition = new Vector3(0f, height / 2f, 0f);
        body.transform.localScale = new Vector3(1f, height / 2f, 1f); // A unit cylinder is 2 tall.
        body.GetComponent<Renderer>().sharedMaterial = GetMaterial("Tower", new Color(0.25f, 0.45f, 0.85f));

        GameObject firePoint = new GameObject("FirePoint");
        firePoint.transform.SetParent(tower.transform);
        firePoint.transform.localPosition = new Vector3(0f, height + 0.2f, 0f);

        Tower towerComponent = tower.AddComponent<Tower>();
        SerializedObject serialized = new SerializedObject(towerComponent);
        serialized.FindProperty("projectilePrefab").objectReferenceValue = projectilePrefab;
        serialized.FindProperty("firePoint").objectReferenceValue = firePoint.transform;
        serialized.ApplyModifiedPropertiesWithoutUndo();

        return SavePrefab(tower, "Tower").GetComponent<Tower>();
    }

    private static void SetUpScene(Tower towerPrefab)
    {
        TowerPlacer placer = Object.FindAnyObjectByType<TowerPlacer>();

        if (placer == null)
        {
            placer = new GameObject("TowerPlacer").AddComponent<TowerPlacer>();
            Undo.RegisterCreatedObjectUndo(placer.gameObject, "Add TowerPlacer");
        }

        SerializedObject serializedPlacer = new SerializedObject(placer);
        serializedPlacer.FindProperty("towerPrefab").objectReferenceValue = towerPrefab;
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
