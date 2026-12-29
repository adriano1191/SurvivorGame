using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "MissionData_", menuName = "SurvivorGame/Mission Data")]
public class MissionData : ScriptableObject
{
    public string missionName = "Nowa misja";
    public List<RoundData> rounds = new();

    [Header("Sklep")]
    [Tooltip("Wzrost cen w sklepie za każdą kolejną rundę. 0.1 = +10% za rundę, 0 = ceny stałe.")]
    public float shopPriceIncreasePerRound = 0f;
}

[Serializable]
public class RoundData
{
    [Header("Czas")]
    public float duration = 60f;
    public float firstWaveDelay = 2f;

    [Header("Fale")]
    public float waveIntervalMin = 5f;
    public float waveIntervalMax = 10f;
    public int enemiesPerWaveMin = 4;
    public int enemiesPerWaveMax = 6;
    public int enemiesPerWaveMinIncrementPerWave = 1;
    public int enemiesPerWaveMaxIncrementPerWave = 1;
    public int spawnPointsPerWaveMin = 1;
    public int spawnPointsPerWaveMax = 2;

    [Header("Siła wrogów w tej rundzie")]
    public float healthMultiplier = 1f;
    public float damageMultiplier = 1f;

    [Header("Skład fal")]
    public List<EnemySpawnEntry> enemies = new();
}

[Serializable]
public class EnemySpawnEntry
{
    public EnemyData enemy;
    [Min(0f)] public float weight = 1f;
}