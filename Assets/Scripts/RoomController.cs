using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// One room of a run (§3's micro loop): enter → gate seals → clear enemies →
/// take the reward → advance. Owns its own spawning and clear-detection; the
/// RunManager only tells it to activate and listens for OnCleared.
///
/// SETUP: Put spawn points as children, assign the enemy prefab, and point
/// exitBarrier at whatever visually blocks the doorway while sealed.
/// </summary>
public class RoomController : MonoBehaviour
{
    [Header("Layout")]
    [Tooltip("Where the player appears when this room begins.")]
    [SerializeField] private Transform playerSpawn;

    [Tooltip("Enemies spawn at these points when the room activates.")]
    [SerializeField] private Transform[] enemySpawns;

    [Header("Content")]
    [SerializeField] private GameObject enemyPrefab;

    [Tooltip("Blocks the doorway until the room is cleared. Hidden on clear.")]
    [SerializeField] private GameObject exitBarrier;

    [Header("Events")]
    public UnityEvent OnCleared;

    /// <summary>Everything this room spawned, alive or dead — dead enemies linger as corpses, so cleanup tracks them separately from liveEnemies.</summary>
    private readonly List<GameObject> spawnedEnemies = new List<GameObject>();

    private readonly List<HealthComponent> liveEnemies = new List<HealthComponent>();
    private bool isActive;
    private bool isCleared;

    public Transform PlayerSpawn => playerSpawn;
    public bool IsCleared => isCleared;

    // ── Public API (called by RunManager) ────────────────────────────────────

    /// <summary>Spawn this room's enemies and seal the exit.</summary>
    public void BeginRoom()
    {
        isActive  = true;
        isCleared = false;

        ClearLeftoverEnemies();
        SpawnEnemies();
        SetBarrier(true);

        // A room with no enemies (reward/vendor rooms) is cleared on arrival.
        if (liveEnemies.Count == 0) MarkCleared();
    }

    /// <summary>Despawn anything this room owns — called when leaving.</summary>
    public void EndRoom()
    {
        isActive = false;
        ClearLeftoverEnemies();
    }

    // ── Internal ─────────────────────────────────────────────────────────────

    private void SpawnEnemies()
    {
        if (enemyPrefab == null || enemySpawns == null) return;

        foreach (Transform point in enemySpawns)
        {
            if (point == null) continue;

            // Parent to the room so the hierarchy stays tidy and deactivating
            // the room takes its enemies (and corpses) with it.
            GameObject enemy = Instantiate(enemyPrefab, point.position, point.rotation, transform);
            spawnedEnemies.Add(enemy);

            HealthComponent health = enemy.GetComponent<HealthComponent>();
            if (health == null) continue;

            liveEnemies.Add(health);
            // Capture the entry so the listener knows which enemy died.
            HealthComponent captured = health;
            health.OnDeath.AddListener(() => HandleEnemyDeath(captured));
        }
    }

    private void HandleEnemyDeath(HealthComponent enemy)
    {
        liveEnemies.Remove(enemy);
        DebugActionFeed.Log($"Enemy down — {liveEnemies.Count} left");

        if (isActive && !isCleared && liveEnemies.Count == 0)
            MarkCleared();
    }

    private void MarkCleared()
    {
        isCleared = true;
        SetBarrier(false);
        DebugActionFeed.Log($"{name} cleared — exit open");
        OnCleared?.Invoke();
    }

    private void ClearLeftoverEnemies()
    {
        // Destroy from spawnedEnemies, not liveEnemies — the dead were already
        // removed from the live list, and skipping them leaves corpses behind.
        foreach (GameObject enemy in spawnedEnemies)
            if (enemy != null) Destroy(enemy);

        spawnedEnemies.Clear();
        liveEnemies.Clear();
    }

    private void SetBarrier(bool sealed_)
    {
        if (exitBarrier != null) exitBarrier.SetActive(sealed_);
    }
}
