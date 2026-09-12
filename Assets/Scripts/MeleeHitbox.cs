using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Attach to a child GameObject under the player's weapon.
/// The GameObject needs a Collider set to IsTrigger = true.
///
/// PlayerCombat calls ActivateHitbox() / DeactivateHitbox() at precise
/// moments in the swing animation.
///
/// SETUP:
///   1. Create a child GameObject under Weapon (e.g. "MeleeHitbox")
///   2. Add a BoxCollider or SphereCollider → set Is Trigger = true
///   3. Attach this script
///   4. Set Target Layers to include the "Enemy" layer
///   5. Drag this into PlayerCombat's Melee Hitbox field
/// </summary>
public class MeleeHitbox : MonoBehaviour
{
    [Header("Targeting")]
    [Tooltip("Only colliders on these layers will be damaged.")]
    [SerializeField] private LayerMask targetLayers;

    [Tooltip("Minimum real time between hits on the SAME target, regardless of activation cycles. A hard backstop against any re-trigger source (repeat Activate calls, animation-event storms, CharacterController re-checking overlap every Update) ever double-counting one swing.")]
    [SerializeField] private float perTargetHitCooldown = 0.35f;

    // ── State ────────────────────────────────────────────────────────────────
    private float currentDamage;

    /// <summary>Colliders hit this swing (cleared on activation) — the primary one-hit-per-swing gate.</summary>
    private readonly HashSet<Collider> hitRegistry = new HashSet<Collider>();

    /// <summary>Last real time each collider was actually damaged — the hard backstop gate, survives across activation cycles.</summary>
    private readonly Dictionary<Collider, float> lastHitTime = new Dictionary<Collider, float>();

    // ────────────────────────────────────────────────────────────────────────
    private void Awake()
    {
        // Start deactivated — PlayerCombat controls activation
        enabled = false;
    }

    // ── Public API (called by PlayerCombat) ──────────────────────────────────

    /// <summary>Turn the hitbox on for a swing. Clears hit registry.</summary>
    public void ActivateHitbox(float damage)
    {
        currentDamage = damage;
        hitRegistry.Clear();
        enabled = true;
    }

    /// <summary>
    /// Turn the hitbox off at the end of the swing window.
    /// Deliberately does NOT clear hitRegistry — ActivateHitbox already clears it
    /// fresh at the start of every swing. Clearing here too created a race: a
    /// trigger callback already queued for this physics step could still arrive
    /// just after disable, find an empty registry, and register a second,
    /// duplicate hit for the same swing.
    /// </summary>
    public void DeactivateHitbox()
    {
        enabled = false;
    }

    // ── Trigger Detection ────────────────────────────────────────────────────

    private void OnTriggerEnter(Collider other) => TryDamage(other);
    private void OnTriggerStay(Collider other)  => TryDamage(other);

    private void TryDamage(Collider other)
    {
        // Ignore if this layer isn't in our target mask
        if (!IsInLayerMask(other.gameObject.layer, targetLayers)) return;

        // Primary gate: already hit this collider during the current activation.
        if (hitRegistry.Contains(other)) return;

        // Hard backstop: regardless of what re-triggered this call, never damage
        // the same target twice within perTargetHitCooldown of real time.
        if (lastHitTime.TryGetValue(other, out float last) && Time.time - last < perTargetHitCooldown) return;

        hitRegistry.Add(other);
        lastHitTime[other] = Time.time;

        // Walk up the hierarchy to find a HealthComponent
        HealthComponent health = other.GetComponentInParent<HealthComponent>();
        if (health != null)
        {
            health.TakeDamage(currentDamage);
            DebugActionFeed.Log($"Hit! {currentDamage:0} dmg -> {health.name}");
        }
    }

    // ── Helpers ──────────────────────────────────────────────────────────────

    private static bool IsInLayerMask(int layer, LayerMask mask)
    {
        return (mask.value & (1 << layer)) != 0;
    }

    // ── Editor Visualization ─────────────────────────────────────────────────

#if UNITY_EDITOR
    private void OnDrawGizmos()
    {
        // Show hitbox shape at all times in Scene view (faint when inactive)
        Gizmos.color = enabled
            ? new Color(1f, 0.1f, 0.1f, 0.6f)  // Red when active
            : new Color(1f, 0.5f, 0f,  0.2f);   // Orange when inactive

        DrawHitboxGizmo();
    }

    private void DrawHitboxGizmo()
    {
        if (TryGetComponent<BoxCollider>(out var box))
        {
            Matrix4x4 old = Gizmos.matrix;
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.DrawCube(box.center, box.size);
            Gizmos.matrix = old;
        }
        else if (TryGetComponent<SphereCollider>(out var sphere))
        {
            Gizmos.DrawSphere(transform.TransformPoint(sphere.center), sphere.radius);
        }
    }
#endif
}
