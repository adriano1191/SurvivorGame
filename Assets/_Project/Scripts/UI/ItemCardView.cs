using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ItemCardView : MonoBehaviour
{
    [SerializeField] private TMP_Text nameText;
    [SerializeField] private TMP_Text descriptionText;
    [SerializeField] private TMP_Text priceText;
    [SerializeField] private Image iconImage; // opcjonalne
    [SerializeField] private Button buyButton;
    [SerializeField] private TMP_Text buyButtonText;
    [SerializeField] private Color unaffordableColor = new(0.95f, 0.35f, 0.3f);

    private int index;
    private Action<int> onBuy;

    private void Awake()
    {
        buyButton.onClick.AddListener(() => onBuy?.Invoke(index));
    }

    public void Bind(int slotIndex, Action<int> onBuyCallback)
    {
        index = slotIndex;
        onBuy = onBuyCallback;
    }

    public void Show(ShopOffer offer, bool affordable, bool canAdd)
    {
        gameObject.SetActive(true);

        nameText.text = offer.Item.itemName;
        descriptionText.text = offer.Item.GetDescription();
        priceText.text = $"{offer.Price} złota";
        priceText.color = affordable || offer.Sold ? Color.white : unaffordableColor;

        if (iconImage != null)
        {
            iconImage.sprite = offer.Item.icon;
            iconImage.enabled = offer.Item.icon != null;
        }

        buyButton.interactable = !offer.Sold && affordable && canAdd;
        buyButtonText.text = offer.Sold ? "Kupione" : (!canAdd ? "Brak miejsca" : "Kup");
    }

    public void Hide()
    {
        gameObject.SetActive(false);
    }
}