using UnityEngine;

/// <summary>
/// A boon altar (§3's "pick one reward"). Stand inside it and press Interact to
/// take the offered boon. One use per room visit — this is the real replacement
/// for BoonDebugGranter's number keys.
///
/// SETUP: Trigger collider, an offer pool, and optionally a renderer to dim once used.
/// </summary>
[RequireComponent(typeof(Collider))]
public class BoonAltar : MonoBehaviour
{
    [Header("Offer")]
    [Tooltip("One of these is offered at random when the altar is used.")]
    [SerializeField] private BoonData[] offerPool;

    [Header("Feedback (optional)")]
    [SerializeField] private Renderer altarRenderer;
    [SerializeField] private Color usedColor = new Color(0.25f, 0.25f, 0.25f, 1f);

    private bool used;
    private PlayerInputHandler playerInput;
    private BoonManager playerBoons;

    private void Reset()
    {
        GetComponent<Collider>().isTrigger = true;
    }

    private void OnEnable()
    {
        used = false;
        if (altarRenderer != null) altarRenderer.material.color = Color.white;
    }

    private void Update()
    {
        if (used || playerInput == null || playerBoons == null) return;
        if (!playerInput.InteractPressed) return;

        Grant();
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;

        playerInput = other.GetComponentInParent<PlayerInputHandler>();
        playerBoons = other.GetComponentInParent<BoonManager>();

        if (!used)
            DebugActionFeed.Log("Altar — press E to take a boon");
    }

    private void OnTriggerExit(Collider other)
    {
        if (!other.CompareTag("Player")) return;

        playerInput = null;
        playerBoons = null;
    }

    private void Grant()
    {
        if (offerPool == null || offerPool.Length == 0) return;

        BoonData offer = offerPool[Random.Range(0, offerPool.Length)];
        playerBoons.Grant(offer);

        used = true;
        if (altarRenderer != null) altarRenderer.material.color = usedColor;
    }
}
