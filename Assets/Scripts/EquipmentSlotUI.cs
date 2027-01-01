using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class EquipmentSlotUI : MonoBehaviour, IPointerClickHandler
{
    [Header("Cấu hình ô trang bị")]
    public EquipmentSlotType slotType = EquipmentSlotType.Hat;
    public string emptyLabel = "Mũ";

    public Image backgroundImage;
    public Image iconImage;
    public TMP_Text labelText;

    [HideInInspector] public InventoryUIController controller;
    public ItemData equippedItem;

    public bool IsEmpty => equippedItem == null;

    public void Equip(ItemData item)
    {
        equippedItem = item;
    }

    public ItemData Unequip()
    {
        ItemData prev = equippedItem;
        equippedItem = null;
        return prev;
    }

    public void UpdateUI(bool isSelected, Color normalColor, Color selectedColor)
    {
        if (backgroundImage != null)
        {
            Sprite sp = isSelected ? PastelSprites.SlotActive : PastelSprites.Slot;
            if (sp != null)
            {
                backgroundImage.sprite = sp;
                backgroundImage.type = Image.Type.Sliced;
                backgroundImage.color = isSelected
                    ? Color.white
                    : (equippedItem == null ? new Color(0.92f, 0.88f, 0.83f, 0.72f) : new Color(0.96f, 0.93f, 0.88f, 0.96f));
            }
            else
            {
                backgroundImage.color = isSelected ? selectedColor : normalColor;
            }
        }

        if (labelText != null)
            labelText.color = equippedItem == null ? PastelPalette.InkSoft : PastelPalette.Ink;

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

        if (equippedItem == null)
        {
            if (iconImage != null)
            {
                iconImage.sprite = null;
                iconImage.enabled = false;
            }
            if (labelText != null)
            {
                labelText.alignment = TextAlignmentOptions.Center;
                labelText.text = emptyLabel;
            }
        }
        else
        {
            bool hasIcon = equippedItem.icon != null;
            if (iconImage != null)
            {
                iconImage.sprite = equippedItem.icon;
                iconImage.color = Color.white;
                iconImage.preserveAspect = true;
                iconImage.enabled = hasIcon;
            }
            if (labelText != null)
                labelText.text = hasIcon ? string.Empty : equippedItem.itemName;
        }
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (controller != null)
            controller.SelectEquipmentSlot(this);
    }
}
