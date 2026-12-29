public enum ModifierType
{
    Flat,        // stała wartość, np. +5
    PercentAdd,  // procent sumowany z innymi PercentAdd, np. +10%
    PercentMult  // mnożnik liczony osobno, rzadkie przypadki
}

public class StatModifier
{
    public float Value;
    public ModifierType Type;
    public object Source; // co dodało ten modyfikator (przedmiot, klasa, budynek...)

    public StatModifier(float value, ModifierType type, object source)
    {
        Value = value;
        Type = type;
        Source = source;
    }
}