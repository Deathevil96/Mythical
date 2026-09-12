using UnityEngine;

/// <summary>
/// Orchestrates player movement and facing.
///
/// CONTROL SCHEME:
///   - Mouse hover: does NOTHING. Character keeps its last facing.
///   - WASD: character rotates toward the movement direction and walks that way.
///   - Left click: character snaps to face the mouse cursor, then attacks.
///                 After the attack, the character stays facing that direction.
///
/// SETUP: Assign a PlayerStats asset in the Inspector.
///        Add a ground plane with a Collider on the "Ground" layer
///        (needed for the click-to-aim raycast).
/// </summary>
[RequireComponent(typeof(CharacterController))]
[RequireComponent(typeof(PlayerInputHandler))]
[RequireComponent(typeof(HealthComponent))]
public class PlayerController : MonoBehaviour
{
    [Header("Configuration")]
    [Tooltip("Assign the PlayerStats ScriptableObject here.")]
    [SerializeField] private PlayerStats stats;

    [Header("Aiming")]
    [Tooltip("Layer mask for the ground plane (used by click-to-aim raycasts).")]
    [SerializeField] private LayerMask groundLayerMask;

    [Header("Rotation")]
    [Tooltip("How fast the character rotates to face a new direction (degrees per second).")]
    [SerializeField] private float rotationSpeed = 720f;

    // ── Cached Components ────────────────────────────────────────────────────
    private CharacterController characterController;
    private PlayerInputHandler  inputHandler;
    private HealthComponent     healthComponent;
    private DashAbility         dashAbility;
    private PlayerCombat        playerCombat;
    private PlayerAnimator      playerAnimator;
    private DivineCastAbility   divineCastAbility;
    private BoonManager         boons;                // Optional

    // ── State ────────────────────────────────────────────────────────────────
    private Vector3 verticalVelocity;       // Gravity accumulator
    private Vector3 lastMoveDirection;      // Used by DashAbility as dash direction
    private Quaternion targetRotation;      // Desired facing — rotation smoothly lerps toward this

    // ── Public State ─────────────────────────────────────────────────────────
    public bool    IsMoving          => inputHandler.MoveInput.magnitude > 0.01f;
    public Vector3 LastMoveDirection => lastMoveDirection;

    // ────────────────────────────────────────────────────────────────────────
    private void Awake()
    {
        characterController = GetComponent<CharacterController>();
        inputHandler        = GetComponent<PlayerInputHandler>();
        healthComponent     = GetComponent<HealthComponent>();
        dashAbility         = GetComponent<DashAbility>();        // Optional
        playerCombat        = GetComponent<PlayerCombat>();       // Optional
        playerAnimator      = GetComponent<PlayerAnimator>();     // Optional
        divineCastAbility   = GetComponent<DivineCastAbility>();  // Optional
        boons               = GetComponent<BoonManager>();        // Optional

        healthComponent.Initialize(stats.maxHealth);

        // Initial facing = whatever the transform is set to in the scene
        targetRotation    = transform.rotation;
        lastMoveDirection = transform.forward;
    }

    private void Update()
    {
        if (healthComponent.IsDead) return;

        HandleActionInput();   // Process attack/dash first so click can update target facing
        HandleMovement();      // Movement updates target facing while WASD is held
        SmoothFaceTarget();    // Smoothly rotate toward the target every frame
    }

    // ── Movement ─────────────────────────────────────────────────────────────

