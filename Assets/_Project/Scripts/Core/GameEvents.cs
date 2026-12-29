using System;
using UnityEngine;

public enum MissionState
{
    Preparing,
    RoundActive,
    RoundSummary,
    MissionComplete,
    Defeat
}

public static class GameEvents
{
    public static event Action<int, int> OnRoundStarted;       // numer rundy (od 1), liczba rund
    public static event Action<RoundResult> OnRoundEnded;
    public static event Action<MissionState> OnMissionStateChanged;
    public static event Action<EnemyController> OnEnemyKilled;
    public static event Action<float> OnDamageDealt;            // obrażenia zadane przez gracza

    public static void RaiseRoundStarted(int roundNumber, int totalRounds) => OnRoundStarted?.Invoke(roundNumber, totalRounds);
    public static void RaiseRoundEnded(RoundResult result) => OnRoundEnded?.Invoke(result);
    public static void RaiseMissionStateChanged(MissionState state) => OnMissionStateChanged?.Invoke(state);
    public static void RaiseEnemyKilled(EnemyController enemy) => OnEnemyKilled?.Invoke(enemy);
    public static void RaiseDamageDealt(float amount) => OnDamageDealt?.Invoke(amount);
    public static event Action<int> OnGoldCollected;

    public static void RaiseGoldCollected(int amount) => OnGoldCollected?.Invoke(amount);

    // Siatka bezpieczeństwa: czyści wszystkie subskrypcje przy każdym starcie gry w edytorze,
    // nawet gdy Unity nie przeładowuje skryptów przy wejściu w Play Mode.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetAll()
    {
        OnRoundStarted = null;
        OnRoundEnded = null;
        OnMissionStateChanged = null;
        OnEnemyKilled = null;
        OnDamageDealt = null;
        OnGoldCollected = null;
    }
}