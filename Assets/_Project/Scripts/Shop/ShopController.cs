using System;
using System.Collections.Generic;
using UnityEngine;

public class ShopOffer
{
    public ItemData Item;
    public int Price;
    public bool Sold;
}

public class ShopController : MonoBehaviour
{
    [Header("Referencje")]
    [SerializeField] private MissionController mission;
    [SerializeField] private Wallet wallet;
    [SerializeField] private Inventory inventory;
    [SerializeField] private Equipment equipment;

    [Header("Oferta")]
    [SerializeField] private List<ItemData> itemPool = new();
    [SerializeField, Min(1)] private int offerSize = 4;

    [Header("Przelosowanie")]
    [SerializeField] private int baseRerollCost = 2;
    [SerializeField] private int rerollCostIncrease = 1;

    [Header("Sprzedaż broni")]
    [SerializeField, Range(0f, 1f)] private float sellRatio = 0.5f;

    private readonly List<ShopOffer> offer = new();
    private int rerollsThisBreak;

    public IReadOnlyList<ShopOffer> Offer => offer;
    public int OfferSize => offerSize;
    public IReadOnlyList<ItemData> ItemPool => itemPool;
    public int CurrentRerollCost => baseRerollCost + rerollCostIncrease * rerollsThisBreak;

    public event Action OnOfferChanged;

    private void OnEnable()
    {
        GameEvents.OnRoundEnded += HandleRoundEnded;
    }

    private void OnDisable()
    {
        GameEvents.OnRoundEnded -= HandleRoundEnded;
    }

    private void HandleRoundEnded(RoundResult result)
    {
        if (result.IsMissionOver) return;

        rerollsThisBreak = 0;
        GenerateOffer();
    }

    private void GenerateOffer()
    {
        offer.Clear();

        // Bronie zawsze mogą trafić do oferty (gracz może zwolnić miejsce, sprzedając broń).
        var candidates = new List<ItemData>();
        foreach (var item in itemPool)
            if (item != null && (item is WeaponData || inventory.CanAdd(item))) candidates.Add(item);

        for (int i = 0; i < offerSize && candidates.Count > 0; i++)
        {
            int index = UnityEngine.Random.Range(0, candidates.Count);
            ItemData item = candidates[index];
            candidates.RemoveAt(index);

            offer.Add(new ShopOffer { Item = item, Price = GetPrice(item) });
        }

        OnOfferChanged?.Invoke();
    }

    private int GetPrice(ItemData item)
    {
        float increase = mission.Mission.shopPriceIncreasePerRound;
        float multiplier = 1f + increase * (mission.CurrentRoundNumber - 1);
        return Mathf.Max(0, Mathf.RoundToInt(item.basePrice * multiplier));
    }

    // Czy gracz może w ogóle przyjąć ten przedmiot (miejsce w rękach albo limit sztuk).
    public bool CanAcquire(ItemData item)
    {
        return item is WeaponData weapon ? equipment.CanEquip(weapon) : inventory.CanAdd(item);
    }

    public bool TryBuy(int index)
    {
        if (index < 0 || index >= offer.Count) return false;

        ShopOffer slot = offer[index];
        if (slot.Sold || !CanAcquire(slot.Item)) return false;
        if (!wallet.TrySpend(slot.Price)) return false;

        if (slot.Item is WeaponData weapon) equipment.TryEquip(weapon);
        else inventory.Add(slot.Item, slot.Price);

        slot.Sold = true;
        OnOfferChanged?.Invoke();
        return true;
    }

    public bool TryReroll()
    {
        if (!wallet.TrySpend(CurrentRerollCost)) return false;

        rerollsThisBreak++;
        GenerateOffer();
        return true;
    }

    public int GetSellValue(WeaponData weapon) => Mathf.RoundToInt(weapon.basePrice * sellRatio);

    public bool CanSell(WeaponBehaviour weapon) => weapon != null && equipment.Weapons.Count > 1;

    public bool TrySellWeapon(WeaponBehaviour weapon)
    {
        if (!CanSell(weapon)) return false;

        int value = GetSellValue(weapon.WeaponData);
        if (!equipment.Unequip(weapon)) return false;

        wallet.Add(value);
        OnOfferChanged?.Invoke();
        return true;
    }
}