using System;
using UnityEngine;

public class Health : MonoBehaviour
{
    [SerializeField] private float maxHealth = 100f;
    [SerializeField] private bool logDebug = false;

    public float Current { get; private set; }
    public float Max => maxHealth;
    public bool IsDead { get; private set; }

    public event Action<float, float> OnHealthChanged; // aktualne, maksymalne
    public event Action<float> OnDamaged;              // FAKTYCZNIE zadane obrażenia
    public event Action OnDied;

    private void Awake()
    {
        Current = maxHealth;
    }

    // Zwraca, ile obrażeń faktycznie zadano (nie więcej niż pozostałe HP).
    public float TakeDamage(float amount)
    {
        if (IsDead || amount <= 0f) return 0f;

        float applied = Mathf.Min(amount, Current);
        Current -= applied;

        OnDamaged?.Invoke(applied);
        OnHealthChanged?.Invoke(Current, Max);

        if (logDebug) Debug.Log($"{name} otrzymał {applied} obrażeń ({Current}/{Max})");

        if (Current <= 0f) Die();
        return applied;
    }

    public void Heal(float amount)
    {
        if (IsDead || amount <= 0f) return;

        Current = Mathf.Min(Max, Current + amount);
        OnHealthChanged?.Invoke(Current, Max);
    }

    public void SetMaxHealth(float newMax, bool keepRatio = true)
    {
        newMax = Mathf.Max(1f, newMax);
        float ratio = maxHealth > 0f ? Current / maxHealth : 1f;

        maxHealth = newMax;
        Current = keepRatio ? ratio * maxHealth : Mathf.Min(Current, maxHealth);
        OnHealthChanged?.Invoke(Current, Max);
    }

    public void ResetHealth()
    {
        IsDead = false;
        Current = maxHealth;
        OnHealthChanged?.Invoke(Current, Max);
    }

    private void Die()
    {
        IsDead = true;
        if (logDebug) Debug.Log($"{name} zginął");
        OnDied?.Invoke();
    }

    [ContextMenu("Debug: zadaj 10 obrażeń")]
    private void DebugDamage()
    {
        if (Application.isPlaying) TakeDamage(10f);
    }

    [ContextMenu("Debug: ulecz 10")]
    private void DebugHeal()
    {
        if (Application.isPlaying) Heal(10f);
    }

    [ContextMenu("Debug: reset")]
    private void DebugReset()
    {
        if (Application.isPlaying) ResetHealth();
    }
}