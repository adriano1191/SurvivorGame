using UnityEngine;

public class MissionAudio : MonoBehaviour
{
    [Header("Muzyka")]
    [Header("Muzyka")]
    [SerializeField] private AudioClip[] musicTracks;

    [Header("Dźwięki rundy")]
    [SerializeField] private SoundData roundStartSound;
    [SerializeField] private SoundData roundSuccessSound;
    [SerializeField] private SoundData missionCompleteSound;
    [SerializeField] private SoundData defeatSound;

    private void OnEnable()
    {
        GameEvents.OnRoundStarted += HandleRoundStarted;
        GameEvents.OnRoundEnded += HandleRoundEnded;
        GameEvents.OnMissionStateChanged += HandleStateChanged;
    }

    private void OnDisable()
    {
        GameEvents.OnRoundStarted -= HandleRoundStarted;
        GameEvents.OnRoundEnded -= HandleRoundEnded;
        GameEvents.OnMissionStateChanged -= HandleStateChanged;
    }

    private void Start()
    {
        if (AudioManager.Instance != null) AudioManager.Instance.PlayPlaylist(musicTracks);
    }

    private void HandleRoundStarted(int roundNumber, int totalRounds)
    {
        Play(roundStartSound);
    }

    private void HandleRoundEnded(RoundResult result)
    {
        if (!result.Success) Play(defeatSound);
        else if (result.IsMissionOver && missionCompleteSound != null) Play(missionCompleteSound);
        else Play(roundSuccessSound);
    }

    private void HandleStateChanged(MissionState state)
    {
        bool ducked = state != MissionState.RoundActive && state != MissionState.Preparing;
        if (AudioManager.Instance != null) AudioManager.Instance.SetMusicDucked(ducked);
    }

    private void Play(SoundData sound)
    {
        if (AudioManager.Instance != null) AudioManager.Instance.Play(sound);
    }
}