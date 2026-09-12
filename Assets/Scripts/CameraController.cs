using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Fixed-angle follow camera — not player-rotated, hybrid top-down/isometric
/// (the Hades/Diablo approach, GDD §4). A real Perspective camera at a narrow
/// FOV kept high and back, rather than a true top-down 90° or Orthographic view.
/// Yaw is fixed: screen-space "up" always maps to the same world direction
/// regardless of player facing.
///
/// SETUP:
///   1. Attach to Main Camera (tag = MainCamera).
///   2. Drag the Player transform into Target.
///   3. Set Ground Layer Mask so cursor look-ahead can raycast the floor.
///   4. Defaults match the GDD-confirmed look: 55° pitch, 30° FOV.
/// </summary>
[RequireComponent(typeof(Camera))]
public class CameraController : MonoBehaviour
{
    [Header("Target")]
    [Tooltip("The Transform to follow (drag the Player here).")]
    [SerializeField] private Transform target;

    [Header("Position")]
    [Tooltip("Fixed vertical tilt in degrees. Calibrated against reference Hades screenshots — 55 (the original GDD number) read too steep/foreshortened in practice.")]
    [SerializeField] private float cameraAngleX = 36f;

    [Tooltip("Distance from the target along the angled axis. Zoomed out from the original 14 to match Hades' wider room framing.")]
    [SerializeField] private float cameraDistance = 22f;

    [Tooltip("Additional upward offset applied to the look-at target point.")]
    [SerializeField] private float heightOffset = 1.5f;

    [Header("Lens")]
    [Tooltip("Narrow FOV keeps the perspective camera close to orthographic while keeping depth/shadows/parallax.")]
    [SerializeField] private float fieldOfView = 28f;

    [Header("Smoothing")]
    [Tooltip("How quickly the camera catches up to the player. Lower = snappier.")]
    [SerializeField] private float smoothTime = 0.12f;

    [Header("Cursor Look-Ahead")]
    [Tooltip("Ground layer for the cursor raycast (same convention as PlayerController's click-to-aim).")]
    [SerializeField] private LayerMask groundLayerMask;

    [Tooltip("Fraction of the distance toward the mouse's world point the camera leads by. GDD default: 0.15-0.2.")]
    [SerializeField, Range(0f, 1f)] private float lookAheadRatio = 0.18f;

    [Tooltip("How smoothly the look-ahead offset blends in.")]
    [SerializeField] private float lookAheadDamp = 0.2f;

    [Header("Room Bounds (assigned per-room by the level generator; optional)")]
    [Tooltip("When enabled, the camera's focus point is clamped inside roomBounds so the arena edge is never visible past the playable space.")]
    [SerializeField] private bool useRoomBounds;
    [SerializeField] private Bounds roomBounds;

    [Header("Boss Zoom Override")]
    [Tooltip("Wider framing used for full-arena visibility during a boss fight (EnterBossZoom / ExitBossZoom).")]
    [SerializeField] private float bossZoomDistance = 20f;
    [SerializeField] private float bossZoomFOV = 40f;
    [SerializeField] private float bossZoomTransitionTime = 0.6f;

    // ── Internal State ───────────────────────────────────────────────────────
    private Vector3 followVelocity;
    private Vector3 lookAheadOffset;
    private Vector3 lookAheadVelocity;
    private float   fovVelocity;
    private bool    bossZoomActive;
    private Camera  cam;

    // ────────────────────────────────────────────────────────────────────────
    private void Awake()
    {
        cam = GetComponent<Camera>();
        cam.fieldOfView = fieldOfView;
    }

    /// <summary>Always run camera logic in LateUpdate so it reads final player position.</summary>
    private void LateUpdate()
    {
        if (target == null) return;

        UpdateLookAhead();
        FollowTarget();
        UpdateLens();
    }

    // ── Camera Logic ─────────────────────────────────────────────────────────

    private void FollowTarget()
    {
        Vector3 focusPoint = target.position + lookAheadOffset;

        if (useRoomBounds)
        {
            focusPoint.x = Mathf.Clamp(focusPoint.x, roomBounds.min.x, roomBounds.max.x);
            focusPoint.z = Mathf.Clamp(focusPoint.z, roomBounds.min.z, roomBounds.max.z);
        }

        Vector3 desiredPosition = ComputeDesiredPosition(focusPoint);

        transform.position = Vector3.SmoothDamp(
            transform.position,
            desiredPosition,
            ref followVelocity,
            smoothTime);

        transform.LookAt(focusPoint + Vector3.up * heightOffset);
    }

    /// <summary>Calculate where the camera should sit relative to the focus point. Yaw is always fixed.</summary>
    private Vector3 ComputeDesiredPosition(Vector3 focusPoint)
    {
        float rad      = cameraAngleX * Mathf.Deg2Rad;
        float distance = bossZoomActive ? bossZoomDistance : cameraDistance;

        float yOffset = distance * Mathf.Sin(rad) + heightOffset;
        float zOffset = -distance * Mathf.Cos(rad);

        return focusPoint + new Vector3(0f, yOffset, zOffset);
    }

    /// <summary>Lead the framing toward the mouse's world point on the ground, by lookAheadRatio of the distance.</summary>
    private void UpdateLookAhead()
    {
        Vector3 targetOffset = Vector3.zero;

        Mouse mouse = Mouse.current;
        if (mouse != null)
        {
            Ray ray = cam.ScreenPointToRay(mouse.position.ReadValue());
            if (Physics.Raycast(ray, out RaycastHit hit, 200f, groundLayerMask))
            {
                Vector3 toCursor = hit.point - target.position;
                toCursor.y = 0f;
                targetOffset = toCursor * lookAheadRatio;
            }
        }

        lookAheadOffset = Vector3.SmoothDamp(lookAheadOffset, targetOffset, ref lookAheadVelocity, lookAheadDamp);
    }

    private void UpdateLens()
    {
        float targetFOV = bossZoomActive ? bossZoomFOV : fieldOfView;
        cam.fieldOfView = Mathf.SmoothDamp(cam.fieldOfView, targetFOV, ref fovVelocity, bossZoomTransitionTime);
    }

    // ── Public API ───────────────────────────────────────────────────────────

    /// <summary>Call when entering a boss arena — widens distance/FOV for full-arena visibility.</summary>
    public void EnterBossZoom() => bossZoomActive = true;

    /// <summary>Call when the boss fight ends — reverts to normal follow framing.</summary>
    public void ExitBossZoom() => bossZoomActive = false;

    /// <summary>Called by the room-graph generator when a room is entered.</summary>
    public void SetRoomBounds(Bounds bounds)
    {
        roomBounds = bounds;
        useRoomBounds = true;
    }

    /// <summary>Called when leaving a bounded room (e.g. back to an open hub area).</summary>
    public void ClearRoomBounds() => useRoomBounds = false;

    // ── Editor Gizmos ────────────────────────────────────────────────────────
#if UNITY_EDITOR
    private void OnDrawGizmosSelected()
    {
        if (target == null) return;

        Gizmos.color = Color.cyan;
        Gizmos.DrawLine(transform.position, target.position);

        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(target.position + Vector3.up * heightOffset, 0.25f);

        Gizmos.color = new Color(0f, 1f, 1f, 0.4f);
        Vector3 desired = ComputeDesiredPosition(target.position);
        Gizmos.DrawWireSphere(desired, 0.3f);

        if (useRoomBounds)
        {
            Gizmos.color = new Color(1f, 0f, 1f, 0.5f);
            Gizmos.DrawWireCube(roomBounds.center, roomBounds.size);
        }
    }
#endif
}
