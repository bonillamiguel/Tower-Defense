using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Moves along a WaypointPath, takes damage, and removes itself when it
/// dies or reaches the end.
/// </summary>
public class Enemy : MonoBehaviour
{
    private static readonly List<Enemy> active = new List<Enemy>();

    /// <summary>Every enemy currently in the scene, so towers can find targets.</summary>
    public static IReadOnlyList<Enemy> Active => active;

    [Tooltip("How much damage this enemy can take before it dies.")]
    [SerializeField] private float maxHealth = 10f;

    [Tooltip("Leave empty to use the first WaypointPath found in the scene.")]
    [SerializeField] private WaypointPath path;

    [Tooltip("Movement speed in units per second.")]
    [SerializeField] private float speed = 5f;

    [Tooltip("Turning speed in degrees per second.")]
    [SerializeField] private float turnSpeed = 360f;

    private int targetIndex;
    private float health;

    /// <summary>How fast and in which direction this enemy moved last frame, so towers can lead their shots.</summary>
    public Vector3 Velocity { get; private set; }

    private void Awake()
    {
        health = maxHealth;
    }

    private void OnEnable()
    {
        active.Add(this);
    }

    private void OnDisable()
    {
        active.Remove(this);
    }

    public void TakeDamage(float amount)
    {
        if (health <= 0f)
        {
            return; // Already dying, so ignore other hits this frame.
        }

        health -= amount;

        if (health <= 0f)
        {
            Destroy(gameObject);
        }
    }

    private void Start()
    {
        if (path == null)
        {
            path = FindAnyObjectByType<WaypointPath>();
        }

        if (path == null || path.Count < 2)
        {
            Debug.LogError("Enemy needs a WaypointPath with at least 2 waypoints.", this);
            enabled = false;
            return;
        }

        // Start at the first waypoint and head toward the second.
        transform.position = AtEnemyHeight(path.GetPosition(0));
        targetIndex = 1;
    }

    private void Update()
    {
        Vector3 target = AtEnemyHeight(path.GetPosition(targetIndex));

        FaceToward(target);

        Vector3 previousPosition = transform.position;
        transform.position = Vector3.MoveTowards(transform.position, target, speed * Time.deltaTime);

        if (Time.deltaTime > 0f)
        {
            Velocity = (transform.position - previousPosition) / Time.deltaTime;
        }

        if (transform.position == target)
        {
            targetIndex++;

            if (targetIndex >= path.Count)
            {
                ReachEnd();
            }
        }
    }

    // Keeps the enemy's own height so waypoints can't sink it into the ground.
    private Vector3 AtEnemyHeight(Vector3 point)
    {
        point.y = transform.position.y;
        return point;
    }

    private void FaceToward(Vector3 target)
    {
        Vector3 direction = target - transform.position;

        if (direction != Vector3.zero)
        {
            Quaternion targetRotation = Quaternion.LookRotation(direction);
            transform.rotation = Quaternion.RotateTowards(
                transform.rotation, targetRotation, turnSpeed * Time.deltaTime);
        }
    }

    private void ReachEnd()
    {
        Debug.Log($"{name} reached the end of the path.");

        if (GameManager.Instance != null)
        {
            GameManager.Instance.LoseLife();
        }
        else
        {
            Debug.LogError("No GameManager in the scene, so no life was lost.", this);
        }

        Destroy(gameObject);
    }
}
