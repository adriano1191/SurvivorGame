public class RoundStatsData
{
    public int EnemiesKilled;
    public int EnemiesAlive;
    public float DamageDealt;
    public float DamageTaken;
    public int GoldCollected;
    public int GoldCarried;// złoto przy sobie na koniec rundy (przy porażce: utracone)

    public void Reset()
    {
        EnemiesKilled = 0;
        EnemiesAlive = 0;
        DamageDealt = 0f;
        DamageTaken = 0f;
        GoldCollected = 0;
    }

    public void AddFrom(RoundStatsData other)
    {
        EnemiesKilled += other.EnemiesKilled;
        EnemiesAlive += other.EnemiesAlive;
        DamageDealt += other.DamageDealt;
        DamageTaken += other.DamageTaken;
        GoldCollected += other.GoldCollected;
    }

    public RoundStatsData Clone()
    {
        return new RoundStatsData
        {
            EnemiesKilled = EnemiesKilled,
            EnemiesAlive = EnemiesAlive,
            DamageDealt = DamageDealt,
            DamageTaken = DamageTaken,
            GoldCollected = GoldCollected
        };
    }
}

public class RoundResult
{
    public int RoundNumber;
    public int TotalRounds;
    public bool Success;
    public bool IsMissionOver;
    public RoundStatsData Round;
    public RoundStatsData MissionTotal;
    public int GoldCarried;
}