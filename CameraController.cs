using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Camera))]
public class Ortho2DZoomAnchor : MonoBehaviour
{
    [Header("Zoom")]
    public float zoomStep = 1.0f;
    public float minOrthoSize = 2f;
    public float maxOrthoSize = 30f;
    public bool smoothZoom = true;
    [Range(0.01f, 0.3f)] public float zoomSmoothTime = 0.08f;

    [Header("Input Lock")]
    [SerializeField] private bool manualInputEnabled = true;

    [Header("Zoom to mouse")]
    public bool zoomToMouse = true;
    public float targetPlaneZ = 0f;

    [Header("Pan")]
    public float panSpeed = 1.0f;
    public bool invertPan = false;

    [Header("Bounds")]
    public bool useBounds = true;
    public float minX = -20f;
    public float maxX = 20f;
    public float minY = -10f;
    public float maxY = 10f;

    [Header("Focus")]
    [SerializeField] private bool smoothFocus = true;
    [SerializeField] private float focusSmoothTime = 0.15f;
    [SerializeField] private Vector3 focusOffset = Vector3.zero;

    [Header("Focus Zoom")]
    [SerializeField] private bool changeZoomOnFocus = true;
    [SerializeField] private float focusOrthoSize = 6f;
    [SerializeField] private bool onlyZoomInOnFocus = true;

    public bool IsFocusing => isFocusing;

    private Camera cam;
    private float targetSize;
    private float zoomVel;
    private Vector2 lastMousePos;

    private bool isFocusing;
    private Vector3 focusTarget;
    private Vector3 focusVelocity;

    private void Awake()
    {
        cam = GetComponent<Camera>();
        cam.orthographic = true;

        targetSize = Mathf.Clamp(cam.orthographicSize, minOrthoSize, maxOrthoSize);

        ClampCameraPosition();
    }

    private void Update()
    {
        if (manualInputEnabled)
        {
            HandleManualZoomInput();
            HandlePan();
        }

        ApplyZoom();
        HandleFocusMove();

        if (!isFocusing)
            ClampCameraPosition();
    }

    public void SetManualInputEnabled(bool enabled)
    {
        manualInputEnabled = enabled;
    }

    public void FocusOnTransform(Transform target)
    {
        if (target == null)
            return;

        FocusOnWorldPosition(target.position);
    }

    public void FocusOnWorldPosition(Vector3 worldPosition)
    {
        FocusOnWorldPosition(worldPosition, focusOrthoSize);
    }

    public void FocusOnWorldPosition(Vector3 worldPosition, float customFocusSize)
    {
        focusTarget = worldPosition;
        focusTarget.z = transform.position.z;

        ApplyFocusZoom(customFocusSize);

        focusVelocity = Vector3.zero;
        isFocusing = true;
    }

    public void FocusOnWorldPositionInstant(Vector3 worldPosition)
    {
        FocusOnWorldPositionInstant(worldPosition, focusOrthoSize);
    }

    public void FocusOnWorldPositionInstant(Vector3 worldPosition, float customFocusSize)
    {
        ApplyFocusZoomInstant(customFocusSize);

        Vector3 target = worldPosition + focusOffset;
        target.z = transform.position.z;

        transform.position = GetClampedCameraPosition(target);
        isFocusing = false;
    }

    private void HandleManualZoomInput()
    {
        if (Mouse.current == null)
            return;

        float scrollY = Mouse.current.scroll.ReadValue().y;

        if (Mathf.Abs(scrollY) <= 0.01f)
            return;

        isFocusing = false;

        Vector3 worldBefore = Vector3.zero;

        if (zoomToMouse)
            worldBefore = WorldAtMouseOnPlane(targetPlaneZ);

        float ticks = scrollY / 120f;

        targetSize = Mathf.Clamp(
            cam.orthographicSize - ticks * zoomStep,
            minOrthoSize,
            maxOrthoSize
        );

        ApplyZoom();

        if (zoomToMouse)
        {
            Vector3 worldAfter = WorldAtMouseOnPlane(targetPlaneZ);
            Vector3 delta = worldBefore - worldAfter;
            delta.z = 0f;

            transform.position += delta;
        }
    }

