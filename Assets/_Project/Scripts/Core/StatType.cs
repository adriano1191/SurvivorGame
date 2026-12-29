using System;

public enum StatType
{
    MaxHealth,
    MoveSpeed,
    AttackSpeed,
    DamagePercent,
    PickupRange,
    Strength,
    Dexterity,
    Intelligence
}

[Serializable]
public class StatBonus
{
    public StatType stat;
    public ModifierType type = ModifierType.Flat;
    public float value;
}

public static class StatText
{
    public static string DisplayName(StatType stat) => stat switch
    {
        StatType.MaxHealth => "Maks. HP",
        StatType.MoveSpeed => "Prędkość ruchu",
        StatType.AttackSpeed => "Szybkość ataku",
        StatType.DamagePercent => "Obrażenia",
        StatType.PickupRange => "Zasięg zbierania",
        StatType.Strength => "Siła",
        StatType.Dexterity => "Zręczność",
        StatType.Intelligence => "Inteligencja",
        _ => stat.ToString()
    };

    public static string Describe(StatBonus bonus)
    {
        // DamagePercent sam jest procentem, więc nawet bonus Flat pokazujemy jako %.
        bool asPercent = bonus.type != ModifierType.Flat || bonus.stat == StatType.DamagePercent;
        float shown = asPercent ? bonus.value * 100f : bonus.value;

        string sign = shown >= 0f ? "+" : "";
        string number = $"{sign}{shown:0.#}{(asPercent ? "%" : "")}";
        string color = bonus.value >= 0f ? "#7CE07C" : "#F25A4D";

        return $"<color={color}>{number}</color> {DisplayName(bonus.stat)}";
    }
}