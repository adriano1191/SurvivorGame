using UnityEngine;

public enum AttributeType
{
    None,
    Strength,
    Dexterity,
    Intelligence
}

[RequireComponent(typeof(Health))]
public class StatSheet : MonoBehaviour
{
    [Header("Wartości bazowe")]
    [SerializeField] private float baseMaxHealth = 100f;
    [SerializeField] private float baseMoveSpeed = 5f;
    [SerializeField] private float baseAttackSpeed = 1f;
    [SerializeField] private float baseDamagePercent = 0f;
    [SerializeField] private float basePickupRange = 1.5f;

    [Header("Atrybuty bazowe")]
    [SerializeField] private float baseStrength = 0f;
    [SerializeField] private float baseDexterity = 0f;
    [SerializeField] private float baseIntelligence = 0f;

    public Stat MaxHealth { get; private set; }
    public Stat MoveSpeed { get; private set; }
    public Stat AttackSpeed { get; private set; }
    public Stat DamagePercent { get; private set; }
    public Stat PickupRange { get; private set; }

    public Stat Strength { get; private set; }
    public Stat Dexterity { get; private set; }
    public Stat Intelligence { get; private set; }


    private Stat[] allStats;
    private Health health;

    private void Awake()
    {
        MaxHealth = new Stat(baseMaxHealth);
        MoveSpeed = new Stat(baseMoveSpeed);
        AttackSpeed = new Stat(baseAttackSpeed);
        DamagePercent = new Stat(baseDamagePercent);
        PickupRange = new Stat(basePickupRange);

        Strength = new Stat(baseStrength);
        Dexterity = new Stat(baseDexterity);
        Intelligence = new Stat(baseIntelligence);


        // Lista wszystkich statystyk, żeby dało się wykonać operację na każdej z nich naraz.
        // PAMIĘTAJ: każdą nową statystykę dopisz też tutaj.
        allStats = new[] { MaxHealth, MoveSpeed, AttackSpeed, DamagePercent, PickupRange, Strength, Dexterity, Intelligence };

        health = GetComponent<Health>();
        MaxHealth.OnValueChanged += HandleMaxHealthChanged;
    }

    private void Start()
    {
        health.SetMaxHealth(MaxHealth.Value, keepRatio: false);
    }

    private void OnDestroy()
    {
        MaxHealth.OnValueChanged -= HandleMaxHealthChanged;
    }

    public float GetAttribute(AttributeType type)
    {
        return type switch
        {
            AttributeType.Strength => Strength.Value,
            AttributeType.Dexterity => Dexterity.Value,
            AttributeType.Intelligence => Intelligence.Value,
            _ => 0f
        };
    }

    public Stat GetStat(StatType type) => type switch
    {
        StatType.MaxHealth => MaxHealth,
        StatType.MoveSpeed => MoveSpeed,
        StatType.AttackSpeed => AttackSpeed,
        StatType.DamagePercent => DamagePercent,
        StatType.PickupRange => PickupRange,
        StatType.Strength => Strength,
        StatType.Dexterity => Dexterity,
        StatType.Intelligence => Intelligence,
        _ => null
    };

    // Wymusza przeliczenie wszystkich statystyk, żeby zainteresowane systemy (np. Health) od razu dostały nowe wartości.
    public void RefreshAll()
    {
        foreach (var stat in allStats) _ = stat.Value;
    }

    public void SetBaseMaxHealth(float value) => MaxHealth.SetBaseValue(value);
    public void SetBaseMoveSpeed(float value) => MoveSpeed.SetBaseValue(value);

    public void ClearAllModifiers()
    {
        foreach (var stat in allStats) stat.ClearModifiers();
    }

    private void HandleMaxHealthChanged(float newMax)
    {
        health.SetMaxHealth(newMax);
    }

    [ContextMenu("Debug: +50% prędkości na 3s")]
    private void DebugSpeedBuff()
    {
        if (!Application.isPlaying) return;
        MoveSpeed.AddModifier(new StatModifier(0.5f, ModifierType.PercentAdd, this));
        Invoke(nameof(RemoveDebugSpeedBuff), 3f);
    }

    private void RemoveDebugSpeedBuff()
    {
        MoveSpeed.RemoveAllFromSource(this);
    }
}