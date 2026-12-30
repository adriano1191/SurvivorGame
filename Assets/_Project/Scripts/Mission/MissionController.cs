using UnityEngine;
using UnityEngine.SceneManagement;

public class MissionController : MonoBehaviour
{
    [Header("Referencje")]
    [SerializeField] private MissionData mission;
    [SerializeField] private EnemySpawner spawner;
    [SerializeField] private Health playerHealth;
    [SerializeField] private MissionStats stats;
    [SerializeField] private Wallet playerWallet;


    [Header("Ustawienia")]
    [SerializeField] private float preparationTime = 2f;
    [SerializeField] private bool refillHealthEachRound = true;
    [Tooltip("Tempo całej rozgrywki: 1 = normalne, 0.7 = o 30% wolniej.")]
    [SerializeField, Range(0.1f, 2f)] private float gameSpeed = 0.7f;

    [Header("Debug")]
    [SerializeField] private bool logToConsole = false;

    public MissionState State { get; private set; }
    public int CurrentRoundNumber => roundIndex + 1;
    public int TotalRounds => mission.rounds.Count;
    public float RoundTimeLeft { get; private set; }
    public float PreparationTimeLeft { get; private set; }
    public RoundResult LastResult { get; private set; }
    public bool CanContinue => State == MissionState.RoundSummary;
    public MissionData Mission => mission;

    private int roundIndex = -1;

    private void Awake()
    {
        Time.timeScale = gameSpeed;
    }

    private void OnEnable()
    {
        playerHealth.OnDied += HandlePlayerDied;
    }

    private void OnDisable()
    {
        playerHealth.OnDied -= HandlePlayerDied;
    }

    private void Start()
    {
        PreparationTimeLeft = preparationTime;
        SetState(MissionState.Preparing);
    }

    private void Update()
    {
        switch (State)
        {
            case MissionState.Preparing:
                PreparationTimeLeft -= Time.deltaTime;
                if (PreparationTimeLeft <= 0f) StartRound(0);
                break;

            case MissionState.RoundActive:
                RoundTimeLeft -= Time.deltaTime;
                if (RoundTimeLeft <= 0f)
                {
                    RoundTimeLeft = 0f;
                    FinishRound(success: true);
                }
                break;
        }
    }

    private void StartRound(int index)
    {
        roundIndex = index;
        RoundData round = mission.rounds[index];

        if (refillHealthEachRound || index == 0) playerHealth.ResetHealth();

        stats.BeginRound();
        spawner.StartRound(round);
        RoundTimeLeft = round.duration;

        SetState(MissionState.RoundActive);
        GameEvents.RaiseRoundStarted(CurrentRoundNumber, TotalRounds);
    }

    private void FinishRound(bool success)
    {
        spawner.StopSpawning();
        stats.EndRound(spawner.ActiveEnemyCount);

        bool isLastRound = roundIndex >= TotalRounds - 1;
        bool isMissionOver = !success || isLastRound;

        LastResult = new RoundResult
        {
            RoundNumber = CurrentRoundNumber,
            TotalRounds = TotalRounds,
            Success = success,
            IsMissionOver = isMissionOver,
            Round = stats.Round.Clone(),
            MissionTotal = stats.Total.Clone(),
            GoldCarried = playerWallet.Gold
        };

        Time.timeScale = 0f;

        if (!success) SetState(MissionState.Defeat);
        else if (isLastRound) SetState(MissionState.MissionComplete);
        else SetState(MissionState.RoundSummary);

        GameEvents.RaiseRoundEnded(LastResult);
        if (logToConsole) LogSummary(LastResult);
    }

    private void HandlePlayerDied()
    {
        if (State == MissionState.RoundActive) FinishRound(success: false);
    }

    public void ContinueToNextRound()
    {
        if (!CanContinue) return;

        Time.timeScale = gameSpeed;
        spawner.EndRound();
        StartRound(roundIndex + 1);
    }

    public void RestartMission()
    {
        Time.timeScale = gameSpeed;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    private void SetState(MissionState newState)
    {
        State = newState;
        GameEvents.RaiseMissionStateChanged(newState);
    }

    private void LogSummary(RoundResult r)
    {
        string header = r.Success ? (r.IsMissionOver ? "MISJA UKOŃCZONA" : "SUKCES") : "PORAŻKA";

        string text =
            $"=== RUNDA {r.RoundNumber}/{r.TotalRounds}: {header} ===\n" +
            $"Zabici: {r.Round.EnemiesKilled} | Przetrwali: {r.Round.EnemiesAlive} | " +
            $"Zadane: {r.Round.DamageDealt:0} | Otrzymane: {r.Round.DamageTaken:0}";

        if (r.IsMissionOver)
            text += $"\nMisja: zabici {r.MissionTotal.EnemiesKilled}, zadane {r.MissionTotal.DamageDealt:0}, otrzymane {r.MissionTotal.DamageTaken:0}";

        Debug.Log(text);
    }
}