using System.Collections.Generic;
using UnityEngine;

public class LootDropper : MonoBehaviour
{
    [SerializeField] private GoldPickup goldPrefab;
    [SerializeField] private int prewarm = 30;

    private ObjectPool<GoldPickup> pool;
    private readonly List<GoldPickup> activeCoins = new();

    private void Awake()
    {
        pool = new ObjectPool<GoldPickup>(goldPrefab, prewarm, new GameObject("Pool_Gold").transform);
    }

    private void OnEnable()
    {
        GameEvents.OnEnemyKilled += HandleEnemyKilled;
        GameEvents.OnRoundStarted += HandleRoundStarted;
    }

    private void OnDisable()
    {
        GameEvents.OnEnemyKilled -= HandleEnemyKilled;
        GameEvents.OnRoundStarted -= HandleRoundStarted;
    }

    private void HandleEnemyKilled(EnemyController enemy)
    {
        EnemyData data = enemy.Data;
        if (data == null) return;
        if (Random.value > data.goldDropChance) return;

        int amount = Random.Range(data.goldMin, data.goldMax + 1);
        if (amount <= 0) return;

        GoldPickup coin = pool.Get(enemy.transform.position, Quaternion.identity);
        coin.Setup(amount, ReleaseCoin);
        activeCoins.Add(coin);
    }

    private void HandleRoundStarted(int roundNumber, int totalRounds)
    {
        // Niezebrane złoto z poprzedniej rundy przepada.
        for (int i = activeCoins.Count - 1; i >= 0; i--)
            ReleaseCoin(activeCoins[i]);
    }

    private void ReleaseCoin(GoldPickup coin)
    {
        if (!activeCoins.Remove(coin)) return;
        pool.Release(coin);
    }
}