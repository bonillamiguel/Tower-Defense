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
    [SerializeField] private Color validColor = new Color(0.5f, 1f, 0.95f, 1f);

    [Tooltip("Color of the range circle where a tower can't be placed.")]
    [SerializeField] private Color invalidColor = new Color(1f, 0.25f, 0.25f, 1f);

    [Tooltip("Width of the bright edge of the range circle.")]
    [SerializeField] private float rimWidth = 0.25f;

    [Tooltip("Width of the dark outline under the bright edge, so it shows up on any ground.")]
    [SerializeField] private float outlineWidth = 0.5f;

    [Tooltip("How see-through the inside of the range circle is. 0 is invisible, 1 is solid.")]
    [Range(0f, 1f)]
    [SerializeField] private float fillOpacity = 0.18f;

    private const int CircleSegments = 64;

    private Camera mainCamera;
    private GameObject rangePreview;
    private MeshRenderer rangeFill;
    private LineRenderer rangeOutline;
    private LineRenderer rangeRim;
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

        rangePreview = CreateRangePreview();
    }

    private void Update()
    {
        messageTimer -= Time.unscaledDeltaTime;

        SelectTowerFromNumberKeys();

        bool finished = GameManager.Instance != null && GameManager.Instance.IsFinished;

        if (finished || Mouse.current == null || TowersLeft <= 0)
        {
            rangePreview.SetActive(false);

            if (!finished && Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
            {
                ShowMessage("No towers left.");
            }

            return;
        }

        bool overGround = TryGetGroundPoint(Mouse.current.position.ReadValue(), out RaycastHit hit);
        string problem = overGround ? GetPlacementProblem(hit) : null;

        UpdateRangePreview(overGround, hit.point, problem == null);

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

    // The preview is three layers, drawn bottom to top: a see-through fill over
    // the whole range, a dark outline, and a bright rim on the outline. The dark
    // outline keeps the rim readable on any ground color.
    private GameObject CreateRangePreview()
    {
        GameObject preview = new GameObject("Range Preview");
        preview.transform.SetParent(transform);

        Material material = new Material(Shader.Find("Sprites/Default"));

        GameObject fillObject = new GameObject("Fill");
        fillObject.transform.SetParent(preview.transform, false);
        fillObject.AddComponent<MeshFilter>().mesh = CreateDiscMesh();
        rangeFill = fillObject.AddComponent<MeshRenderer>();
        rangeFill.sharedMaterial = material;
        rangeFill.sortingOrder = 0;
        DisableShadows(rangeFill);

        rangeOutline = CreateRing("Outline", preview.transform, material, outlineWidth, 1);
        rangeRim = CreateRing("Rim", preview.transform, material, rimWidth, 2);

        Color outlineColor = new Color(0f, 0f, 0f, 0.7f);
        rangeOutline.startColor = outlineColor;
        rangeOutline.endColor = outlineColor;

        preview.SetActive(false);
        return preview;
    }

    private static LineRenderer CreateRing(string name, Transform parent, Material material, float width, int sortingOrder)
    {
        LineRenderer line = new GameObject(name).AddComponent<LineRenderer>();
        line.transform.SetParent(parent, false);
        line.useWorldSpace = false;
        line.loop = true;
        line.positionCount = CircleSegments;
        line.widthMultiplier = width;
        line.sharedMaterial = material;
        line.sortingOrder = sortingOrder;
        DisableShadows(line);
        return line;
    }

    private static void DisableShadows(Renderer renderer)
    {
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;
    }

    // A flat circle of radius 1 lying on the ground, scaled up to the tower's range.
    private static Mesh CreateDiscMesh()
    {
        Vector3[] vertices = new Vector3[CircleSegments + 1];
        int[] triangles = new int[CircleSegments * 3];

        vertices[0] = Vector3.zero;

        for (int i = 0; i < CircleSegments; i++)
        {
            float angle = i * Mathf.PI * 2f / CircleSegments;
            vertices[i + 1] = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));

            // Wound clockwise seen from above, so the face points up at the camera.
            triangles[i * 3] = 0;
            triangles[i * 3 + 1] = i == CircleSegments - 1 ? 1 : i + 2;
            triangles[i * 3 + 2] = i + 1;
        }

        Mesh mesh = new Mesh { name = "Range Disc", vertices = vertices, triangles = triangles };
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    private void UpdateRangePreview(bool visible, Vector3 center, bool valid)
    {
        rangePreview.SetActive(visible);

        if (!visible)
        {
            return;
        }

        float radius = towerPrefabs[selectedIndex].Range;

        for (int i = 0; i < CircleSegments; i++)
        {
            float angle = i * Mathf.PI * 2f / CircleSegments;
            Vector3 point = new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius);
            rangeOutline.SetPosition(i, point);
            rangeRim.SetPosition(i, point);
        }

        rangeFill.transform.localScale = new Vector3(radius, 1f, radius);

        // Float just above the ground so the tiles don't hide it.
        rangePreview.transform.position = center + Vector3.up * 0.1f;

        Color color = valid ? validColor : invalidColor;
        rangeRim.startColor = color;
        rangeRim.endColor = color;

        // The fill is a faint version of the rim color. (It gets its own copy of
        // the material the first time, so this doesn't tint the rings.)
        Color fill = new Color(color.r, color.g, color.b, fillOpacity);
        rangeFill.material.color = fill;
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

        GUIStyle style = UiTheme.Style(GUI.skin.label, 24);
        style.richText = true;

        // One line under the lives counter: each tower's key and name, with the
        // selected one highlighted, e.g. "[1] Rapid Tower   [2] Cannon Tower".
        var line = new System.Text.StringBuilder();

        for (int i = 0; i < towerPrefabs.Length; i++)
        {
            string entry = $"[{i + 1}] {towerPrefabs[i].DisplayName}";
            line.Append(i == selectedIndex ? $"<color=#FFD94D>{entry}</color>" : $"<color=#FFFFFF99>{entry}</color>");
            line.Append("     ");
        }

        // How many towers are left, turning red once they're all used.
        string countColor = TowersLeft > 0 ? "#FFFFFF" : "#FF6666";
        line.Append($"<color={countColor}>Towers left: {TowersLeft} / {maxTowers}</color>");

        // The lower half of the HUD strip, drawn here so it's always behind this line.
        GameManager.DrawHudStrip(GameManager.HudLineSplit, GameManager.HudStripBottom);
        GUI.Label(new Rect(20, 70, 1600, 40), line.ToString(), style);

        // Bottom-center box: a short message after a click that can't place a tower,
        // or, until the first tower is placed, how to place one.
        if (messageTimer > 0f)
        {
            DrawBottomBox(message, style);
        }
        else if (towersPlaced == 0)
        {
            string switchHint = towerPrefabs.Length > 1 ? $" Press 1-{towerPrefabs.Length} to switch type." : "";
            DrawBottomBox("Left-click the grass to place a tower." + switchHint, style);
        }
    }

    private static void DrawBottomBox(string text, GUIStyle style)
    {
        Vector2 size = style.CalcSize(new GUIContent(text));
        Rect box = new Rect((Screen.width - size.x) / 2f - 20, Screen.height - size.y - 60, size.x + 40, size.y + 20);

        GUI.color = new Color(0f, 0f, 0f, 0.6f);
        GUI.DrawTexture(box, Texture2D.whiteTexture);
        GUI.color = Color.white;

        GUI.Label(new Rect(box.x + 20, box.y + 10, size.x, size.y), text, style);
    }
}