    private void HandleMovement()
    {
        // DashAbility drives movement during a dash — skip normal move
        if (dashAbility != null && dashAbility.IsDashing) return;

        // Freeze movement during an attack swing (rooted attack feel)
        if (playerCombat != null && playerCombat.IsAttacking)
        {
            ApplyGravity();
            characterController.Move(verticalVelocity * Time.deltaTime);
            return;
        }

        Vector2 input   = inputHandler.MoveInput;
        Vector3 moveDir = new Vector3(input.x, 0f, input.y);

        // If moving, update facing target to the movement direction
        if (moveDir.sqrMagnitude > 0.01f)
        {
            lastMoveDirection = moveDir.normalized;
            targetRotation    = Quaternion.LookRotation(lastMoveDirection);
        }

        ApplyGravity();

        float moveSpeed = boons != null ? boons.Apply(BoonStat.MoveSpeed, stats.moveSpeed) : stats.moveSpeed;

        Vector3 totalMove = moveDir * moveSpeed + verticalVelocity;
        characterController.Move(totalMove * Time.deltaTime);
    }

    private void ApplyGravity()
    {
        if (characterController.isGrounded)
            verticalVelocity.y = -2f;  // Small downforce to stay grounded on slopes
        else
            verticalVelocity.y -= 9.81f * Time.deltaTime;
    }

    // ── Facing ───────────────────────────────────────────────────────────────

    /// <summary>
    /// Smoothly rotates the transform toward the target rotation each frame.
    /// The target is updated by movement and by click-to-aim — this just
    /// interpolates, giving a pleasant rotational feel rather than a snap.
    /// </summary>
    private void SmoothFaceTarget()
    {
        transform.rotation = Quaternion.RotateTowards(
            transform.rotation,
            targetRotation,
            rotationSpeed * Time.deltaTime);
    }

    // ── Actions ──────────────────────────────────────────────────────────────

    private void HandleActionInput()
    {
        if (inputHandler.DashPressed)
            dashAbility?.TryDash(lastMoveDirection);

        if (inputHandler.AttackPressed)
            HandleAttackPress();

        if (inputHandler.AstraSwapPressed)
            playerCombat?.CycleAstra();

        if (inputHandler.CastPressed)
            divineCastAbility?.TryCast();
    }

    /// <summary>
    /// On attack press: aim the character at the Aim input, then trigger the combo.
    /// Aim is a screen point on KeyboardMouse (raycast to the ground) or a stick
    /// direction on Gamepad (used directly) — PlayerInputHandler stays device-agnostic,
    /// this is the one place that branches on which kind of value Aim currently holds.
    /// </summary>
    private void HandleAttackPress()
    {
        if (playerCombat == null) return;

        Vector3? direction = ComputeAimDirection();
        if (direction.HasValue)
        {
            // Update the facing target — character rotates to this over a few frames
            targetRotation    = Quaternion.LookRotation(direction.Value);
            lastMoveDirection = direction.Value;
        }

        // Trigger the actual attack (combo system handles the rest)
        playerCombat.TryAttack();
    }

    /// <summary>Resolves PlayerInputHandler's Aim value into a world-space facing direction, or null if it can't be resolved this frame.</summary>
    private Vector3? ComputeAimDirection()
    {
        if (inputHandler.AimIsGamepad)
        {
            Vector2 stick = inputHandler.AimInput;
            if (stick.sqrMagnitude < 0.01f) return null;
            return new Vector3(stick.x, 0f, stick.y).normalized;
        }

        // KeyboardMouse: Aim is a screen position — raycast to the ground plane.
        if (Camera.main == null) return null;

        Ray ray = Camera.main.ScreenPointToRay(inputHandler.AimInput);
        if (!Physics.Raycast(ray, out RaycastHit hit, 200f, groundLayerMask)) return null;

        Vector3 lookTarget = hit.point;
        lookTarget.y = transform.position.y; // Keep on horizontal plane

        Vector3 direction = lookTarget - transform.position;
        return direction.sqrMagnitude > 0.01f ? direction.normalized : (Vector3?)null;
    }

    // ── Public API (called by DashAbility) ───────────────────────────────────

    /// <summary>DashAbility calls this each frame to move during the dash burst.</summary>
    public void MoveRaw(Vector3 velocity)
    {
        characterController.Move(velocity * Time.deltaTime);
    }
}
