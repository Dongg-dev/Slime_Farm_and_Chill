using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class AlmanacItemRecord
{
    public string itemId;
    public int timesCollected;
    public MutationRarity highestRarity = MutationRarity.Common;
    public float bestFishWeightKg;
    public int firstDiscoveredDay = 1;
}

[Serializable]
public class AlmanacMutationRecord
{
    public string mutationId;
    public string mutationName;
    public int timesFound;
    public MutationRarity highestRarity = MutationRarity.Uncommon;
    public float bestScale = 1f;
}

[Serializable]
public class SavedAlmanacData
{
    public List<AlmanacItemRecord> items = new List<AlmanacItemRecord>();
    public List<AlmanacMutationRecord> mutations = new List<AlmanacMutationRecord>();
    public List<int> claimedMilestonePercents = new List<int>();
}

/// <summary>
/// Sổ Tay Bách Khoa Toàn Thư (Almanac / Collection Book):
/// Tự động ghi nhận Nông sản, Cá (kèm kỷ lục cân nặng kg), Quặng, Vật liệu và các Biến thể Đột Biến hiếm đã khám phá.
/// Thưởng Vàng tự động khi đạt các mốc hoàn thành 25% / 50% / 75% / 100%.
/// </summary>
public class CollectionAlmanacManager : MonoBehaviour
{
    public static CollectionAlmanacManager Instance { get; private set; }

    public List<AlmanacItemRecord> discoveredItems = new List<AlmanacItemRecord>();
    public List<AlmanacMutationRecord> discoveredMutations = new List<AlmanacMutationRecord>();
    public List<int> claimedMilestones = new List<int>();

    public event Action OnAlmanacUpdated;

    private readonly Dictionary<string, AlmanacItemRecord> itemMap = new Dictionary<string, AlmanacItemRecord>(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, AlmanacMutationRecord> mutationMap = new Dictionary<string, AlmanacMutationRecord>(StringComparer.OrdinalIgnoreCase);
    private HotbarManager boundHotbar;

    private static readonly int[] MilestonePercents = { 25, 50, 75, 100 };
    private static readonly int[] MilestoneGoldRewards = { 300, 700, 1500, 3500 };

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        RebuildDictionaries();
    }

    void OnEnable()
    {
        SoilPlot.OnAnyCropHarvested += HandleCropHarvested;
        BindHotbar();
    }

    void Start()
    {
        BindHotbar();
        ScanInitialInventorySilently();
    }

    void OnDisable()
    {
        SoilPlot.OnAnyCropHarvested -= HandleCropHarvested;
        if (boundHotbar != null)
        {
            boundHotbar.OnItemAddedDetailed -= HandleItemAddedDetailed;
            boundHotbar = null;
        }
    }

    void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    void Update()
    {
        if (boundHotbar == null)
            BindHotbar();
    }

    public bool IsItemDiscovered(string itemId) => !string.IsNullOrEmpty(itemId) && itemMap.ContainsKey(itemId);
    public bool TryGetItemRecord(string itemId, out AlmanacItemRecord rec) => itemMap.TryGetValue(itemId ?? string.Empty, out rec);
    public bool TryGetMutationRecord(string mutationId, out AlmanacMutationRecord rec) => mutationMap.TryGetValue(mutationId ?? string.Empty, out rec);

    public int GetTotalTrackableEntries()
    {
        GameAssetRegistry reg = GameAssetRegistry.GetOrLoad();
        if (reg == null) return Mathf.Max(1, discoveredItems.Count + discoveredMutations.Count);

        int count = 0;
        for (int i = 0; i < reg.items.Count; i++)
        {
            if (IsTrackableCollectible(reg.items[i])) count++;
        }
        count += reg.mutations.Count;
        return Mathf.Max(1, count);
    }

    public int GetDiscoveredTrackableCount()
    {
        GameAssetRegistry reg = GameAssetRegistry.GetOrLoad();
        if (reg == null) return discoveredItems.Count + discoveredMutations.Count;

        int count = 0;
        for (int i = 0; i < reg.items.Count; i++)
        {
            ItemData it = reg.items[i];
            if (IsTrackableCollectible(it) && IsItemDiscovered(GameAssetRegistry.GetAssetId(it)))
                count++;
        }
        for (int i = 0; i < reg.mutations.Count; i++)
        {
            CropMutationData m = reg.mutations[i];
            if (m != null && mutationMap.ContainsKey(GameAssetRegistry.GetAssetId(m)))
                count++;
        }
        return count;
    }

