using System;
using System.Collections.Generic;
using UnityEngine;

public class Stat
{
    private float baseValue;
    private readonly List<StatModifier> modifiers = new();
    private float cachedValue;
    private bool isDirty = true;

    public event Action<float> OnValueChanged;

    public Stat(float baseValue)
    {
        this.baseValue = baseValue;
    }

    public float Value
    {
        get
        {
            if (isDirty) Recalculate();
            return cachedValue;
        }
    }

    public void AddModifier(StatModifier modifier)
    {
        modifiers.Add(modifier);
        isDirty = true;
    }

    public void SetBaseValue(float value)
    {
        if (Mathf.Approximately(baseValue, value)) return;
        baseValue = value;
        isDirty = true;
    }

    public void RemoveAllFromSource(object source)
    {
        int removed = modifiers.RemoveAll(m => m.Source == source);
        if (removed > 0) isDirty = true;
    }

    // Dla efektów dynamicznych (np. bonus zależny od liczby wrogów w pobliżu):
    // dodaje modyfikator przy pierwszym wywołaniu, a przy kolejnych podmienia jego wartość.
    public void SetOrUpdateModifier(object source, float newValue, ModifierType type)
    {
        var existing = modifiers.Find(m => m.Source == source);
        if (existing != null)
        {
            if (Mathf.Approximately(existing.Value, newValue)) return;
            existing.Value = newValue;
        }
        else
        {
            modifiers.Add(new StatModifier(newValue, type, source));
        }
        isDirty = true;
    }

    private void Recalculate()
    {
        float flat = 0f;
        float percentAdd = 0f;
        float percentMult = 1f;

        foreach (var m in modifiers)
        {
            switch (m.Type)
            {
                case ModifierType.Flat: flat += m.Value; break;
                case ModifierType.PercentAdd: percentAdd += m.Value; break;
                case ModifierType.PercentMult: percentMult *= (1f + m.Value); break;
            }
        }

        cachedValue = (baseValue + flat) * (1f + percentAdd) * percentMult;
        isDirty = false;
        OnValueChanged?.Invoke(cachedValue);
    }

    public void ClearModifiers()
    {
        if (modifiers.Count == 0) return;
        modifiers.Clear();
        isDirty = true;
    }
}