using UnityEngine;

/// <summary>
/// Flies toward one enemy and damages it on arrival.
/// </summary>
public class Projectile : MonoBehaviour
{
    [Tooltip("Movement speed in units per second.")]
    [SerializeField] private float speed = 20f;

    private Enemy target;
    private float damage;

    public void Launch(Enemy newTarget, float newDamage)
    {
        target = newTarget;
        damage = newDamage;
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
