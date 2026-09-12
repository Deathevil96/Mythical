using UnityEngine;

/// <summary>
/// The only script that talks to the enemy's Animator component.
/// Mirrors PlayerAnimator's role for the player.
///
/// ANIMATOR SETUP:
///   Float   → "Speed"   (0 = idle, 1 = chasing)
///   Trigger → "Attack"
///   Trigger → "Hit"
///   Bool    → "IsDead"
/// </summary>
[RequireComponent(typeof(Animator))]
[RequireComponent(typeof(HealthComponent))]
public class EnemyAnimator : MonoBehaviour
{
    private static readonly int SpeedHash  = Animator.StringToHash("Speed");
    private static readonly int AttackHash = Animator.StringToHash("Attack");
    private static readonly int HitHash    = Animator.StringToHash("Hit");
    private static readonly int IsDeadHash = Animator.StringToHash("IsDead");

    [Header("Locomotion Smoothing")]
    [SerializeField] private float speedDampTime = 0.1f;

    private Animator animator;
    private HealthComponent healthComponent;

    private void Awake()
    {
        animator        = GetComponent<Animator>();
        healthComponent = GetComponent<HealthComponent>();

        healthComponent.OnDeath.AddListener(PlayDeath);
        healthComponent.OnDamageTaken.AddListener(PlayHit);
    }

    private void OnDestroy()
    {
        if (healthComponent == null) return;
        healthComponent.OnDeath.RemoveListener(PlayDeath);
        healthComponent.OnDamageTaken.RemoveListener(PlayHit);
    }

    /// <summary>Drive the locomotion blend. 0 = idle, 1 = full chase speed.</summary>
    public void SetSpeed(float normalizedSpeed)
    {
        animator.SetFloat(SpeedHash, normalizedSpeed, speedDampTime, Time.deltaTime);
    }

    public void PlayAttack() => animator.SetTrigger(AttackHash);

    public void PlayDeath() => animator.SetBool(IsDeadHash, true);

    public void PlayHit()
    {
        if (healthComponent != null && healthComponent.IsDead) return;
        animator.SetTrigger(HitHash);
    }
}
