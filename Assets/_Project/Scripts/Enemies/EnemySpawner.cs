using System.Collections.Generic;
using UnityEngine;

public class EnemySpawner : MonoBehaviour, IEnemyProjectileLauncher
{
    [Header("Referencje")]
    [SerializeField] private Transform player;

    [Header("Arena (obszar pojawiania się)")]
    [SerializeField] private Vector2 arenaCenter = Vector2.zero;
    [SerializeField] private Vector2 arenaSize = new(16f, 9f);
    [SerializeField] private float edgeInset = 0.5f;

    [Header("Pojawianie się")]
    [SerializeField] private float minDistanceFromPlayer = 4f;
    [SerializeField] private float clusterRadius = 1f;
    [SerializeField] private int maxAliveEnemies = 150;
    [SerializeField] private int poolPrewarmPerType = 20;

    private readonly Dictionary<EnemyController, ObjectPool<EnemyController>> pools = new();
    private readonly List<EnemyController> activeEnemies = new();
    private Transform poolParent;
    private readonly Dictionary<EnemyProjectile, ObjectPool<EnemyProjectile>> projectilePools = new();
    private readonly Dictionary<EnemyProjectile, ObjectPool<EnemyProjectile>> activeProjectiles = new(); // pocisk → jego pula

    private RoundData currentRound;
    private float waveTimer;
    private int waveIndex;
    private bool isRunning;

    public int ActiveEnemyCount => activeEnemies.Count;

    public int TotalCreatedEnemies
    {
        get
        {
            int total = 0;
            foreach (var pool in pools.Values) total += pool.TotalCreatedCount;
            return total;
        }
    }

    private void Awake()
    {
        poolParent = new GameObject("Pool_Enemies").transform;
    }

    private void Start()
    {
        if (player == null && PlayerController.Instance != null)
            player = PlayerController.Instance.transform;
    }

    // ---------- Sterowanie rundą (wywołuje MissionController, na razie skrypt testowy) ----------

    public void StartRound(RoundData round)
    {
        EndRound(); // gwarancja pustej areny na starcie rundy

        currentRound = round;
        waveIndex = 0;
        waveTimer = round.firstWaveDelay;
        isRunning = true;

        // Przygotuj pule dla wrogów z tej rundy, żeby nie tworzyć obiektów w trakcie walki.
        foreach (var entry in round.enemies)
            if (entry.enemy != null && entry.enemy.prefab != null) GetPool(entry.enemy.prefab);
    }

    public void EndRound()
    {
        isRunning = false;

        // Od końca, bo ReleaseEnemy usuwa elementy z tej samej listy.
        for (int i = activeEnemies.Count - 1; i >= 0; i--)
            ReleaseEnemy(activeEnemies[i]);

        foreach (var projectile in new List<EnemyProjectile>(activeProjectiles.Keys))
            ReleaseProjectile(projectile);
    }
    public void StopSpawning()
    {
        isRunning = false; // nowe fale przestają przychodzić, obecni wrogowie zostają
    }

    // ---------- Pociski wrogów ----------

    public void Launch(EnemyProjectile prefab, Vector2 position, Vector2 direction, float speed, float damage, float lifetime)
    {
        if (!projectilePools.TryGetValue(prefab, out var pool))
        {
            pool = new ObjectPool<EnemyProjectile>(prefab, 10, poolParent);
            projectilePools.Add(prefab, pool);
        }

        EnemyProjectile projectile = pool.Get(position, Quaternion.identity);
        activeProjectiles[projectile] = pool;
        projectile.Launch(direction, speed, damage, lifetime, ReleaseProjectile);
    }

    private void ReleaseProjectile(EnemyProjectile projectile)
    {
        if (!activeProjectiles.Remove(projectile, out var pool)) return;
        pool.Release(projectile);
    }

    // ---------- Fale ----------

    private void Update()
    {
        if (!isRunning) return;

        waveTimer -= Time.deltaTime;
        if (waveTimer > 0f) return;

        SpawnWave();
        waveTimer = Random.Range(currentRound.waveIntervalMin, currentRound.waveIntervalMax);
    }

