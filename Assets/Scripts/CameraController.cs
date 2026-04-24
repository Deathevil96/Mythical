using UnityEngine;

/// <summary>
/// Smooth top-down camera that follows the player with a slight angle,
/// matching the Hades isometric-ish perspective.
///
/// Features:
///   - Configurable pitch angle (35–50° for a Hades look)
///   - Smooth follow with SmoothDamp
///   - Subtle mouse-influenced offset (camera leans toward cursor, like Hades)
///   - Gizmo visualization in Scene view
///
/// SETUP:
///   1. Create a new Camera GameObject (or use Main Camera).
///   2. Attach this script.
///   3. Drag the Player transform into the Target field.
///   4. Set Camera Angle X to ~40 for a Hades feel.
///   5. Adjust Camera Distance and Height Offset to frame your scene.
/// </summary>
public class CameraController : MonoBehaviour
{
    [Header("Target")]
    [Tooltip("The Transform to follow (drag the Player here).")]
    [SerializeField] private Transform target;

    [Header("Position")]
    [Tooltip("Vertical tilt of the camera in degrees. 90 = straight down; ~40 = Hades-style.")]
    [SerializeField] private float cameraAngleX = 42f;

    [Tooltip("Distance from the target along the angled axis.")]
    [SerializeField] private float cameraDistance = 14f;

    [Tooltip("Additional upward offset applied to the look-at target point.")]
    [SerializeField] private float heightOffset = 1.5f;

    [Header("Smoothing")]
    [Tooltip("How quickly the camera catches up to the player. Lower = snappier.")]
    [SerializeField] private float smoothTime = 0.12f;

    [Header("Mouse Influence (Hades-style cursor lean)")]
    [Tooltip("How much the camera shifts toward the mouse cursor. 0 = disabled.")]
    [SerializeField, Range(0f, 3f)] private float mouseInfluenceStrength = 1.5f;

    [Tooltip("How smoothly the mouse influence blends in.")]
    [SerializeField] private float mouseInfluenceDamp = 0.2f;

    // ── Internal State ───────────────────────────────────────────────────────
    private Vector3 followVelocity      = Vector3.zero;
    private Vector3 mouseOffset         = Vector3.zero;
    private Vector3 mouseOffsetVelocity = Vector3.zero;
    private Camera  cam;

    // ────────────────────────────────────────────────────────────────────────
    private void Awake()
    {
        cam = GetComponent<Camera>();
    }

    /// <summary>Always run camera logic in LateUpdate so it reads final player position.</summary>
    private void LateUpdate()
    {
        if (target == null) return;

        UpdateMouseOffset();
        FollowTarget();
    }

    // ── Camera Logic ─────────────────────────────────────────────────────────

    private void FollowTarget()
    {
        Vector3 desiredPosition = ComputeDesiredPosition(target.position);
        desiredPosition += mouseOffset;

        transform.position = Vector3.SmoothDamp(
            transform.position,
            desiredPosition,
            ref followVelocity,
            smoothTime);

        // Always look at the player (with height offset for better framing)
        transform.LookAt(target.position + Vector3.up * heightOffset);
    }

    /// <summary>Calculate where the camera should sit relative to the target.</summary>
    private Vector3 ComputeDesiredPosition(Vector3 targetPosition)
    {
        float rad = cameraAngleX * Mathf.Deg2Rad;

        // Y component from the angle, Z component (backward) from cosine
        float yOffset = cameraDistance * Mathf.Sin(rad) + heightOffset;
        float zOffset = -cameraDistance * Mathf.Cos(rad);

        return targetPosition + new Vector3(0f, yOffset, zOffset);
    }

    /// <summary>Smoothly shift the camera toward the mouse cursor (Hades effect).</summary>
    private void UpdateMouseOffset()
    {
        if (mouseInfluenceStrength <= 0f)
        {
            mouseOffset = Vector3.zero;
            return;
        }

        // Map mouse from screen-space [0,1] to world-space offset [-1,1]
        Vector3 viewportPos = cam.ScreenToViewportPoint(Input.mousePosition);
        float   mx          = (viewportPos.x - 0.5f) * 2f;
        float   my          = (viewportPos.y - 0.5f) * 2f;

        Vector3 targetOffset = new Vector3(mx, 0f, my) * mouseInfluenceStrength;

        mouseOffset = Vector3.SmoothDamp(
            mouseOffset,
            targetOffset,
            ref mouseOffsetVelocity,
            mouseInfluenceDamp);
    }

    // ── Editor Gizmos ────────────────────────────────────────────────────────
#if UNITY_EDITOR
    private void OnDrawGizmosSelected()
    {
        if (target == null) return;

        // Draw line from camera to target
        Gizmos.color = Color.cyan;
        Gizmos.DrawLine(transform.position, target.position);

        // Draw target point
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(target.position + Vector3.up * heightOffset, 0.25f);

        // Draw desired camera position in Edit mode
        Gizmos.color = new Color(0f, 1f, 1f, 0.4f);
        Vector3 desired = ComputeDesiredPosition(target.position);
        Gizmos.DrawWireSphere(desired, 0.3f);
    }
#endif
}
