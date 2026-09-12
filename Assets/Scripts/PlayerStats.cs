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
}
