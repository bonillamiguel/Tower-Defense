using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Menu item that builds the tower, projectile, and enemy prefabs from the
/// Kenney Tower Defense Kit models in Assets/Models and wires them into the
/// open scene. Safe to run more than once: it overwrites what it made before.
/// </summary>
public static class TowerDefenseSetup
{
    private const string PrefabFolder = "Assets/Prefabs";
    private const string MaterialFolder = "Assets/Materials";
    private const string ModelFolder = "Assets/Models";
    private const string BaseEnemyPath = PrefabFolder + "/Enemy.prefab";

    [MenuItem("Tower Defense/Set Up Level")]
    private static void SetUpLevel()
    {
        EnsureFolder(PrefabFolder);

        if (LoadModel("tower-round-bottom-a") == null)
        {
            return; // LoadModel already explained what's missing.
        }

        Projectile rapidShot = BuildProjectilePrefab("RapidProjectile", "weapon-ammo-bullet", 0.35f);
        Projectile cannonShot = BuildProjectilePrefab("CannonProjectile", "weapon-ammo-cannonball", 0.6f);
        Projectile sniperShot = BuildProjectilePrefab("SniperProjectile", "weapon-ammo-arrow", 1.2f, pointAlongFlight: true);

        // Two tower types that differ in rate of fire, projectile speed, and height (rubric, B grade).
        // Each tower is a stack of kit pieces, bottom to top, with a weapon on top.
        Tower rapidTower = BuildTowerPrefab(new TowerStats
        {
            prefabName = "RapidTower",
            displayName = "Rapid Tower",
            description = "short, fires fast, light damage",
            pieces = new[] { "tower-square-bottom-a", "tower-square-top-a", "weapon-turret" },
            width = 1.6f,
            projectile = rapidShot,
            fireRate = 3f,
            projectileSpeed = 30f,
            damage = 2f,
            range = 7f,
            turnSpeed = 540f, // Snappy little turret.
        });

        Tower cannonTower = BuildTowerPrefab(new TowerStats
        {
            prefabName = "CannonTower",
            displayName = "Cannon Tower",
            description = "tall, fires slowly, heavy damage, long range",
            pieces = new[]
            {
                "tower-round-bottom-a", "tower-round-middle-a", "tower-round-middle-b",
                "tower-round-middle-a", "tower-round-top-a", "weapon-cannon",
            },
            width = 1.8f,
            projectile = cannonShot,
            fireRate = 0.5f,
            projectileSpeed = 12f,
            damage = 10f,
            range = 12f,
            turnSpeed = 180f, // Heavy cannon swings around slowly.
        });

        Tower sniperTower = BuildTowerPrefab(new TowerStats
        {
            prefabName = "SniperTower",
            displayName = "Sniper Tower",
            description = "huge range, very slow, arrows pierce 3 UFOs",
            pieces = new[]
            {
                "tower-square-bottom-b", "tower-square-middle-a", "tower-square-middle-b",
                "tower-square-middle-a", "tower-square-top-b", "weapon-ballista",
            },
            width = 1.6f,
            projectile = sniperShot,
            fireRate = 1f / 3f, // One shot every 3 seconds.
            projectileSpeed = 60f,
            damage = 15f,
            range = 20f,
            turnSpeed = 120f, // Takes its time lining up a shot.
            enemiesPerShot = 3, // Arrows pierce through up to 3 UFOs.
        });

        // Enemy types that differ in speed and HP (rubric, A grade).
        // The existing Enemy prefab is the basic type; the others are copies of it.
        Enemy basicEnemy = BuildEnemyPrefab("Enemy", "enemy-ufo-a", speed: 6f, health: 10f, size: 2f);
        Enemy fastEnemy = BuildEnemyPrefab("FastEnemy", "enemy-ufo-b", speed: 11f, health: 4f, size: 1.3f);
        Enemy tankEnemy = BuildEnemyPrefab("TankEnemy", "enemy-ufo-c", speed: 3f, health: 45f, size: 3f);

        if (basicEnemy == null || fastEnemy == null || tankEnemy == null)
        {
            return; // BuildEnemyPrefab already logged why.
        }

        SetUpScene(new[] { rapidTower, cannonTower, sniperTower });
        SetUpWaves(basicEnemy, fastEnemy, tankEnemy);
        DeleteOldAssets();

        Debug.Log("Level setup done. Save the scene (Cmd+S), then press Play.");
    }

    private struct TowerStats
    {
        public string prefabName;
        public string displayName;
        public string description;
        public string[] pieces;
        public float width;
        public Projectile projectile;
        public float fireRate;
        public float projectileSpeed;
        public float damage;
        public float range;
        public float turnSpeed;
        public int enemiesPerShot; // 0 means the default of 1.
    }

