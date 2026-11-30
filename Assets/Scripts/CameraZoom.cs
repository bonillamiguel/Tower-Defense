using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Scroll-wheel zoom toward the point under the mouse, plus WASD/arrow-key
/// panning while zoomed in. Zooming all the way out returns to the camera's
/// starting view, so the whole map is always one scroll away.
/// GameManager adds this to the level camera automatically; add it yourself to
/// tune the settings in the Inspector.
/// </summary>
[RequireComponent(typeof(Camera))]
public class CameraZoom : MonoBehaviour
{
    [Tooltip("How far the camera can move in from its starting spot, along the direction it faces.")]
    [SerializeField] private float maxZoom = 18f;

    [Tooltip("How far one notch of the scroll wheel zooms.")]
    [SerializeField] private float zoomPerNotch = 2.5f;

    [Tooltip("How far the view can pan from center when fully zoomed in. Less zoom allows less panning.")]
    [SerializeField] private float maxPan = 20f;

    [Tooltip("Panning speed with WASD or the arrow keys, in units per second at full zoom.")]
    [SerializeField] private float panSpeed = 25f;

    [Tooltip("How quickly the camera glides to where it's going. Higher is snappier.")]
    [SerializeField] private float smoothing = 12f;

    [Tooltip("Multiplies scroll input. Raise it if zoom feels slow, lower it if it jumps too far.")]
    [SerializeField] private float scrollSensitivity = 1f;

    // Windows reports 120 per wheel notch. macOS reports much smaller, line-sized
    // amounts (and trackpads send many small ones), so it gets its own scale.
    private static float ScrollUnitsPerNotch =>
        Application.platform == RuntimePlatform.OSXEditor || Application.platform == RuntimePlatform.OSXPlayer ? 1f : 120f;

    private Camera zoomCamera;
    private Vector3 startPosition;
    private float zoom;    // 0 is the starting view, maxZoom is fully zoomed in.
    private Vector3 pan;   // Sideways offset from the starting view, along the ground.

    private void Start()
    {
        zoomCamera = GetComponent<Camera>();
        startPosition = transform.position;
    }

    private void Update()
    {
        // Unscaled time, so the camera still moves on the win and game over screens.
        float deltaTime = Time.unscaledDeltaTime;

        HandleScroll();
        HandlePanKeys(deltaTime);
        ClampPan();

        transform.position = Vector3.Lerp(transform.position, TargetPosition(zoom, pan), 1f - Mathf.Exp(-smoothing * deltaTime));
    }

    private void HandleScroll()
    {
        Mouse mouse = Mouse.current;

        if (mouse == null)
        {
            return;
        }

        // Capped so one big flick can't jump all the way in or out in a single frame.
        float notches = Mathf.Clamp(mouse.scroll.ReadValue().y / ScrollUnitsPerNotch * scrollSensitivity, -3f, 3f);

        if (Mathf.Approximately(notches, 0f) || !IsMouseOverGameView(mouse))
        {
            return;
        }

        Vector2 cursor = mouse.position.ReadValue();
        float newZoom = Mathf.Clamp(zoom + notches * zoomPerNotch, 0f, maxZoom);

        // Keep the ground point under the cursor in the same place on screen:
        // find it before and after the zoom, and pan by the difference.
        if (TryGroundPointUnderCursor(cursor, TargetPosition(zoom, pan), out Vector3 before)
            && TryGroundPointUnderCursor(cursor, TargetPosition(newZoom, pan), out Vector3 after))
        {
            pan += before - after;
        }

        zoom = newZoom;
    }

    private void HandlePanKeys(float deltaTime)
    {
        Keyboard keyboard = Keyboard.current;

        if (keyboard == null || zoom <= 0f)
        {
            return;
        }

        Vector2 input = Vector2.zero;

        if (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed) input.y += 1f;
        if (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed) input.y -= 1f;
        if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed) input.x += 1f;
        if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed) input.x -= 1f;

        // Move along the ground relative to where the camera faces, so W is "up the screen".
        Vector3 right = Flatten(transform.right);
        Vector3 forward = Flatten(transform.forward);
        pan += (right * input.x + forward * input.y) * panSpeed * deltaTime;
    }

    // The more you zoom in, the further you can pan. Fully zoomed out, the view is centered.
    private void ClampPan()
    {
        float limit = maxPan * (zoom / maxZoom);
        pan.x = Mathf.Clamp(pan.x, -limit, limit);
        pan.z = Mathf.Clamp(pan.z, -limit, limit);
        pan.y = 0f;
    }

    private Vector3 TargetPosition(float zoomAmount, Vector3 panOffset)
    {
        return startPosition + transform.forward * zoomAmount + panOffset;
    }

    // Where a ray through the cursor hits the ground (y = 0), if the camera were at cameraPosition.
    private bool TryGroundPointUnderCursor(Vector2 cursor, Vector3 cameraPosition, out Vector3 point)
    {
        Ray ray = zoomCamera.ScreenPointToRay(cursor);
        ray.origin += cameraPosition - transform.position; // Same direction, from the other position.

        Plane ground = new Plane(Vector3.up, Vector3.zero);

        if (ground.Raycast(ray, out float distance))
        {
            point = ray.GetPoint(distance);
            return true;
        }

        point = Vector3.zero;
        return false;
    }

    private static bool IsMouseOverGameView(Mouse mouse)
    {
        Vector2 position = mouse.position.ReadValue();
        return position.x >= 0f && position.y >= 0f && position.x <= Screen.width && position.y <= Screen.height;
    }

    private static Vector3 Flatten(Vector3 direction)
    {
        direction.y = 0f;
        return direction.normalized;
    }
}
