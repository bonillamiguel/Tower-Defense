using UnityEngine;

/// <summary>
/// Flies toward one enemy and damages it on arrival.
/// </summary>
public class Projectile : MonoBehaviour
{
    private Enemy target;
    private float damage;
    private float speed;

    /// <summary>The tower that fires this sets where it goes, how hard it hits, and how fast it flies.</summary>
    public void Launch(Enemy newTarget, float newDamage, float newSpeed)
    {
        target = newTarget;
        damage = newDamage;
        speed = newSpeed;
    }

    private void Update()
    {
        // The target may have died or reached the end while this was flying.
        if (target == null)
        {
            Destroy(gameObject);
            return;
        }

        Vector3 targetPosition = target.transform.position;
        transform.position = Vector3.MoveTowards(transform.position, targetPosition, speed * Time.deltaTime);

        if (transform.position == targetPosition)
        {
            target.TakeDamage(damage);
            Destroy(gameObject);
        }
    }
}
