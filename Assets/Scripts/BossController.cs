using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Yuga boss AI (§9) — a phased, telegraphed moveset rather than the grunt's
/// single punch. Chases to preferred range, picks an attack, telegraphs it
/// (§5's readability rule: every hit is announced before it lands), commits,
/// then recovers. Crossing the phase threshold speeds it up and unlocks the
/// shockwave.
///
/// Room clearing needs no special case: the boss carries a HealthComponent like
/// any enemy, so RoomController's kill-tracking already handles "boss dies =
/// room cleared".
///
/// SETUP: Assign BossStats, a telegraph Renderer, and the player layer mask.
/// </summary>
[RequireComponent(typeof(CharacterController))]
[RequireComponent(typeof(HealthComponent))]
public class BossController : MonoBehaviour
{
    private enum State { Idle, Chase, Telegraph, Attack, Recover, Dead }
    private enum Attack { Slam, Charge, Shockwave }

    [Header("Configuration")]
    [SerializeField] private BossStats stats;
    [SerializeField] private LayerMask playerLayerMask;

    [Header("Telegraph")]
    [Tooltip("Flashes per-attack colors during windup so each attack reads differently.")]
    [SerializeField] private Renderer telegraphRenderer;
    [SerializeField] private Color slamColor = new Color(1f, 0.35f, 0.1f);
    [SerializeField] private Color chargeColor = new Color(1f, 0.85f, 0.2f);
    [SerializeField] private Color shockwaveColor = new Color(0.7f, 0.3f, 1f);

    [Header("Rotation")]
    [SerializeField] private float rotationSpeed = 240f;

    [Header("Events")]
    public UnityEvent OnPhaseTwo;
    public UnityEvent OnDefeated;

    // ── Cached ───────────────────────────────────────────────────────────────
    private CharacterController characterController;
    private HealthComponent     healthComponent;
    private EnemyAnimator       animatorProxy;
    private Transform           player;
    private CameraController    cameraController;

    // ── State ────────────────────────────────────────────────────────────────
    private State   state = State.Idle;
    private bool    inPhaseTwo;
    private Color   originalColor;
    private Vector3 verticalVelocity;

    public bool InPhaseTwo => inPhaseTwo;

    // ────────────────────────────────────────────────────────────────────────
    private void Awake()
    {
        characterController = GetComponent<CharacterController>();
        healthComponent     = GetComponent<HealthComponent>();
        animatorProxy       = GetComponent<EnemyAnimator>();

        healthComponent.Initialize(stats.maxHealth);
        healthComponent.OnDeath.AddListener(HandleDeath);
        healthComponent.OnHealthChanged.AddListener(HandleHealthChanged);

        GameObject playerGO = GameObject.FindGameObjectWithTag("Player");
        if (playerGO != null) player = playerGO.transform;

        cameraController = Object.FindFirstObjectByType<CameraController>();

        if (telegraphRenderer != null) originalColor = telegraphRenderer.material.color;
    }

    private void OnDestroy()
    {
        if (healthComponent == null) return;
        healthComponent.OnDeath.RemoveListener(HandleDeath);
        healthComponent.OnHealthChanged.RemoveListener(HandleHealthChanged);
    }

    private void Start()
    {
        cameraController?.EnterBossZoom();
        DebugActionFeed.Log($"{stats.bossName} awakens");
        state = State.Chase;
    }

    private void Update()
    {
        if (state == State.Dead || player == null) return;

        ApplyGravity();

        if (state == State.Chase)
            TickChase();
        else
            characterController.Move(verticalVelocity * Time.deltaTime);
    }

    // ── Chase ────────────────────────────────────────────────────────────────

    private void TickChase()
    {
        float distance = DistanceToPlayer();

        if (distance <= stats.preferredRange)
        {
            StartCoroutine(AttackSequence());
            return;
        }

        Vector3 toPlayer = player.position - transform.position;
        toPlayer.y = 0f;
        Vector3 dir = toPlayer.normalized;

        FaceDirection(dir);

        float speed = stats.moveSpeed * (inPhaseTwo ? stats.phase2SpeedMultiplier : 1f);
        characterController.Move((dir * speed + verticalVelocity) * Time.deltaTime);
        animatorProxy?.SetSpeed(1f);
    }

    // ── Attacks ──────────────────────────────────────────────────────────────

    private IEnumerator AttackSequence()
    {
        state = State.Telegraph;
        animatorProxy?.SetSpeed(0f);

        Attack chosen = ChooseAttack();
        float telegraph = TelegraphTime(chosen);

        SetTelegraphColor(TelegraphColor(chosen));
        DebugActionFeed.Log($"{stats.bossName}: {chosen} incoming");

        FaceDirection(player.position - transform.position);
        yield return new WaitForSeconds(telegraph);
        SetTelegraphColor(originalColor);

        if (state == State.Dead) yield break;

        state = State.Attack;
        animatorProxy?.PlayAttack();

        switch (chosen)
        {
            case Attack.Slam:      yield return ExecuteSlam();      break;
            case Attack.Charge:    yield return ExecuteCharge();    break;
            case Attack.Shockwave: yield return ExecuteShockwave(); break;
        }

        if (state == State.Dead) yield break;

        state = State.Recover;
        float recovery = stats.recoveryTime / (inPhaseTwo ? stats.phase2AggressionMultiplier : 1f);
        yield return new WaitForSeconds(recovery);

        if (state == State.Dead) yield break;
        state = State.Chase;
    }

