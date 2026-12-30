using System.Text;
using UnityEngine;

[CreateAssetMenu(fileName = "WeaponData_", menuName = "SurvivorGame/Weapon Data")]
public class WeaponData : ItemData
{
    [Header("Broń")]
    public WeaponBehaviour weaponPrefab;
    [Range(1, 2)] public int handsRequired = 1;

    [Header("Obrażenia")]
    public float baseDamage = 10f;
    public AttributeType scalingAttribute = AttributeType.None;
    public float scalingCoefficient = 0f; // 0.75 = 75% wartości atrybutu

    [Header("Atak")]
    public float cooldown = 1f; // sekundy między atakami przy AttackSpeed = 1
    public float range = 6f;

    [Header("Pocisk (bronie dystansowe)")]
    public Projectile projectilePrefab;
    public float projectileSpeed = 10f;
    public float projectileLifetime = 1.5f;

    [Header("Wręcz")]
    [Range(10f, 360f)] public float arcAngle = 90f;

    [Header("Dźwięk")]
    public SoundData fireSound;

    public override string GetDescription()
    {
        var sb = new StringBuilder();
        sb.AppendLine(handsRequired >= 2 ? "Broń dwuręczna" : "Broń jednoręczna");

        string scaling = scalingAttribute != AttributeType.None && scalingCoefficient != 0f
            ? $" + {scalingCoefficient * 100f:0}% {AttributeGenitive(scalingAttribute)}"
            : "";
        sb.AppendLine($"Obrażenia: {baseDamage:0.#}{scaling}");
        sb.AppendLine($"Atak co {cooldown:0.##} s, zasięg {range:0.#}");

        if (weaponPrefab is MeleeWeapon melee)
            sb.AppendLine(melee.Style == MeleeStyle.Sweep ? $"Cios w łuku {arcAngle:0}°" : "Pchnięcie");

        string itemPart = base.GetDescription(); // bonusy i tekst fabularny z ItemData
        if (!string.IsNullOrEmpty(itemPart)) sb.Append(itemPart);

        return sb.ToString().TrimEnd();
    }

    private static string AttributeGenitive(AttributeType type) => type switch
    {
        AttributeType.Strength => "Siły",
        AttributeType.Dexterity => "Zręczności",
        AttributeType.Intelligence => "Inteligencji",
        _ => ""
    };
}