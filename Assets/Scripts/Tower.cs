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

    [Tooltip("How many enemies one shot can pass through and damage before it stops. 1 is a normal shot.")]
    [Min(1)]
    [SerializeField] private int enemiesPerShot = 1;

    [Header("Turning")]
    [Tooltip("The part of the model that swivels to aim, like the cannon on top. Leave empty for a tower that doesn't turn.")]
    [SerializeField] private Transform turret;

    [Tooltip("How fast the turret swivels, in degrees per second.")]
    [SerializeField] private float turnSpeed = 360f;

    [Tooltip("The turret only fires once it's pointing within this many degrees of its aim point.")]
    [SerializeField] private float fireAngle = 15f;

    [Tooltip("Extra rotation if the model's barrel doesn't point along its forward (blue) axis. Try 90, 180, or -90.")]
    [SerializeField] private float modelYawOffset = 0f;

    private float cooldown;

    public string DisplayName => displayName;
    public string Description => description;
    public float Range => range;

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

        // Track a target every frame so the turret keeps turning between shots.
        Enemy target = FindClosestEnemyInRange();

        if (target == null)
        {
            return;
        }

        Vector3 spawnPosition = firePoint != null ? firePoint.position : transform.position;
        Vector3 aimPoint = PredictAimPoint(spawnPosition, target.transform.position, target.Velocity, projectileSpeed);

        bool facingTarget = TurnToward(aimPoint);

        if (cooldown <= 0f && facingTarget)
        {
            Projectile projectile = Instantiate(projectilePrefab, spawnPosition, Quaternion.identity);
            projectile.Launch(aimPoint - spawnPosition, projectileSpeed, damage, enemiesPerShot);
            cooldown = 1f / fireRate;
        }
    }

    /// <summary>
    /// Swivels the turret around the vertical axis toward a point.
    /// Returns true once it's pointing close enough to fire.
    /// </summary>
    private bool TurnToward(Vector3 point)
    {
        if (turret == null)
        {
            return true; // Nothing to turn, so it's always ready.
        }

        Vector3 direction = point - turret.position;
        direction.y = 0f;

        if (direction.sqrMagnitude < 0.0001f)
        {
            return true; // Target is directly above or below.
        }

        Quaternion facing = Quaternion.LookRotation(direction) * Quaternion.Euler(0f, modelYawOffset, 0f);
        turret.rotation = Quaternion.RotateTowards(turret.rotation, facing, turnSpeed * Time.deltaTime);

        return Quaternion.Angle(turret.rotation, facing) <= fireAngle;
    }

    /// <summary>
    /// Where to aim so a projectile fired now meets a target that keeps moving
    /// at its current velocity.
    /// </summary>
    /// <remarks>
    /// After t seconds the target is at targetPosition + targetVelocity * t, and the
    /// projectile has flown projectileSpeed * t. They meet when those distances match:
    ///     |offset + targetVelocity * t| = projectileSpeed * t
    /// Squaring both sides gives a quadratic a*t^2 + b*t + c = 0, solved below.
    /// </remarks>
    private static Vector3 PredictAimPoint(Vector3 shooterPosition, Vector3 targetPosition, Vector3 targetVelocity, float projectileSpeed)
    {
        Vector3 offset = targetPosition - shooterPosition;

        float a = Vector3.Dot(targetVelocity, targetVelocity) - projectileSpeed * projectileSpeed;
        float b = 2f * Vector3.Dot(offset, targetVelocity);
        float c = Vector3.Dot(offset, offset);

        float time;

        if (Mathf.Abs(a) < 0.0001f)
        {
            // Target and projectile have the same speed, so the equation is linear.
            time = Mathf.Abs(b) > 0.0001f ? -c / b : -1f;
        }
        else
        {
            float discriminant = b * b - 4f * a * c;

            if (discriminant < 0f)
            {
                return targetPosition; // Can't catch it, so aim straight at it.
            }

            float root = Mathf.Sqrt(discriminant);
            float t1 = (-b - root) / (2f * a);
            float t2 = (-b + root) / (2f * a);

            // Use the soonest meeting time that's in the future.
            time = Mathf.Min(t1, t2) > 0f ? Mathf.Min(t1, t2) : Mathf.Max(t1, t2);
        }

        if (time <= 0f)
        {
            return targetPosition;
        }

        return targetPosition + targetVelocity * time;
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
