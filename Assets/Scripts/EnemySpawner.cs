using System.Collections;
using UnityEngine;

/// <summary>
/// Spawns waves of enemies at the start of a WaypointPath.
/// </summary>
public class EnemySpawner : MonoBehaviour
{
    [System.Serializable]
    private class Wave
    {
        [Tooltip("How many enemies this wave spawns.")]
        public int enemyCount = 5;

        [Tooltip("Seconds between each enemy in this wave.")]
        public float spawnInterval = 1f;
    }

    [Tooltip("The enemy prefab to spawn.")]
    [SerializeField] private Enemy enemyPrefab;

    [Tooltip("Leave empty to use the first WaypointPath found in the scene.")]
    [SerializeField] private WaypointPath path;

    [Tooltip("Seconds to wait before the first wave.")]
    [SerializeField] private float firstWaveDelay = 2f;

    [Tooltip("Seconds between the last spawn of one wave and the start of the next.")]
    [SerializeField] private float timeBetweenWaves = 5f;

    [SerializeField] private Wave[] waves =
    {
        new Wave { enemyCount = 5, spawnInterval = 1f },
        new Wave { enemyCount = 8, spawnInterval = 0.8f },
        new Wave { enemyCount = 12, spawnInterval = 0.6f },
    };

    private void Start()
    {
        if (path == null)
        {
            path = FindAnyObjectByType<WaypointPath>();
        }

        if (enemyPrefab == null || path == null || path.Count < 2)
        {
            Debug.LogError("EnemySpawner needs an enemy prefab and a WaypointPath with at least 2 waypoints.", this);
            enabled = false;
            return;
        }

        StartCoroutine(RunWaves());
    }

    private IEnumerator RunWaves()
    {
        yield return new WaitForSeconds(firstWaveDelay);

        for (int i = 0; i < waves.Length; i++)
        {
            Debug.Log($"Wave {i + 1} of {waves.Length} started.");

            for (int j = 0; j < waves[i].enemyCount; j++)
            {
                SpawnEnemy();
                yield return new WaitForSeconds(waves[i].spawnInterval);
            }

            if (i < waves.Length - 1)
            {
                yield return new WaitForSeconds(timeBetweenWaves);
            }
        }

        Debug.Log("All waves have spawned.");
    }

    private void SpawnEnemy()
    {
        // Keep the prefab's height so the enemy stands on the ground.
        Vector3 position = path.GetPosition(0);
        position.y = enemyPrefab.transform.position.y;

        Instantiate(enemyPrefab, position, Quaternion.identity);
    }
}
