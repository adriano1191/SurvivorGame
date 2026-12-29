using UnityEngine;

public class MissionStats : MonoBehaviour
{
    [SerializeField] private Health playerHealth;

    public RoundStatsData Round { get; } = new();
    public RoundStatsData Total { get; } = new();

    private void OnEnable()
    {
        GameEvents.OnEnemyKilled += HandleEnemyKilled;
        GameEvents.OnDamageDealt += HandleDamageDealt;
        GameEvents.OnGoldCollected += HandleGoldCollected;   // OnEnable
        if (playerHealth != null) playerHealth.OnDamaged += HandlePlayerDamaged;
    }

    private void OnDisable()
    {
        GameEvents.OnEnemyKilled -= HandleEnemyKilled;
        GameEvents.OnDamageDealt -= HandleDamageDealt;
        GameEvents.OnGoldCollected -= HandleGoldCollected;   // OnDisable
        if (playerHealth != null) playerHealth.OnDamaged -= HandlePlayerDamaged;
    }

    public void BeginRound()
    {
        Round.Reset();
    }

    public void EndRound(int enemiesAlive)
    {
        Round.EnemiesAlive = enemiesAlive;
        Total.AddFrom(Round);
    }

    private void HandleEnemyKilled(EnemyController enemy) => Round.EnemiesKilled++;
    private void HandleDamageDealt(float amount) => Round.DamageDealt += amount;
    private void HandlePlayerDamaged(float amount) => Round.DamageTaken += amount;
    private void HandleGoldCollected(int amount) => Round.GoldCollected += amount;
}