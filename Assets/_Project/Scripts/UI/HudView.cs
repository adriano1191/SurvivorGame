using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class HudView : MonoBehaviour
{
    [Header("Źródła danych")]
    [SerializeField] private MissionController mission;
    [SerializeField] private Health playerHealth;

    [Header("Elementy UI")]
    [SerializeField] private Image healthFill;
    [SerializeField] private TMP_Text healthText;
    [SerializeField] private TMP_Text roundText;
    [SerializeField] private TMP_Text timerText;
    [SerializeField] private Wallet playerWallet;
    [SerializeField] private TMP_Text goldText;


    private int lastShownSeconds = -1;
    private MissionState lastShownState;

    private void OnEnable()
    {
        playerHealth.OnHealthChanged += UpdateHealth;
        GameEvents.OnRoundStarted += UpdateRound;
        playerWallet.OnGoldChanged += UpdateGold;
    }

    private void OnDisable()
    {
        playerHealth.OnHealthChanged -= UpdateHealth;
        GameEvents.OnRoundStarted -= UpdateRound;
        playerWallet.OnGoldChanged -= UpdateGold;
    }

    private void Start()
    {
        UpdateHealth(playerHealth.Current, playerHealth.Max);
        roundText.text = "";
        UpdateGold(playerWallet.Gold);
    }

    private void Update()
    {
        float time;
        string prefix;

        switch (mission.State)
        {
            case MissionState.Preparing:
                time = mission.PreparationTimeLeft;
                prefix = "Start za ";
                break;
            case MissionState.RoundActive:
                time = mission.RoundTimeLeft;
                prefix = "";
                break;
            default:
                return; // gra zamrożona: zostawiamy ostatnią wartość
        }

        int seconds = Mathf.CeilToInt(time);

        // Odświeżamy tekst tylko przy zmianie wyświetlanej liczby albo stanu.
        if (seconds == lastShownSeconds && mission.State == lastShownState) return;

        lastShownSeconds = seconds;
        lastShownState = mission.State;
        timerText.text = prefix + seconds;
    }
    private void UpdateGold(int gold) => goldText.text = $"Złoto: {gold}";
    private void UpdateHealth(float current, float max)
    {
        healthFill.fillAmount = max > 0f ? current / max : 0f;
        healthText.text = $"{Mathf.CeilToInt(current)} / {Mathf.CeilToInt(max)}";
    }

    private void UpdateRound(int roundNumber, int totalRounds)
    {
        roundText.text = $"Runda {roundNumber}/{totalRounds}";
    }
}