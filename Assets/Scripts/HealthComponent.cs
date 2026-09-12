using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Generic health system. Attach to any damageable entity (player, enemy, boss).
/// Wire OnHealthChanged / OnDeath in the Inspector for UI or VFX reactions.
/// </summary>
public class HealthComponent : MonoBehaviour
{
    [Header("Settings")]
    [Tooltip("Max health when not driven by a PlayerStats asset.")]
    [SerializeField] private float defaultMaxHealth = 100f;

    // ── Unity Events (wire these in the Inspector) ───────────────────────────
    [Header("Events")]
    [Tooltip("Fired on any health change. Args: (currentHP, maxHP)")]
    public UnityEvent<float, float> OnHealthChanged;

    [Tooltip("Fired once when the entity dies.")]
    public UnityEvent OnDeath;

    [Tooltip("Fired every time damage is taken (good hook for hit-flash VFX).")]
    public UnityEvent OnDamageTaken;

    // ── Public Read-only State ───────────────────────────────────────────────
    public float CurrentHealth  => currentHealth;
    public float MaxHealth      => maxHealth;
    public bool  IsDead         => isDead;
    public bool  IsInvincible   => isInvincible;

    // ── Private State ────────────────────────────────────────────────────────
    private float maxHealth;
    private float currentHealth;
    private bool  isDead;
    private bool  isInvincible;

    // ────────────────────────────────────────────────────────────────────────
    private void Awake()
    {
        // Fallback init (override by calling Initialize() from a controller)
        maxHealth     = defaultMaxHealth;
        currentHealth = maxHealth;
    }

    // ── Public API ───────────────────────────────────────────────────────────

    /// <summary>Call from PlayerController / EnemyController Awake to set max HP.</summary>
    public void Initialize(float max)
    {
        maxHealth     = max;
        currentHealth = max;
        isDead        = false;
        isInvincible  = false;

        // Must fire — otherwise a HUD that subscribed before this runs never
        // learns the real values and sits on 0/0 until the first damage tick.
        OnHealthChanged?.Invoke(currentHealth, maxHealth);
    }

    /// <summary>Deal damage. Respects invincibility and death state.</summary>
    public void TakeDamage(float amount)
    {
        if (isDead || isInvincible) return;

        currentHealth = Mathf.Max(0f, currentHealth - amount);

        OnDamageTaken?.Invoke();
        OnHealthChanged?.Invoke(currentHealth, maxHealth);

        if (currentHealth <= 0f)
            HandleDeath();
    }

    /// <summary>Restore health, clamped to maxHealth.</summary>
    public void Heal(float amount)
    {
        if (isDead) return;

        currentHealth = Mathf.Min(maxHealth, currentHealth + amount);
        OnHealthChanged?.Invoke(currentHealth, maxHealth);
    }

    /// <summary>Toggle invincibility frames (used by DashAbility, cutscenes, etc.).</summary>
    public void SetInvincible(bool state) => isInvincible = state;

    // ── Private ──────────────────────────────────────────────────────────────
    private void HandleDeath()
    {
        isDead = true;
        OnDeath?.Invoke();
    }
}
