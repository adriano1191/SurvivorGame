using System.Collections.Generic;
using System.Text;
using UnityEngine;

[CreateAssetMenu(fileName = "Item_", menuName = "SurvivorGame/Item Data")]
public class ItemData : ScriptableObject
{
    public string itemName = "Nowy przedmiot";
    public Sprite icon;
    [TextArea] public string flavorText;

    [Min(0)] public int basePrice = 10;

    [Tooltip("Ile sztuk można mieć. 0 = bez limitu.")]
    [Min(0)] public int maxStacks = 0;

    public List<StatBonus> bonuses = new();

    public virtual string GetDescription()
    {
        var sb = new StringBuilder();
        foreach (var bonus in bonuses) sb.AppendLine(StatText.Describe(bonus));

        if (!string.IsNullOrWhiteSpace(flavorText))
            sb.Append($"<i><color=#AAAAAA>{flavorText}</color></i>");

        return sb.ToString().TrimEnd();
    }
}