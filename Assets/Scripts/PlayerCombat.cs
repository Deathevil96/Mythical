using System.Collections;
using UnityEngine;

/// <summary>
/// Manages the melee combo chain.
///
/// HOW IT WORKS:
///   - Each attack in the chain has its own duration, hitbox-on time, and hitbox-off time.
///   - Pressing attack DURING a swing queues the next combo hit.
///   - After the final combo hit, there's a short cooldown before a new chain can start.
///
/// DESIGNER WORKFLOW:
///   1. Adjust maxComboCount in PlayerStats (1–6).
///   2. Expand the three arrays below to match (index 0 = first hit, index 1 = second, etc.)
///   3. Tune hitboxStartTimes / hitboxEndTimes to sync with your animation frames.
///
/// SETUP:
///   - Attach to the player GameObject alongside PlayerController.
///   - Assign the PlayerStats asset and the MeleeHitbox reference.
/// </summary>
public class PlayerCombat : MonoBehaviour
{
    [Header("Configuration")]
    [Tooltip("Assign the same PlayerStats used by PlayerController.")]
    [SerializeField] private PlayerStats stats;

    [Tooltip("Drag the MeleeHitbox component (on the weapon child object) here.")]
    [SerializeField] private MeleeHitbox meleeHitbox;

    [Header("Combo Attack Timing  (index = combo step)")]
    [Tooltip("Total duration of each attack state in seconds.")]
    [SerializeField] private float[] attackDurations    = { 0.35f, 0.35f, 0.55f };

    [Tooltip("Time (seconds into the attack) when the hitbox turns ON.")]
    [SerializeField] private float[] hitboxStartTimes   = { 0.10f, 0.10f, 0.15f };

    [Tooltip("Time (seconds into the attack) when the hitbox turns OFF.")]
    [SerializeField] private float[] hitboxEndTimes     = { 0.27f, 0.27f, 0.44f };

    // ── State ────────────────────────────────────────────────────────────────
    private int  comboStep     = 0;
    private bool isAttacking   = false;
    private bool comboQueued   = false;
    private bool isOnCooldown  = false;

    private Coroutine attackCoroutine;
    private Coroutine cooldownCoroutine;

    // ── Cached Components ────────────────────────────────────────────────────
    private PlayerAnimator playerAnimator;
    private HealthComponent healthComponent;

    // ── Public State ─────────────────────────────────────────────────────────
    public bool IsAttacking      => isAttacking;
    public int  CurrentComboStep => comboStep;

    // ────────────────────────────────────────────────────────────────────────
    private void Awake()
    {
        playerAnimator  = GetComponent<PlayerAnimator>();
        healthComponent = GetComponent<HealthComponent>();

        // Validate array sizes against maxComboCount for designer safety
        ValidateArrayLengths();
        meleeHitbox?.DeactivateHitbox();
    }

    // ── Public API (called by PlayerController) ──────────────────────────────

    /// <summary>Request an attack. Queues combo continuation if mid-swing.</summary>
    public void TryAttack()
    {
        if (healthComponent != null && healthComponent.IsDead) return;
        if (isOnCooldown) return;

        if (isAttacking)
        {
            // Buffer the next hit if there are more combo steps available
            if (comboStep < stats.maxComboCount - 1)
                comboQueued = true;
            return;
        }

        BeginAttack();
    }

    // ── Internal ─────────────────────────────────────────────────────────────

    private void BeginAttack()
    {
        if (attackCoroutine != null) StopCoroutine(attackCoroutine);
        if (cooldownCoroutine != null) StopCoroutine(cooldownCoroutine);

        attackCoroutine = StartCoroutine(AttackRoutine());
    }

    private IEnumerator AttackRoutine()
    {
        isAttacking = true;
        comboQueued = false;

        int step = Mathf.Clamp(comboStep, 0, attackDurations.Length - 1);

        // Notify animator which combo step this is
        playerAnimator?.PlayAttack(step);

        // Run the hitbox timing for this step
        yield return HitboxRoutine(step);

        isAttacking = false;

        // ── Decide what happens next ──────────────────────────────────────────

        bool hasMoreComboSteps = comboStep < stats.maxComboCount - 1;

        if (comboQueued && hasMoreComboSteps)
        {
            // Player buffered the next hit — continue the chain immediately
            comboStep++;
            BeginAttack();
        }
        else
        {
            // Chain ended — reset step and apply cooldown
            comboStep = 0;
            cooldownCoroutine = StartCoroutine(AttackCooldownRoutine());
        }
    }

    private IEnumerator HitboxRoutine(int step)
    {
        float elapsed   = 0f;
        float duration  = attackDurations[step];
        float hitStart  = hitboxStartTimes[step];
        float hitEnd    = hitboxEndTimes[step];
        bool  hitboxOn  = false;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;

            // Frame-precise hitbox activation
            if (!hitboxOn && elapsed >= hitStart)
            {
                meleeHitbox?.ActivateHitbox(stats.attackDamage);
                hitboxOn = true;
            }

            if (hitboxOn && elapsed >= hitEnd)
            {
                meleeHitbox?.DeactivateHitbox();
                hitboxOn = false;
            }

            yield return null;
        }

        // Safety: always deactivate at end of step
        meleeHitbox?.DeactivateHitbox();
    }

    private IEnumerator AttackCooldownRoutine()
    {
        isOnCooldown = true;
        yield return new WaitForSeconds(stats.attackCooldown);
        isOnCooldown = false;
    }

    // ── Validation ───────────────────────────────────────────────────────────

    private void ValidateArrayLengths()
    {
        if (stats == null) return;

        int expected = stats.maxComboCount;
        if (attackDurations.Length  < expected ||
            hitboxStartTimes.Length < expected ||
            hitboxEndTimes.Length   < expected)
        {
            Debug.LogWarning(
                $"[PlayerCombat] Array lengths on {name} don't match maxComboCount ({expected}). " +
                "Please expand attackDurations, hitboxStartTimes, and hitboxEndTimes in the Inspector.",
                this);
        }
    }
}
