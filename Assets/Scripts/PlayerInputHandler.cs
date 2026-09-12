using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Reads the "Player" action map from a shared Input Actions asset and exposes
/// clean, typed properties. Two control schemes (KeyboardMouse, Gamepad) bind
/// to the same actions, so this script — and everything downstream of it —
/// never branches on device type except for Aim, which is inherently
/// different in kind between the two (a screen point vs. a stick direction);
/// AimIsGamepad tells the consumer (PlayerController) which one it's holding.
///
/// SETUP: Assign Assets/Settings/Input/PlayerControls.inputactions in the Inspector.
/// </summary>
public class PlayerInputHandler : MonoBehaviour
{
    [Header("Configuration")]
    [Tooltip("Shared Input Actions asset. The 'Player' action map is used.")]
    [SerializeField] private InputActionAsset actions;

    // ── Public Read-only Input State ─────────────────────────────────────────

    /// <summary>Normalised WASD / left-stick direction. Zero when idle.</summary>
    public Vector2 MoveInput { get; private set; }

    /// <summary>Mouse screen position (KeyboardMouse) or a stick direction (Gamepad) — see AimIsGamepad.</summary>
    public Vector2 AimInput { get; private set; }

    /// <summary>True when Aim's active control came from a gamepad this frame.</summary>
    public bool AimIsGamepad { get; private set; }

    public bool AttackPressed    { get; private set; }
    public bool DashPressed      { get; private set; }
    public bool CastPressed      { get; private set; }
    public bool AstraSwapPressed { get; private set; }
    public bool AveshaPressed    { get; private set; }
    public bool PausePressed     { get; private set; }
    public bool InteractPressed  { get; private set; }

    // ── Cached Actions ───────────────────────────────────────────────────────
    private InputActionMap playerMap;
    private InputAction moveAction;
    private InputAction aimAction;
    private InputAction attackAction;
    private InputAction dashAction;
    private InputAction castAction;
    private InputAction astraSwapAction;
    private InputAction aveshaAction;
    private InputAction pauseAction;
    private InputAction interactAction;

    // ────────────────────────────────────────────────────────────────────────
    private void Awake()
    {
        if (actions == null)
        {
            Debug.LogError("[PlayerInputHandler] No Input Actions asset assigned.", this);
            return;
        }

        playerMap = actions.FindActionMap("Player", throwIfNotFound: true);

        moveAction      = playerMap.FindAction("Move");
        aimAction       = playerMap.FindAction("Aim");
        attackAction    = playerMap.FindAction("Attack");
        dashAction      = playerMap.FindAction("Dash");
        castAction      = playerMap.FindAction("Cast");
        astraSwapAction = playerMap.FindAction("AstraSwap");
        aveshaAction    = playerMap.FindAction("Avesha");
        pauseAction     = playerMap.FindAction("Pause");
        interactAction  = playerMap.FindAction("Interact");
    }

    private void OnEnable()  => playerMap?.Enable();
    private void OnDisable() => playerMap?.Disable();

    private void Update()
    {
        if (playerMap == null) return;

        MoveInput = moveAction.ReadValue<Vector2>();

        AimInput     = aimAction.ReadValue<Vector2>();
        AimIsGamepad = aimAction.activeControl != null && aimAction.activeControl.device is Gamepad;

        AttackPressed    = attackAction.WasPressedThisFrame();
        DashPressed      = dashAction.WasPressedThisFrame();
        CastPressed      = castAction.WasPressedThisFrame();
        AstraSwapPressed = astraSwapAction.WasPressedThisFrame();
        AveshaPressed    = aveshaAction.WasPressedThisFrame();
        PausePressed     = pauseAction.WasPressedThisFrame();
        InteractPressed  = interactAction.WasPressedThisFrame();
    }
}
