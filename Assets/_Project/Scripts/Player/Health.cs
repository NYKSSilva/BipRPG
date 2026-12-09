using UnityEngine;
using UnityEngine.Events;

public class Health : MonoBehaviour
{
    [Header("Vida")]
    public int maxHealth = 100;
    public bool invulnerable;

    [Header("Resistência")]
    [Range(0f, 0.95f)]
    public float damageResistance;
    public float damageMultiplier = 1f;

    public int Current { get; private set; }
    public bool CanReceiveDamage => !invulnerable && Current > 0;
    public UnityEvent<int, int> OnChanged = new UnityEvent<int, int>();
    public UnityEvent OnDeath = new UnityEvent();

    private void Awake()
    {
        maxHealth = Mathf.Max(1, maxHealth);
        Current = maxHealth;
        OnChanged.Invoke(Current, maxHealth);
    }

    public void TakeDamage(int amount)
    {
        TryTakeDamage(amount);
    }

    public bool TryTakeDamage(int amount)
    {
        if (!CanReceiveDamage || amount <= 0)
            return false;

        float adjusted = amount * Mathf.Max(0.01f, damageMultiplier);
        int effectiveDamage = Mathf.Max(1, Mathf.RoundToInt(adjusted * (1f - Mathf.Clamp(damageResistance, 0f, 0.95f))));
        int appliedDamage = Mathf.Min(Current, effectiveDamage);
        Current = Mathf.Max(0, Current - appliedDamage);
        MatchStatistics.Instance?.RegisterDamage(this, appliedDamage);
        OnChanged.Invoke(Current, maxHealth);
        if (Current == 0)
        {
            MatchStatistics.Instance?.RegisterDeath(this);
            OnDeath.Invoke();
        }
        return true;
    }

    public void Heal(int amount)
    {
        if (Current <= 0 || amount <= 0)
            return;

        Current = Mathf.Min(maxHealth, Current + amount);
        OnChanged.Invoke(Current, maxHealth);
    }

    private void OnValidate()
    {
        maxHealth = Mathf.Max(1, maxHealth);
        damageResistance = Mathf.Clamp(damageResistance, 0f, 0.95f);
        damageMultiplier = Mathf.Max(0.01f, damageMultiplier);
    }
}
