using System.Collections;
using UnityEngine;

/// <summary>
/// Spawns waves of enemies at the start of a WaypointPath.
/// Each wave is a list of groups, like "5 basic enemies, then 3 tanks".
/// </summary>
public class EnemySpawner : MonoBehaviour
{
    [System.Serializable]
    private class EnemyGroup
    {
        [Tooltip("Which enemy type this group spawns.")]
        public Enemy enemyPrefab;

        [Tooltip("How many of that enemy to spawn.")]
        public int count = 5;
    }

    [System.Serializable]
    private class Wave
    {
        [Tooltip("Groups spawn in order, top to bottom.")]
        public EnemyGroup[] groups;

        [Tooltip("Seconds between each enemy in this wave.")]
        public float spawnInterval = 1f;
    }

    [Tooltip("Leave empty to use the first WaypointPath found in the scene.")]
    [SerializeField] private WaypointPath path;

    [Tooltip("Build time before the first wave, in seconds. The player can skip it with Space.")]
    [SerializeField] private float preRoundTime = 15f;

    [Tooltip("Countdown between the last spawn of one wave and the start of the next, in seconds. Also skippable.")]
    [SerializeField] private float timeBetweenWaves = 5f;

    [SerializeField] private Wave[] waves;

    /// <summary>True once the last enemy of the last wave has spawned.</summary>
    public bool AllWavesSpawned { get; private set; }

    /// <summary>The wave in progress, counting from 1. 0 before the first wave starts.</summary>
    public int CurrentWave { get; private set; }

    public int WaveCount => waves != null ? waves.Length : 0;

    /// <summary>Seconds until the next wave starts, or 0 while a wave is spawning.</summary>
    public float Countdown { get; private set; }

    public bool IsCountingDown => Countdown > 0f;

    private bool skipCountdown;

    /// <summary>Ends the current countdown so the next wave starts right away.</summary>
    public void StartNextWaveNow()
    {
        if (IsCountingDown)
        {
            skipCountdown = true;
        }
    }

    private void Start()
    {
        if (path == null)
        {
            path = FindAnyObjectByType<WaypointPath>();
        }

        if (path == null || path.Count < 2 || waves == null || waves.Length == 0)
        {
            Debug.LogError("EnemySpawner needs waves and a WaypointPath with at least 2 waypoints.", this);
            enabled = false;
            return;
        }

        StartCoroutine(RunWaves());
    }

    private IEnumerator RunWaves()
    {
        yield return CountDown(preRoundTime);

        for (int i = 0; i < waves.Length; i++)
        {
            CurrentWave = i + 1;
            Debug.Log($"Wave {CurrentWave} of {waves.Length} started.");

            foreach (EnemyGroup group in waves[i].groups)
            {
                if (group.enemyPrefab == null)
                {
                    Debug.LogError($"Wave {i + 1} has a group with no enemy prefab.", this);
                    continue;
                }

                for (int j = 0; j < group.count; j++)
                {
                    SpawnEnemy(group.enemyPrefab);
                    yield return new WaitForSeconds(waves[i].spawnInterval);
                }
            }

            if (i < waves.Length - 1)
            {
                yield return CountDown(timeBetweenWaves);
            }
        }

        AllWavesSpawned = true;
        Debug.Log("All waves have spawned.");
    }

    // Waits the given seconds while publishing the time left, unless the player skips it.
    private IEnumerator CountDown(float seconds)
    {
        skipCountdown = false;
        Countdown = seconds;

        while (Countdown > 0f && !skipCountdown)
        {
            yield return null;
            Countdown -= Time.deltaTime;
        }

        Countdown = 0f;
        skipCountdown = false;
    }

    private void SpawnEnemy(Enemy enemyPrefab)
    {
        // Keep the prefab's height so the enemy stands on the ground.
        Vector3 position = path.GetPosition(0);
        position.y = enemyPrefab.transform.position.y;

        Instantiate(enemyPrefab, position, Quaternion.identity);
    }
}
