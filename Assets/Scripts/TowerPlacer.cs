using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Lets the player click the ground to place towers, up to a limit, and shows
/// the selected tower's range under the mouse before placing it.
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

    [Header("Range preview")]
    [Tooltip("Color of the range circle where a tower can be placed.")]
    [SerializeField] private Color validColor = new Color(0.3f, 1f, 0.3f, 0.9f);

    [Tooltip("Color of the range circle where a tower can't be placed.")]
    [SerializeField] private Color invalidColor = new Color(1f, 0.3f, 0.3f, 0.9f);

    private const int CircleSegments = 64;

    private Camera mainCamera;
    private LineRenderer rangeCircle;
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
            return;
        }

        rangeCircle = CreateRangeCircle();
    }

    private void Update()
    {
        messageTimer -= Time.unscaledDeltaTime;

        SelectTowerFromNumberKeys();

        bool finished = GameManager.Instance != null && GameManager.Instance.IsFinished;

        if (finished || Mouse.current == null || TowersLeft <= 0)
        {
            rangeCircle.enabled = false;

            if (!finished && Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
            {
                ShowMessage("No towers left.");
            }

            return;
        }

        bool overGround = TryGetGroundPoint(Mouse.current.position.ReadValue(), out RaycastHit hit);
        string problem = overGround ? GetPlacementProblem(hit) : null;

        UpdateRangeCircle(overGround, hit.point, problem == null);

        if (!overGround || !Mouse.current.leftButton.wasPressedThisFrame)
        {
            return;
        }

        if (problem != null)
        {
            ShowMessage(problem);
            return;
        }

        Instantiate(towerPrefabs[selectedIndex], hit.point, Quaternion.identity);
        towersPlaced++;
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

    private bool TryGetGroundPoint(Vector2 screenPosition, out RaycastHit hit)
    {
        Ray ray = mainCamera.ScreenPointToRay(screenPosition);

        // Ignore triggers so the mouse passes through projectiles in flight.
        return Physics.Raycast(ray, out hit, Mathf.Infinity, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
    }

    /// <summary>Why a tower can't go where the mouse is, or null if it can.</summary>
    private string GetPlacementProblem(RaycastHit hit)
    {
        if (hit.collider.GetComponentInParent<Tower>() != null || hit.collider.GetComponentInParent<Enemy>() != null)
        {
            return "Can't build there.";
        }

        if (hit.collider.GetComponentInParent<Scenery>() != null)
        {
            return "Can't build on scenery.";
        }

        if (path != null && DistanceToPath(hit.point) < minDistanceFromPath)
        {
            return "Can't build on the path.";
        }

        foreach (Tower tower in Tower.Active)
        {
            if (FlatDistance(tower.transform.position, hit.point) < minDistanceBetweenTowers)
            {
                return "Too close to another tower.";
            }
        }

        return null;
    }

    private LineRenderer CreateRangeCircle()
    {
        LineRenderer line = new GameObject("Range Preview").AddComponent<LineRenderer>();
        line.transform.SetParent(transform);
        line.useWorldSpace = false;
        line.loop = true;
        line.positionCount = CircleSegments;
        line.widthMultiplier = 0.15f;
        line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        line.receiveShadows = false;
        line.material = new Material(Shader.Find("Sprites/Default"));
        line.enabled = false;
        return line;
    }

    private void UpdateRangeCircle(bool visible, Vector3 center, bool valid)
    {
        rangeCircle.enabled = visible;

        if (!visible)
        {
            return;
        }

        float radius = towerPrefabs[selectedIndex].Range;

        for (int i = 0; i < CircleSegments; i++)
        {
            float angle = i * Mathf.PI * 2f / CircleSegments;
            rangeCircle.SetPosition(i, new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius));
        }

        // Float just above the ground so the tiles don't hide it.
        rangeCircle.transform.position = center + Vector3.up * 0.1f;

        Color color = valid ? validColor : invalidColor;
        rangeCircle.startColor = color;
        rangeCircle.endColor = color;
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
        if (GameManager.Instance != null && GameManager.Instance.IsFinished)
        {
            return; // The end screen takes over.
        }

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
