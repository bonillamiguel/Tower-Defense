using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Flies in a straight line using physics and damages enemies it touches. Most
/// projectiles stop at the first enemy; piercing ones (like the Sniper's arrows)
/// carry on through several. Anything that isn't an enemy, like the ground, stops it.
/// Needs a Rigidbody and a trigger collider (the setup menu adds both).
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class Projectile : MonoBehaviour
{
    [Tooltip("Seconds before a projectile that missed removes itself.")]
    [SerializeField] private float lifetime = 4f;

    private float damage;
    private int hitsLeft;
    private bool finished;

    // Enemies already hit, so a piercing shot can't hit the same one twice.
    private readonly HashSet<Enemy> alreadyHit = new HashSet<Enemy>();

    /// <summary>
    /// The tower that fires this sets its direction, speed, damage, and how many
    /// enemies it can hit before it stops (1 for a normal shot).
    /// </summary>
    public void Launch(Vector3 direction, float speed, float newDamage, int maxEnemies = 1)
    {
        damage = newDamage;
        hitsLeft = Mathf.Max(1, maxEnemies);

        Rigidbody body = GetComponent<Rigidbody>();
        body.useGravity = false;
        body.linearVelocity = direction.normalized * speed;

        transform.rotation = Quaternion.LookRotation(direction);
        Destroy(gameObject, lifetime);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (finished)
        {
            return; // Already stopped this frame.
        }

        // Fly through towers (including the one that fired), other projectiles, and scenery.
        if (other.GetComponentInParent<Tower>() != null
            || other.GetComponentInParent<Projectile>() != null
            || other.GetComponentInParent<Scenery>() != null)
        {
            return;
        }

        Enemy enemy = other.GetComponentInParent<Enemy>();

        if (enemy == null)
        {
            Stop(); // Anything else, like the ground, stops the projectile.
            return;
        }

        if (!alreadyHit.Add(enemy))
        {
            return; // Already damaged this one.
        }

        enemy.TakeDamage(damage);
        hitsLeft--;

        if (hitsLeft <= 0)
        {
            Stop();
        }
    }

    private void Stop()
    {
        finished = true;
        Destroy(gameObject);
    }
}
