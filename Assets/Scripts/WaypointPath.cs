using UnityEngine;

/// <summary>
/// Defines a path using this object's children as waypoints.
/// Enemies visit them in Hierarchy order, from top to bottom.
/// </summary>
public class WaypointPath : MonoBehaviour
{
    public int Count => transform.childCount;

    public Vector3 GetPosition(int index)
    {
        return transform.GetChild(index).position;
    }

    // Draws the path in the Scene view so it's visible while editing.
    private void OnDrawGizmos()
    {
        Gizmos.color = Color.yellow;

        for (int i = 0; i < Count; i++)
        {
            Gizmos.DrawSphere(GetPosition(i), 0.25f);

            if (i < Count - 1)
            {
                Gizmos.DrawLine(GetPosition(i), GetPosition(i + 1));
            }
        }
    }
}
