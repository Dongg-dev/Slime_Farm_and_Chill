using System;
using System.Collections.Generic;
using UnityEngine;

public enum CraftingCategory
{
    Utility,    // Tiện ích
    Building,   // Xây nhà
    Decoration  // Trang trí
}

[Serializable]
public class IngredientRequirement
{
    public ItemData item;
    [Min(1)]
    public int amount = 1;
}

[CreateAssetMenu(fileName = "NewCraftingRecipe", menuName = "Crafting/Crafting Recipe")]
public class CraftingRecipe : ScriptableObject
{
    [Header("Thông tin Công thức")]
    public string recipeName;
    public CraftingCategory category = CraftingCategory.Utility;
    [TextArea(2, 4)]
    public string description;
    [Tooltip("Bật để có thể mở chế tạo nhanh bằng phím C mà không cần đứng cạnh Bàn Chế Tạo")]
    public bool isBasicRecipe = true;

    [Header("Nguyên liệu Yêu cầu")]
    public List<IngredientRequirement> ingredients = new List<IngredientRequirement>();

    [Header("Thành phẩm")]
    public ItemData resultItem;
    [Min(1)]
    public int resultAmount = 1;

    public string GetDisplayName()
    {
        if (!string.IsNullOrWhiteSpace(recipeName))
            return recipeName;
        return resultItem != null && !string.IsNullOrWhiteSpace(resultItem.itemName)
            ? resultItem.itemName
            : name;
    }

    public string GetDisplayDescription()
    {
        if (!string.IsNullOrWhiteSpace(description))
            return description;
        if (resultItem != null)
        {
            string desc = resultItem.GetDisplayDescription(null, false);
            if (!string.IsNullOrWhiteSpace(desc))
                return desc;
        }
        return "Vật phẩm chế tạo từ nguyên liệu thu thập.";
    }

    public bool CanCraft(HotbarManager inventory)
    {
        return CanCraft(inventory, out _);
    }

    public bool CanCraft(HotbarManager inventory, out string failReason)
    {
        failReason = string.Empty;
        if (inventory == null)
        {
            failReason = "Không tìm thấy túi đồ!";
            return false;
        }

        if (resultItem == null || resultAmount <= 0)
        {
            failReason = "Công thức chưa có thành phẩm hợp lệ!";
            return false;
        }

        // Gộp tổng số lượng theo từng ItemData để tránh đếm thiếu nếu công thức lặp cùng 1 loại
        Dictionary<ItemData, int> aggregated = BuildAggregatedRequirements();
        foreach (KeyValuePair<ItemData, int> kv in aggregated)
        {
            if (kv.Key == null)
            {
                failReason = "Công thức có nguyên liệu trống!";
                return false;
            }

            int owned = inventory.GetItemCount(kv.Key);
            if (owned < kv.Value)
            {
                failReason = $"Thiếu {kv.Key.itemName} ({owned}/{kv.Value})!";
                return false;
            }
        }

        int outCount = Mathf.Max(1, resultAmount);
        if (!inventory.CanAddItem(resultItem, outCount) && !WillConsumptionFreeEnoughSpace(inventory, aggregated, resultItem, outCount))
        {
            failReason = "Túi đồ đã đầy!";
            return false;
        }

        return true;
    }

    public bool ConsumeAndCraft(HotbarManager inventory)
    {
        if (!CanCraft(inventory, out _))
            return false;

        Dictionary<ItemData, int> aggregated = BuildAggregatedRequirements();
        foreach (KeyValuePair<ItemData, int> kv in aggregated)
        {
            if (!inventory.ConsumeItemByData(kv.Key, kv.Value))
                return false;
        }

        int outCount = Mathf.Max(1, resultAmount);
        if (!inventory.AddItem(resultItem, outCount))
        {
            // Khôi phục lại nguyên liệu nếu túi đồ bất ngờ hết chỗ
            foreach (KeyValuePair<ItemData, int> kv in aggregated)
                inventory.AddItem(kv.Key, kv.Value);
            return false;
        }

        Debug.Log($"Đã chế tạo thành công +{outCount} {resultItem.itemName}!");
        return true;
    }

    private Dictionary<ItemData, int> BuildAggregatedRequirements()
    {
        var map = new Dictionary<ItemData, int>();
        if (ingredients == null) return map;

        for (int i = 0; i < ingredients.Count; i++)
        {
            IngredientRequirement req = ingredients[i];
            if (req == null) continue;
            if (req.item == null)
            {
                if (!map.ContainsKey(null))
                    map.Add(null, 0);
                continue;
            }

            int need = Mathf.Max(1, req.amount);
            if (map.TryGetValue(req.item, out int cur))
                map[req.item] = cur + need;
            else
                map.Add(req.item, need);
        }

        return map;
    }

    private static bool WillConsumptionFreeEnoughSpace(
        HotbarManager inventory,
        Dictionary<ItemData, int> aggregated,
        ItemData outItem,
        int outCount)
    {
        if (inventory == null || inventory.slots == null || outItem == null) return false;

        int freedSlots = 0;
        foreach (KeyValuePair<ItemData, int> kv in aggregated)
        {
            int rem = kv.Value;
            for (int i = 0; i < inventory.slots.Count && rem > 0; i++)
            {
                InventorySlot s = inventory.slots[i];
                if (s == null || s.IsEmpty || s.item != kv.Key) continue;
                if (s.amount <= rem)
                {
                    rem -= s.amount;
                    freedSlots++;
                }
                else
                {
                    rem = 0;
                }
            }
        }

        int neededSlots = outItem.isStackable ? 1 : outCount;
        return freedSlots >= neededSlots;
    }
}
