using UnityEngine;

/// <summary>
/// ScriptableObject holding tuning values for a melee grunt enemy.
/// Mirrors PlayerStats' pattern — single source of truth per enemy archetype,
/// swappable per prefab so new enemy types (ranged, elite, hazard-user) don't need new code.
/// </summary>
[CreateAssetMenu(fileName = "EnemyStats", menuName = "IndianMythology/Enemy Stats")]
public class EnemyStats : ScriptableObject
{
    [Header("━━  Movement  ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━")]
    public float moveSpeed = 3.5f;

    [Header("━━  Health  ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━")]
    public float maxHealth = 50f;

    [Header("━━  Detection & Combat  ━━━━━━━━━━━━━━━━━━━━━━")]
    [Tooltip("Distance at which the enemy notices the player and starts chasing.")]
    public float detectionRange = 10f;

    [Tooltip("Distance at which the enemy stops chasing and attacks instead. Must stay within the attack hitbox's actual physical reach from the body root, or the hitbox will never connect.")]
    public float attackRange = 1.1f;

    [Tooltip("Damage dealt per hit.")]
    public float attackDamage = 10f;

    [Tooltip("Seconds between attacks.")]
    public float attackCooldown = 1.5f;

    [Tooltip("Seconds spent telegraphing (color flash) before the hitbox activates.")]
    public float telegraphDuration = 0.5f;
}
