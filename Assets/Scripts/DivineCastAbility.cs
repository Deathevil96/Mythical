using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Divine Cast — cooldown-based special tied to the equipped Astra (§5).
/// Reads its damage/cooldown from whichever AstraData PlayerCombat currently
/// has equipped, so it stays in sync automatically when the player swaps weapons.
///
/// SETUP: Attach alongside PlayerController/PlayerCombat on the player GameObject.
///        Assign enemyLayerMask; castVFX/audioSource/castSound are optional feedback.
/// </summary>
[RequireComponent(typeof(PlayerCombat))]
public class DivineCastAbility : MonoBehaviour
{
    [Header("Configuration")]
    [Tooltip("Layer(s) the cast can damage.")]
    [SerializeField] private LayerMask enemyLayerMask;

    [Tooltip("Radius of the damage burst around the player.")]
    [SerializeField] private float castRadius = 3.5f;

    [Header("Feedback (optional)")]
    [SerializeField] private ParticleSystem castVFX;
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip castSound;

    // ── State ────────────────────────────────────────────────────────────────
    private bool  isOnCooldown;
    private float cooldownRemaining;

    // ── Cached Components ────────────────────────────────────────────────────
    private PlayerCombat    playerCombat;
    private HealthComponent healthComponent;
    private BoonManager     boons;           // Optional

    // ── Public State ─────────────────────────────────────────────────────────
    public bool  CanCast           => !isOnCooldown;
    public float CooldownRemaining => cooldownRemaining;
    public float CooldownDuration
    {
        get
        {
            if (playerCombat == null || playerCombat.EquippedAstra == null) return 0f;

            float baseCooldown = playerCombat.EquippedAstra.castCooldown;
            return boons != null ? boons.Apply(BoonStat.CastCooldown, baseCooldown) : baseCooldown;
        }
    }

    // ────────────────────────────────────────────────────────────────────────
    private void Awake()
    {
        playerCombat    = GetComponent<PlayerCombat>();
        healthComponent = GetComponent<HealthComponent>();
        boons           = GetComponent<BoonManager>();
    }

    private void Update()
    {
        if (!isOnCooldown) return;

        cooldownRemaining -= Time.deltaTime;
        if (cooldownRemaining <= 0f)
        {
            isOnCooldown      = false;
            cooldownRemaining = 0f;
        }
    }

    // ── Public API (called by PlayerController) ──────────────────────────────

    /// <summary>Attempt a Divine Cast. No-op if dead, on cooldown, or no Astra equipped.</summary>
    public void TryCast()
    {
        AstraData astra = playerCombat.EquippedAstra;
        if (astra == null) return;
        if (healthComponent != null && healthComponent.IsDead) return;
        if (isOnCooldown) return;

        float damage = boons != null ? boons.Apply(BoonStat.CastDamage, astra.castDamage) : astra.castDamage;

        int hitCount = DealBurstDamage(damage);
        PlayFeedback();

        isOnCooldown      = true;
        cooldownRemaining = CooldownDuration;

        DebugActionFeed.Log($"Cast! {damage:0} dmg to {hitCount} target(s) — {astra.astraName}");
    }

    // ── Internal ─────────────────────────────────────────────────────────────

    private int DealBurstDamage(float damage)
    {
        Collider[] hits = Physics.OverlapSphere(transform.position, castRadius, enemyLayerMask);
        var damaged = new HashSet<HealthComponent>();

        foreach (Collider hit in hits)
        {
            HealthComponent health = hit.GetComponentInParent<HealthComponent>();
            if (health != null && damaged.Add(health))
                health.TakeDamage(damage);
        }

        return damaged.Count;
    }

    private void PlayFeedback()
    {
        castVFX?.Play();
        if (audioSource != null && castSound != null)
            audioSource.PlayOneShot(castSound);
    }

#if UNITY_EDITOR
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(0.3f, 0.6f, 1f, 0.35f);
        Gizmos.DrawWireSphere(transform.position, castRadius);
    }
#endif
}
