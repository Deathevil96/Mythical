using UnityEngine;

/// <summary>
/// Doorway trigger at the far end of a room. Walking into it once the room is
/// cleared advances the run. Sealed rooms are blocked by the barrier rather than
/// by this script, but it re-checks anyway so a gap in the barrier can't skip a fight.
///
/// SETUP: A trigger collider on the doorway, with the room's RunManager assigned.
/// </summary>
[RequireComponent(typeof(Collider))]
public class RoomExit : MonoBehaviour
{
    [SerializeField] private RunManager runManager;
    [SerializeField] private RoomController room;

    private bool used;

    private void Reset()
    {
        GetComponent<Collider>().isTrigger = true;
    }

    private void OnEnable()
    {
        used = false;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (used) return;
        if (!other.CompareTag("Player")) return;
        if (room != null && !room.IsCleared) return;
        if (runManager == null) return;

        used = true;
        runManager.AdvanceRoom();
    }
}
