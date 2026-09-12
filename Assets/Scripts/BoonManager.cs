using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Holds the boons collected during a run and applies §7's stacking rules.
/// Every stat read that should respond to boons routes through Apply().
///
/// Stacking model (matches the standalone Boon Stacker simulator):
///   - Each boon's value scales by its tier.
///   - Repeat boons affecting the SAME stat get diminishing returns: the nth
///     boon on a stat contributes value * diminishingReturns^(n-1), so stacking
///     the same stat curves off instead of running away.
///   - Cooldown stats are inverted — a positive bonus shortens them.
///
/// SETUP: One instance per run. Lives on the player so abilities can find it
/// with GetComponent; swap to a run-scoped singleton when the hub/run flow exists.
/// </summary>
public class BoonManager : MonoBehaviour
{
    [Header("Stacking Rules (§7 — tuned in the Boon Stacker simulator)")]
    [Tooltip("Each repeat boon on the same stat multiplies the previous bonus by this. 1 = no diminishing returns.")]
    [SerializeField, Range(0.4f, 1f)] private float diminishingReturns = 0.75f;

    [Tooltip("Value multiplier per tier, indexed Common / Rare / Epic / Divine.")]
    [SerializeField] private float[] tierMultipliers = { 1f, 1.4f, 1.9f, 2.6f };

    [Header("Events")]
    [Tooltip("Fired whenever the active boon list changes — HUD/UI listens here.")]
    public UnityEvent OnBoonsChanged;

    private readonly List<BoonData> activeBoons = new List<BoonData>();

    public IReadOnlyList<BoonData> ActiveBoons => activeBoons;

    // ── Public API ───────────────────────────────────────────────────────────

    /// <summary>Add a boon to the run. Duplicates are allowed — that's what stacking is for.</summary>
    public void Grant(BoonData boon)
    {
        if (boon == null) return;

        activeBoons.Add(boon);
        OnBoonsChanged?.Invoke();
        DebugActionFeed.Log($"Boon: {boon.boonName} ({boon.god}, {boon.tier})");
    }

    /// <summary>Clear everything — call on death/run end, since boons are per-run (§12).</summary>
    public void ClearRun()
    {
        activeBoons.Clear();
        OnBoonsChanged?.Invoke();
    }

    /// <summary>
    /// Apply all active boons affecting this stat to a base value.
    /// Returns baseValue unchanged when no boons apply, so call sites stay simple.
    /// </summary>
    public float Apply(BoonStat stat, float baseValue)
    {
        float bonus = TotalBonus(stat);
        if (Mathf.Approximately(bonus, 0f)) return baseValue;

        // Cooldowns invert: a positive bonus should shorten them, never below zero.
        if (stat == BoonStat.DashCooldown || stat == BoonStat.CastCooldown)
            return baseValue / (1f + bonus);

        return baseValue * (1f + bonus);
    }

    /// <summary>Summed fractional bonus for a stat, after tier scaling and diminishing returns.</summary>
    public float TotalBonus(BoonStat stat)
    {
        float total = 0f;
        int stackIndex = 0;

        foreach (BoonData boon in activeBoons)
        {
            if (boon == null || boon.stat != stat) continue;

            total += boon.baseValue * TierMultiplier(boon.tier) * Mathf.Pow(diminishingReturns, stackIndex);
            stackIndex++;
        }

        return total;
    }

    /// <summary>True when the run holds a boon from each of two gods — the duo-boon gate (§7).</summary>
    public bool HasDuo(BoonGod a, BoonGod b) => HasGod(a) && HasGod(b);

    public bool HasGod(BoonGod god)
    {
        foreach (BoonData boon in activeBoons)
            if (boon != null && boon.god == god) return true;

        return false;
    }

    // ── Internal ─────────────────────────────────────────────────────────────

    private float TierMultiplier(BoonTier tier)
    {
        int index = (int)tier;
        return index >= 0 && index < tierMultipliers.Length ? tierMultipliers[index] : 1f;
    }
}
