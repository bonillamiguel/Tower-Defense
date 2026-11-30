using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Lets the player click the ground to place towers, up to a limit.
/// Put one of these in the scene.
/// </summary>
public class TowerPlacer : MonoBehaviour
{
    [Tooltip("The tower types the player can choose from. Number keys 1, 2, 3... pick them in this order.")]
    [SerializeField] private Tower[] towerPrefabs;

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
    private int selectedIndex;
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

        if (towerPrefabs == null || towerPrefabs.Length == 0 || System.Array.IndexOf(towerPrefabs, null) >= 0 || mainCamera == null)
        {
            Debug.LogError("TowerPlacer needs at least one tower prefab (with no empty slots) and a camera tagged MainCamera.", this);
            enabled = false;
        }
    }

    private void Update()
    {
        messageTimer -= Time.unscaledDeltaTime;

        SelectTowerFromNumberKeys();

        bool gameOver = GameManager.Instance != null && GameManager.Instance.IsGameOver;

        if (gameOver || Mouse.current == null || !Mouse.current.leftButton.wasPressedThisFrame)
        {
            return;
        }

        TryPlaceTower(Mouse.current.position.ReadValue());
    }

    private void SelectTowerFromNumberKeys()
    {
        Keyboard keyboard = Keyboard.current;

        if (keyboard == null)
        {
            return;
        }

        Key[] numberKeys = { Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4, Key.Digit5 };

        for (int i = 0; i < towerPrefabs.Length && i < numberKeys.Length; i++)
        {
            if (keyboard[numberKeys[i]].wasPressedThisFrame)
            {
                selectedIndex = i;
            }
        }
    }

    private void TryPlaceTower(Vector2 screenPosition)
    {
        if (TowersLeft <= 0)
        {
            ShowMessage("No towers left.");
            return;
        }

        Ray ray = mainCamera.ScreenPointToRay(screenPosition);

        // Ignore triggers so clicks pass through projectiles in flight.
        if (!Physics.Raycast(ray, out RaycastHit hit, Mathf.Infinity, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            return; // Clicked off the map.
        }

        // Only build on the ground, not on top of an enemy or another tower.
        if (hit.collider.GetComponentInParent<Tower>() != null || hit.collider.GetComponentInParent<Enemy>() != null)
        {
            ShowMessage("Can't build there.");
            return;
        }

        if (hit.collider.GetComponentInParent<Scenery>() != null)
        {
            ShowMessage("Can't build on scenery.");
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

        Instantiate(towerPrefabs[selectedIndex], position, Quaternion.identity);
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

        float y = 70f;

        GUI.Label(new Rect(20, y, 900, 40), "Left-click the ground (not the path) to place a tower.", style);
        y += 35f;

        if (towerPrefabs.Length > 1)
        {
            GUI.Label(new Rect(20, y, 900, 40), "Press a number key to choose a tower type:", style);
            y += 35f;
        }

        for (int i = 0; i < towerPrefabs.Length; i++)
        {
            string marker = i == selectedIndex ? ">" : "   ";
            Tower tower = towerPrefabs[i];
            GUI.Label(new Rect(20, y, 900, 40), $"{marker} {i + 1}: {tower.DisplayName} - {tower.Description}", style);
            y += 35f;
        }

        GUI.Label(new Rect(20, y, 900, 40), $"Towers left: {TowersLeft} / {maxTowers}", style);
        y += 35f;

        if (messageTimer > 0f)
        {
            GUI.Label(new Rect(20, y, 900, 40), message, style);
        }
    }
}
