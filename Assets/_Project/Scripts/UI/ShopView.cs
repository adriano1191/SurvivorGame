using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class ShopView : MonoBehaviour
{
    [Header("Źródła")]
    [SerializeField] private MissionController mission;
    [SerializeField] private ShopController shop;
    [SerializeField] private Wallet wallet;
    [SerializeField] private Inventory inventory;
    [SerializeField] private Equipment equipment;

    [Header("Elementy UI")]
    [SerializeField] private GameObject panel;
    [SerializeField] private Transform cardsParent;
    [SerializeField] private ItemCardView cardPrefab;
    [SerializeField] private TMP_Text goldText;
    [SerializeField] private TMP_Text inventoryText;
    [SerializeField] private Button rerollButton;
    [SerializeField] private TMP_Text rerollButtonText;
    [SerializeField] private Button nextRoundButton;
    [SerializeField] private TMP_Text nextRoundButtonText;

    [Header("Bronie w dłoniach (2 sloty)")]
    [SerializeField] private TMP_Text[] weaponSlotTexts = new TMP_Text[2];
    [SerializeField] private Button[] sellButtons = new Button[2];
    [SerializeField] private TMP_Text[] sellButtonTexts = new TMP_Text[2];

    private readonly List<ItemCardView> cards = new();

    private void Awake()
    {
        panel.SetActive(false);
        rerollButton.onClick.AddListener(HandleReroll);
        nextRoundButton.onClick.AddListener(mission.ContinueToNextRound);

        for (int i = 0; i < sellButtons.Length; i++)
        {
            int slot = i; // kopia: każdy przycisk musi pamiętać swój numer
            sellButtons[i].onClick.AddListener(() => HandleSell(slot));
        }
    }

    private void OnDestroy()
    {
        rerollButton.onClick.RemoveListener(HandleReroll);
        nextRoundButton.onClick.RemoveListener(mission.ContinueToNextRound);
        foreach (var button in sellButtons) button.onClick.RemoveAllListeners();
    }

    private void Start()
    {
        for (int i = 0; i < shop.OfferSize; i++)
        {
            ItemCardView card = Instantiate(cardPrefab, cardsParent);
            card.Bind(i, HandleBuy);
            card.Hide();
            cards.Add(card);
        }
    }

    private void OnEnable()
    {
        shop.OnOfferChanged += Refresh;
        inventory.OnInventoryChanged += Refresh;
        equipment.OnEquipmentChanged += Refresh;
        wallet.OnGoldChanged += HandleGoldChanged;
        GameEvents.OnRoundStarted += HandleRoundStarted;
    }

    private void OnDisable()
    {
        shop.OnOfferChanged -= Refresh;
        inventory.OnInventoryChanged -= Refresh;
        equipment.OnEquipmentChanged -= Refresh;
        wallet.OnGoldChanged -= HandleGoldChanged;
        GameEvents.OnRoundStarted -= HandleRoundStarted;
    }

    public void Open()
    {
        panel.SetActive(true);
        nextRoundButtonText.text = $"Rozpocznij rundę {mission.CurrentRoundNumber + 1}";
        Refresh();
        EventSystem.current.SetSelectedGameObject(nextRoundButton.gameObject);
    }

    private void HandleRoundStarted(int roundNumber, int totalRounds) => panel.SetActive(false);
    private void HandleBuy(int index) => shop.TryBuy(index);
    private void HandleReroll() => shop.TryReroll();
    private void HandleGoldChanged(int gold) => Refresh();

    private void HandleSell(int slot)
    {
        if (slot < equipment.Weapons.Count) shop.TrySellWeapon(equipment.Weapons[slot]);
    }

    private void Refresh()
    {
        if (!panel.activeSelf) return;

        goldText.text = $"Złoto: {wallet.Gold}";

        IReadOnlyList<ShopOffer> offer = shop.Offer;
        for (int i = 0; i < cards.Count; i++)
        {
            if (i < offer.Count)
                cards[i].Show(offer[i], wallet.Gold >= offer[i].Price, shop.CanAcquire(offer[i].Item));
            else
                cards[i].Hide();
        }

        int cost = shop.CurrentRerollCost;
        rerollButtonText.text = $"Przelosuj ({cost} złota)";
        rerollButton.interactable = wallet.Gold >= cost;

        inventoryText.text = BuildInventoryText();
        RefreshWeapons();
    }

    private void RefreshWeapons()
    {
        IReadOnlyList<WeaponBehaviour> weapons = equipment.Weapons;
        bool twoHanderEquipped = weapons.Count == 1 && weapons[0].WeaponData.handsRequired >= 2;

        for (int i = 0; i < weaponSlotTexts.Length; i++)
        {
            if (i < weapons.Count)
            {
                WeaponData data = weapons[i].WeaponData;
                string hands = data.handsRequired >= 2 ? "dwuręczna" : "jednoręczna";
                weaponSlotTexts[i].text = $"{data.itemName} ({hands})";

                sellButtons[i].gameObject.SetActive(true);
                sellButtons[i].interactable = shop.CanSell(weapons[i]);
                sellButtonTexts[i].text = $"Sprzedaj (+{shop.GetSellValue(data)})";
            }
            else
            {
                weaponSlotTexts[i].text = twoHanderEquipped ? "(zajęta przez broń dwuręczną)" : "Wolna dłoń";
                sellButtons[i].gameObject.SetActive(false);
            }
        }
    }

    private string BuildInventoryText()
    {
        if (inventory.Items.Count == 0) return "Ekwipunek: pusty";

        var sb = new StringBuilder("Ekwipunek: ");
        bool first = true;
        foreach (var entry in inventory.Items)
        {
            if (!first) sb.Append(", ");
            sb.Append(entry.Key.itemName);
            if (entry.Value > 1) sb.Append($" x{entry.Value}");
            first = false;
        }
        return sb.ToString();
    }
}