using UnityEngine;

[CreateAssetMenu(fileName = "EnemyData_", menuName = "SurvivorGame/Enemy Data")]
public class EnemyData : ScriptableObject
{
    [Header("Identyfikacja")]
    public string enemyName = "Nowy wróg";

    [Header("Prefab")]
    public EnemyController prefab;

    [Header("Statystyki bazowe")]
    public float maxHealth = 20f;
    public float moveSpeed = 2f;
    [Tooltip("Wyłącz, jeśli wróg nie ma ranić samym dotknięciem (strzelec, złodziej). Ataki działają nadal.")]
    public bool dealsContactDamage = true;
    public float contactDamage = 5f;

    [Header("Pojawianie się")]
    [Tooltip("Ile sztuk pojawia się naraz, gdy fala wylosuje ten typ (rój).")]
    [Min(1)] public int groupSize = 1;

    [Tooltip("Po tylu sekundach wróg znika bez nagrody. 0 = zostaje do końca.")]
    [Min(0f)] public float lifetime = 0f;

    [Header("Atak")]
    [Tooltip("Puste = wróg rani tylko dotykiem.")]
    public EnemyAttackBehaviour attack;

    [Header("Ruch")]
    public EnemyMovementProfile movement = new();

    [Header("Nagrody")]
    [Range(0f, 1f)] public float goldDropChance = 0.5f;
    public int goldMin = 1;
    public int goldMax = 1;
    public int xpReward = 1;

    [Header("Flagi")]
    public bool isElite = false;
    public bool isBoss = false;
}