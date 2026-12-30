using System;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(StatSheet))]
public class Equipment : MonoBehaviour
{
    public const int HandSlots = 2;

    [SerializeField] private LayerMask enemyLayer;
    [SerializeField] private List<WeaponData> startingWeapons = new();

    private readonly List<WeaponBehaviour> weapons = new();
    private StatSheet stats;
    private Transform visual;
    private Transform frontHand;
    private Transform backHand;
    private int frontWeaponOrder;
    private int backWeaponOrder;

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
        FindHands();
    }

    private void FindHands()
    {
        visual = transform.Find("Visual");
        if (visual == null) visual = transform;
        frontHand = visual.Find("Hand_Front");
        backHand = visual.Find("Hand_Back");
        if (frontHand == null) frontHand = transform;
        if (backHand == null) backHand = transform;

        // Przednia dłoń zakrywa uchwyt, tylna broń jest schowana za swoją dłonią i ciałem.
        if (frontHand.TryGetComponent<SpriteRenderer>(out var front))
        {
            frontWeaponOrder = front.sortingOrder;
            front.sortingOrder = frontWeaponOrder + 1;
        }
        if (backHand.TryGetComponent<SpriteRenderer>(out var back))
            backWeaponOrder = back.sortingOrder - 1;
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

    // Pierwsza broń trafia do przedniej dłoni, druga do tylnej. Dwuręczna jest trzymana w przedniej.
    private void UpdatePositions()
    {
        for (int i = 0; i < weapons.Count; i++)
        {
            Transform hand = i == 0 ? frontHand : backHand;
            weapons[i].AttachTo(hand, visual, i == 0 ? frontWeaponOrder : backWeaponOrder);
        }
    }
}
