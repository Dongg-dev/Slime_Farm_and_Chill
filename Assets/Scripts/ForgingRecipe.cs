using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class ForgingIngredient
{
    public ItemData item;
    [Min(1)]
    public int amount = 1;
}

[CreateAssetMenu(fileName = "NewForgingRecipe", menuName = "Farming/Forging Recipe")]
public class ForgingRecipe : ScriptableObject
{
    [Header("Thông tin Công thức")]
    public string recipeName;
    [TextArea(2, 3)]
    public string description;

    [Header("Thành phẩm")]
    public ItemData resultItem;
    [Min(1)]
    public int resultAmount = 1;

    [Header("Chi phí Vàng & Nguyên liệu")]
    [Min(0)]
    public int goldCost = 50;
    public List<ForgingIngredient> ingredients = new List<ForgingIngredient>();

    public string GetDisplayTitle()
    {
        if (!string.IsNullOrWhiteSpace(recipeName))
            return recipeName;
        return resultItem != null ? resultItem.itemName : name;
    }

    public bool HasAllIngredients(HotbarManager hotbar)
    {
        if (hotbar == null) return false;
        if (ingredients == null) return true;

        for (int i = 0; i < ingredients.Count; i++)
        {
            ForgingIngredient ing = ingredients[i];
            if (ing == null || ing.item == null) continue;
            if (hotbar.GetItemCount(ing.item) < Mathf.Max(1, ing.amount))
                return false;
        }
        return true;
    }

    public bool CanCraft(HotbarManager hotbar, EconomyManager economy, out string reason)
    {
        if (resultItem == null)
        {
            reason = "Công thức chưa có vật phẩm thành phẩm.";
            return false;
        }

        if (hotbar == null)
        {
            reason = "Không tìm thấy HotbarManager.";
            return false;
        }

        if (!HasAllIngredients(hotbar))
        {
            reason = "Thiếu nguyên liệu rèn!";
            return false;
        }

        if (goldCost > 0)
        {
            if (economy == null || !economy.HasEnoughGold(goldCost))
            {
                reason = $"Không đủ {goldCost:N0} G!";
                return false;
            }
        }

        if (!hotbar.CanAddItem(resultItem, Mathf.Max(1, resultAmount)))
        {
            reason = "Túi đồ đã đầy!";
            return false;
        }

        reason = string.Empty;
        return true;
    }
}
