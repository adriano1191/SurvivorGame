using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Menu startowe i pauza. Obiekt z tym komponentem leży w scenie i jest zawsze aktywny,
// a ukrywany jest tylko panel pod nim. Menu tworzy się w edytorze: SurvivorGame → Utwórz menu w scenie.
public class GameMenu : MonoBehaviour
{
    private const string VolumeKey = "options.volume";
    private const string FullscreenKey = "options.fullscreen";
    private const int WindowedWidth = 1280;
    private const int WindowedHeight = 720;

    [Header("Źródła")]
    [SerializeField] private MissionController mission;

    [Header("Panele")]
    [SerializeField] private GameObject root;
    [SerializeField] private GameObject mainPanel;
    [SerializeField] private GameObject optionsPanel;

    [Header("Menu główne")]
    [SerializeField] private Button resumeButton;
    [SerializeField] private TMP_Text resumeLabel;
    [SerializeField] private Button optionsButton;
    [SerializeField] private Button restartButton;
    [SerializeField] private Button quitButton;

    [Header("Opcje")]
    [SerializeField] private Slider volumeSlider;
    [SerializeField] private TMP_Text volumeLabel;
    [SerializeField] private Button screenModeButton;
    [SerializeField] private TMP_Text screenModeLabel;
    [SerializeField] private Button backButton;

    // Menu startowe pokazuje się raz na uruchomienie, nie po każdym restarcie misji.
    private static bool gameStarted;

    private bool isOpen;

    public bool IsOpen => isOpen;
    private bool fullscreen;
    private float previousTimeScale = 1f;
    private GameObject previousSelection;
    private readonly Dictionary<CanvasGroup, bool> blockedUi = new();

    // Domain Reload jest wyłączony, więc pole statyczne trzeba zerować przy każdym Play.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => gameStarted = false;

    private void Awake()
    {
        AudioListener.volume = PlayerPrefs.GetFloat(VolumeKey, 1f);

        fullscreen = PlayerPrefs.GetInt(FullscreenKey, Screen.fullScreen ? 1 : 0) == 1;
        if (PlayerPrefs.HasKey(FullscreenKey)) ApplyScreenMode();

        GetComponent<Canvas>().enabled = true;
        

        resumeButton.onClick.AddListener(Close);
        optionsButton.onClick.AddListener(ShowOptions);
        restartButton.onClick.AddListener(Restart);
        quitButton.onClick.AddListener(Quit);
        screenModeButton.onClick.AddListener(ToggleScreenMode);
        backButton.onClick.AddListener(ShowMain);

        volumeSlider.SetValueWithoutNotify(AudioListener.volume);
        volumeSlider.onValueChanged.AddListener(SetVolume);
        SetVolume(AudioListener.volume);
        UpdateScreenModeLabel();

        optionsPanel.SetActive(false);
        root.SetActive(false);
    }

    private void Start()
    {
        if (!gameStarted) Open();
    }

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null || !keyboard.escapeKey.wasPressedThisFrame) return;

        if (!isOpen) Open();
        else if (optionsPanel.activeSelf) ShowMain();
        else if (gameStarted) Close(); // z menu startowego ESC nie wychodzi
    }

    private void Open()
    {
        if (isOpen) return;
        isOpen = true;

        // Zapamiętujemy tempo: 0 w sklepie i podsumowaniu, gameSpeed w trakcie walki.
        previousTimeScale = Time.timeScale;
        Time.timeScale = 0f;

        previousSelection = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
        BlockGameUi();

        resumeLabel.text = gameStarted ? "Wznów" : "Start";
        root.SetActive(true);
        ShowMain();
    }

    private void Close()
    {
        if (!isOpen) return;
        isOpen = false;
        gameStarted = true;

        root.SetActive(false);
        Time.timeScale = previousTimeScale;
        UnblockGameUi();

        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(previousSelection);
    }

    private void Restart()
    {
        Close();
        mission.RestartMission();
    }

    private void Quit()
    {
        PlayerPrefs.Save();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private void ShowMain()
    {
        bool fromOptions = optionsPanel.activeSelf;
        if (fromOptions) PlayerPrefs.Save();

        optionsPanel.SetActive(false);
        mainPanel.SetActive(true);
        Select(fromOptions ? optionsButton : resumeButton);
    }

    private void ShowOptions()
    {
        mainPanel.SetActive(false);
        optionsPanel.SetActive(true);
        Select(volumeSlider);
    }

    private static void Select(Selectable selectable)
    {
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(selectable.gameObject);
    }

    // Przyciski pod menu nie mogą reagować na klawiaturę ani pada.
    private void BlockGameUi()
    {
        blockedUi.Clear();
        foreach (var canvas in FindObjectsByType<Canvas>())
        {
            if (!canvas.isRootCanvas || canvas.transform.IsChildOf(transform)) continue;

            if (!canvas.TryGetComponent<CanvasGroup>(out var group))
                group = canvas.gameObject.AddComponent<CanvasGroup>();

            blockedUi[group] = group.interactable;
            group.interactable = false;
        }
    }

    private void UnblockGameUi()
    {
        foreach (var pair in blockedUi)
            if (pair.Key != null) pair.Key.interactable = pair.Value;
        blockedUi.Clear();
    }

    private void SetVolume(float value)
    {
        AudioListener.volume = value;
        PlayerPrefs.SetFloat(VolumeKey, value);
        volumeLabel.text = $"Głośność: {value * 100f:0}%";
    }

    private void ToggleScreenMode()
    {
        fullscreen = !fullscreen;
        PlayerPrefs.SetInt(FullscreenKey, fullscreen ? 1 : 0);
        ApplyScreenMode();
        UpdateScreenModeLabel();
    }

    private void ApplyScreenMode()
    {
        if (fullscreen)
            Screen.SetResolution(Display.main.systemWidth, Display.main.systemHeight, FullScreenMode.FullScreenWindow);
        else
            Screen.SetResolution(WindowedWidth, WindowedHeight, FullScreenMode.Windowed);
    }

    private void UpdateScreenModeLabel()
    {
        screenModeLabel.text = fullscreen ? "Ekran: pełny" : "Ekran: okno";
    }
}
