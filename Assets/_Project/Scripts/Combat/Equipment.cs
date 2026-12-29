using System;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(StatSheet))]
public class Equipment : MonoBehaviour
{
    public const int HandSlots = 2;

    [SerializeField] private LayerMask enemyLayer;
    [SerializeField] private List<WeaponData> startingWeapons = new();

    [Header("Pozycje broni względem bohatera")]
    [SerializeField] private Vector2 leftHandOffset = new(-0.45f, -0.1f);
    [SerializeField] private Vector2 rightHandOffset = new(0.45f, -0.1f);
    [SerializeField] private Vector2 twoHandedOffset = new(0.35f, -0.1f);

    private readonly List<WeaponBehaviour> weapons = new();
    private StatSheet stats;

    public IReadOnlyList<WeaponBehaviour> Weapons => weapons;
    public event Action OnEquipmentChanged;

    public int UsedHands
    {
        get
        {
            int used = 0;
            foreach (var weapon in weapons) used += weapon.WeaponData.handsRequired;
            return used;
        }
    }

    public int FreeHands => HandSlots - UsedHands;

    private void Awake()
    {
        stats = GetComponent<StatSheet>();
    }

    private void Start()
    {
        foreach (var weaponData in startingWeapons) TryEquip(weaponData);
    }

    public bool CanEquip(WeaponData data)
    {
        return data != null && data.weaponPrefab != null && data.handsRequired <= FreeHands;
    }

    public bool TryEquip(WeaponData data)
    {
        if (!CanEquip(data)) return false;

        WeaponBehaviour weapon = Instantiate(data.weaponPrefab, transform);
        weapon.Initialize(data, stats, transform, enemyLayer);
        weapons.Add(weapon);

        // Bonusy broni (jeśli ma) działają jak bonusy przedmiotu; źródłem jest ten konkretny egzemplarz.
        foreach (var bonus in data.bonuses)
        {
            Stat stat = stats.GetStat(bonus.stat);
            if (stat != null) stat.AddModifier(new StatModifier(bonus.value, bonus.type, weapon));
        }

        stats.RefreshAll();
        UpdatePositions();
        OnEquipmentChanged?.Invoke();
        return true;
    }

    public bool Unequip(WeaponBehaviour weapon)
    {
        if (!weapons.Remove(weapon)) return false;

        foreach (var bonus in weapon.WeaponData.bonuses)
        {
            Stat stat = stats.GetStat(bonus.stat);
            if (stat != null) stat.RemoveAllFromSource(weapon);
        }

        stats.RefreshAll();
        Destroy(weapon.gameObject);
        UpdatePositions();
        OnEquipmentChanged?.Invoke();
        return true;
    }

    private void UpdatePositions()
    {
        if (weapons.Count == 1 && weapons[0].WeaponData.handsRequired >= 2)
        {
            weapons[0].transform.localPosition = twoHandedOffset;
            return;
        }

        for (int i = 0; i < weapons.Count; i++)
            weapons[i].transform.localPosition = i == 0 ? leftHandOffset : rightHandOffset;
    }
}