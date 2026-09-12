using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Screen-space HUD reflecting the player's live state. Pure display — reads
/// events from HealthComponent/PlayerCombat, never touches gameplay logic.
///
/// SETUP: Assign every field to the matching UI element under the HUD Canvas.
/// </summary>
public class PlayerHUD : MonoBehaviour
{
    [Header("Source")]
    [SerializeField] private HealthComponent playerHealth;
    [SerializeField] private PlayerCombat playerCombat;
    [SerializeField] private DashAbility dashAbility;
    [SerializeField] private DivineCastAbility divineCastAbility;

    [Header("Health")]
    [SerializeField] private Image healthFill;
    [SerializeField] private Text healthText;

    [Header("Astra")]
    [SerializeField] private Text astraNameText;

    [Header("Dash cooldown (ticks live — no discrete event fits a continuous fill)")]
    [SerializeField] private Image dashFill;

    [Header("Divine Cast cooldown")]
    [SerializeField] private Image castFill;

    [Header("Avesha (visual stub — §5's meter isn't implemented yet)")]
    [SerializeField] private Image aveshaFill;

    private float lastLoggedHealth;

    private void Awake()
    {
        if (playerHealth != null)
        {
            playerHealth.OnHealthChanged.AddListener(HandleHealthChanged);
            lastLoggedHealth = playerHealth.CurrentHealth;
            HandleHealthChanged(playerHealth.CurrentHealth, playerHealth.MaxHealth);
        }

        if (playerCombat != null)
        {
            playerCombat.OnAstraChanged.AddListener(HandleAstraChanged);
            if (playerCombat.EquippedAstra != null)
                HandleAstraChanged(playerCombat.EquippedAstra);
        }

        if (aveshaFill != null) aveshaFill.fillAmount = 0f;
    }

    private void OnDestroy()
    {
        if (playerHealth != null) playerHealth.OnHealthChanged.RemoveListener(HandleHealthChanged);
        if (playerCombat != null) playerCombat.OnAstraChanged.RemoveListener(HandleAstraChanged);
    }

    private void Update()
    {
        if (dashFill != null && dashAbility != null)
        {
            float duration = dashAbility.CooldownDuration;
            dashFill.fillAmount = duration > 0f ? 1f - (dashAbility.CooldownRemaining / duration) : 1f;
        }

        if (castFill != null && divineCastAbility != null)
        {
            float duration = divineCastAbility.CooldownDuration;
            castFill.fillAmount = duration > 0f ? 1f - (divineCastAbility.CooldownRemaining / duration) : 1f;
        }
    }

    private void HandleHealthChanged(float current, float max)
    {
        if (healthFill != null) healthFill.fillAmount = max > 0f ? current / max : 0f;
        if (healthText != null) healthText.text = $"{Mathf.CeilToInt(current)} / {Mathf.CeilToInt(max)}";

        if (!Mathf.Approximately(current, lastLoggedHealth))
        {
            float delta = current - lastLoggedHealth;
            DebugActionFeed.Log(delta < 0 ? $"Player took {-delta:0} dmg -> {current:0} HP" : $"Player healed {delta:0} -> {current:0} HP");
            lastLoggedHealth = current;
        }
    }

    private void HandleAstraChanged(AstraData astra)
    {
        if (astraNameText != null) astraNameText.text = astra != null ? astra.astraName : "—";
    }
}
