using UnityEngine;

/// <summary>
/// Drives a run through its sequence of rooms (§3's macro loop, first pass).
/// Rooms are authored in-scene and advanced in order; the room-graph generator
/// from §8 will later replace this fixed list with a generated sequence, but the
/// interface RoomController exposes shouldn't need to change when it does.
///
/// SETUP: Assign the rooms in play order and the player transform.
/// </summary>
public class RunManager : MonoBehaviour
{
    [Header("Run")]
    [Tooltip("Rooms in the order they're played.")]
    [SerializeField] private RoomController[] rooms;

    [SerializeField] private Transform player;

    private int currentIndex = -1;

    public RoomController CurrentRoom =>
        currentIndex >= 0 && currentIndex < rooms.Length ? rooms[currentIndex] : null;

    private void Start()
    {
        // Rooms are authored side by side in the scene and all start enabled —
        // hide every one before opening the first, or the player sees (and the
        // camera can wander into) rooms they haven't reached yet.
        foreach (RoomController room in rooms)
            if (room != null) room.gameObject.SetActive(false);

        EnterRoom(0);
    }

    // ── Public API (called by RoomExit) ──────────────────────────────────────

    /// <summary>Advance to the next room. Ends the run when the last one is done.</summary>
    public void AdvanceRoom()
    {
        if (CurrentRoom != null && !CurrentRoom.IsCleared) return;

        int next = currentIndex + 1;
        if (next >= rooms.Length)
        {
            CompleteRun();
            return;
        }

        EnterRoom(next);
    }

    // ── Internal ─────────────────────────────────────────────────────────────

    private void EnterRoom(int index)
    {
        if (rooms == null || index < 0 || index >= rooms.Length) return;

        if (CurrentRoom != null)
        {
            CurrentRoom.EndRoom();
            CurrentRoom.gameObject.SetActive(false);
        }

        currentIndex = index;
        RoomController room = rooms[index];
        room.gameObject.SetActive(true);

        MovePlayerTo(room.PlayerSpawn);
        room.BeginRoom();

        DebugActionFeed.Log($"Room {index + 1}/{rooms.Length} — {room.name}");
    }

    private void MovePlayerTo(Transform spawn)
    {
        if (player == null || spawn == null) return;

        // CharacterController fights direct transform writes — disable across the move.
        CharacterController cc = player.GetComponent<CharacterController>();
        if (cc != null) cc.enabled = false;

        player.position = spawn.position;
        player.rotation = spawn.rotation;

        if (cc != null) cc.enabled = true;
        Physics.SyncTransforms();
    }

    private void CompleteRun()
    {
        if (CurrentRoom != null) CurrentRoom.EndRoom();
        DebugActionFeed.Log("RUN COMPLETE — all rooms cleared");
    }
}
