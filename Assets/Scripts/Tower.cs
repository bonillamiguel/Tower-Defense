using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Fires projectiles at the closest enemy within range.
/// </summary>
public class Tower : MonoBehaviour
{
    private static readonly List<Tower> active = new List<Tower>();

    /// <summary>Every tower currently in the scene, so placement can check spacing.</summary>
    public static IReadOnlyList<Tower> Active => active;

    [Tooltip("Name shown to the player when choosing a tower.")]
    [SerializeField] private string displayName = "Tower";

    [Tooltip("Short description shown to the player when choosing a tower.")]
    [SerializeField] private string description = "";

    [Tooltip("The projectile prefab to fire.")]
    [SerializeField] private Projectile projectilePrefab;

    [Tooltip("Where projectiles spawn, usually the top of the tower. Leave empty to use the tower's position.")]
    [SerializeField] private Transform firePoint;

    [Tooltip("How far this tower can reach, in units.")]
    [SerializeField] private float range = 8f;

    [Tooltip("Shots per second.")]
    [SerializeField] private float fireRate = 1f;

    [Tooltip("Damage dealt by each shot.")]
    [SerializeField] private float damage = 5f;

    [Tooltip("How fast projectiles fly, in units per second.")]
    [SerializeField] private float projectileSpeed = 20f;

    private float cooldown;

    public string DisplayName => displayName;
    public string Description => description;

    private void OnEnable()
    {
        active.Add(this);
    }

    private void OnDisable()
    {
        active.Remove(this);
    }

    private void Start()
    {
        if (projectilePrefab == null)
        {
            Debug.LogError("Tower needs a projectile prefab.", this);
            enabled = false;
        }
    }

    private void Update()
    {
        cooldown -= Time.deltaTime;

        if (cooldown > 0f)
        {
            return;
        }

        Enemy target = FindClosestEnemyInRange();

        if (target != null)
        {
            Vector3 spawnPosition = firePoint != null ? firePoint.position : transform.position;
            Projectile projectile = Instantiate(projectilePrefab, spawnPosition, Quaternion.identity);
            projectile.Launch(target, damage, projectileSpeed);
            cooldown = 1f / fireRate;
        }
    }

    private Enemy FindClosestEnemyInRange()
    {
        Enemy closest = null;
        float closestDistance = range;

        foreach (Enemy enemy in Enemy.Active)
        {
            float distance = Vector3.Distance(transform.position, enemy.transform.position);

            if (distance <= closestDistance)
            {
                closest = enemy;
                closestDistance = distance;
            }
        }

        return closest;
    }

    // Shows the tower's range in the Scene view when it's selected.
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, range);
    }
}
