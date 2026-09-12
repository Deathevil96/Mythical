using UnityEngine;

/// <summary>
/// Per-Astra (weapon) combat tuning. PlayerCombat reads whichever AstraData is
/// currently equipped rather than branching internally — swapping weapons means
/// swapping this asset, not touching code.
///
/// NOTE: All Astras currently share the same placeholder sword-swing clips (no
/// weapon-specific art exists yet), so attackDurations/hitboxStartTimes/hitboxEndTimes
/// stay tied to those clips' real lengths across every Astra for now. Damage,
/// cooldown, and the hit window WITHIN each swing are what differentiate weapons
/// until real per-Astra animation exists — full playstyle differentiation (§6)
/// needs that art.
/// </summary>
[CreateAssetMenu(fileName = "AstraData", menuName = "IndianMythology/Astra Data")]
public class AstraData : ScriptableObject
{
    [Header("━━  Identity  ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━")]
    public string astraName = "Vajra";
    public string patronGod = "Indra";
    [TextArea] public string playstyleDescription;

    [Header("━━  Combo Timing (index = combo step)  ━━━━━━━━")]
    [Tooltip("Total duration of each attack state in seconds. Tied to the shared swing clips' real lengths until this Astra has its own animations.")]
    public float[] attackDurations = { 0.6f, 0.933f, 1.067f };

    [Tooltip("Time (seconds into the attack) when the hitbox turns ON.")]
    public float[] hitboxStartTimes = { 0.15f, 0.25f, 0.30f };

    [Tooltip("Time (seconds into the attack) when the hitbox turns OFF.")]
    public float[] hitboxEndTimes = { 0.35f, 0.55f, 0.65f };

    [Header("━━  Damage & Feel  ━━━━━━━━━━━━━━━━━━━━━━━━━━━━")]
    public float attackDamage = 25f;
    public float attackCooldown = 0.35f;
    [Range(1, 6)] public int maxComboCount = 3;

    [Header("━━  Divine Cast (stub, §5 — not yet implemented)  ━━")]
    public float castDamage = 15f;
    public float castCooldown = 3f;

    [Header("━━  Avesha Override (stub, §5 — not yet implemented)  ━━")]
    [TextArea] public string aveshaDescription;
}