    public float GetCompletionPercent()
    {
        return Mathf.Clamp01((float)GetDiscoveredTrackableCount() / GetTotalTrackableEntries()) * 100f;
    }

    public static bool IsTrackableCollectible(ItemData item)
    {
        if (item == null) return false;
        if (item.name.IndexOf("Test", StringComparison.OrdinalIgnoreCase) >= 0) return false;
        if (item.name.IndexOf("Demo", StringComparison.OrdinalIgnoreCase) >= 0) return false;
        return item.toolType == ToolType.Fish
            || item.toolType == ToolType.Ore
            || (item.toolType == ToolType.Hand && (item.isConsumable || item.sellPrice > 0));
    }

    public void RecordItemDiscovery(ItemData item, int amount, MutationInstance mut, CaughtFishInstance fish, bool notifyToast = true)
    {
        if (item == null || amount <= 0) return;

        string id = GameAssetRegistry.GetAssetId(item);
        if (string.IsNullOrEmpty(id)) return;

        bool isNew = !itemMap.TryGetValue(id, out AlmanacItemRecord rec);
        if (isNew)
        {
            int day = SeasonWeatherManager.Instance != null ? SeasonWeatherManager.Instance.currentDay : 1;
            rec = new AlmanacItemRecord
            {
                itemId = id,
                timesCollected = 0,
                highestRarity = MutationRarity.Common,
                bestFishWeightKg = 0f,
                firstDiscoveredDay = day
            };
            discoveredItems.Add(rec);
            itemMap[id] = rec;
        }

        rec.timesCollected += amount;

        if (mut != null && mut.IsValid)
        {
            MutationRarity r = mut.GetEffectiveRarity();
            if ((int)r > (int)rec.highestRarity) rec.highestRarity = r;
            RecordMutationDiscovery(mut, notifyToast);
        }

        bool newFishRecord = false;
        if (fish != null && fish.IsValid)
        {
            if ((int)fish.rarity > (int)rec.highestRarity)
                rec.highestRarity = fish.rarity;
            if (fish.weightKg > rec.bestFishWeightKg + 0.005f)
            {
                newFishRecord = rec.bestFishWeightKg > 0.01f;
                rec.bestFishWeightKg = fish.weightKg;
            }
        }

        if (notifyToast && isNew && IsTrackableCollectible(item))
            ShowToast($"Bách Khoa mới: {item.itemName}!");
        else if (notifyToast && newFishRecord)
            ShowToast($"Kỷ lục mới! {item.itemName} — {rec.bestFishWeightKg:0.##} kg!");

        if (notifyToast)
            CheckMilestones();

        OnAlmanacUpdated?.Invoke();
    }

    public void RecordMutationDiscovery(MutationInstance mut, bool notifyToast = true)
    {
        if (mut == null || !mut.IsValid) return;

        string mutId = mut.sourceData != null ? GameAssetRegistry.GetAssetId(mut.sourceData) : mut.mutationName;
        if (string.IsNullOrEmpty(mutId)) return;

        bool isNew = !mutationMap.TryGetValue(mutId, out AlmanacMutationRecord rec);
        if (isNew)
        {
            rec = new AlmanacMutationRecord
            {
                mutationId = mutId,
                mutationName = string.IsNullOrEmpty(mut.mutationName) ? mutId : mut.mutationName,
                timesFound = 0,
                highestRarity = mut.GetEffectiveRarity(),
                bestScale = mut.rolledScale
            };
            discoveredMutations.Add(rec);
            mutationMap[mutId] = rec;
        }

        rec.timesFound++;
        MutationRarity r = mut.GetEffectiveRarity();
        if ((int)r > (int)rec.highestRarity) rec.highestRarity = r;
        if (mut.rolledScale > rec.bestScale) rec.bestScale = mut.rolledScale;

        if (notifyToast && isNew)
            ShowToast($"Khám phá Đột Biến mới: {rec.mutationName}!");
    }