    private Attack ChooseAttack()
    {
        float distance = DistanceToPlayer();

        // Shockwave is the phase-2 punish for staying at range.
        if (inPhaseTwo && distance > stats.preferredRange * 1.2f && Random.value < 0.5f)
            return Attack.Shockwave;

        // Close enough to slam, otherwise close the gap with a charge.
        if (distance <= stats.slamRadius * 0.8f)
            return Attack.Slam;

        return Attack.Charge;
    }

    private IEnumerator ExecuteSlam()
    {
        DamagePlayerInRadius(stats.slamRadius, stats.slamDamage, "Slam");
        yield return new WaitForSeconds(0.3f);
    }

    private IEnumerator ExecuteShockwave()
    {
        DamagePlayerInRadius(stats.shockwaveRadius, stats.shockwaveDamage, "Shockwave");
        yield return new WaitForSeconds(0.4f);
    }

    private IEnumerator ExecuteCharge()
    {
        Vector3 dir = player.position - transform.position;
        dir.y = 0f;
        dir.Normalize();

        bool hitPlayer = false;
        float elapsed = 0f;

        while (elapsed < stats.chargeDuration)
        {
            characterController.Move((dir * stats.chargeSpeed + verticalVelocity) * Time.deltaTime);
            elapsed += Time.deltaTime;

            if (!hitPlayer && DistanceToPlayer() <= stats.chargeHitRadius)
            {
                hitPlayer = true;
                DamagePlayerInRadius(stats.chargeHitRadius, stats.chargeDamage, "Charge");
            }

            yield return null;
        }
    }

    /// <summary>Single damage pulse to the player if they're inside radius.</summary>
    private void DamagePlayerInRadius(float radius, float damage, string label)
    {
        Collider[] hits = Physics.OverlapSphere(transform.position, radius, playerLayerMask);
        var damaged = new HashSet<HealthComponent>();

        foreach (Collider hit in hits)
        {
            HealthComponent health = hit.GetComponentInParent<HealthComponent>();
            if (health == null || !damaged.Add(health)) continue;

            health.TakeDamage(damage);
            DebugActionFeed.Log($"{label} hit! {damage:0} dmg");
        }
    }

    // ── Phase / death ────────────────────────────────────────────────────────

    private void HandleHealthChanged(float current, float max)
    {
        if (inPhaseTwo || max <= 0f) return;
        if (current / max > stats.phase2Threshold) return;

        inPhaseTwo = true;
        DebugActionFeed.Log($"{stats.bossName} enters PHASE 2");
        OnPhaseTwo?.Invoke();
    }

    private void HandleDeath()
    {
        state = State.Dead;
        StopAllCoroutines();
        SetTelegraphColor(originalColor);
        cameraController?.ExitBossZoom();
        DebugActionFeed.Log($"{stats.bossName} DEFEATED");
        OnDefeated?.Invoke();
    }

    // ── Helpers ──────────────────────────────────────────────────────────────

    private void SetTelegraphColor(Color color)
    {
        if (telegraphRenderer != null) telegraphRenderer.material.color = color;
    }

    private Color TelegraphColor(Attack attack)
    {
        if (attack == Attack.Slam) return slamColor;
        if (attack == Attack.Charge) return chargeColor;
        return shockwaveColor;
    }

    private float TelegraphTime(Attack attack)
    {
        float baseTime = attack == Attack.Slam ? stats.slamTelegraph
                       : attack == Attack.Charge ? stats.chargeTelegraph
                       : stats.shockwaveTelegraph;

        // Phase 2 tightens the reaction window, but never below a readable floor.
        return inPhaseTwo ? Mathf.Max(0.25f, baseTime / stats.phase2AggressionMultiplier) : baseTime;
    }

    private void FaceDirection(Vector3 direction)
    {
        direction.y = 0f;
        if (direction.sqrMagnitude < 0.001f) return;

        Quaternion target = Quaternion.LookRotation(direction.normalized);
        transform.rotation = Quaternion.RotateTowards(transform.rotation, target, rotationSpeed * Time.deltaTime);
    }

    private void ApplyGravity()
    {
        if (characterController.isGrounded) verticalVelocity.y = -2f;
        else verticalVelocity.y -= 9.81f * Time.deltaTime;
    }

    private float DistanceToPlayer() => Vector3.Distance(transform.position, player.position);

#if UNITY_EDITOR
    private void OnDrawGizmosSelected()
    {
        if (stats == null) return;

        Gizmos.color = new Color(1f, 0.35f, 0.1f, 0.4f);
        Gizmos.DrawWireSphere(transform.position, stats.slamRadius);
        Gizmos.color = new Color(0.7f, 0.3f, 1f, 0.35f);
        Gizmos.DrawWireSphere(transform.position, stats.shockwaveRadius);
    }
#endif
}
