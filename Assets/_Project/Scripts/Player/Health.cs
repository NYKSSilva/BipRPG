using UnityEngine;
using UnityEngine.Events;

public class Health : MonoBehaviour
{
    [Header("Vida")]
    public int maxHealth = 100;
    public bool invulnerable;

    public int Current { get; private set; }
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
        if (invulnerable || Current <= 0 || amount <= 0)
            return;

        Current = Mathf.Max(0, Current - amount);
        OnChanged.Invoke(Current, maxHealth);
        if (Current == 0)
            OnDeath.Invoke();
    }

    public void Heal(int amount)
    {
        if (Current <= 0 || amount <= 0)
            return;

        Current = Mathf.Min(maxHealth, Current + amount);
        OnChanged.Invoke(Current, maxHealth);
    }
}
