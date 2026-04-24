using UnityEngine;

/// <summary>
/// Reads Unity's legacy Input system and exposes clean, typed properties.
///
/// DESIGNER NOTE: To swap to Unity's new Input System, only change THIS file.
/// No other script touches Input directly.
/// </summary>
public class PlayerInputHandler : MonoBehaviour
{
    // ── Public Read-only Input State ─────────────────────────────────────────

    /// <summary>Normalised WASD / left-stick direction. Zero when idle.</summary>
    public Vector2 MoveInput { get; private set; }

    /// <summary>True on the frame the primary attack button is pressed.</summary>
    public bool AttackPressed { get; private set; }

    /// <summary>True on the frame the dash button is pressed.</summary>
    public bool DashPressed { get; private set; }

    // ────────────────────────────────────────────────────────────────────────
    private void Update()
    {
        ReadMovement();
        ReadActions();
    }

    // ── Private Readers ──────────────────────────────────────────────────────
    private void ReadMovement()
    {
        float h = Input.GetAxisRaw("Horizontal"); // A/D or Left/Right
        float v = Input.GetAxisRaw("Vertical");   // W/S or Up/Down

        // Normalize so diagonal movement isn't faster
        MoveInput = new Vector2(h, v).normalized;
    }

    private void ReadActions()
    {
        AttackPressed = Input.GetMouseButtonDown(0); // Left Mouse Button
        DashPressed   = Input.GetKeyDown(KeyCode.Space);
    }
}
