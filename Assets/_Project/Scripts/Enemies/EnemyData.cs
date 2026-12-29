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
    public float contactDamage = 5f;

    [Header("Nagrody")]
    [Range(0f, 1f)] public float goldDropChance = 0.5f;
    public int goldMin = 1;
    public int goldMax = 1;
    public int xpReward = 1;

    [Header("Flagi")]
    public bool isElite = false;
    public bool isBoss = false;
}