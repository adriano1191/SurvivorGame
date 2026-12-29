using System;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(StatSheet))]
public class Inventory : MonoBehaviour
{
    private readonly Dictionary<ItemData, int> counts = new();
    private StatSheet stats;

    public IReadOnlyDictionary<ItemData, int> Items => counts;
    public int TotalValue { get; private set; } // suma zapłaconych cen, do sprzedaży przy wycofaniu się

    public event Action OnInventoryChanged;

    private void Awake()
    {
        stats = GetComponent<StatSheet>();
    }

    public int GetCount(ItemData item) => counts.TryGetValue(item, out int count) ? count : 0;

    public bool CanAdd(ItemData item)
    {
        return item != null && (item.maxStacks <= 0 || GetCount(item) < item.maxStacks);
    }

    public bool Add(ItemData item, int pricePaid)
    {
        if (!CanAdd(item)) return false;

        counts[item] = GetCount(item) + 1;

        foreach (var bonus in item.bonuses)
        {
            Stat stat = stats.GetStat(bonus.stat);
            if (stat != null) stat.AddModifier(new StatModifier(bonus.value, bonus.type, item));
        }

        stats.RefreshAll();
        TotalValue += pricePaid;
        OnInventoryChanged?.Invoke();
        return true;
    }
}