using UnityEngine;

/// <summary>
/// The only script that talks to the Animator component.
/// All other scripts call methods here — no magic strings anywhere else.
///
/// ANIMATOR SETUP (create these parameters in the Animator window):
///   Float   → "Speed"         (0 = idle, 1 = running)
///   Trigger → "Attack"        (triggers an attack state)
///   Int     → "ComboStep"     (0, 1, 2 … drives which attack animation plays)
///   Trigger → "Dash"          (triggers the dash animation)
///   Bool    → "IsDead"        (true = play death animation)
///
/// DESIGNER NOTE: All parameter names are hashed at startup for performance.
/// If you rename a parameter, change the string in the corresponding static field below.
/// </summary>
[RequireComponent(typeof(Animator))]
public class PlayerAnimator : MonoBehaviour
{
    // ── Animator Parameter Hashes ────────────────────────────────────────────
    // Hashing once at startup is faster than passing strings every frame.
    private static readonly int SpeedHash    = Animator.StringToHash("Speed");
    private static readonly int AttackHash   = Animator.StringToHash("Attack");
    private static readonly int ComboHash    = Animator.StringToHash("ComboStep");
    private static readonly int DashHash     = Animator.StringToHash("Dash");
    private static readonly int IsDeadHash   = Animator.StringToHash("IsDead");
    private static readonly int HitHash      = Animator.StringToHash("Hit");

    [Header("Locomotion Smoothing")]
    [Tooltip("Damp time for the Speed blend (lower = snappier transitions).")]
    [SerializeField] private float speedDampTime = 0.1f;

    // ── Cached Components ────────────────────────────────────────────────────
    private Animator         animator;
    private PlayerController playerController;
    private DashAbility      dashAbility;
    private HealthComponent  healthComponent;

    // ────────────────────────────────────────────────────────────────────────
    private void Awake()
    {
        animator         = GetComponent<Animator>();
        playerController = GetComponent<PlayerController>();
        dashAbility      = GetComponent<DashAbility>();
        healthComponent  = GetComponent<HealthComponent>();

        // React to health events directly — HealthComponent stays engine-agnostic,
        // PlayerAnimator stays the single point of contact with the Animator.
        healthComponent.OnDeath.AddListener(PlayDeath);
        healthComponent.OnDamageTaken.AddListener(PlayHit);
    }

    private void OnDestroy()
    {
        if (healthComponent == null) return;
        healthComponent.OnDeath.RemoveListener(PlayDeath);
        healthComponent.OnDamageTaken.RemoveListener(PlayHit);
    }

    private void Update()
    {
        UpdateLocomotion();
    }

    // ── Per-Frame Updates ────────────────────────────────────────────────────

    private void UpdateLocomotion()
    {
        float targetSpeed = playerController.IsMoving ? 1f : 0f;
        // Damped blend so transitions aren't jarring
        animator.SetFloat(SpeedHash, targetSpeed, speedDampTime, Time.deltaTime);
    }

    // ── Public API (called by gameplay systems) ──────────────────────────────

    /// <summary>Trigger an attack animation for the given combo step (0-based).</summary>
    public void PlayAttack(int comboStep)
    {
        animator.SetInteger(ComboHash, comboStep);
        animator.SetTrigger(AttackHash);
    }

    /// <summary>Trigger the dash animation.</summary>
    public void TriggerDash()
    {
        animator.SetTrigger(DashHash);
    }

    /// <summary>Lock the character into the death animation.</summary>
    public void PlayDeath()
    {
        animator.SetBool(IsDeadHash, true);
    }

    /// <summary>Trigger a brief hit-reaction flinch. Suppressed once dead.</summary>
    public void PlayHit()
    {
        if (healthComponent != null && healthComponent.IsDead) return;
        animator.SetTrigger(HitHash);
    }
}
