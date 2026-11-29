using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Lets the player click the ground to place towers, up to a limit.
/// Put one of these in the scene.
/// </summary>
public class TowerPlacer : MonoBehaviour
{
    [Tooltip("The tower prefab to place.")]
    [SerializeField] private Tower towerPrefab;

    [Tooltip("How many towers the player can place in total.")]
    [SerializeField] private int maxTowers = 5;

    [Tooltip("Towers can't be placed closer than this to the enemy path.")]
    [SerializeField] private float minDistanceFromPath = 2f;

    [Tooltip("Towers can't be placed closer than this to another tower.")]
    [SerializeField] private float minDistanceBetweenTowers = 2f;

    [Tooltip("Leave empty to use the first WaypointPath found in the scene.")]
    [SerializeField] private WaypointPath path;

    private Camera mainCamera;
    private int towersPlaced;
    private string message = "";
    private float messageTimer;

    public int TowersLeft => maxTowers - towersPlaced;

    private void Start()
    {
        mainCamera = Camera.main;

        if (path == null)
        {
            path = FindAnyObjectByType<WaypointPath>();
        }

        if (towerPrefab == null || mainCamera == null)
        {
            Debug.LogError("TowerPlacer needs a tower prefab and a camera tagged MainCamera.", this);
            enabled = false;
        }
    }

    private void Update()
    {
        messageTimer -= Time.unscaledDeltaTime;

        bool gameOver = GameManager.Instance != null && GameManager.Instance.IsGameOver;

        if (gameOver || Mouse.current == null || !Mouse.current.leftButton.wasPressedThisFrame)
        {
            return;
        }

        TryPlaceTower(Mouse.current.position.ReadValue());
    }

    private void TryPlaceTower(Vector2 screenPosition)
    {
        if (TowersLeft <= 0)
        {
            ShowMessage("No towers left.");
            return;
        }

        Ray ray = mainCamera.ScreenPointToRay(screenPosition);

        if (!Physics.Raycast(ray, out RaycastHit hit))
        {
            return; // Clicked off the map.
        }

        // Only build on the ground, not on top of an enemy or another tower.
        if (hit.collider.GetComponentInParent<Tower>() != null || hit.collider.GetComponentInParent<Enemy>() != null)
        {
            ShowMessage("Can't build there.");
            return;
        }

        Vector3 position = hit.point;

        if (path != null && DistanceToPath(position) < minDistanceFromPath)
        {
            ShowMessage("Can't build on the path.");
            return;
        }

        foreach (Tower tower in Tower.Active)
        {
            if (FlatDistance(tower.transform.position, position) < minDistanceBetweenTowers)
            {
                ShowMessage("Too close to another tower.");
                return;
            }
        }

        Instantiate(towerPrefab, position, Quaternion.identity);
        towersPlaced++;
    }

    // Shortest distance from a point to any segment of the path, ignoring height.
    private float DistanceToPath(Vector3 point)
    {
        float shortest = float.MaxValue;

        for (int i = 0; i < path.Count - 1; i++)
        {
            Vector3 a = path.GetPosition(i);
            Vector3 b = path.GetPosition(i + 1);
            a.y = b.y = point.y = 0f;

            Vector3 segment = b - a;
            float t = segment.sqrMagnitude > 0f
                ? Mathf.Clamp01(Vector3.Dot(point - a, segment) / segment.sqrMagnitude)
                : 0f;

            shortest = Mathf.Min(shortest, Vector3.Distance(point, a + t * segment));
        }

        return shortest;
    }

    private static float FlatDistance(Vector3 a, Vector3 b)
    {
        a.y = b.y = 0f;
        return Vector3.Distance(a, b);
    }

    private void ShowMessage(string text)
    {
        message = text;
        messageTimer = 2f;
    }

    // Temporary on-screen display for greyboxing. Replace with real UI later.
    private void OnGUI()
    {
        GUIStyle style = new GUIStyle(GUI.skin.label) { fontSize = 24 };

        GUI.Label(new Rect(20, 70, 800, 40), "Left-click the ground to place a tower.", style);
        GUI.Label(new Rect(20, 105, 800, 40), $"Towers left: {TowersLeft} / {maxTowers}", style);

        if (messageTimer > 0f)
        {
            GUI.Label(new Rect(20, 140, 800, 40), message, style);
        }
    }
}
