using UnityEngine;
using UnityEngine.UI;

public class HealthBar : MonoBehaviour
{
    [Header("Referências")]
    public Slider slider;
    public Health health;
    public Text valueText;

    private void OnEnable()
    {
        if (health != null)
            health.OnChanged.AddListener(Atualizar);
        if (health != null)
            Atualizar(health.Current, health.maxHealth);
    }

    private void OnDisable()
    {
        if (health != null)
            health.OnChanged.RemoveListener(Atualizar);
    }

    public void Atualizar(int atual, int maximo)
    {
        if (slider != null)
        {
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = maximo > 0 ? (float)atual / maximo : 0f;
        }
        if (valueText != null)
            valueText.text = $"{atual} / {maximo}";
    }
}
