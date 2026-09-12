using UnityEngine;

/// <summary>
/// Tuning for a yuga boss (§9). Separate from EnemyStats because a boss has a
/// phase threshold and a whole moveset rather than one attack — grunts and
/// bosses shouldn't share a tuning surface just because both are hostile.
/// </summary>
[CreateAssetMenu(fileName = "BossStats", menuName = "IndianMythology/Boss Stats")]
public class BossStats : ScriptableObject
{
    [Header("━━  Identity  ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━")]
    public string bossName = "Ravana";
    [TextArea] public string description = "Treta Yuga's canonical adversary — the Ramayana's antagonist (§9).";

    [Header("━━  Core  ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━")]
    public float maxHealth = 400f;
    public float moveSpeed = 3f;

    [Tooltip("Distance at which the boss stops closing and picks an attack.")]
    public float preferredRange = 3f;

    [Header("━━  Phase 2  ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━")]
    [Tooltip("Health fraction that triggers phase 2. 0.5 = at half health.")]
    [Range(0.1f, 0.9f)] public float phase2Threshold = 0.5f;

    [Tooltip("Move speed and attack rate both scale by this in phase 2.")]
    public float phase2SpeedMultiplier = 1.35f;

    [Tooltip("Recovery between attacks is divided by this in phase 2 — higher = more aggressive.")]
    public float phase2AggressionMultiplier = 1.5f;

    [Header("━━  Slam (melee AoE)  ━━━━━━━━━━━━━━━━━━━━━━━━")]
    public float slamRadius = 3.5f;
    public float slamDamage = 18f;
    public float slamTelegraph = 0.7f;

    [Header("━━  Charge (lunge)  ━━━━━━━━━━━━━━━━━━━━━━━━━━")]
    public float chargeSpeed = 14f;
    public float chargeDuration = 0.5f;
    public float chargeDamage = 14f;
    public float chargeHitRadius = 1.8f;
    public float chargeTelegraph = 0.8f;

    [Header("━━  Shockwave (phase 2 only)  ━━━━━━━━━━━━━━━━")]
    public float shockwaveRadius = 7f;
    public float shockwaveDamage = 22f;
    public float shockwaveTelegraph = 1f;

    [Header("━━  Pacing  ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━")]
    [Tooltip("Idle time after an attack before choosing the next one.")]
    public float recoveryTime = 1.4f;
}
