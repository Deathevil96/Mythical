using System.Collections;
using UnityEngine;

/// <summary>
/// Handles the dash burst + invincibility frames.
/// I-Frames (invincibility frames) last slightly longer than the physical dash,
/// matching the Hades feel where you can dodge through projectiles.
///
/// SETUP: Attach alongside PlayerController on the player GameObject.
///        Assign the same PlayerStats asset.
/// </summary>
public class DashAbility : MonoBehaviour
{
    [Header("Configuration")]
    [Tooltip("Assign the same PlayerStats used by PlayerController.")]
    [SerializeField] private PlayerStats stats;

    // ── Cached Components ────────────────────────────────────────────────────
    private HealthComponent  healthComponent;
    private PlayerController playerController;
    private PlayerAnimator   playerAnimator;
    private BoonManager      boons;           // Optional

    // ── State ────────────────────────────────────────────────────────────────
    private bool  isDashing;
    private bool  isOnCooldown;
    private float cooldownEndTime;

    // ── Public State ─────────────────────────────────────────────────────────
    public bool  IsDashing => isDashing;
    public bool  CanDash   => !isDashing && !isOnCooldown;

    /// <summary>Seconds left before the dash is ready again. 0 when ready — drives the HUD's cooldown bar.</summary>
    public float CooldownRemaining => Mathf.Max(0f, cooldownEndTime - Time.time);
    public float CooldownDuration  => boons != null ? boons.Apply(BoonStat.DashCooldown, stats.dashCooldown) : stats.dashCooldown;

    // ────────────────────────────────────────────────────────────────────────
    private void Awake()
    {
        healthComponent  = GetComponent<HealthComponent>();
        playerController = GetComponent<PlayerController>();
        playerAnimator   = GetComponent<PlayerAnimator>();
        boons            = GetComponent<BoonManager>();
    }

    // ── Public API ───────────────────────────────────────────────────────────

    /// <summary>
    /// Called by PlayerController. Ignores the call if on cooldown.
    /// Dashes in the given world-space direction.
    /// </summary>
    public void TryDash(Vector3 direction)
    {
        if (!CanDash) return;
        if (direction.sqrMagnitude < 0.01f) return;

        DebugActionFeed.Log("Dash!");
        StartCoroutine(DashRoutine(direction.normalized));
    }

    // ── Private ──────────────────────────────────────────────────────────────

    private IEnumerator DashRoutine(Vector3 direction)
    {
        // ── 1. Enter Dash ────────────────────────────────────────────────────
        isDashing    = true;
        isOnCooldown = true;
        cooldownEndTime = Time.time + CooldownDuration;
        healthComponent.SetInvincible(true);
        playerAnimator?.TriggerDash();

        // ── 2. Move Burst ────────────────────────────────────────────────────
        float elapsed = 0f;
        while (elapsed < stats.dashDuration)
        {
            playerController.MoveRaw(direction * stats.dashSpeed);
            elapsed += Time.deltaTime;
            yield return null;
        }

        isDashing = false; // Physical dash done

        // ── 3. Extended I-Frames (linger slightly past movement) ─────────────
        float remainingIFrames = stats.dashInvincibilityDuration - stats.dashDuration;
        if (remainingIFrames > 0f)
            yield return new WaitForSeconds(remainingIFrames);

        healthComponent.SetInvincible(false);

        // ── 4. Cooldown ──────────────────────────────────────────────────────
        // Counts from dash start, not from here — otherwise the lockout is
        // cooldown + i-frame time, and the HUD bar reads "ready" early.
        while (Time.time < cooldownEndTime)
            yield return null;

        isOnCooldown = false;
    }
}
