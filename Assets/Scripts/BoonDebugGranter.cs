using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// DEBUG ONLY — grants boons with the number keys so §7's stacking is testable
/// before boon altars exist (they arrive with §8's rooms). Delete this component
/// once altars can grant boons for real.
///
/// Note: §4 eventually reserves 1-6 for direct Astra select. Nothing is bound
/// there yet, so these keys are on loan until that system lands.
/// </summary>
[RequireComponent(typeof(BoonManager))]
public class BoonDebugGranter : MonoBehaviour
{
    [Tooltip("Boons granted by keys 1..5, in order. Key 0 clears the run.")]
    [SerializeField] private BoonData[] grantable;

    private BoonManager boons;

    private void Awake()
    {
        boons = GetComponent<BoonManager>();
    }

    private void Update()
    {
        Keyboard kb = Keyboard.current;
        if (kb == null || boons == null) return;

        if (kb.digit1Key.wasPressedThisFrame) TryGrant(0);
        if (kb.digit2Key.wasPressedThisFrame) TryGrant(1);
        if (kb.digit3Key.wasPressedThisFrame) TryGrant(2);
        if (kb.digit4Key.wasPressedThisFrame) TryGrant(3);
        if (kb.digit5Key.wasPressedThisFrame) TryGrant(4);

        if (kb.digit0Key.wasPressedThisFrame)
        {
            boons.ClearRun();
            DebugActionFeed.Log("Boons cleared");
        }
    }

    private void TryGrant(int index)
    {
        if (grantable == null || index < 0 || index >= grantable.Length) return;
        boons.Grant(grantable[index]);
    }
}
