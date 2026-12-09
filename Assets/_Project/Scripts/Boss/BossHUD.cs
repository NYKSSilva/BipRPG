using UnityEngine;
using UnityEngine.UI;

public class BossHUD : MonoBehaviour
{
    [Header("Elementos da interface")]
    public CanvasGroup canvasGroup;
    public Slider healthSlider;
    public Text nameLabel;
    public Text healthLabel;
    public Text statusLabel;

    private Health currentHealth;

    private void Awake()
    {
        if (canvasGroup == null)
            canvasGroup = GetComponent<CanvasGroup>();
        AtualizarVisibilidade(false);
    }

    private void OnDisable()
    {
        if (currentHealth != null)
            currentHealth.OnChanged.RemoveListener(AoAlterarVida);
    }

    private void OnEnable()
    {
        if (currentHealth != null)
        {
            currentHealth.OnChanged.RemoveListener(AoAlterarVida);
            currentHealth.OnChanged.AddListener(AoAlterarVida);
        }
    }

    public void Show(Health health, string bossName)
    {
        gameObject.SetActive(true);
        if (currentHealth != health)
        {
            if (currentHealth != null)
                currentHealth.OnChanged.RemoveListener(AoAlterarVida);
            currentHealth = health;
            if (currentHealth != null)
                currentHealth.OnChanged.AddListener(AoAlterarVida);
        }

        if (nameLabel != null)
            nameLabel.text = bossName.ToUpperInvariant();
        if (statusLabel != null)
            statusLabel.text = string.Empty;
        if (currentHealth != null)
            AoAlterarVida(currentHealth.Current, currentHealth.maxHealth);
        AtualizarVisibilidade(true);
    }

    public void SetWarning(string message)
    {
        if (statusLabel != null)
            statusLabel.text = message;
    }

    public void ShowVictory()
    {
        if (currentHealth != null)
        {
            currentHealth.OnChanged.RemoveListener(AoAlterarVida);
            currentHealth = null;
        }
        if (healthSlider != null)
            healthSlider.value = 0f;
        if (healthLabel != null)
            healthLabel.text = "0";
        if (statusLabel != null)
            statusLabel.text = "VITÓRIA — CHEFE DERROTADO";
        AtualizarVisibilidade(true);
    }

    public void HideEncounter()
    {
        if (currentHealth != null)
        {
            currentHealth.OnChanged.RemoveListener(AoAlterarVida);
            currentHealth = null;
        }
        AtualizarVisibilidade(false);
    }

    private void AoAlterarVida(int current, int maximum)
    {
        if (healthSlider != null)
            healthSlider.value = maximum > 0 ? (float)current / maximum : 0f;
        if (healthLabel != null)
            healthLabel.text = $"{current} / {maximum}";
    }

    private void AtualizarVisibilidade(bool visible)
    {
        if (canvasGroup != null)
        {
            canvasGroup.alpha = visible ? 1f : 0f;
            canvasGroup.interactable = visible;
            canvasGroup.blocksRaycasts = visible;
        }
    }
}
