using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Danh bạ tập trung ánh xạ ID ổn định (tên Asset) sang ItemData / CropData / CropMutationData / FruitTreeData
/// phục vụ hệ thống Save/Load JSON (hoạt động cả trong Editor và bản Build).
/// </summary>
[CreateAssetMenu(fileName = "GameAssetRegistry", menuName = "SlimeGame/Core/Game Asset Registry")]
public class GameAssetRegistry : ScriptableObject
{
    public const string ResourcePath = "GameAssetRegistry";

    private static GameAssetRegistry cachedInstance;

    [Header("Danh sách dữ liệu được quét tự động bởi Setup Tool")]
    public List<ItemData> items = new List<ItemData>();
    public List<CropData> crops = new List<CropData>();
    public List<CropMutationData> mutations = new List<CropMutationData>();
    public List<FruitTreeData> fruitTrees = new List<FruitTreeData>();

    [Header("Prefab mặc định để tái tạo thế giới khi Load")]
    public GameObject defaultSoilPlotPrefab;
    public GameObject defaultTrellisPrefab;

    private Dictionary<string, ItemData> itemLookup;
    private Dictionary<string, CropData> cropLookup;
    private Dictionary<string, CropMutationData> mutationLookup;
    private Dictionary<string, FruitTreeData> fruitTreeLookup;

    public static GameAssetRegistry GetOrLoad()
    {
        if (cachedInstance == null)
            cachedInstance = Resources.Load<GameAssetRegistry>(ResourcePath);
        return cachedInstance;
    }

    public static string GetAssetId(UnityEngine.Object asset)
    {
        return asset != null ? asset.name : string.Empty;
    }

    public void RebuildLookups()
    {
        itemLookup = new Dictionary<string, ItemData>(StringComparer.OrdinalIgnoreCase);
        for (int i = 0; i < items.Count; i++)
        {
            ItemData it = items[i];
            if (it == null) continue;
            if (!string.IsNullOrEmpty(it.name)) itemLookup[it.name] = it;
            if (!string.IsNullOrEmpty(it.itemName) && !itemLookup.ContainsKey(it.itemName))
                itemLookup[it.itemName] = it;
        }

        cropLookup = new Dictionary<string, CropData>(StringComparer.OrdinalIgnoreCase);
        for (int i = 0; i < crops.Count; i++)
        {
            CropData c = crops[i];
            if (c == null) continue;
            if (!string.IsNullOrEmpty(c.name)) cropLookup[c.name] = c;
            if (!string.IsNullOrEmpty(c.cropName) && !cropLookup.ContainsKey(c.cropName))
                cropLookup[c.cropName] = c;
        }

        mutationLookup = new Dictionary<string, CropMutationData>(StringComparer.OrdinalIgnoreCase);
        for (int i = 0; i < mutations.Count; i++)
        {
            CropMutationData m = mutations[i];
            if (m == null) continue;
            if (!string.IsNullOrEmpty(m.name)) mutationLookup[m.name] = m;
            if (!string.IsNullOrEmpty(m.mutationName) && !mutationLookup.ContainsKey(m.mutationName))
                mutationLookup[m.mutationName] = m;
        }

        fruitTreeLookup = new Dictionary<string, FruitTreeData>(StringComparer.OrdinalIgnoreCase);
        for (int i = 0; i < fruitTrees.Count; i++)
        {
            FruitTreeData t = fruitTrees[i];
            if (t == null) continue;
            if (!string.IsNullOrEmpty(t.name)) fruitTreeLookup[t.name] = t;
            if (!string.IsNullOrEmpty(t.treeName) && !fruitTreeLookup.ContainsKey(t.treeName))
                fruitTreeLookup[t.treeName] = t;
        }
    }

    public ItemData FindItem(string id)
    {
        if (string.IsNullOrEmpty(id)) return null;
        if (itemLookup == null) RebuildLookups();
        return itemLookup.TryGetValue(id, out ItemData result) ? result : null;
    }

    public CropData FindCrop(string id)
    {
        if (string.IsNullOrEmpty(id)) return null;
        if (cropLookup == null) RebuildLookups();
        return cropLookup.TryGetValue(id, out CropData result) ? result : null;
    }

    public CropMutationData FindMutation(string id)
    {
        if (string.IsNullOrEmpty(id)) return null;
        if (mutationLookup == null) RebuildLookups();
        return mutationLookup.TryGetValue(id, out CropMutationData result) ? result : null;
    }

    public FruitTreeData FindFruitTree(string id)
    {
        if (string.IsNullOrEmpty(id)) return null;
        if (fruitTreeLookup == null) RebuildLookups();
        return fruitTreeLookup.TryGetValue(id, out FruitTreeData result) ? result : null;
    }
}