    private static Tower BuildTowerPrefab(TowerStats stats)
    {
        // The root sits on the ground, so placing it at a click point works.
        GameObject tower = new GameObject(stats.prefabName);
        GameObject model = new GameObject("Model");
        model.transform.SetParent(tower.transform, false);

        // Stack each piece on top of the one below it. The last piece is the
        // weapon, which goes on a "Turret" pivot so the tower can swivel it to aim.
        float stackTop = 0f;
        Transform turret = null;

        for (int i = 0; i < stats.pieces.Length; i++)
        {
            bool isWeapon = i == stats.pieces.Length - 1;
            Transform parent = model.transform;

            if (isWeapon)
            {
                turret = new GameObject("Turret").transform;
                turret.SetParent(model.transform, false);
                turret.localPosition = new Vector3(0f, stackTop, 0f);
                parent = turret;
            }

            GameObject piece = InstantiateModel(stats.pieces[i], parent);
            Bounds pieceBounds = GetBounds(piece);
            piece.transform.position += new Vector3(-pieceBounds.center.x, stackTop - pieceBounds.min.y, -pieceBounds.center.z);
            stackTop += pieceBounds.size.y;
        }

        // Scale the whole stack so the tower is the chosen width.
        Bounds modelBounds = GetBounds(model);
        float widest = Mathf.Max(modelBounds.size.x, modelBounds.size.z);
        model.transform.localScale = Vector3.one * (stats.width / widest);
        modelBounds = GetBounds(model);

        // A box collider lets the placer tell when a click lands on a tower.
        BoxCollider collider = tower.AddComponent<BoxCollider>();
        collider.center = modelBounds.center;
        collider.size = modelBounds.size;

        GameObject firePoint = new GameObject("FirePoint");
        firePoint.transform.SetParent(tower.transform, false);
        firePoint.transform.localPosition = new Vector3(0f, modelBounds.max.y + 0.2f, 0f);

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
        serialized.FindProperty("turret").objectReferenceValue = turret;
        serialized.FindProperty("turnSpeed").floatValue = stats.turnSpeed;
        serialized.FindProperty("enemiesPerShot").intValue = Mathf.Max(1, stats.enemiesPerShot);
        serialized.ApplyModifiedPropertiesWithoutUndo();

        Debug.Log($"{stats.prefabName} is {modelBounds.size.y:0.0} units tall.");
        return SavePrefab(tower, stats.prefabName).GetComponent<Tower>();
    }

    // pointAlongFlight: for long projectiles like arrows, turns the model so its
    // long side faces forward, since Projectile points the object where it flies.
    private static Projectile BuildProjectilePrefab(string name, string modelName, float size, bool pointAlongFlight = false)
    {
        GameObject projectile = new GameObject(name);

        GameObject model = InstantiateModel(modelName, projectile.transform);
        if (pointAlongFlight)
        {
            AlignLongestSideForward(model);
        }

        FitAndCenter(model, size);

        // Projectiles fly under physics and detect hits with a trigger, so they
        // pass through things without bouncing off them.
        SphereCollider collider = projectile.AddComponent<SphereCollider>();
        collider.isTrigger = true;
        collider.radius = size / 2f;

        Rigidbody body = projectile.AddComponent<Rigidbody>();
        body.useGravity = false;
        body.interpolation = RigidbodyInterpolation.Interpolate;
        body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;

        projectile.AddComponent<Projectile>();

        return SavePrefab(projectile, name).GetComponent<Projectile>();
    }

