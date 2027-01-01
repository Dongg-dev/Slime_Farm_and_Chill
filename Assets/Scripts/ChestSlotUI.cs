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

        bool hasSpecialRarity = !isEmpty && (slotData.HasMutation || slotData.HasForgedData || slotData.HasCaughtFish);
        Color rarityColor = hasSpecialRarity ? slotData.GetRarityColor() : Color.white;

        if (backgroundImage != null)
        {
            if (PastelSprites.Slot != null)
            {
                backgroundImage.sprite = PastelSprites.Slot;
                backgroundImage.type = Image.Type.Sliced;
                if (hasSpecialRarity)
                {
                    Color rarityPastelBg = Color.Lerp(Color.white, rarityColor, 0.18f);
                    rarityPastelBg.a = 0.97f;
                    backgroundImage.color = rarityPastelBg;
                }
                else
                {
                    backgroundImage.color = isEmpty ? new Color(0.91f, 0.87f, 0.82f, 0.65f) : new Color(0.96f, 0.93f, 0.88f, 0.96f);
                }
            }
            else
            {
                backgroundImage.color = isEmpty ? emptyBg : (hasSpecialRarity ? Color.Lerp(Color.white, rarityColor, 0.18f) : occupiedBg);
            }
        }

        if (labelText != null)
            labelText.color = PastelPalette.Ink;

        if (rarityOutline != null)
        {
            rarityOutline.effectColor = hasSpecialRarity ? rarityColor : new Color(0.49f, 0.42f, 0.37f, 0.16f);
            rarityOutline.effectDistance = new Vector2(2f, -2f);
        }

        if (iconImage == null)
        {
            Transform iconTr = transform.Find("ItemIcon");
            if (iconTr != null) iconImage = iconTr.GetComponent<Image>();
            else
            {
                GameObject iconGo = new GameObject("ItemIcon", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                iconGo.transform.SetParent(transform, false);
                iconGo.transform.SetAsFirstSibling();
                RectTransform rt = iconGo.GetComponent<RectTransform>();
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.one;
                rt.offsetMin = new Vector2(8f, 8f);
                rt.offsetMax = new Vector2(-8f, -8f);
                iconImage = iconGo.GetComponent<Image>();
                iconImage.preserveAspect = true;
                iconImage.raycastTarget = false;
            }
        }

        if (isEmpty)
        {
            if (iconImage != null) iconImage.enabled = false;
            if (labelText != null) labelText.text = string.Empty;
        }
        else
        {
            bool hasIcon = slotData.item.icon != null;
            if (iconImage != null)
            {
                iconImage.sprite = slotData.item.icon;
                iconImage.color = Color.white;
                iconImage.preserveAspect = true;
                iconImage.enabled = hasIcon;
            }

            if (labelText != null)
            {
                if (hasIcon)
                {
                    labelText.alignment = TextAlignmentOptions.BottomRight;
                    labelText.fontSize = 12.5f;
                    labelText.margin = new Vector4(3f, 2f, 5f, 3f);
                    labelText.text = slotData.item.isStackable && slotData.amount > 1 ? $"<b>x{slotData.amount}</b>" : string.Empty;
                }
                else
                {
                    labelText.alignment = TextAlignmentOptions.Center;
                    labelText.text = slotData.item.isStackable ? $"{slotData.item.itemName}\nx{slotData.amount}" : slotData.item.itemName;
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
