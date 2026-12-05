using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ChestSlotUI : MonoBehaviour
{
    public Image backgroundImage;
    public Image iconImage;
    public TMP_Text labelText;
    public Outline rarityOutline;
    public Button clickButton;

    private int boundIndex;
    private Action<int> onSlotClicked;

    public void Bind(int index, InventorySlot slotData, Color emptyBg, Color occupiedBg, Action<int> clickCallback)
    {
        boundIndex = index;
        onSlotClicked = clickCallback;

        if (backgroundImage == null) backgroundImage = GetComponent<Image>();
        if (rarityOutline == null && backgroundImage != null)
            rarityOutline = backgroundImage.GetComponent<Outline>() ?? backgroundImage.gameObject.AddComponent<Outline>();

        bool isEmpty = slotData == null || slotData.IsEmpty || slotData.item == null;

        if (backgroundImage != null)
            backgroundImage.color = isEmpty ? emptyBg : occupiedBg;

        if (rarityOutline != null)
        {
            bool hasSpecialRarity = !isEmpty && (slotData.HasMutation || slotData.HasForgedData || slotData.HasCaughtFish);
            rarityOutline.effectColor = hasSpecialRarity ? slotData.GetRarityColor() : new Color(1f, 1f, 1f, 0.22f);
            rarityOutline.effectDistance = new Vector2(2f, -2f);
        }

        if (isEmpty)
        {
            if (iconImage != null) iconImage.enabled = false;
            if (labelText != null) labelText.text = string.Empty;
        }
        else
        {
            if (iconImage != null)
            {
                iconImage.sprite = slotData.item.icon;
                iconImage.enabled = slotData.item.icon != null;
            }

            if (labelText != null)
            {
                if (slotData.HasMutation)
                {
                    string hexColor = ColorUtility.ToHtmlStringRGB(slotData.mutationInstance.badgeColor);
                    string qtySuffix = slotData.item.isStackable ? $"\nx{slotData.amount}" : string.Empty;
                    labelText.text = $"{slotData.item.itemName}\n<color=#{hexColor}><size=78%>[{slotData.mutationInstance.mutationName}]</size></color>{qtySuffix}";
                }
                else if (slotData.HasForgedData)
                {
                    MutationRarity r = slotData.forgedData.EffectiveRarity;
                    string hexColor = MutationRarityUtility.GetHexColor(r);
                    labelText.text = $"{slotData.GetDisplayName()}\n<color=#{hexColor}><size=78%>[{MutationRarityUtility.GetDisplayName(r)}]</size></color>";
                }
                else if (slotData.HasCaughtFish)
                {
                    string hexColor = MutationRarityUtility.GetHexColor(slotData.caughtFish.rarity);
                    string qtySuffix = slotData.amount > 1 ? $" x{slotData.amount}" : string.Empty;
                    labelText.text = $"{slotData.GetDisplayName()}{qtySuffix}\n<color=#{hexColor}><size=78%>[{slotData.caughtFish.weightKg:0.##}kg]</size></color>";
                }
                else if (slotData.item.isStackable)
                {
                    labelText.text = $"{slotData.item.itemName}\nx{slotData.amount}";
                }
                else
                {
                    labelText.text = slotData.item.itemName;
                }
            }
        }

        if (clickButton != null)
        {
            clickButton.onClick.RemoveAllListeners();
            clickButton.onClick.AddListener(() => onSlotClicked?.Invoke(boundIndex));
        }
    }
}