    private static Enemy BuildEnemyPrefab(string name, string modelName, float speed, float health, float size)
    {
        if (AssetDatabase.LoadAssetAtPath<Enemy>(BaseEnemyPath) == null)
        {
            Debug.LogError($"Couldn't find an Enemy component on {BaseEnemyPath}, so no enemy types were made.");
            return null;
        }

        GameObject enemy = PrefabUtility.LoadPrefabContents(BaseEnemyPath);
        enemy.name = name;

        // Clear out the old capsule (or the model from an earlier run of this menu).
        foreach (Collider oldCollider in enemy.GetComponents<Collider>())
        {
            Object.DestroyImmediate(oldCollider);
        }

        Object.DestroyImmediate(enemy.GetComponent<MeshRenderer>());
        Object.DestroyImmediate(enemy.GetComponent<MeshFilter>());

        for (int i = enemy.transform.childCount - 1; i >= 0; i--)
        {
            Object.DestroyImmediate(enemy.transform.GetChild(i).gameObject);
        }

        // The root is the enemy's center, hovering at its own size above the ground.
        enemy.transform.localScale = Vector3.one;
        enemy.transform.rotation = Quaternion.identity;
        enemy.transform.position = new Vector3(0f, size * 0.75f, 0f);

        GameObject model = InstantiateModel(modelName, enemy.transform);
        Bounds bounds = FitAndCenter(model, size);

        BoxCollider collider = enemy.AddComponent<BoxCollider>();
        collider.center = Vector3.zero;
        collider.size = bounds.size;

        SerializedObject serialized = new SerializedObject(enemy.GetComponent<Enemy>());
        serialized.FindProperty("speed").floatValue = speed;
        serialized.FindProperty("maxHealth").floatValue = health;
        serialized.ApplyModifiedPropertiesWithoutUndo();

        GameObject saved = PrefabUtility.SaveAsPrefabAsset(enemy, $"{PrefabFolder}/{name}.prefab");
        PrefabUtility.UnloadPrefabContents(enemy);
        return saved.GetComponent<Enemy>();
    }

    // Applies the open level's wave preset without rebuilding any prefabs.
    [MenuItem("Tower Defense/Set Waves for This Level")]
    private static void SetWavesForThisLevel()
    {
        Enemy basic = AssetDatabase.LoadAssetAtPath<Enemy>(BaseEnemyPath);
        Enemy fast = AssetDatabase.LoadAssetAtPath<Enemy>($"{PrefabFolder}/FastEnemy.prefab");
        Enemy tank = AssetDatabase.LoadAssetAtPath<Enemy>($"{PrefabFolder}/TankEnemy.prefab");

        if (basic == null || fast == null || tank == null)
        {
            Debug.LogError("Enemy prefabs are missing. Run Tower Defense > Set Up Level first.");
            return;
        }

        SetUpWaves(basic, fast, tank);
    }

    // Each wave: seconds between spawns, then (enemy type, count) groups in spawn order.
    // Levels without a preset here keep whatever waves are set in the Inspector.
    private static (float interval, (Enemy type, int count)[] groups)[] WavePreset(string levelName, Enemy basic, Enemy fast, Enemy tank)
    {
        switch (levelName)
        {
            case "Level-1":
                return new[]
                {
                    (1.0f, new[] { (basic, 6) }),
                    (0.7f, new[] { (fast, 6), (basic, 4) }),
                    (0.8f, new[] { (tank, 2), (basic, 6), (fast, 6) }),
                    (0.6f, new[] { (fast, 8), (tank, 4), (fast, 8) }),
                };

            // Harder: a longer road gives towers more time per UFO, so send far more,
            // packed tighter, with Tanks from wave 2 and a Tank-heavy sixth wave.
            case "Level-2":
                return new[]
                {
                    (0.7f, new[] { (basic, 10), (fast, 6) }),
                    (0.5f, new[] { (fast, 16), (tank, 3) }),
                    (0.6f, new[] { (tank, 6), (basic, 10), (fast, 10) }),
                    (0.4f, new[] { (fast, 24), (tank, 5) }),
                    (0.5f, new[] { (tank, 10), (fast, 16), (basic, 12) }),
                    (0.4f, new[] { (tank, 14), (fast, 20) }),
                };

            default:
                return null;
        }
    }

