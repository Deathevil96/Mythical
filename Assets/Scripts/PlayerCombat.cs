using System.Collections;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Manages the melee combo chain, driven entirely by whichever AstraData is
/// currently equipped — this script never branches on which weapon it is.
///
/// HOW IT WORKS:
///   - Each attack in the chain has its own duration, hitbox-on time, and hitbox-off
///     time, all read from the equipped AstraData.
///   - Pressing attack DURING a swing queues the next combo hit.
///   - After the final combo hit, there's a short cooldown before a new chain can start.
///
/// DESIGNER WORKFLOW:
///   To tune a weapon, edit its AstraData asset — never this script.
///   To add a weapon to the player's loadout, add its AstraData to availableAstras.
///
/// SETUP:
///   - Attach to the player GameObject alongside PlayerController.
///   - Assign the MeleeHitbox reference and at least one AstraData in availableAstras.
/// </summary>
public class PlayerCombat : MonoBehaviour
{
    [Header("Configuration")]
    [Tooltip("Drag the MeleeHitbox component (on the weapon child object) here.")]
    [SerializeField] private MeleeHitbox meleeHitbox;

    [Header("Loadout")]
    [Tooltip("Astras available to cycle through this run. Index 0 is equipped at start.")]
    [SerializeField] private AstraData[] availableAstras;

    [Header("Events")]
    [Tooltip("Fired whenever the equipped Astra changes — HUD listens here instead of polling.")]
    public UnityEvent<AstraData> OnAstraChanged;

    // ── State ────────────────────────────────────────────────────────────────
    private AstraData equippedAstra;
    private int  astraIndex   = 0;
    private int  comboStep    = 0;
    private bool isAttacking  = false;
    private bool comboQueued  = false;
    private bool isOnCooldown = false;

    private Coroutine attackCoroutine;
    private Coroutine cooldownCoroutine;

    // ── Cached Components ────────────────────────────────────────────────────
    private PlayerAnimator  playerAnimator;
    private HealthComponent healthComponent;
    private BoonManager     boons;           // Optional — combat works without it

    // ── Public State ─────────────────────────────────────────────────────────
    public bool      IsAttacking      => isAttacking;
    public int       CurrentComboStep => comboStep;
    public AstraData EquippedAstra    => equippedAstra;

    // ────────────────────────────────────────────────────────────────────────
    private void Awake()
    {
        playerAnimator  = GetComponent<PlayerAnimator>();
        healthComponent = GetComponent<HealthComponent>();
        boons           = GetComponent<BoonManager>();

        if (availableAstras != null && availableAstras.Length > 0)
            EquipAstra(availableAstras[0]);
        else
            Debug.LogError($"[PlayerCombat] No AstraData assigned on {name}. Assign at least one in availableAstras.", this);

        meleeHitbox?.DeactivateHitbox();
    }

    // ── Public API (called by PlayerController) ──────────────────────────────

    /// <summary>Request an attack. Queues combo continuation if mid-swing.</summary>
    public void TryAttack()
    {
        if (equippedAstra == null) return;
        if (healthComponent != null && healthComponent.IsDead) return;
        if (isOnCooldown) return;

        if (isAttacking)
        {
            // Buffer the next hit if there are more combo steps available
            if (comboStep < equippedAstra.maxComboCount - 1)
                comboQueued = true;
            return;
        }

        BeginAttack();
    }

    /// <summary>Cycles to the next Astra in availableAstras (called on the AstraSwap input).</summary>
    public void CycleAstra()
    {
        if (availableAstras == null || availableAstras.Length <= 1) return;
        if (isAttacking) return; // don't swap mid-swing

        astraIndex = (astraIndex + 1) % availableAstras.Length;
        EquipAstra(availableAstras[astraIndex]);
    }

    /// <summary>Equips a specific Astra directly and resets combo/attack state.</summary>
    public void EquipAstra(AstraData astra)
    {
        if (astra == null) return;

        equippedAstra = astra;
        comboStep     = 0;
        comboQueued   = false;

        if (attackCoroutine != null)   { StopCoroutine(attackCoroutine);   attackCoroutine = null; }
        if (cooldownCoroutine != null) { StopCoroutine(cooldownCoroutine); cooldownCoroutine = null; }
        isAttacking  = false;
        isOnCooldown = false;
        meleeHitbox?.DeactivateHitbox();

        ValidateArrayLengths();
        OnAstraChanged?.Invoke(equippedAstra);
        DebugActionFeed.Log($"Astra swapped -> {equippedAstra.astraName} ({equippedAstra.patronGod})");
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

        int step = Mathf.Clamp(comboStep, 0, equippedAstra.attackDurations.Length - 1);

        DebugActionFeed.Log($"Attack (combo {step + 1}/{equippedAstra.maxComboCount}) — {equippedAstra.astraName}");

        // Notify animator which combo step this is
        playerAnimator?.PlayAttack(step);

        // Run the hitbox timing for this step
        yield return HitboxRoutine(step);

        isAttacking = false;

        // ── Decide what happens next ──────────────────────────────────────────

        bool hasMoreComboSteps = comboStep < equippedAstra.maxComboCount - 1;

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
        float duration  = equippedAstra.attackDurations[step];
        float hitStart  = equippedAstra.hitboxStartTimes[step];
        float hitEnd    = equippedAstra.hitboxEndTimes[step];
        bool  hitboxOn  = false;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;

            // Frame-precise hitbox activation
            if (!hitboxOn && elapsed >= hitStart)
            {
                float damage = boons != null
                    ? boons.Apply(BoonStat.AttackDamage, equippedAstra.attackDamage)
                    : equippedAstra.attackDamage;

                meleeHitbox?.ActivateHitbox(damage);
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
        yield return new WaitForSeconds(equippedAstra.attackCooldown);
        isOnCooldown = false;
    }

    // ── Validation ───────────────────────────────────────────────────────────

    private void ValidateArrayLengths()
    {
        if (equippedAstra == null) return;

        int expected = equippedAstra.maxComboCount;
        if (equippedAstra.attackDurations.Length  < expected ||
            equippedAstra.hitboxStartTimes.Length < expected ||
            equippedAstra.hitboxEndTimes.Length   < expected)
        {
            Debug.LogWarning(
                $"[PlayerCombat] {equippedAstra.astraName}'s timing arrays don't match its maxComboCount ({expected}). " +
                "Expand attackDurations, hitboxStartTimes, and hitboxEndTimes on that AstraData asset.",
                this);
        }
    }
}