    public SavedAlmanacData ExportSaveData()
    {
        SavedAlmanacData data = new SavedAlmanacData();
        for (int i = 0; i < discoveredItems.Count; i++)
        {
            AlmanacItemRecord r = discoveredItems[i];
            data.items.Add(new AlmanacItemRecord
            {
                itemId = r.itemId,
                timesCollected = r.timesCollected,
                highestRarity = r.highestRarity,
                bestFishWeightKg = r.bestFishWeightKg,
                firstDiscoveredDay = r.firstDiscoveredDay
            });
        }
        for (int i = 0; i < discoveredMutations.Count; i++)
        {
            AlmanacMutationRecord m = discoveredMutations[i];
            data.mutations.Add(new AlmanacMutationRecord
            {
                mutationId = m.mutationId,
                mutationName = m.mutationName,
                timesFound = m.timesFound,
                highestRarity = m.highestRarity,
                bestScale = m.bestScale
            });
        }
        data.claimedMilestonePercents = new List<int>(claimedMilestones);
        return data;
    }

    public void RestoreFromSave(SavedAlmanacData data)
    {
        discoveredItems.Clear();
        discoveredMutations.Clear();
        claimedMilestones.Clear();

        if (data != null)
        {
            if (data.items != null) discoveredItems.AddRange(data.items);
            if (data.mutations != null) discoveredMutations.AddRange(data.mutations);
            if (data.claimedMilestonePercents != null) claimedMilestones.AddRange(data.claimedMilestonePercents);
        }

        RebuildDictionaries();
        OnAlmanacUpdated?.Invoke();
    }

    private void CheckMilestones()
    {
        float pct = GetCompletionPercent();
        for (int i = 0; i < MilestonePercents.Length; i++)
        {
            int threshold = MilestonePercents[i];
            if (pct >= threshold && !claimedMilestones.Contains(threshold))
            {
                claimedMilestones.Add(threshold);
                int gold = MilestoneGoldRewards[i];
                if (EconomyManager.Instance != null)
                    EconomyManager.Instance.AddGold(gold);
                AudioManager.Play(SoundId.MutationSparkle, 0.9f, 0.02f);
                ShowToast($"Đạt mốc Bách Khoa {threshold}%! Thưởng +{gold:N0} G!");
            }
        }
    }

    private void RebuildDictionaries()
    {
        itemMap.Clear();
        for (int i = 0; i < discoveredItems.Count; i++)
        {
            AlmanacItemRecord r = discoveredItems[i];
            if (r != null && !string.IsNullOrEmpty(r.itemId))
                itemMap[r.itemId] = r;
        }

        mutationMap.Clear();
        for (int i = 0; i < discoveredMutations.Count; i++)
        {
            AlmanacMutationRecord m = discoveredMutations[i];
            if (m != null && !string.IsNullOrEmpty(m.mutationId))
                mutationMap[m.mutationId] = m;
        }
    }

    private void BindHotbar()
    {
        if (boundHotbar != null) return;
        boundHotbar = FindAnyObjectByType<HotbarManager>();
        if (boundHotbar != null)
        {
            boundHotbar.OnItemAddedDetailed -= HandleItemAddedDetailed;
            boundHotbar.OnItemAddedDetailed += HandleItemAddedDetailed;
        }
    }

    private void ScanInitialInventorySilently()
    {
        if (boundHotbar == null || boundHotbar.slots == null) return;
        for (int i = 0; i < boundHotbar.slots.Count; i++)
        {
            InventorySlot s = boundHotbar.slots[i];
            if (s != null && !s.IsEmpty)
                RecordItemDiscovery(s.item, s.amount, s.mutationInstance, s.caughtFish, notifyToast: false);
        }
    }

    private void HandleItemAddedDetailed(
        ItemData item,
        int amount,
        MutationInstance mut,
        ForgedEquipmentInstance forged,
        CaughtFishInstance fish)
    {
        RecordItemDiscovery(item, amount, mut, fish, notifyToast: true);
    }

    private void HandleCropHarvested(CropData crop, MutationInstance mut, int amount)
    {
        if (mut != null && mut.IsValid)
            RecordMutationDiscovery(mut, notifyToast: true);
    }

    private static void ShowToast(string msg)
    {
        if (PauseSettingsUI.Instance != null)
            PauseSettingsUI.Instance.ShowToast(msg);
        else if (PlayerHUDController.Instance != null)
            PlayerHUDController.Instance.ShowWarning(msg);
    }
}
