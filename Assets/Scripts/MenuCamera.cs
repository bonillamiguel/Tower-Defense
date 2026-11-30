using UnityEngine;

/// <summary>
/// Slowly circles the camera around a point, for the main menu backdrop.
/// </summary>
public class MenuCamera : MonoBehaviour
{
    [Tooltip("The point to circle around.")]
    [SerializeField] private Vector3 center = Vector3.zero;

    [Tooltip("Distance from the center, along the ground.")]
    [SerializeField] private float radius = 22f;

    [Tooltip("Height above the center.")]
    [SerializeField] private float height = 12f;

    [Tooltip("Degrees per second.")]
    [SerializeField] private float speed = 6f;

    [Tooltip("Shifts the view so the center appears this far right of the middle of the screen, leaving room for the menu.")]
    [SerializeField] private float lookOffset = 9f;

    private float angle;

    private void Update()
    {
        angle += speed * Time.deltaTime;

        float radians = angle * Mathf.Deg2Rad;
        transform.position = center + new Vector3(Mathf.Sin(radians) * radius, height, Mathf.Cos(radians) * radius);

        // Look a little to the left of the center, which puts the center on the right.
        transform.LookAt(center);
        transform.LookAt(center - transform.right * lookOffset);
    }
}
