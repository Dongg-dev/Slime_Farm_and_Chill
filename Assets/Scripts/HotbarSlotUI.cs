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
        if (iconImage != null) iconImage.raycastTarget = false;
        if (labelText != null) labelText.raycastTarget = false;
        EnsureBorderVisual();
        ApplyBorderColor(defaultBorderColor);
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
        EnsureBorderVisual();

        if (backgroundImage != null)
        {
            backgroundImage.color = isSelected ? selectedColor : normalColor;
            transform.localScale = isSelected ? Vector3.one * 1.1f : Vector3.one;
        }

        Color targetBorderColor = (slotData != null && !slotData.IsEmpty && (slotData.HasMutation || slotData.HasForgedData || slotData.HasCaughtFish))
            ? slotData.GetRarityColor()
            : fallbackBorderColor;
        ApplyBorderColor(targetBorderColor);

        if (slotData == null || slotData.IsEmpty)
        {
            if (iconImage != null) iconImage.enabled = false;
            if (labelText != null)
            {
                bool isHotbar = manager == null || slotIndex < manager.hotbarSize;
                labelText.text = isHotbar ? (slotIndex + 1).ToString() : string.Empty;
            }
        }
        else
        {
            if (iconImage != null)
            {
                iconImage.sprite = slotData.item.icon;
                iconImage.enabled = (slotData.item.icon != null);
            }

            if (labelText != null)
            {
                if (slotData.HasMutation)
                {
                    string hexColor = ColorUtility.ToHtmlStringRGB(slotData.mutationInstance.badgeColor);
                    string qtySuffix = slotData.item.isStackable ? $"\nx{slotData.amount}" : string.Empty;
                    labelText.text = $"{slotData.item.itemName}\n<color=#{hexColor}><size=80%>[{slotData.mutationInstance.mutationName}]</size></color>{qtySuffix}";
                }
                else if (slotData.HasForgedData)
                {
                    MutationRarity effRarity = slotData.forgedData.EffectiveRarity;
                    string hexColor = MutationRarityUtility.GetHexColor(effRarity);
                    string rarityName = MutationRarityUtility.GetDisplayName(effRarity);
                    labelText.text = $"{slotData.GetDisplayName()}\n<color=#{hexColor}><size=80%>[{rarityName}]</size></color>";
                }
                else if (slotData.HasCaughtFish)
                {
                    string hexColor = MutationRarityUtility.GetHexColor(slotData.caughtFish.rarity);
                    string rarityName = slotData.caughtFish.GetRarityDisplayName();
                    string qtySuffix = slotData.amount > 1 ? $" x{slotData.amount}" : string.Empty;
                    labelText.text = $"{slotData.GetDisplayName()}{qtySuffix}\n<color=#{hexColor}><size=80%>[{rarityName}]</size></color>";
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