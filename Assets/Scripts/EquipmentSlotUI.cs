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
            backgroundImage.color = isSelected ? selectedColor : normalColor;

        if (equippedItem == null)
        {
            if (iconImage != null)
            {
                iconImage.sprite = null;
                iconImage.enabled = false;
            }
            if (labelText != null)
                labelText.text = emptyLabel;
        }
        else
        {
            if (iconImage != null)
            {
                iconImage.sprite = equippedItem.icon;
                iconImage.enabled = (equippedItem.icon != null);
            }
            if (labelText != null)
                labelText.text = equippedItem.itemName;
        }
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (controller != null)
            controller.SelectEquipmentSlot(this);
    }
}
