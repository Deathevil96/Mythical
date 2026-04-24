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

    // ── State ────────────────────────────────────────────────────────────────
    private bool isDashing;
    private bool isOnCooldown;

    // ── Public State ─────────────────────────────────────────────────────────
    public bool IsDashing => isDashing;
    public bool CanDash   => !isDashing && !isOnCooldown;

    // ────────────────────────────────────────────────────────────────────────
    private void Awake()
    {
        healthComponent  = GetComponent<HealthComponent>();
        playerController = GetComponent<PlayerController>();
        playerAnimator   = GetComponent<PlayerAnimator>();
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

        StartCoroutine(DashRoutine(direction.normalized));
    }

    // ── Private ──────────────────────────────────────────────────────────────

    private IEnumerator DashRoutine(Vector3 direction)
    {
        // ── 1. Enter Dash ────────────────────────────────────────────────────
        isDashing    = true;
        isOnCooldown = true;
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
        yield return new WaitForSeconds(stats.dashCooldown);
        isOnCooldown = false;
    }
}
