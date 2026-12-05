using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ShopItemRowUI : MonoBehaviour
{
    [Header("Thành phần hiển thị")]
    public Image rowBackground;
    public Image iconBackground;
    public Outline iconOutline;
    public Image iconImage;
    public TMP_Text nameText;
    public TMP_Text infoText;
    public TMP_Text priceText;

    [Header("Nút thao tác")]
    public Button actionButton;
    public TMP_Text actionButtonText;
    public Button sellAllButton;
    public TMP_Text sellAllButtonText;

    private static readonly Color DefaultRowColor = new Color(0.16f, 0.19f, 0.24f, 0.96f);
    private static readonly Color DefaultIconBgColor = new Color(0.22f, 0.25f, 0.31f, 1f);
    private static readonly Color BuyButtonColor = new Color(0.18f, 0.56f, 0.34f, 1f);
    private static readonly Color SellButtonColor = new Color(0.82f, 0.50f, 0.14f, 1f);
    private static readonly Color DisabledButtonColor = new Color(0.32f, 0.35f, 0.40f, 1f);

    public void SetupForBuy(ItemData item, bool canAfford, bool hasInventorySpace, Action onBuyClicked)
    {
        if (item == null) return;

        SetIcon(item.icon, false, Color.clear);

        if (nameText != null)
            nameText.text = item.itemName;

        if (infoText != null)
        {
            string desc = !string.IsNullOrWhiteSpace(item.description)
                ? item.description.Trim()
                : $"Loại: {item.toolType}";
            infoText.text = desc;
        }

        if (priceText != null)
        {
            string colorHex = canAfford ? "FFD147" : "FF6B6B";
            priceText.text = item.buyPrice > 0
                ? $"<color=#{colorHex}>{item.buyPrice:N0} G</color>"
                : "<color=#999999>Không bán</color>";
        }

        bool interactable = item.buyPrice > 0 && canAfford && hasInventorySpace;
        string btnLabel = item.buyPrice <= 0
            ? "Không bán"
            : (!canAfford ? "Thiếu G" : (!hasInventorySpace ? "Đầy túi" : "Mua"));

        ConfigureActionButton(btnLabel, interactable, BuyButtonColor, onBuyClicked);
        HideSellAllButton();
    }

    public void SetupForSell(InventorySlot slot, Action onSellOneClicked, Action onSellAllClicked)
    {
        if (slot == null || slot.IsEmpty || slot.item == null) return;

        bool hasMutation = slot.HasMutation;
        bool hasFish = slot.HasCaughtFish;
        bool hasForged = slot.HasForgedData;
        bool hasRarity = hasMutation || hasFish || hasForged;
        Color rarityColor = hasRarity ? slot.GetRarityColor() : Color.clear;

        SetIcon(slot.item.icon, hasRarity, rarityColor);

        if (nameText != null)
        {
            if (hasMutation)
            {
                slot.mutationInstance.EnsureQualityEvaluated();
                string rarityHex = ColorUtility.ToHtmlStringRGB(rarityColor);
                string mutHex = ColorUtility.ToHtmlStringRGB(slot.mutationInstance.badgeColor);
                nameText.text = $"<color=#{rarityHex}>[{slot.mutationInstance.GetRarityName()}]</color> {slot.item.itemName} <color=#{mutHex}>[{slot.mutationInstance.mutationName}]</color>";
            }
            else if (hasFish)
            {
                string rarityHex = ColorUtility.ToHtmlStringRGB(rarityColor);
                nameText.text = $"<color=#{rarityHex}>[{slot.caughtFish.GetRarityDisplayName()}]</color> {slot.GetDisplayName()}";
            }
            else if (hasForged)
            {
                string rarityHex = ColorUtility.ToHtmlStringRGB(rarityColor);
                nameText.text = $"<color=#{rarityHex}>[{MutationRarityUtility.GetDisplayName(slot.forgedData.EffectiveRarity)}]</color> {slot.GetDisplayName()}";
            }
            else
            {
                nameText.text = slot.item.itemName;
            }
        }

        if (infoText != null)
        {
            if (hasMutation)
            {
                MutationInstance mut = slot.mutationInstance;
                float mult = mut.GetEffectivePriceMultiplier();
                int pct = Mathf.RoundToInt(mut.qualityScore * 100f);
                infoText.text = $"SL: x{slot.amount} | Độ to x{mut.rolledScale:0.00} | Giá x{mult:0.##} | Điểm: {pct}%";
            }
            else if (hasFish)
            {
                CaughtFishInstance fish = slot.caughtFish;
                infoText.text = $"Cân nặng: {fish.weightKg:0.##} kg | Dài: {fish.lengthCm:0.#} cm | SL: x{slot.amount}";
            }
            else if (hasForged)
            {
                ForgedEquipmentInstance f = slot.forgedData;
                infoText.text = $"ST: {f.GetEffectiveDamage():0.#} | Lực: {f.GetEffectiveToolPower()} | Cường hóa: +{f.enhanceLevel}";
            }
            else
            {
                infoText.text = $"Số lượng trong túi: x{slot.amount} | Loại: {slot.item.toolType}";
            }
        }

        int unitSell = slot.GetUnitSellPrice();
        if (priceText != null)
        {
            if (hasMutation)
            {
                string rarityHex = ColorUtility.ToHtmlStringRGB(rarityColor);
                float mult = slot.mutationInstance.GetEffectivePriceMultiplier();
                priceText.text = $"<color=#{rarityHex}>+{unitSell:N0} G</color>\n<size=75%><color=#FFD147>(x{mult:0.##})</color></size>";
            }
            else if (hasRarity)
            {
                string rarityHex = ColorUtility.ToHtmlStringRGB(rarityColor);
                priceText.text = $"<color=#{rarityHex}>+{unitSell:N0} G</color>";
            }
            else
            {
                priceText.text = $"<color=#FFD147>+{unitSell:N0} G</color>";
            }
        }

        ConfigureActionButton("Bán", unitSell > 0, SellButtonColor, onSellOneClicked);

        if (sellAllButton != null)
        {
            bool showSellAll = slot.amount > 1 && unitSell > 0 && onSellAllClicked != null;
            sellAllButton.gameObject.SetActive(showSellAll);
            if (showSellAll)
            {
                if (sellAllButtonText != null)
                    sellAllButtonText.text = $"Hết (+{unitSell * slot.amount:N0}G)";
                sellAllButton.onClick.RemoveAllListeners();
                sellAllButton.onClick.AddListener(() => onSellAllClicked.Invoke());
            }
        }
    }

    private void SetIcon(Sprite sprite, bool hasRarityOutline, Color rarityColor)
    {
        if (rowBackground != null)
            rowBackground.color = DefaultRowColor;
        if (iconBackground != null)
            iconBackground.color = DefaultIconBgColor;

        if (iconImage != null)
        {
            iconImage.sprite = sprite;
            iconImage.enabled = (sprite != null);
        }

        if (iconOutline == null && iconBackground != null)
            iconOutline = iconBackground.GetComponent<Outline>();

        if (iconOutline != null)
        {
            iconOutline.enabled = hasRarityOutline;
            if (hasRarityOutline)
            {
                iconOutline.effectColor = rarityColor;
                iconOutline.useGraphicAlpha = false;
            }
        }
    }

    private void ConfigureActionButton(string label, bool interactable, Color activeColor, Action onClick)
    {
        if (actionButtonText != null)
            actionButtonText.text = label;

        if (actionButton != null)
        {
            actionButton.interactable = interactable;
            Image btnImg = actionButton.GetComponent<Image>();
            if (btnImg != null)
                btnImg.color = interactable ? activeColor : DisabledButtonColor;

            actionButton.onClick.RemoveAllListeners();
            if (interactable && onClick != null)
                actionButton.onClick.AddListener(() => onClick.Invoke());
        }
    }

    private void HideSellAllButton()
    {
        if (sellAllButton != null)
            sellAllButton.gameObject.SetActive(false);
    }
}
