using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Toggles the on-screen debug overlay (action feed + controls legend) with F1.
/// Deliberately reads the keyboard directly rather than through PlayerControls —
/// this is a dev/debug convenience, not a real game control, and shouldn't
/// live in the same action map as gameplay bindings.
/// </summary>
public class DebugOverlayToggle : MonoBehaviour
{
    [SerializeField] private GameObject[] panels;
    [SerializeField] private bool startVisible = true;

    private bool visible;

    private void Awake()
    {
        visible = startVisible;
        Apply();
    }

    private void Update()
    {
        if (Keyboard.current != null && Keyboard.current.f1Key.wasPressedThisFrame)
        {
            visible = !visible;
            Apply();
        }
    }

    private void Apply()
    {
        foreach (var p in panels)
            if (p != null) p.SetActive(visible);
    }
}
