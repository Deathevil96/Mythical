using UnityEngine;

/// <summary>Which god granted a boon — drives duo-boon pairing (§7).</summary>
public enum BoonGod
{
    Agni, Varuna, Vayu, Surya, Chandra,
    Kubera, Ganesha, Saraswati, Lakshmi, Durga
}

/// <summary>Rarity tiers, mirroring Hades' structure (§7).</summary>
public enum BoonTier { Common, Rare, Epic, Divine }

/// <summary>
/// The player stat a boon modifies. Each entry must have a corresponding
/// read site that routes through BoonManager.Apply — adding a value here does
/// nothing on its own.
/// </summary>
public enum BoonStat
{
    AttackDamage,
    MoveSpeed,
    DashCooldown,
    CastDamage,
    CastCooldown,
    MaxHealth
}

/// <summary>
/// One boon offer. Pure data — BoonManager owns all stacking logic, so tuning a
/// boon never means touching code (§16's modularity preference).
///
/// Values are fractional bonuses: 0.25 = +25%. For stats where lower is better
/// (cooldowns), a positive value still means "better" — BoonManager inverts it.
/// </summary>
[CreateAssetMenu(fileName = "BoonData", menuName = "IndianMythology/Boon Data")]
public class BoonData : ScriptableObject
{
    [Header("━━  Identity  ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━")]
    public string boonName = "Flame Tongue";
    public BoonGod god = BoonGod.Agni;
    public BoonTier tier = BoonTier.Common;
    [TextArea] public string description;

    [Header("━━  Effect  ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━")]
    public BoonStat stat = BoonStat.AttackDamage;

    [Tooltip("Fractional bonus at Common tier. 0.25 = +25%. Tier scaling is applied on top by BoonManager.")]
    public float baseValue = 0.25f;
}
