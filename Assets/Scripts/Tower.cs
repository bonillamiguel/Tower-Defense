using UnityEngine;

/// <summary>
/// Fires projectiles at the closest enemy within range.
/// </summary>
public class Tower : MonoBehaviour
{
    [Tooltip("The projectile prefab to fire.")]
    [SerializeField] private Projectile projectilePrefab;

    [Tooltip("How far this tower can reach, in units.")]
    [SerializeField] private float range = 8f;

    [Tooltip("Shots per second.")]
    [SerializeField] private float fireRate = 1f;

    [Tooltip("Damage dealt by each shot.")]
    [SerializeField] private float damage = 5f;

    private float cooldown;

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
            Projectile projectile = Instantiate(projectilePrefab, transform.position, Quaternion.identity);
            projectile.Launch(target, damage);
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
