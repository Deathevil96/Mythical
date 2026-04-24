using UnityEngine;

/// <summary>
/// ScriptableObject that holds all player tuning values.
/// Create via: Right-click in Project → IndianMythology → Player Stats
/// Assign to every component that needs it — single source of truth.
/// </summary>
[CreateAssetMenu(fileName = "PlayerStats", menuName = "IndianMythology/Player Stats")]
public class PlayerStats : ScriptableObject
{
    [Header("━━  Movement  ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━")]
    [Tooltip("Base movement speed in units per second.")]
    public float moveSpeed = 6f;

    [Header("━━  Dash  ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━")]
    [Tooltip("Speed of the dash burst (units per second).")]
    public float dashSpeed = 18f;

    [Tooltip("How long the dash movement lasts (seconds).")]
    public float dashDuration = 0.15f;

    [Tooltip("Cooldown before the player can dash again (seconds).")]
    public float dashCooldown = 0.8f;

    [Tooltip("Invincibility window during the dash. Should be >= dashDuration.")]
    public float dashInvincibilityDuration = 0.22f;

    [Header("━━  Health  ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━")]
    [Tooltip("Maximum health points.")]
    public float maxHealth = 100f;

    [Header("━━  Melee Combat  ━━━━━━━━━━━━━━━━━━━━━━━━━━━━")]
    [Tooltip("Base damage dealt per hit.")]
    public float attackDamage = 25f;

    [Tooltip("Cooldown after a full combo ends before a new one can begin.")]
    public float attackCooldown = 0.35f;

    [Tooltip("Time window after an attack finishes to continue the combo.")]
    public float comboWindowDuration = 0.55f;

    [Tooltip("Maximum number of hits in a single combo chain.")]
    [Range(1, 6)]
    public int maxComboCount = 3;
}
