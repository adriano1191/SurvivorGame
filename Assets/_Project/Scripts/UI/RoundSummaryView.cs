using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class RoundSummaryView : MonoBehaviour
{
    [Header("Źródło akcji")]
    [SerializeField] private MissionController mission;

    [Header("Elementy UI")]
    [SerializeField] private GameObject panel;
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text roundInfoText;
    [SerializeField] private TMP_Text roundStatsText;
    [SerializeField] private TMP_Text missionStatsText;
    [SerializeField] private Button continueButton;
    [SerializeField] private Button restartButton;
    [SerializeField] private ShopView shopView;

    [Header("Kolory tytułu")]
    [SerializeField] private Color successColor = new(0.4f, 0.9f, 0.4f);
    [SerializeField] private Color defeatColor = new(0.95f, 0.35f, 0.3f);

    private void Awake()
    {
        panel.SetActive(false);
        continueButton.onClick.AddListener(OpenShop);
        restartButton.onClick.AddListener(mission.RestartMission);
    }

    private void OnDestroy()
    {
        continueButton.onClick.RemoveListener(OpenShop);
        restartButton.onClick.RemoveListener(mission.RestartMission);
    }

    private void OpenShop()
    {
        panel.SetActive(false);
        shopView.Open();
    }

    private void OnEnable()
    {
        GameEvents.OnRoundEnded += Show;
        GameEvents.OnRoundStarted += Hide;
    }

    private void OnDisable()
    {
        GameEvents.OnRoundEnded -= Show;
        GameEvents.OnRoundStarted -= Hide;
    }

    private void Show(RoundResult r)
    {
        panel.SetActive(true);

        if (!r.Success) titleText.text = "PORAŻKA";
        else if (r.IsMissionOver) titleText.text = "MISJA UKOŃCZONA";
        else titleText.text = "SUKCES";
        titleText.color = r.Success ? successColor : defeatColor;

        roundInfoText.text = $"Runda {r.RoundNumber}/{r.TotalRounds}   |   Pozostało rund: {r.TotalRounds - r.RoundNumber}";
        string goldLine = r.Success
    ? $"\nZłoto przy sobie: {r.GoldCarried}"
    : $"\n<color=#F25A4D>Utracono: {r.GoldCarried} złota</color>";
        roundStatsText.text = FormatStats(r.Round) + goldLine;

        missionStatsText.gameObject.SetActive(r.IsMissionOver);
        if (r.IsMissionOver)
            missionStatsText.text = "— Cała misja —\n" + FormatStats(r.MissionTotal);

        continueButton.gameObject.SetActive(!r.IsMissionOver);

        // Zaznacz pierwszy dostępny przycisk: Enter lub przycisk na padzie od razu go aktywuje.
        GameObject firstButton = r.IsMissionOver ? restartButton.gameObject : continueButton.gameObject;
        EventSystem.current.SetSelectedGameObject(firstButton);
    }

    private void Hide(int roundNumber, int totalRounds)
    {
        panel.SetActive(false);
    }

    private static string FormatStats(RoundStatsData s)
    {
        return $"Zabici: {s.EnemiesKilled}\n" +
               $"Przetrwali: {s.EnemiesAlive}\n" +
               $"Zadane obrażenia: {s.DamageDealt:0}\n" +
               $"Otrzymane obrażenia: {s.DamageTaken:0}\n" +
               $"Zebrane złoto: {s.GoldCollected}";
    }
}