    private void SpawnWave()
    {
        waveIndex++;

        int growth = waveIndex - 1; // pierwsza fala = wartości bazowe
        int minEnemies = currentRound.enemiesPerWaveMin + currentRound.enemiesPerWaveMinIncrementPerWave * growth;
        int maxEnemies = currentRound.enemiesPerWaveMax + currentRound.enemiesPerWaveMaxIncrementPerWave * growth;
        maxEnemies = Mathf.Max(minEnemies, maxEnemies); // max nigdy poniżej min

        int enemyCount = Random.Range(minEnemies, maxEnemies + 1);
        int pointCount = Mathf.Max(1, Random.Range(currentRound.spawnPointsPerWaveMin, currentRound.spawnPointsPerWaveMax + 1));


        var spawnPoints = new Vector2[pointCount];
        for (int p = 0; p < pointCount; p++) spawnPoints[p] = PickEdgePoint();

        int spawned = 0;
        for (int i = 0; i < enemyCount; i++)
        {
            if (activeEnemies.Count >= maxAliveEnemies) break;

            EnemyData enemyData = PickWeightedEnemy();
            if (enemyData == null) continue;
            if (enemyData.prefab == null)
            {
                Debug.LogWarning($"Pomijam wroga '{enemyData.name}': pole Prefab jest puste.", enemyData);
                continue;
            }

            // Wrogowie rozdzielani po kolei między punkty, każdy z małym losowym przesunięciem (zwarta grupa).
            Vector2 basePoint = spawnPoints[i % pointCount];
            // Rój: jedno losowanie daje całą grupę w tym samym miejscu.
            for (int g = 0; g < Mathf.Max(1, enemyData.groupSize) && activeEnemies.Count < maxAliveEnemies; g++)
            {
                Vector2 position = ClampToArena(basePoint + Random.insideUnitCircle * clusterRadius);
                SpawnEnemy(enemyData, position);
                spawned++;
            }
        }

        Debug.Log($"Fala {waveIndex}: +{spawned} wrogów, żywych: {activeEnemies.Count}");
    }

    private void SpawnEnemy(EnemyData enemyData, Vector2 position)
    {
        var pool = GetPool(enemyData.prefab);
        EnemyController enemy = pool.Get(position, Quaternion.identity);
        enemy.Initialize(enemyData, player, currentRound.healthMultiplier, currentRound.damageMultiplier, HandleEnemyDied,
                         ReleaseEnemy, new Rect(arenaCenter - arenaSize * 0.5f, arenaSize), this); // ReleaseEnemy przy ucieczce = bez nagrody
        activeEnemies.Add(enemy);
    }

    private void HandleEnemyDied(EnemyController enemy)
    {
        GameEvents.RaiseEnemyKilled(enemy);
        ReleaseEnemy(enemy);
    }

    private void ReleaseEnemy(EnemyController enemy)
    {
        if (!activeEnemies.Remove(enemy)) return; // już zwrócony, nic nie rób
        GetPool(enemy.Data.prefab).Release(enemy);
    }

    private ObjectPool<EnemyController> GetPool(EnemyController prefab)
    {
        if (!pools.TryGetValue(prefab, out var pool))
        {
            pool = new ObjectPool<EnemyController>(prefab, poolPrewarmPerType, poolParent);
            pools.Add(prefab, pool);
        }
        return pool;
    }

    // ---------- Losowanie ----------

    private EnemyData PickWeightedEnemy()
    {
        float totalWeight = 0f;
        foreach (var entry in currentRound.enemies)
            if (entry.enemy != null) totalWeight += entry.weight;

        if (totalWeight <= 0f) return null;

        float roll = Random.Range(0f, totalWeight);
        foreach (var entry in currentRound.enemies)
        {
            if (entry.enemy == null) continue;
            roll -= entry.weight;
            if (roll <= 0f) return entry.enemy;
        }
        return null;
    }

    private Vector2 PickEdgePoint()
    {
        Vector2 best = arenaCenter;
        float bestDistance = -1f;

        // Kilka prób znalezienia punktu wystarczająco daleko od gracza.
        for (int attempt = 0; attempt < 10; attempt++)
        {
            Vector2 candidate = RandomEdgePoint();
            if (player == null) return candidate;

            float distance = Vector2.Distance(candidate, player.position);
            if (distance >= minDistanceFromPlayer) return candidate;

            if (distance > bestDistance)
            {
                bestDistance = distance;
                best = candidate;
            }
        }
        return best; // nie znaleziono idealnego: bierzemy najdalszy z próbowanych
    }

    private Vector2 RandomEdgePoint()
    {
        Vector2 half = arenaSize * 0.5f - Vector2.one * edgeInset;

        return Random.Range(0, 4) switch
        {
            0 => arenaCenter + new Vector2(Random.Range(-half.x, half.x), half.y),  // góra
            1 => arenaCenter + new Vector2(Random.Range(-half.x, half.x), -half.y), // dół
            2 => arenaCenter + new Vector2(-half.x, Random.Range(-half.y, half.y)), // lewo
            _ => arenaCenter + new Vector2(half.x, Random.Range(-half.y, half.y)),  // prawo
        };
    }

    private Vector2 ClampToArena(Vector2 position)
    {
        Vector2 half = arenaSize * 0.5f - Vector2.one * edgeInset;
        return new Vector2(
            Mathf.Clamp(position.x, arenaCenter.x - half.x, arenaCenter.x + half.x),
            Mathf.Clamp(position.y, arenaCenter.y - half.y, arenaCenter.y + half.y));
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireCube(arenaCenter, arenaSize - Vector2.one * edgeInset * 2f);
    }
}