    private static void SetUpWaves(Enemy basic, Enemy fast, Enemy tank)
    {
        EnemySpawner spawner = Object.FindAnyObjectByType<EnemySpawner>();

        if (spawner == null)
        {
            Debug.LogWarning("No EnemySpawner in the open scene, so waves weren't set up.");
            return;
        }

        string levelName = spawner.gameObject.scene.name;
        var waves = WavePreset(levelName, basic, fast, tank);

        if (waves == null)
        {
            Debug.Log($"No wave preset for {levelName} in TowerDefenseSetup.cs, so its waves in the Inspector were kept.");
            return;
        }

        SerializedObject serialized = new SerializedObject(spawner);
        SerializedProperty waveList = serialized.FindProperty("waves");
        waveList.arraySize = waves.Length;

        for (int i = 0; i < waves.Length; i++)
        {
            SerializedProperty wave = waveList.GetArrayElementAtIndex(i);
            wave.FindPropertyRelative("spawnInterval").floatValue = waves[i].interval;

            SerializedProperty groupList = wave.FindPropertyRelative("groups");
            groupList.arraySize = waves[i].groups.Length;

            for (int j = 0; j < waves[i].groups.Length; j++)
            {
                SerializedProperty group = groupList.GetArrayElementAtIndex(j);
                group.FindPropertyRelative("enemyPrefab").objectReferenceValue = waves[i].groups[j].type;
                group.FindPropertyRelative("count").intValue = waves[i].groups[j].count;
            }
        }

        serialized.ApplyModifiedProperties();
        EditorSceneManager.MarkSceneDirty(spawner.gameObject.scene);
        Debug.Log($"Set {waves.Length} waves for {levelName}. Save the scene (Cmd+S).");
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

    // Removes colored materials and the single tower type that earlier versions of this menu made.
    private static void DeleteOldAssets()
    {
        string[] oldPaths =
        {
            $"{PrefabFolder}/Tower.prefab",
            $"{PrefabFolder}/Projectile.prefab",
            $"{MaterialFolder}/Tower.mat",
            $"{MaterialFolder}/Projectile.mat",
            $"{MaterialFolder}/RapidTower.mat",
            $"{MaterialFolder}/CannonTower.mat",
            $"{MaterialFolder}/RapidProjectile.mat",
            $"{MaterialFolder}/CannonProjectile.mat",
            $"{MaterialFolder}/Enemy.mat",
            $"{MaterialFolder}/FastEnemy.mat",
            $"{MaterialFolder}/TankEnemy.mat",
        };

        foreach (string path in oldPaths)
        {
            AssetDatabase.DeleteAsset(path); // Does nothing if the file isn't there.
        }

        if (AssetDatabase.IsValidFolder(MaterialFolder) && AssetDatabase.FindAssets("", new[] { MaterialFolder }).Length == 0)
        {
            AssetDatabase.DeleteAsset(MaterialFolder);
        }
    }

    internal static GameObject LoadModel(string modelName)
    {
        string path = $"{ModelFolder}/{modelName}.fbx";
        GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(path);

        if (model == null)
        {
            Debug.LogError($"Couldn't find {path}. Import the Kenney Tower Defense Kit FBX models into {ModelFolder}.");
        }

        return model;
    }

    internal static GameObject InstantiateModel(string modelName, Transform parent)
    {
        GameObject model = LoadModel(modelName);
        GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(model, parent);
        instance.transform.localPosition = Vector3.zero;
        instance.transform.localRotation = Quaternion.identity;

        // The models are only for looks; gameplay colliders live on the root.
        foreach (Collider modelCollider in instance.GetComponentsInChildren<Collider>())
        {
            Object.DestroyImmediate(modelCollider);
        }

        return instance;
    }

    // Scales a model so its largest side is `size`, and centers it on its parent.
    // Returns the model's bounds in the parent's space.
    // Turns a model so its longest side runs along the parent's forward (Z) axis.
    private static void AlignLongestSideForward(GameObject model)
    {
        Vector3 size = GetBounds(model).size;

        if (size.x >= size.y && size.x >= size.z)
        {
            model.transform.Rotate(0f, 90f, 0f, Space.World);
        }
        else if (size.y >= size.x && size.y >= size.z)
        {
            model.transform.Rotate(90f, 0f, 0f, Space.World);
        }
    }

    internal static Bounds FitAndCenter(GameObject model, float size)
    {
        Bounds bounds = GetBounds(model);
        float largest = Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z);
        model.transform.localScale *= size / largest;

        bounds = GetBounds(model);
        model.transform.localPosition -= bounds.center - model.transform.parent.position;

        bounds = GetBounds(model);
        bounds.center -= model.transform.parent.position;
        return bounds;
    }

    // Combined bounds of every mesh under `root`, in world space. Works on
    // objects that aren't in a scene yet, unlike Renderer.bounds.
    internal static Bounds GetBounds(GameObject root)
    {
        Bounds bounds = new Bounds(root.transform.position, Vector3.zero);
        bool first = true;

        foreach (MeshFilter filter in root.GetComponentsInChildren<MeshFilter>())
        {
            if (filter.sharedMesh == null)
            {
                continue;
            }

            Bounds local = filter.sharedMesh.bounds;
            Matrix4x4 toWorld = filter.transform.localToWorldMatrix;

            for (int i = 0; i < 8; i++)
            {
                Vector3 corner = local.center + Vector3.Scale(local.extents,
                    new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                Vector3 worldCorner = toWorld.MultiplyPoint3x4(corner);

                if (first)
                {
                    bounds = new Bounds(worldCorner, Vector3.zero);
                    first = false;
                }
                else
                {
                    bounds.Encapsulate(worldCorner);
                }
            }
        }

        return bounds;
    }

    private static GameObject SavePrefab(GameObject instance, string name)
    {
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(instance, $"{PrefabFolder}/{name}.prefab");
        Object.DestroyImmediate(instance);
        return prefab;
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
