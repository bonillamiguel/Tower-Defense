using UnityEngine;

/// <summary>
/// Flies in a straight line using physics and damages the first enemy it touches.
/// Needs a Rigidbody and a trigger collider (the setup menu adds both).
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class Projectile : MonoBehaviour
{
    [Tooltip("Seconds before a projectile that missed removes itself.")]
    [SerializeField] private float lifetime = 4f;

    private float damage;
    private bool hasHit;

    /// <summary>The tower that fires this sets its direction, speed, and damage.</summary>
    public void Launch(Vector3 direction, float speed, float newDamage)
    {
        damage = newDamage;

        Rigidbody body = GetComponent<Rigidbody>();
        body.useGravity = false;
        body.linearVelocity = direction.normalized * speed;

        transform.rotation = Quaternion.LookRotation(direction);
        Destroy(gameObject, lifetime);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (hasHit)
        {
            return; // Already hit something this frame.
        }

        // Fly through towers (including the one that fired), other projectiles, and scenery.
        if (other.GetComponentInParent<Tower>() != null
            || other.GetComponentInParent<Projectile>() != null
            || other.GetComponentInParent<Scenery>() != null)
        {
            return;
        }

        hasHit = true;

        Enemy enemy = other.GetComponentInParent<Enemy>();

        if (enemy != null)
        {
            enemy.TakeDamage(damage);
        }

        // Anything else, like the ground, just stops the projectile.
        Destroy(gameObject);
    }
}
