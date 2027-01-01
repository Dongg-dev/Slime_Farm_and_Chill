using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

public class HotbarSlotUI : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IDropHandler, IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler
{
    public static int HoveredSlotIndex { get; private set; } = -1;
    public Image backgroundImage;
    public Image iconImage;
    public TMP_Text labelText; // Hiện tên hoặc số lượng

    [Header("Viền Phẩm Chất (Rarity Border)")]
    public Image borderImage;
    public Outline borderOutline;
    public Color defaultBorderColor = new Color(1f, 1f, 1f, 0.25f);

    [HideInInspector] public int slotIndex;
    [HideInInspector] public HotbarManager manager;

    private static int draggedSlotIndex = -1;
    private static GameObject dragGhostObj;

    void Awake()
    {
        if (backgroundImage == null) backgroundImage = GetComponent<Image>();
        EnsureIconVisual();
        if (iconImage != null) iconImage.raycastTarget = false;
        if (labelText != null) labelText.raycastTarget = false;
        EnsureBorderVisual();
        ApplyBorderColor(defaultBorderColor);
    }

    private void EnsureIconVisual()
    {
        if (iconImage == null)
        {
            Transform iconTr = transform.Find("ItemIcon");
            if (iconTr != null)
                iconImage = iconTr.GetComponent<Image>();
        }

        if (iconImage == null)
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
            iconImage.enabled = false;
        }
    }

    private void EnsureBorderVisual()
    {
        if (borderImage == null)
        {
            Transform borderTr = transform.Find("RarityBorder");
            if (borderTr != null)
                borderImage = borderTr.GetComponent<Image>();
        }

        if (borderImage != null)
            borderImage.raycastTarget = false;

        if (borderImage == null && borderOutline == null && backgroundImage != null)
        {
            borderOutline = backgroundImage.GetComponent<Outline>();
            if (borderOutline == null)
                borderOutline = backgroundImage.gameObject.AddComponent<Outline>();

            borderOutline.effectDistance = new Vector2(3f, -3f);
            borderOutline.useGraphicAlpha = false;
        }
    }

    private void ApplyBorderColor(Color color)
    {
        if (borderImage != null)
            borderImage.color = color;

        if (borderOutline != null)
            borderOutline.effectColor = color;
    }

    void OnDisable()
    {
        if (HoveredSlotIndex == slotIndex)
            HoveredSlotIndex = -1;

        if (draggedSlotIndex == slotIndex)
        {
            draggedSlotIndex = -1;
            DestroyDragGhost();
        }
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        HoveredSlotIndex = slotIndex;
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (HoveredSlotIndex == slotIndex)
            HoveredSlotIndex = -1;
    }

    public void UpdateUI(InventorySlot slotData, bool isSelected, Color normalColor, Color selectedColor)
    {
        UpdateUI(slotData, isSelected, normalColor, selectedColor, defaultBorderColor);
    }

    public void UpdateUI(InventorySlot slotData, bool isSelected, Color normalColor, Color selectedColor, Color fallbackBorderColor)
    {
        if (backgroundImage == null) backgroundImage = GetComponent<Image>();
        EnsureIconVisual();
        EnsureBorderVisual();

        bool isEmpty = slotData == null || slotData.IsEmpty;
        bool hasSpecialRarity = !isEmpty && (slotData.HasMutation || slotData.HasForgedData || slotData.HasCaughtFish);
        Color rarityColor = hasSpecialRarity ? slotData.GetRarityColor() : Color.white;

        if (backgroundImage != null)
        {
            Sprite activeSp = PastelSprites.SlotActive;
            Sprite normalSp = PastelSprites.Slot;
            if (activeSp != null && normalSp != null)
            {
                backgroundImage.sprite = isSelected ? activeSp : normalSp;
                backgroundImage.type = Image.Type.Sliced;

                Color occupiedCream = new Color(0.96f, 0.93f, 0.88f, 0.96f);
                Color emptyCream = new Color(0.91f, 0.87f, 0.82f, 0.65f);
                // Pha nền pastel dịu theo màu phẩm chất giống ô chi tiết (ảnh 2)!
                Color rarityPastelBg = Color.Lerp(Color.white, rarityColor, 0.18f);
                rarityPastelBg.a = 0.97f;

                if (isSelected)
                    backgroundImage.color = hasSpecialRarity ? Color.Lerp(Color.white, rarityColor, 0.12f) : Color.white;
                else if (hasSpecialRarity)
                    backgroundImage.color = rarityPastelBg;
                else
                    backgroundImage.color = isEmpty ? emptyCream : occupiedCream;
            }
            else
            {
                backgroundImage.color = isSelected ? selectedColor : (hasSpecialRarity ? Color.Lerp(Color.white, rarityColor, 0.18f) : normalColor);
            }
            transform.localScale = isSelected ? Vector3.one * 1.10f : Vector3.one;
        }

        if (labelText != null)
            labelText.color = isEmpty ? PastelPalette.InkSoft : PastelPalette.Ink;

        Color targetBorderColor = hasSpecialRarity
            ? rarityColor
            : (isSelected ? PastelPalette.Honey : new Color(0.49f, 0.42f, 0.37f, 0.18f));
        ApplyBorderColor(targetBorderColor);

        if (slotData == null || slotData.IsEmpty)
        {
            if (iconImage != null) iconImage.enabled = false;
            if (labelText != null)
            {
                bool isHotbar = manager == null || slotIndex < manager.hotbarSize;
                labelText.alignment = TextAlignmentOptions.Center;
                labelText.fontSize = 13f;
                labelText.text = isHotbar ? (slotIndex + 1).ToString() : string.Empty;
            }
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
                    // Khi có icon: hiện badge số lượng / phẩm chất / cân nặng gọn gàng ở góc dưới-phải giống bản mẫu HTML!
                    labelText.alignment = TextAlignmentOptions.BottomRight;
                    labelText.fontSize = 12.5f;
                    labelText.margin = new Vector4(3f, 2f, 5f, 3f);

                    if (slotData.HasMutation)
                    {
                        labelText.text = (slotData.item.isStackable && slotData.amount > 1) ? $"<b>x{slotData.amount}</b>" : string.Empty;
                    }
                    else if (slotData.HasForgedData)
                    {
                        labelText.text = slotData.forgedData.enhanceLevel > 0 ? $"<b><color=#2E9E6E>+{slotData.forgedData.enhanceLevel}</color></b>" : string.Empty;
                    }
                    else if (slotData.HasCaughtFish)
                    {
                        labelText.text = $"<b>{slotData.caughtFish.weightKg:0.#}kg</b>";
                    }
                    else if (slotData.item.isStackable && slotData.amount > 1)
                    {
                        labelText.text = $"<b>x{slotData.amount}</b>";
                    }
                    else
                    {
                        labelText.text = string.Empty;
                    }
                }
                else
                {
                    labelText.alignment = TextAlignmentOptions.Center;
                    labelText.fontSize = 11.5f;
                    labelText.margin = Vector4.zero;
                    labelText.text = slotData.item.isStackable
                        ? $"{slotData.item.itemName}\nx{slotData.amount}"
                        : slotData.item.itemName;
                }
            }
        }
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (manager == null || slotIndex < 0 || slotIndex >= manager.slots.Count || manager.slots[slotIndex].IsEmpty)
            return;

        draggedSlotIndex = slotIndex;
        CreateDragGhost(manager.slots[slotIndex], eventData.position);
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (dragGhostObj != null)
            dragGhostObj.transform.position = eventData.position;
    }

    public void OnDrop(PointerEventData eventData)
    {
        if (manager == null || draggedSlotIndex == -1 || draggedSlotIndex == slotIndex)
            return;

        manager.SwapSlots(draggedSlotIndex, slotIndex);
        manager.NotifySlotClicked(slotIndex);
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        draggedSlotIndex = -1;
        DestroyDragGhost();
    }

    private void CreateDragGhost(InventorySlot slotData, Vector2 screenPos)
    {
        DestroyDragGhost();

        Canvas rootCanvas = GetComponentInParent<Canvas>();
        if (rootCanvas == null || slotData == null || slotData.IsEmpty) return;

        dragGhostObj = new GameObject("DragGhost", typeof(RectTransform));
        dragGhostObj.transform.SetParent(rootCanvas.transform, false);
        dragGhostObj.transform.SetAsLastSibling();
        dragGhostObj.transform.position = screenPos;

        RectTransform rt = dragGhostObj.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(82f, 82f);

        Image bg = dragGhostObj.AddComponent<Image>();
        bg.color = new Color(0.15f, 0.18f, 0.24f, 0.85f);
        bg.raycastTarget = false;

        if (slotData.HasMutation)
        {
            Outline ghostOutline = dragGhostObj.AddComponent<Outline>();
            ghostOutline.effectColor = slotData.mutationInstance.GetRarityColor();
            ghostOutline.effectDistance = new Vector2(3f, -3f);
            ghostOutline.useGraphicAlpha = false;
        }

        if (slotData.item.icon != null)
        {
            GameObject iconObj = new GameObject("Icon", typeof(RectTransform));
            iconObj.transform.SetParent(dragGhostObj.transform, false);
            RectTransform iconRt = iconObj.GetComponent<RectTransform>();
            iconRt.anchorMin = Vector2.zero;
            iconRt.anchorMax = Vector2.one;
            iconRt.offsetMin = new Vector2(8f, 8f);
            iconRt.offsetMax = new Vector2(-8f, -8f);
            Image img = iconObj.AddComponent<Image>();
            img.sprite = slotData.item.icon;
            img.preserveAspect = true;
            img.raycastTarget = false;
        }

        GameObject txtObj = new GameObject("Label", typeof(RectTransform));
        txtObj.transform.SetParent(dragGhostObj.transform, false);
        RectTransform txtRt = txtObj.GetComponent<RectTransform>();
        txtRt.anchorMin = Vector2.zero;
        txtRt.anchorMax = Vector2.one;
        txtRt.offsetMin = new Vector2(4f, 4f);
        txtRt.offsetMax = new Vector2(-4f, -4f);
        TextMeshProUGUI tmp = txtObj.AddComponent<TextMeshProUGUI>();
        tmp.text = slotData.item.isStackable ? $"{slotData.GetDisplayName()}\nx{slotData.amount}" : slotData.GetDisplayName();
        tmp.fontSize = 12f;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = Color.white;
        tmp.raycastTarget = false;
    }

    private static void DestroyDragGhost()
    {
        if (dragGhostObj != null)
        {
            Destroy(dragGhostObj);
            dragGhostObj = null;
        }
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (manager != null)
            manager.NotifySlotClicked(slotIndex);
    }
}