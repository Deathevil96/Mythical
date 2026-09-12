using System.Collections;
using UnityEngine;

/// <summary>
/// Melee grunt AI: Idle -> Chase -> Telegraph -> Attack -> Cooldown, back to Chase.
/// Uses CharacterController for movement, matching the player's movement style.
///
/// SETUP: Assign an EnemyStats asset, a MeleeHitbox child (targeting the "Player" layer),
///        and a Renderer whose material flashes during the telegraph windup.
/// </summary>
[RequireComponent(typeof(CharacterController))]
[RequireComponent(typeof(HealthComponent))]
[RequireComponent(typeof(EnemyAnimator))]
public class EnemyController : MonoBehaviour
{
    private enum State { Idle, Chase, Telegraph, Attack, Cooldown, Dead }

    [Header("Configuration")]
    [Tooltip("Assign the EnemyStats ScriptableObject here.")]
    [SerializeField] private EnemyStats stats;

    [Tooltip("Drag the MeleeHitbox component (child object) here.")]
    [SerializeField] private MeleeHitbox meleeHitbox;

    [Header("Telegraph")]
    [Tooltip("Renderer whose material color flashes during the windup — reads as the yuga's telegraph accent later.")]
    [SerializeField] private Renderer telegraphRenderer;
    [SerializeField] private Color telegraphColor = Color.red;

    [Header("Rotation")]
    [SerializeField] private float rotationSpeed = 480f;

    [Header("Attack Timing")]
    [Tooltip("Length of the attack animation clip in seconds — the state holds here before returning to Cooldown. Hitbox on/off is driven by that clip's own Hit/StopHit Animation Events.")]
    [SerializeField] private float attackClipDuration = 0.5f;

    // ── Cached Components ────────────────────────────────────────────────────
    private CharacterController characterController;
    private HealthComponent     healthComponent;
    private EnemyAnimator       enemyAnimator;
    private Transform           player;

    // ── State ────────────────────────────────────────────────────────────────
    private State   state = State.Idle;
    private float   cooldownTimer;
    private Color   originalColor;
    private Vector3 verticalVelocity;

    // ────────────────────────────────────────────────────────────────────────
    private void Awake()
    {
        characterController = GetComponent<CharacterController>();
        healthComponent      = GetComponent<HealthComponent>();
        enemyAnimator        = GetComponent<EnemyAnimator>();

        healthComponent.Initialize(stats.maxHealth);
        healthComponent.OnDeath.AddListener(HandleDeath);

        GameObject playerGO = GameObject.FindGameObjectWithTag("Player");
        if (playerGO != null) player = playerGO.transform;

        if (telegraphRenderer != null) originalColor = telegraphRenderer.material.color;

        meleeHitbox?.DeactivateHitbox();
    }

    private void OnDestroy()
    {
        if (healthComponent != null) healthComponent.OnDeath.RemoveListener(HandleDeath);
    }

    private void Update()
    {
        if (state == State.Dead || player == null) return;

        ApplyGravity();

        switch (state)
        {
            case State.Idle:
                TickIdle();
                characterController.Move(verticalVelocity * Time.deltaTime);
                break;

            case State.Chase:
                TickChase();
                break;

            case State.Cooldown:
                TickCooldown();
                characterController.Move(verticalVelocity * Time.deltaTime);
                break;

            // Telegraph/Attack are driven entirely by AttackRoutine — the enemy is rooted.
        }
    }

    // ── State Ticks ──────────────────────────────────────────────────────────

    private void TickIdle()
    {
        enemyAnimator.SetSpeed(0f);
        if (DistanceToPlayer() <= stats.detectionRange)
            state = State.Chase;
    }

    private void TickChase()
    {
        float distance = DistanceToPlayer();

        if (distance <= stats.attackRange)
        {
            StartCoroutine(AttackRoutine());
            return;
        }

        Vector3 toPlayer = player.position - transform.position;
        toPlayer.y = 0f;
        Vector3 moveDir = toPlayer.normalized;

        FaceDirection(moveDir);

        Vector3 move = moveDir * stats.moveSpeed + verticalVelocity;
        characterController.Move(move * Time.deltaTime);
        enemyAnimator.SetSpeed(1f);
    }

    private void TickCooldown()
    {
        enemyAnimator.SetSpeed(0f);
        cooldownTimer -= Time.deltaTime;
        if (cooldownTimer <= 0f)
            state = DistanceToPlayer() <= stats.detectionRange ? State.Chase : State.Idle;
    }

    private IEnumerator AttackRoutine()
    {
        state = State.Telegraph;
        enemyAnimator.SetSpeed(0f);

        if (telegraphRenderer != null) telegraphRenderer.material.color = telegraphColor;
        yield return new WaitForSeconds(stats.telegraphDuration);
        if (telegraphRenderer != null) telegraphRenderer.material.color = originalColor;

        if (state == State.Dead) yield break;

        state = State.Attack;
        FaceDirection(player.position - transform.position);
        enemyAnimator.PlayAttack();

        // Hitbox timing is driven by the Hit/StopHit Animation Events baked into
        // the attack clip (see Hit()/StopHit() below) — wait out the full swing.
        yield return new WaitForSeconds(attackClipDuration);
        meleeHitbox?.DeactivateHitbox();

        if (state == State.Dead) yield break;

        cooldownTimer = stats.attackCooldown;
        state = State.Cooldown;
    }

    // ── Animation Event Receivers ────────────────────────────────────────────
    // The Freeflow Combat attack clips bake in "Hit"/"StopHit" events at the
    // exact swing frames — Unity calls these by name via SendMessage.

    /// <summary>Called by an Animation Event at the frame the punch connects.</summary>
    public void Hit() => meleeHitbox?.ActivateHitbox(stats.attackDamage);

    /// <summary>Called by an Animation Event right after the connect frame.</summary>
    public void StopHit() => meleeHitbox?.DeactivateHitbox();

    // ── Helpers ──────────────────────────────────────────────────────────────

    private void FaceDirection(Vector3 direction)
    {
        direction.y = 0f;
        if (direction.sqrMagnitude < 0.001f) return;

        Quaternion target = Quaternion.LookRotation(direction.normalized);
        transform.rotation = Quaternion.RotateTowards(transform.rotation, target, rotationSpeed * Time.deltaTime);
    }

    private void ApplyGravity()
    {
        if (characterController.isGrounded)
            verticalVelocity.y = -2f;
        else
            verticalVelocity.y -= 9.81f * Time.deltaTime;
    }

    private float DistanceToPlayer() => Vector3.Distance(transform.position, player.position);

    private void HandleDeath()
    {
        state = State.Dead;
        StopAllCoroutines();
        meleeHitbox?.DeactivateHitbox();
    }

#if UNITY_EDITOR
    private void OnDrawGizmosSelected()
    {
        if (stats == null) return;

        Gizmos.color = new Color(1f, 1f, 0f, 0.5f);
        Gizmos.DrawWireSphere(transform.position, stats.detectionRange);

        Gizmos.color = new Color(1f, 0f, 0f, 0.6f);
        Gizmos.DrawWireSphere(transform.position, stats.attackRange);
    }
#endif
}
