using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    [Header("Mikser")]
    [SerializeField] private AudioMixerGroup musicGroup;
    [SerializeField] private AudioMixerGroup sfxGroup;

    [Header("Efekty")]
    [SerializeField] private int sfxVoices = 24;

    [Header("Muzyka")]
    [SerializeField, Range(0f, 1f)] private float musicVolume = 0.6f;
    [SerializeField, Range(0f, 1f)] private float duckedMultiplier = 0.35f;
    [SerializeField] private float duckSpeed = 3f;

    private AudioSource musicSource;
    private AudioSource[] voices;
    private SoundData[] voiceSound;
    private readonly Dictionary<SoundData, float> lastPlayTime = new();

    private float duckFactor = 1f;
    private float duckTarget = 1f;

    private AudioClip[] playlist;
    private readonly List<int> playOrder = new();
    private int orderPosition;
    private int lastTrackIndex = -1;

    private void Awake()
    {
        Instance = this;

        musicSource = CreateSource("Music", musicGroup);
        musicSource.loop = true;

        voices = new AudioSource[sfxVoices];
        voiceSound = new SoundData[sfxVoices];
        for (int i = 0; i < sfxVoices; i++)
            voices[i] = CreateSource($"SFX_{i}", sfxGroup);
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private AudioSource CreateSource(string sourceName, AudioMixerGroup group)
    {
        var go = new GameObject(sourceName);
        go.transform.SetParent(transform);

        var source = go.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 0f; // dźwięk „płaski", bez zależności od pozycji
        source.outputAudioMixerGroup = group;
        return source;
    }

    public void Play(SoundData sound)
    {
        if (sound == null) return;

        AudioClip clip = sound.PickClip();
        if (clip == null) return;

        // Czas niezależny od timeScale: dźwięki UI działają też przy zamrożonej grze.
        float now = Time.unscaledTime;
        if (lastPlayTime.TryGetValue(sound, out float last) && now - last < sound.minInterval) return;

        int activeOfThisSound = 0;
        int freeVoice = -1;

        for (int i = 0; i < voices.Length; i++)
        {
            if (voices[i].isPlaying)
            {
                if (voiceSound[i] == sound) activeOfThisSound++;
            }
            else if (freeVoice < 0)
            {
                freeVoice = i;
            }
        }

        if (activeOfThisSound >= sound.maxInstances || freeVoice < 0) return;

        AudioSource voice = voices[freeVoice];
        voice.clip = clip;
        voice.volume = sound.volume;
        voice.pitch = Random.Range(sound.pitchMin, sound.pitchMax);
        voice.Play();

        voiceSound[freeVoice] = sound;
        lastPlayTime[sound] = now;
    }

    public void PlayMusic(AudioClip clip)
    {
        if (clip == null) return;

        playlist = null; // pojedynczy utwór: wyłączamy tryb listy
        musicSource.loop = true;

        if (musicSource.clip == clip && musicSource.isPlaying) return;
        musicSource.clip = clip;
        musicSource.Play();
    }

    public void PlayPlaylist(AudioClip[] tracks)
    {
        if (tracks == null || tracks.Length == 0) return;

        playlist = tracks;
        musicSource.loop = tracks.Length == 1; // jeden utwór na liście: zwykła pętla
        lastTrackIndex = -1;
        BuildOrder();
        PlayNextTrack();
    }

    private void BuildOrder()
    {
        playOrder.Clear();
        for (int i = 0; i < playlist.Length; i++) playOrder.Add(i);

        // Tasowanie (algorytm Fishera-Yatesa): każda kolejność jest równie prawdopodobna.
        for (int i = playOrder.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            (playOrder[i], playOrder[j]) = (playOrder[j], playOrder[i]);
        }

        // Ostatnio grany utwór nie może zacząć nowej kolejki.
        if (playOrder.Count > 1 && playOrder[0] == lastTrackIndex)
            (playOrder[0], playOrder[^1]) = (playOrder[^1], playOrder[0]);

        orderPosition = 0;
    }

    private void PlayNextTrack()
    {
        // Pomijamy puste pozycje na liście; maksymalnie jedna pełna próba, żeby nie wpaść w pętlę.
        for (int attempts = 0; attempts < playlist.Length; attempts++)
        {
            if (orderPosition >= playOrder.Count) BuildOrder();

            int index = playOrder[orderPosition++];
            if (playlist[index] == null) continue;

            lastTrackIndex = index;
            musicSource.clip = playlist[index];
            musicSource.Play();
            return;
        }
    }

    public void SetMusicDucked(bool ducked)
    {
        duckTarget = ducked ? duckedMultiplier : 1f;
    }

    private void Update()
    {
        // Płynne ściszanie i podgłaśnianie muzyki, także przy zamrożonej grze.
        duckFactor = Mathf.MoveTowards(duckFactor, duckTarget, duckSpeed * Time.unscaledDeltaTime);
        musicSource.volume = musicVolume * duckFactor;
        // Utwór się skończył: zagraj następny z listy.
        // Warunek isFocused: po zminimalizowaniu gry dźwięk się zatrzymuje i nie chcemy wtedy przeskakiwać utworów.
        if (playlist != null && playlist.Length > 1 && !musicSource.isPlaying && Application.isFocused)
            PlayNextTrack();
    }
}