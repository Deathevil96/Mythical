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

    // ── State ────────────────────────────────────────────────────────────────
    private float              currentDamage;

    /// <summary>Tracks which colliders have already been hit THIS swing to prevent double-hits.</summary>
    private readonly HashSet<Collider> hitRegistry = new HashSet<Collider>();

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

    /// <summary>Turn the hitbox off at the end of the swing window.</summary>
    public void DeactivateHitbox()
    {
        enabled = false;
        hitRegistry.Clear();
    }

    // ── Trigger Detection ────────────────────────────────────────────────────

    private void OnTriggerEnter(Collider other)
    {
        // Ignore if this layer isn't in our target mask
        if (!IsInLayerMask(other.gameObject.layer, targetLayers)) return;

        // Prevent hitting the same collider twice in one swing
        if (hitRegistry.Contains(other)) return;
        hitRegistry.Add(other);

        // Walk up the hierarchy to find a HealthComponent
        HealthComponent health = other.GetComponentInParent<HealthComponent>();
        if (health != null)
        {
            health.TakeDamage(currentDamage);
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