    private void HandlePan()
    {
        if (Mouse.current == null)
            return;

        if (Mouse.current.middleButton.wasPressedThisFrame)
        {
            lastMousePos = Mouse.current.position.ReadValue();
            isFocusing = false;
        }

        if (Mouse.current.middleButton.isPressed)
        {
            Vector2 currentMousePos = Mouse.current.position.ReadValue();
            Vector2 delta = currentMousePos - lastMousePos;

            lastMousePos = currentMousePos;

            float direction = invertPan ? -1f : 1f;

            Vector3 move = new Vector3(-delta.x, -delta.y, 0f) * direction;
            move *= (2f * cam.orthographicSize / Screen.height) * panSpeed;

            transform.position += move;
        }
    }

    private void ApplyZoom()
    {
        if (smoothZoom)
        {
            cam.orthographicSize = Mathf.SmoothDamp(
                cam.orthographicSize,
                targetSize,
                ref zoomVel,
                zoomSmoothTime
            );
        }
        else
        {
            cam.orthographicSize = targetSize;
        }
    }

    private void HandleFocusMove()
    {
        if (!isFocusing)
            return;

        Vector3 wantedPosition = focusTarget + focusOffset;
        wantedPosition.z = transform.position.z;

        wantedPosition = GetClampedCameraPosition(wantedPosition);

        if (smoothFocus)
        {
            transform.position = Vector3.SmoothDamp(
                transform.position,
                wantedPosition,
                ref focusVelocity,
                focusSmoothTime
            );

            if (Vector3.Distance(transform.position, wantedPosition) < 0.02f)
            {
                transform.position = wantedPosition;
                isFocusing = false;
            }
        }
        else
        {
            transform.position = wantedPosition;
            isFocusing = false;
        }
    }

    private void ApplyFocusZoom(float wantedSize)
    {
        if (!changeZoomOnFocus)
            return;

        float clampedSize = Mathf.Clamp(wantedSize, minOrthoSize, maxOrthoSize);

        if (onlyZoomInOnFocus)
        {
            if (cam.orthographicSize > clampedSize || targetSize > clampedSize)
                targetSize = clampedSize;
        }
        else
        {
            targetSize = clampedSize;
        }

        zoomVel = 0f;
    }

    private void ApplyFocusZoomInstant(float wantedSize)
    {
        if (!changeZoomOnFocus)
            return;

        float clampedSize = Mathf.Clamp(wantedSize, minOrthoSize, maxOrthoSize);

        if (onlyZoomInOnFocus)
        {
            if (cam.orthographicSize > clampedSize || targetSize > clampedSize)
            {
                targetSize = clampedSize;
                cam.orthographicSize = clampedSize;
            }
        }
        else
        {
            targetSize = clampedSize;
            cam.orthographicSize = clampedSize;
        }

        zoomVel = 0f;
    }

    private void ClampCameraPosition()
    {
        if (!useBounds)
            return;

        transform.position = GetClampedCameraPosition(transform.position);
    }

    private Vector3 GetClampedCameraPosition(Vector3 position)
    {
        if (!useBounds)
            return position;

        float verticalExtent = cam.orthographicSize;
        float horizontalExtent = verticalExtent * cam.aspect;

        float clampedX;
        float clampedY;

        if ((maxX - minX) <= horizontalExtent * 2f)
            clampedX = (minX + maxX) * 0.5f;
        else
            clampedX = Mathf.Clamp(position.x, minX + horizontalExtent, maxX - horizontalExtent);

        if ((maxY - minY) <= verticalExtent * 2f)
            clampedY = (minY + maxY) * 0.5f;
        else
            clampedY = Mathf.Clamp(position.y, minY + verticalExtent, maxY - verticalExtent);

        return new Vector3(clampedX, clampedY, position.z);
    }

    private Vector3 WorldAtMouseOnPlane(float planeZ)
    {
        if (Mouse.current == null)
            return Vector3.zero;

        Vector2 mousePosition = Mouse.current.position.ReadValue();
        Ray ray = cam.ScreenPointToRay(mousePosition);

        float distance = (planeZ - ray.origin.z) / ray.direction.z;

        return ray.origin + ray.direction * distance;
    }
}