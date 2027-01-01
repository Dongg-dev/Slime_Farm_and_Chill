using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

#region Save Data DTOs
[Serializable]
public class SaveSlotMetadata
{
    public int saveVersion = 1;
    public int slotIndex = 1;
    public string savedAtIso = string.Empty;
    public string sceneName = string.Empty;
    public int day = 1;
    public Season season = Season.Spring;
    public WeatherType weather = WeatherType.Sunny;
    public float hour = 6f;
    public int gold = 0;

    // Hồ sơ Đảo Ngẫu Nhiên (0 = map tĩnh truyền thống)
    public string islandName = string.Empty;
    public int islandSeed = 0;
    public IslandBiome islandBiome = IslandBiome.Meadow;
}

[Serializable]
public class SavedMutationData
{
    public bool hasValue;
    public string sourceDataId;
    public string mutationName;
    public CropMutationType mutationType;
    public Color badgeColor = Color.yellow;
    public float rolledScale = 1f;
    public int fixedHarvestAmount;
    public float yieldScaleMultiplier = 1f;
    public int bonusYieldAmount;
    public float sellScaleMultiplier = 1f;
    public float rolledPriceMultiplier = 1f;
    public int finalSellValue;
    public float finalNutrition;
    public float finalHealAmount;
    public float qualityScore;
    public MutationRarity rarity = MutationRarity.Common;
    public List<RolledMutationEffect> effects = new List<RolledMutationEffect>();
}

[Serializable]
public class SavedInventorySlot
{
    public int index;
    public string itemId;
    public int amount;
    public SavedMutationData mutation;
    public bool hasForged;
    public ForgedEquipmentInstance forgedData;
    public bool hasFish;
    public CaughtFishInstance caughtFish;
}

[Serializable]
public class SavedFertilizer
{
    public FertilizerType type;
    public float expMultiplier = 1f;
    public float mutationChanceBonus;
    public bool hasDuration;
    public float remainingHours;
}

[Serializable]
public class SavedSoilPlot
{
    public Vector3 position;
    public Quaternion rotation;
    public Vector3 scale = Vector3.one;
    public bool isWatered;
    public float waterRemainingHours;
    public bool hasTrellis;
    public bool isPlanted;
    public string cropDataId;
    public string sourceSeedItemId;
    public int currentStage;
    public float currentExp;
    public bool isRegrowing;
    public string currentMutationId;
    public SavedMutationData mutationInstance;
    public List<SavedFertilizer> fertilizers = new List<SavedFertilizer>();
}

[Serializable]
public class SavedFruitSlot
{
    public bool hasFruit;
    public string mutationDataId;
    public SavedMutationData mutationInstance;
}

[Serializable]
public class SavedFruitTree
{
    public Vector3 position;
    public Quaternion rotation;
    public string fruitTreeDataId;
    public int currentStage;
    public float currentExp;
    public float fruitTimerHours;
    public List<SavedFruitSlot> fruitSlots = new List<SavedFruitSlot>();
}

[Serializable]
public class SavedChestData
{
    public string hierarchyPath;
    public string chestTitle;
    public int slotCapacity;
    public List<SavedInventorySlot> slots = new List<SavedInventorySlot>();
}

[Serializable]
public class SavedBuildingData
{
    public string sourceItemId;
    public Vector3 position;
    public Quaternion rotation;
    public Vector3 scale = Vector3.one;
    public bool hasChest;
    public SavedChestData chestData;
}

[Serializable]
public class GameSaveData
{
    public SaveSlotMetadata meta = new SaveSlotMetadata();
    public WeatherType tomorrowWeather = WeatherType.Sunny;

    // Player
    public Vector3 playerPosition;
    public float playerRotationY;
    public float currentHP = 100f;
    public float maxHP = 100f;
    public float currentStamina = 100f;
    public float maxStamina = 100f;

    // Inventory & Equipment
    public int selectedHotbarIndex = 0;
    public int totalInventorySlots = 18;
    public List<SavedInventorySlot> inventorySlots = new List<SavedInventorySlot>();
    public string equippedHatId;
    public string equippedShirtId;
    public string equippedPantsId;
    public string equippedAccessoryId;

    // World entities
    public List<SavedSoilPlot> soilPlots = new List<SavedSoilPlot>();
    public List<SavedFruitTree> fruitTrees = new List<SavedFruitTree>();
    public List<SavedBuildingData> buildings = new List<SavedBuildingData>();
    public List<SavedChestData> sceneChests = new List<SavedChestData>();

    // Phase 2 Progression (Skills, Quests, Almanac)
    public List<SkillProgress> skills = new List<SkillProgress>();
    public SavedQuestData questData = new SavedQuestData();
    public SavedAlmanacData almanacData = new SavedAlmanacData();

    // Phase 3 World (Tamed Slimes & Villager Friendship & Recruited Island Settlers)
    public List<SavedFarmSlime> tamedSlimes = new List<SavedFarmSlime>();
    public List<SavedVillagerState> villagers = new List<SavedVillagerState>();
    public List<string> recruitedSettlerIds = new List<string>();
    public int slimeSanctuaryMaxCapacity = 6;
}
#endregion

/// <summary>
/// Hệ thống Lưu / Tải JSON nhiều slot (1..3 + Autosave slot 0).
/// Lưu toàn bộ trạng thái Thời gian/Mùa/Thời tiết, Tiền, Nhân vật, Túi đồ (+đột biến/rèn/cá),
/// Ô đất trồng, Cây ăn quả, Công trình xây dựng và Rương chứa đồ.
/// </summary>
public class SaveSystem : MonoBehaviour
{
    public static SaveSystem Instance { get; private set; }

    public const int AutosaveSlot = 0;
    public const int MaxManualSlots = 3;

    [Header("Cấu hình Save/Load")]
    public GameAssetRegistry assetRegistry;
    public bool enableQuickSaveHotkeys = true;
    public KeyCode quickSaveKey = KeyCode.F5;
    public KeyCode quickLoadKey = KeyCode.F9;
    public int activeSaveSlot = 1;

    public event Action<int, SaveSlotMetadata> OnGameSaved;
    public event Action<int, SaveSlotMetadata> OnGameLoaded;

    public string SaveDirectoryPath => Path.Combine(Application.persistentDataPath, "Saves");

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        EnsureRegistry();
    }

    void Start()
    {
        if (SceneBootContext.ConsumePendingLoadSlot(out int slotToLoad))
            StartCoroutine(LoadPendingSlotNextFrame(slotToLoad));
    }

    private System.Collections.IEnumerator LoadPendingSlotNextFrame(int slotIndex)
    {
        yield return null;
        if (LoadGame(slotIndex))
        {
            string label = slotIndex == AutosaveSlot ? "Autosave" : $"Slot {slotIndex}";
            ShowToast($"Chào mừng trở lại! Đã tải bản lưu ({label}).");
        }
    }

    void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    void Update()
    {
        if (!enableQuickSaveHotkeys) return;
        if (GameStateManager.GameplayBlocked) return;

        if (Input.GetKeyDown(quickSaveKey))
        {
            bool ok = SaveGame(Mathf.Clamp(activeSaveSlot, 1, MaxManualSlots));
            if (ok)
                ShowToast($"Đã lưu nhanh vào Slot {activeSaveSlot}!");
        }
        else if (Input.GetKeyDown(quickLoadKey))
        {
            int slot = Mathf.Clamp(activeSaveSlot, 1, MaxManualSlots);
            if (HasSaveFile(slot))
            {
                if (LoadGame(slot))
                    ShowToast($"Đã tải bản lưu Slot {slot}!");
            }
            else
            {
                ShowToast($"Slot {slot} chưa có bản lưu nào!");
            }
        }
    }

    public string GetSaveFilePath(int slotIndex)
    {
        string fileName = slotIndex == AutosaveSlot ? "autosave.json" : $"save_slot_{slotIndex}.json";
        return Path.Combine(SaveDirectoryPath, fileName);
    }

    public bool HasSaveFile(int slotIndex)
    {
        return File.Exists(GetSaveFilePath(slotIndex));
    }

    public bool TryReadSlotMetadata(int slotIndex, out SaveSlotMetadata metadata)
    {
        metadata = null;
        string path = GetSaveFilePath(slotIndex);
        if (!File.Exists(path)) return false;

        try
        {
            string json = File.ReadAllText(path);
            GameSaveData data = JsonUtility.FromJson<GameSaveData>(json);
            if (data == null || data.meta == null) return false;
            metadata = data.meta;
            return true;
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"[SaveSystem] Không đọc được metadata slot {slotIndex}: {ex.Message}");
            return false;
        }
    }

    public bool DeleteSave(int slotIndex)
    {
        string path = GetSaveFilePath(slotIndex);
        if (!File.Exists(path)) return false;
        try
        {
            File.Delete(path);
            return true;
        }
        catch (Exception ex)
        {
            Debug.LogError($"[SaveSystem] Lỗi xóa slot {slotIndex}: {ex.Message}");
            return false;
        }
    }

    private GameSaveData cachedHomeIslandSnapshot;

    public bool SaveGame(int slotIndex)
    {
        if (StarseaVoyageManager.Instance != null && StarseaVoyageManager.Instance.IsOnWildIslet)
        {
            ShowToast("Hãy lên Thuyền quay về Đảo Nhà trước khi lưu tiến trình!");
            return false;
        }

        EnsureRegistry();
        try
        {
            GameSaveData data = CaptureWorldState(slotIndex);
            Directory.CreateDirectory(SaveDirectoryPath);
            string path = GetSaveFilePath(slotIndex);
            string tempPath = path + ".tmp";

            string json = JsonUtility.ToJson(data, prettyPrint: true);
            File.WriteAllText(tempPath, json);
            if (File.Exists(path)) File.Delete(path);
            File.Move(tempPath, path);

            if (slotIndex >= 1 && slotIndex <= MaxManualSlots)
                activeSaveSlot = slotIndex;

            AudioManager.Play(SoundId.SaveSuccess, 0.8f, 0.02f);
            OnGameSaved?.Invoke(slotIndex, data.meta);
            Debug.Log($"[SaveSystem] Đã lưu thành công vào: {path}");
            return true;
        }
        catch (Exception ex)
        {
            Debug.LogError($"[SaveSystem] Lưu game thất bại (slot {slotIndex}): {ex}");
            AudioManager.Play(SoundId.ErrorWarning, 0.8f, 0.02f);
            return false;
        }
    }

    /// <summary>
    /// Lưu bản chụp toàn bộ ruộng, cây ăn quả, công trình & đàn Slime của Đảo Nhà trước khi ra khơi sang Tiểu Đảo Hoang.
    /// </summary>
    public void SaveHomeIslandSnapshot()
    {
        EnsureRegistry();
        cachedHomeIslandSnapshot = CaptureWorldState(AutosaveSlot);

        // Xóa tạm các bản thể thực địa Đảo Nhà trên scene (sẽ được khôi phục 100% khi quay về!)
        SoilPlot[] plots = FindObjectsByType<SoilPlot>();
        for (int i = 0; i < plots.Length; i++) if (plots[i] != null) Destroy(plots[i].gameObject);

        FruitTree[] trees = FindObjectsByType<FruitTree>();
        for (int i = 0; i < trees.Length; i++) if (trees[i] != null) Destroy(trees[i].gameObject);

        DestructibleBuilding[] blds = FindObjectsByType<DestructibleBuilding>();
        for (int i = 0; i < blds.Length; i++)
        {
            if (blds[i] != null && blds[i].sourceItem != null)
                Destroy(blds[i].gameObject);
        }

        for (int i = FarmSlimeCompanion.ActiveCompanions.Count - 1; i >= 0; i--)
        {
            if (FarmSlimeCompanion.ActiveCompanions[i] != null)
                Destroy(FarmSlimeCompanion.ActiveCompanions[i].gameObject);
        }
        FarmSlimeCompanion.ActiveCompanions.Clear();
    }

    /// <summary>
    /// Khôi phục lại Ruộng, Cây ăn quả, Công trình, Rương & Đàn Slime của Đảo Nhà khi cập bến trở về
    /// (KHÔNG ghi đè Túi đồ, Vàng, Kỹ năng, Nhiệm vụ, Bách khoa vừa thu hoạch trên Đảo Hoang!).
    /// </summary>
    public void RestoreHomeIslandWorldOnly()
    {
        if (cachedHomeIslandSnapshot == null) return;
        EnsureRegistry();
        GameSaveData data = cachedHomeIslandSnapshot;

        // 1. Rebuild SoilPlots
        PlayerFarming farming = FindAnyObjectByType<PlayerFarming>();
        GameObject soilPrefab = (farming != null && farming.soilPlotPrefab != null)
            ? farming.soilPlotPrefab
            : (assetRegistry != null ? assetRegistry.defaultSoilPlotPrefab : null);
        GameObject trellisPrefab = (farming != null && farming.defaultTrellisPrefab != null)
            ? farming.defaultTrellisPrefab
            : (assetRegistry != null ? assetRegistry.defaultTrellisPrefab : null);

        if (soilPrefab != null && data.soilPlots != null)
        {
            for (int i = 0; i < data.soilPlots.Count; i++)
            {
                SavedSoilPlot sp = data.soilPlots[i];
                GameObject plotObj = Instantiate(soilPrefab, sp.position, sp.rotation);
                plotObj.transform.localScale = sp.scale;
                SoilPlot plot = plotObj.GetComponent<SoilPlot>();
                if (plot == null) continue;

                CropData crop = assetRegistry != null ? assetRegistry.FindCrop(sp.cropDataId) : null;
                ItemData seed = assetRegistry != null ? assetRegistry.FindItem(sp.sourceSeedItemId) : null;
                CropMutationData mutData = assetRegistry != null ? assetRegistry.FindMutation(sp.currentMutationId) : null;
                MutationInstance mutInst = DeserializeMutation(sp.mutationInstance);
                List<ActiveFertilizer> ferts = new List<ActiveFertilizer>();
                if (sp.fertilizers != null)
                {
                    for (int f = 0; f < sp.fertilizers.Count; f++)
                    {
                        SavedFertilizer sf = sp.fertilizers[f];
                        ferts.Add(new ActiveFertilizer { type = sf.type, expMultiplier = sf.expMultiplier, mutationChanceBonus = sf.mutationChanceBonus, hasDuration = sf.hasDuration, remainingHours = sf.remainingHours });
                    }
                }
                plot.RestoreFromSave(sp.isWatered, sp.waterRemainingHours, sp.hasTrellis, trellisPrefab, crop, seed, sp.currentStage, sp.currentExp, sp.isRegrowing, ferts, mutData, mutInst);
            }
        }

        // 2. Rebuild FruitTrees
        if (assetRegistry != null && data.fruitTrees != null)
        {
            for (int i = 0; i < data.fruitTrees.Count; i++)
            {
                SavedFruitTree st = data.fruitTrees[i];
                FruitTreeData treeData = assetRegistry.FindFruitTree(st.fruitTreeDataId);
                if (treeData == null) continue;
                FruitTree tree = FruitTree.Spawn(treeData, st.position);
                tree.transform.rotation = st.rotation;
                List<FruitSlotState> restoredSlots = new List<FruitSlotState>();
                if (st.fruitSlots != null)
                {
                    for (int fs = 0; fs < st.fruitSlots.Count; fs++)
                    {
                        SavedFruitSlot sfs = st.fruitSlots[fs];
                        restoredSlots.Add(new FruitSlotState { hasFruit = sfs.hasFruit, mutationData = assetRegistry.FindMutation(sfs.mutationDataId), mutationInstance = DeserializeMutation(sfs.mutationInstance) });
                    }
                }
                tree.RestoreFromSave(treeData, st.currentStage, st.currentExp, st.fruitTimerHours, restoredSlots);
            }
        }

        // 3. Rebuild Buildings + Chests
        if (assetRegistry != null && data.buildings != null)
        {
            for (int i = 0; i < data.buildings.Count; i++)
            {
                SavedBuildingData sb = data.buildings[i];
                ItemData item = assetRegistry.FindItem(sb.sourceItemId);
                if (item == null || item.placeablePrefab == null) continue;
                GameObject go = Instantiate(item.placeablePrefab, sb.position, sb.rotation);
                go.transform.localScale = sb.scale;
                DestructibleBuilding db = go.GetComponent<DestructibleBuilding>() ?? go.AddComponent<DestructibleBuilding>();
                db.sourceItem = item;
                if (sb.hasChest && sb.chestData != null)
                {
                    StorageChest chest = go.GetComponentInChildren<StorageChest>();
                    if (chest != null) DeserializeChest(sb.chestData, chest);
                }
            }
        }

        // 4. Restore Tamed Slimes & Existing Villager Friendship (GIỮ NGUYÊN cư dân mới chiêu mộ từ Đảo Hoang!)
        if (SlimeSanctuaryStation.PrimaryInstance != null)
        {
            SlimeSanctuaryStation.PrimaryInstance.maxSlimes = Mathf.Max(6, data.slimeSanctuaryMaxCapacity);
            SlimeSanctuaryStation.PrimaryInstance.RestoreAllTamedSlimes(data.tamedSlimes);
        }
        VillagerNPC.RestoreAllStates(data.villagers);

        cachedHomeIslandSnapshot = null;
    }

    public bool LoadGame(int slotIndex)
    {
        EnsureRegistry();
        string path = GetSaveFilePath(slotIndex);
        if (!File.Exists(path))
        {
            Debug.LogWarning($"[SaveSystem] Không tìm thấy file save: {path}");
            return false;
        }

        try
        {
            string json = File.ReadAllText(path);
            GameSaveData data = JsonUtility.FromJson<GameSaveData>(json);
            if (data == null)
            {
                Debug.LogError($"[SaveSystem] File save rỗng hoặc lỗi cấu trúc: {path}");
                return false;
            }

            ApplyWorldState(data);

            if (slotIndex >= 1 && slotIndex <= MaxManualSlots)
                activeSaveSlot = slotIndex;

            AudioManager.Play(SoundId.SaveSuccess, 0.75f, 0.02f);
            OnGameLoaded?.Invoke(slotIndex, data.meta);
            Debug.Log($"[SaveSystem] Đã tải thành công bản lưu slot {slotIndex} (Ngày {data.meta.day}, {data.meta.season}).");
            return true;
        }
        catch (Exception ex)
        {
            Debug.LogError($"[SaveSystem] Tải game thất bại (slot {slotIndex}): {ex}");
            AudioManager.Play(SoundId.ErrorWarning, 0.8f, 0.02f);
            return false;
        }
    }

    private void EnsureRegistry()
    {
        if (assetRegistry == null)
            assetRegistry = GameAssetRegistry.GetOrLoad();
        if (assetRegistry != null)
            assetRegistry.RebuildLookups();
    }

    private GameSaveData CaptureWorldState(int slotIndex)
    {
        GameSaveData save = new GameSaveData();

        // 1. Metadata & Time/Season/Weather
        SeasonWeatherManager swm = SeasonWeatherManager.Instance != null
            ? SeasonWeatherManager.Instance
            : FindAnyObjectByType<SeasonWeatherManager>();
        TimeManager tm = TimeManager.Instance != null
            ? TimeManager.Instance
            : FindAnyObjectByType<TimeManager>();
        EconomyManager eco = EconomyManager.Instance != null
            ? EconomyManager.Instance
            : FindAnyObjectByType<EconomyManager>();

        save.meta.saveVersion = 1;
        save.meta.slotIndex = slotIndex;
        save.meta.savedAtIso = DateTime.Now.ToString("dd/MM/yyyy HH:mm");
        save.meta.sceneName = SceneManager.GetActiveScene().name;
        save.meta.gold = eco != null ? eco.currentGold : 0;

        if (ProceduralIslandGenerator.Instance != null && ProceduralIslandGenerator.Instance.activeProfile != null)
        {
            save.meta.islandName = ProceduralIslandGenerator.Instance.activeProfile.islandName;
            save.meta.islandSeed = ProceduralIslandGenerator.Instance.activeProfile.islandSeed;
            save.meta.islandBiome = ProceduralIslandGenerator.Instance.activeProfile.biome;
        }

        if (swm != null)
        {
            save.meta.day = swm.currentDay;
            save.meta.season = swm.currentSeason;
            save.meta.weather = swm.currentWeather;
            save.meta.hour = swm.currentHour;
            save.tomorrowWeather = swm.tomorrowWeather;
        }
        else if (tm != null)
        {
            save.meta.day = tm.currentDay;
            save.meta.hour = tm.currentTimeOfDay;
        }

        // 2. Player Transform & Stats
        ThirdPersonMovement movement = FindAnyObjectByType<ThirdPersonMovement>();
        if (movement != null)
        {
            save.playerPosition = movement.transform.position;
            save.playerRotationY = movement.transform.eulerAngles.y;
        }

        PlayerStats stats = PlayerStats.Instance != null
            ? PlayerStats.Instance
            : FindAnyObjectByType<PlayerStats>();
        if (stats != null)
        {
            save.currentHP = stats.currentHP;
            save.maxHP = stats.maxHP;
            save.currentStamina = stats.currentStamina;
            save.maxStamina = stats.maxStamina;
        }

        // 3. Inventory & Equipment
        HotbarManager hotbar = FindAnyObjectByType<HotbarManager>();
        if (hotbar != null)
        {
            save.selectedHotbarIndex = hotbar.selectedIndex;
            save.totalInventorySlots = hotbar.slots != null ? hotbar.slots.Count : 0;
            if (hotbar.slots != null)
            {
                for (int i = 0; i < hotbar.slots.Count; i++)
                {
                    InventorySlot s = hotbar.slots[i];
                    if (s == null || s.IsEmpty) continue;
                    save.inventorySlots.Add(SerializeSlot(i, s));
                }
            }
        }

        InventoryUIController invUI = FindAnyObjectByType<InventoryUIController>(FindObjectsInactive.Include);
        if (invUI != null)
        {
            save.equippedHatId = invUI.slotHat != null ? GameAssetRegistry.GetAssetId(invUI.slotHat.equippedItem) : string.Empty;
            save.equippedShirtId = invUI.slotShirt != null ? GameAssetRegistry.GetAssetId(invUI.slotShirt.equippedItem) : string.Empty;
            save.equippedPantsId = invUI.slotPants != null ? GameAssetRegistry.GetAssetId(invUI.slotPants.equippedItem) : string.Empty;
            save.equippedAccessoryId = invUI.slotAccessory != null ? GameAssetRegistry.GetAssetId(invUI.slotAccessory.equippedItem) : string.Empty;
        }

        // 4. SoilPlots
        SoilPlot[] allPlots = FindObjectsByType<SoilPlot>();
        for (int i = 0; i < allPlots.Length; i++)
        {
            SoilPlot plot = allPlots[i];
            if (plot == null) continue;

            SavedSoilPlot sp = new SavedSoilPlot
            {
                position = plot.transform.position,
                rotation = plot.transform.rotation,
                scale = plot.transform.localScale,
                isWatered = plot.isWatered,
                waterRemainingHours = plot.waterRemainingHours,
                hasTrellis = plot.hasTrellis,
                isPlanted = plot.isPlanted,
                cropDataId = GameAssetRegistry.GetAssetId(plot.currentCropData),
                sourceSeedItemId = GameAssetRegistry.GetAssetId(plot.sourceSeedItem),
                currentStage = plot.currentStage,
                currentExp = plot.currentExp,
                isRegrowing = plot.isRegrowing,
                currentMutationId = GameAssetRegistry.GetAssetId(plot.currentMutation),
                mutationInstance = SerializeMutation(plot.currentMutationInstance)
            };

            if (plot.activeFertilizers != null)
            {
                for (int f = 0; f < plot.activeFertilizers.Count; f++)
                {
                    ActiveFertilizer af = plot.activeFertilizers[f];
                    if (af == null || af.type == FertilizerType.None) continue;
                    sp.fertilizers.Add(new SavedFertilizer
                    {
                        type = af.type,
                        expMultiplier = af.expMultiplier,
                        mutationChanceBonus = af.mutationChanceBonus,
                        hasDuration = af.hasDuration,
                        remainingHours = af.remainingHours
                    });
                }
            }

            save.soilPlots.Add(sp);
        }

        // 5. FruitTrees
        FruitTree[] allTrees = FindObjectsByType<FruitTree>();
        for (int i = 0; i < allTrees.Length; i++)
        {
            FruitTree tree = allTrees[i];
            if (tree == null || tree.data == null) continue;

            SavedFruitTree st = new SavedFruitTree
            {
                position = tree.transform.position,
                rotation = tree.transform.rotation,
                fruitTreeDataId = GameAssetRegistry.GetAssetId(tree.data),
                currentStage = tree.currentStage,
                currentExp = tree.currentExp,
                fruitTimerHours = tree.fruitTimerHours
            };

            if (tree.fruitSlots != null)
            {
                for (int fs = 0; fs < tree.fruitSlots.Count; fs++)
                {
                    FruitSlotState slot = tree.fruitSlots[fs];
                    st.fruitSlots.Add(new SavedFruitSlot
                    {
                        hasFruit = slot != null && slot.hasFruit,
                        mutationDataId = slot != null ? GameAssetRegistry.GetAssetId(slot.mutationData) : string.Empty,
                        mutationInstance = slot != null ? SerializeMutation(slot.mutationInstance) : new SavedMutationData()
                    });
                }
            }

            save.fruitTrees.Add(st);
        }

        // 6. Placed Buildings (with optional embedded chests) + Standalone Scene Chests
        HashSet<StorageChest> capturedChests = new HashSet<StorageChest>();
        DestructibleBuilding[] allBuildings = FindObjectsByType<DestructibleBuilding>();
        for (int i = 0; i < allBuildings.Length; i++)
        {
            DestructibleBuilding b = allBuildings[i];
            if (b == null || b.sourceItem == null) continue;

            SavedBuildingData sb = new SavedBuildingData
            {
                sourceItemId = GameAssetRegistry.GetAssetId(b.sourceItem),
                position = b.transform.position,
                rotation = b.transform.rotation,
                scale = b.transform.localScale
            };

            StorageChest chest = b.GetComponentInChildren<StorageChest>();
            if (chest != null)
            {
                capturedChests.Add(chest);
                sb.hasChest = true;
                sb.chestData = SerializeChest(chest);
            }

            save.buildings.Add(sb);
        }

        StorageChest[] allChests = FindObjectsByType<StorageChest>();
        for (int i = 0; i < allChests.Length; i++)
        {
            StorageChest chest = allChests[i];
            if (chest == null || capturedChests.Contains(chest)) continue;
            save.sceneChests.Add(SerializeChest(chest));
        }

        // 7. Phase 2 Progression (Skills, Quests, Almanac)
        if (SkillProgressionManager.Instance != null)
            save.skills = SkillProgressionManager.Instance.ExportSaveData();
        if (QuestManager.Instance != null)
            save.questData = QuestManager.Instance.ExportSaveData();
        if (CollectionAlmanacManager.Instance != null)
            save.almanacData = CollectionAlmanacManager.Instance.ExportSaveData();

        // 8. Phase 3 World (Tamed Slimes, Recruited Settlers & Villager Friendship)
        if (SlimeSanctuaryStation.PrimaryInstance != null)
        {
            save.tamedSlimes = SlimeSanctuaryStation.PrimaryInstance.ExportAllTamedSlimes();
            save.slimeSanctuaryMaxCapacity = SlimeSanctuaryStation.PrimaryInstance.maxSlimes;
        }
        if (IslandSettlerManager.Instance != null)
            save.recruitedSettlerIds = IslandSettlerManager.Instance.ExportRecruitedIds();
        save.villagers = VillagerNPC.ExportAllStates();

        return save;
    }

    private void ApplyWorldState(GameSaveData data)
    {
        if (GameStateManager.Instance != null)
            GameStateManager.Instance.CloseAllGameplayWindows();

        // 0. Nếu đang ở scene Đảo Ngẫu Nhiên và Seed/Biome khác bản lưu -> tái sinh đúng hòn đảo đó trước!
        if (ProceduralIslandGenerator.Instance != null && data.meta != null && data.meta.islandSeed != 0)
        {
            IslandProfile cur = ProceduralIslandGenerator.Instance.activeProfile;
            if (cur == null || cur.islandSeed != data.meta.islandSeed || cur.biome != data.meta.islandBiome)
            {
                ProceduralIslandGenerator.Instance.GenerateIsland(new IslandProfile
                {
                    islandName = string.IsNullOrEmpty(data.meta.islandName) ? "Đảo Đã Lưu" : data.meta.islandName,
                    islandSeed = data.meta.islandSeed,
                    biome = data.meta.islandBiome
                });
            }
        }

        // 1. Time / Season / Weather / Gold
        SeasonWeatherManager swm = SeasonWeatherManager.Instance != null
            ? SeasonWeatherManager.Instance
            : FindAnyObjectByType<SeasonWeatherManager>();
        TimeManager tm = TimeManager.Instance != null
            ? TimeManager.Instance
            : FindAnyObjectByType<TimeManager>();

        if (swm != null)
        {
            swm.RestoreStateFromSave(
                data.meta.day,
                data.meta.season,
                data.meta.weather,
                data.tomorrowWeather,
                data.meta.hour);
        }
        else if (tm != null)
        {
            tm.RestoreStateFromSave(data.meta.day, data.meta.hour);
        }

        EconomyManager eco = EconomyManager.Instance != null
            ? EconomyManager.Instance
            : FindAnyObjectByType<EconomyManager>();
        if (eco != null)
            eco.SetGold(data.meta.gold);

        // 2. Player Transform & Stats
        ThirdPersonMovement movement = FindAnyObjectByType<ThirdPersonMovement>();
        if (movement != null)
        {
            CharacterController cc = movement.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;
            movement.transform.position = data.playerPosition;
            movement.transform.rotation = Quaternion.Euler(0f, data.playerRotationY, 0f);
            if (cc != null) cc.enabled = true;
        }

        PlayerStats stats = PlayerStats.Instance != null
            ? PlayerStats.Instance
            : FindAnyObjectByType<PlayerStats>();
        if (stats != null)
            stats.SetStatsFromSave(data.currentHP, data.maxHP, data.currentStamina, data.maxStamina);

        // 3. Inventory & Equipment
        HotbarManager hotbar = FindAnyObjectByType<HotbarManager>();
        if (hotbar != null && assetRegistry != null)
        {
            int extraNeeded = data.totalInventorySlots - hotbar.slots.Count;
            if (extraNeeded > 0)
                hotbar.ExpandBackpack(extraNeeded);

            for (int i = 0; i < hotbar.slots.Count; i++)
                hotbar.slots[i].Clear();

            if (data.inventorySlots != null)
            {
                for (int i = 0; i < data.inventorySlots.Count; i++)
                {
                    SavedInventorySlot ss = data.inventorySlots[i];
                    if (ss == null || ss.index < 0 || ss.index >= hotbar.slots.Count) continue;
                    DeserializeSlotInto(ss, hotbar.slots[ss.index]);
                }
            }

            hotbar.selectedIndex = Mathf.Clamp(data.selectedHotbarIndex, -1, hotbar.hotbarSize - 1);
            hotbar.RefreshAllUI();
        }

        InventoryUIController invUI = FindAnyObjectByType<InventoryUIController>(FindObjectsInactive.Include);
        if (invUI != null && assetRegistry != null)
        {
            if (invUI.slotHat != null) invUI.slotHat.Equip(assetRegistry.FindItem(data.equippedHatId));
            if (invUI.slotShirt != null) invUI.slotShirt.Equip(assetRegistry.FindItem(data.equippedShirtId));
            if (invUI.slotPants != null) invUI.slotPants.Equip(assetRegistry.FindItem(data.equippedPantsId));
            if (invUI.slotAccessory != null) invUI.slotAccessory.Equip(assetRegistry.FindItem(data.equippedAccessoryId));
        }

        // 4. Rebuild SoilPlots
        PlayerFarming farming = FindAnyObjectByType<PlayerFarming>();
        GameObject soilPrefab = (farming != null && farming.soilPlotPrefab != null)
            ? farming.soilPlotPrefab
            : (assetRegistry != null ? assetRegistry.defaultSoilPlotPrefab : null);
        GameObject trellisPrefab = (farming != null && farming.defaultTrellisPrefab != null)
            ? farming.defaultTrellisPrefab
            : (assetRegistry != null ? assetRegistry.defaultTrellisPrefab : null);

        if (soilPrefab != null && data.soilPlots != null)
        {
            SoilPlot[] existingPlots = FindObjectsByType<SoilPlot>();
            for (int i = 0; i < existingPlots.Length; i++)
            {
                if (existingPlots[i] != null)
                    Destroy(existingPlots[i].gameObject);
            }

            for (int i = 0; i < data.soilPlots.Count; i++)
            {
                SavedSoilPlot sp = data.soilPlots[i];
                GameObject plotObj = Instantiate(soilPrefab, sp.position, sp.rotation);
                plotObj.transform.localScale = sp.scale;
                SoilPlot plot = plotObj.GetComponent<SoilPlot>();
                if (plot == null) continue;

                CropData crop = assetRegistry != null ? assetRegistry.FindCrop(sp.cropDataId) : null;
                ItemData seed = assetRegistry != null ? assetRegistry.FindItem(sp.sourceSeedItemId) : null;
                CropMutationData mutData = assetRegistry != null ? assetRegistry.FindMutation(sp.currentMutationId) : null;
                MutationInstance mutInst = DeserializeMutation(sp.mutationInstance);

                List<ActiveFertilizer> ferts = new List<ActiveFertilizer>();
                if (sp.fertilizers != null)
                {
                    for (int f = 0; f < sp.fertilizers.Count; f++)
                    {
                        SavedFertilizer sf = sp.fertilizers[f];
                        ferts.Add(new ActiveFertilizer
                        {
                            type = sf.type,
                            expMultiplier = sf.expMultiplier,
                            mutationChanceBonus = sf.mutationChanceBonus,
                            hasDuration = sf.hasDuration,
                            remainingHours = sf.remainingHours
                        });
                    }
                }

                plot.RestoreFromSave(
                    sp.isWatered,
                    sp.waterRemainingHours,
                    sp.hasTrellis,
                    trellisPrefab,
                    crop,
                    seed,
                    sp.currentStage,
                    sp.currentExp,
                    sp.isRegrowing,
                    ferts,
                    mutData,
                    mutInst);
            }
        }

        // 5. Rebuild FruitTrees
        if (assetRegistry != null && data.fruitTrees != null)
        {
            FruitTree[] existingTrees = FindObjectsByType<FruitTree>();
            for (int i = 0; i < existingTrees.Length; i++)
            {
                if (existingTrees[i] != null)
                    Destroy(existingTrees[i].gameObject);
            }

            for (int i = 0; i < data.fruitTrees.Count; i++)
            {
                SavedFruitTree st = data.fruitTrees[i];
                FruitTreeData treeData = assetRegistry.FindFruitTree(st.fruitTreeDataId);
                if (treeData == null) continue;

                FruitTree tree = FruitTree.Spawn(treeData, st.position);
                tree.transform.rotation = st.rotation;

                List<FruitSlotState> restoredSlots = new List<FruitSlotState>();
                if (st.fruitSlots != null)
                {
                    for (int fs = 0; fs < st.fruitSlots.Count; fs++)
                    {
                        SavedFruitSlot sfs = st.fruitSlots[fs];
                        restoredSlots.Add(new FruitSlotState
                        {
                            hasFruit = sfs.hasFruit,
                            mutationData = assetRegistry.FindMutation(sfs.mutationDataId),
                            mutationInstance = DeserializeMutation(sfs.mutationInstance)
                        });
                    }
                }

                tree.RestoreFromSave(treeData, st.currentStage, st.currentExp, st.fruitTimerHours, restoredSlots);
            }
        }

        // 6. Rebuild Placed Buildings & Chests
        if (assetRegistry != null && data.buildings != null)
        {
            DestructibleBuilding[] existingBuildings = FindObjectsByType<DestructibleBuilding>();
            for (int i = 0; i < existingBuildings.Length; i++)
            {
                if (existingBuildings[i] != null && existingBuildings[i].sourceItem != null)
                    Destroy(existingBuildings[i].gameObject);
            }

            for (int i = 0; i < data.buildings.Count; i++)
            {
                SavedBuildingData sb = data.buildings[i];
                ItemData item = assetRegistry.FindItem(sb.sourceItemId);
                if (item == null || item.placeablePrefab == null) continue;

                GameObject go = Instantiate(item.placeablePrefab, sb.position, sb.rotation);
                go.transform.localScale = sb.scale;

                DestructibleBuilding db = go.GetComponent<DestructibleBuilding>();
                if (db == null) db = go.AddComponent<DestructibleBuilding>();
                db.sourceItem = item;

                if (sb.hasChest && sb.chestData != null)
                {
                    StorageChest chest = go.GetComponentInChildren<StorageChest>();
                    if (chest != null)
                        DeserializeChest(sb.chestData, chest);
                }
            }
        }

        // 7. Restore standalone scene-baked chests
        if (data.sceneChests != null && data.sceneChests.Count > 0)
        {
            StorageChest[] chests = FindObjectsByType<StorageChest>();
            Dictionary<string, StorageChest> byPath = new Dictionary<string, StorageChest>();
            for (int i = 0; i < chests.Length; i++)
            {
                if (chests[i] == null) continue;
                if (chests[i].GetComponentInParent<DestructibleBuilding>() != null) continue;
                string pathKey = GetHierarchyPath(chests[i].transform);
                byPath[pathKey] = chests[i];
            }

            for (int i = 0; i < data.sceneChests.Count; i++)
            {
                SavedChestData sc = data.sceneChests[i];
                if (sc != null && byPath.TryGetValue(sc.hierarchyPath, out StorageChest targetChest))
                    DeserializeChest(sc, targetChest);
            }
        }

        // 8. Phase 2 Progression (Skills, Quests, Almanac)
        if (SkillProgressionManager.Instance != null)
            SkillProgressionManager.Instance.RestoreFromSave(data.skills);
        if (QuestManager.Instance != null)
            QuestManager.Instance.RestoreFromSave(data.questData);
        if (CollectionAlmanacManager.Instance != null)
            CollectionAlmanacManager.Instance.RestoreFromSave(data.almanacData);

        // 9. Phase 3 World (Tamed Slimes, Recruited Settlers & Villager Friendship)
        if (SlimeSanctuaryStation.PrimaryInstance != null)
        {
            SlimeSanctuaryStation.PrimaryInstance.maxSlimes = Mathf.Max(6, data.slimeSanctuaryMaxCapacity);
            SlimeSanctuaryStation.PrimaryInstance.RestoreAllTamedSlimes(data.tamedSlimes);
        }
        if (IslandSettlerManager.Instance != null)
            IslandSettlerManager.Instance.RestoreRecruitedIds(data.recruitedSettlerIds);
        VillagerNPC.RestoreAllStates(data.villagers);
        if (FestivalManager.Instance != null)
            FestivalManager.Instance.EvaluateFestivalForToday(notifyToast: false);

        if (PlayerHUDController.Instance != null)
            PlayerHUDController.Instance.SyncAllImmediate();
        if (AudioManager.Instance != null)
            AudioManager.Instance.SyncEnvironmentAudio(immediate: true);
    }

    private SavedInventorySlot SerializeSlot(int index, InventorySlot slot)
    {
        return new SavedInventorySlot
        {
            index = index,
            itemId = GameAssetRegistry.GetAssetId(slot.item),
            amount = slot.amount,
            mutation = SerializeMutation(slot.mutationInstance),
            hasForged = slot.HasForgedData,
            forgedData = slot.HasForgedData ? slot.forgedData.Clone() : null,
            hasFish = slot.HasCaughtFish,
            caughtFish = slot.HasCaughtFish ? slot.caughtFish.Clone() : null
        };
    }

    private void DeserializeSlotInto(SavedInventorySlot src, InventorySlot dst)
    {
        dst.Clear();
        if (src == null || assetRegistry == null) return;

        ItemData item = assetRegistry.FindItem(src.itemId);
        if (item == null || src.amount <= 0) return;

        dst.item = item;
        dst.amount = src.amount;
        dst.mutationInstance = DeserializeMutation(src.mutation);
        dst.forgedData = src.hasForged && src.forgedData != null ? src.forgedData.Clone() : null;
        dst.caughtFish = src.hasFish && src.caughtFish != null ? src.caughtFish.Clone() : null;
    }

    private SavedMutationData SerializeMutation(MutationInstance mut)
    {
        SavedMutationData dto = new SavedMutationData();
        if (mut == null || !mut.IsValid) return dto;

        dto.hasValue = true;
        dto.sourceDataId = GameAssetRegistry.GetAssetId(mut.sourceData);
        dto.mutationName = mut.mutationName;
        dto.mutationType = mut.mutationType;
        dto.badgeColor = mut.badgeColor;
        dto.rolledScale = mut.rolledScale;
        dto.fixedHarvestAmount = mut.fixedHarvestAmount;
        dto.yieldScaleMultiplier = mut.yieldScaleMultiplier;
        dto.bonusYieldAmount = mut.bonusYieldAmount;
        dto.sellScaleMultiplier = mut.sellScaleMultiplier;
        dto.rolledPriceMultiplier = mut.rolledPriceMultiplier;
        dto.finalSellValue = mut.finalSellValue;
        dto.finalNutrition = mut.finalNutrition;
        dto.finalHealAmount = mut.finalHealAmount;
        dto.qualityScore = mut.qualityScore;
        dto.rarity = mut.rarity;
        if (mut.effects != null)
            dto.effects = new List<RolledMutationEffect>(mut.effects);

        return dto;
    }

    private MutationInstance DeserializeMutation(SavedMutationData dto)
    {
        if (dto == null || !dto.hasValue) return null;

        MutationInstance mut = new MutationInstance
        {
            sourceData = assetRegistry != null ? assetRegistry.FindMutation(dto.sourceDataId) : null,
            mutationName = dto.mutationName,
            mutationType = dto.mutationType,
            badgeColor = dto.badgeColor,
            rolledScale = dto.rolledScale,
            fixedHarvestAmount = dto.fixedHarvestAmount,
            yieldScaleMultiplier = dto.yieldScaleMultiplier,
            bonusYieldAmount = dto.bonusYieldAmount,
            sellScaleMultiplier = dto.sellScaleMultiplier,
            rolledPriceMultiplier = dto.rolledPriceMultiplier,
            finalSellValue = dto.finalSellValue,
            finalNutrition = dto.finalNutrition,
            finalHealAmount = dto.finalHealAmount,
            qualityScore = dto.qualityScore,
            rarity = dto.rarity,
            effects = dto.effects != null ? new List<RolledMutationEffect>(dto.effects) : new List<RolledMutationEffect>()
        };
        mut.EnsureQualityEvaluated();
        return mut;
    }

    private SavedChestData SerializeChest(StorageChest chest)
    {
        chest.EnsureSlotCount();
        SavedChestData dto = new SavedChestData
        {
            hierarchyPath = GetHierarchyPath(chest.transform),
            chestTitle = chest.chestTitle,
            slotCapacity = chest.slotCapacity
        };

        for (int i = 0; i < chest.storedSlots.Count; i++)
        {
            InventorySlot s = chest.storedSlots[i];
            if (s == null || s.IsEmpty) continue;
            dto.slots.Add(SerializeSlot(i, s));
        }

        return dto;
    }

    private void DeserializeChest(SavedChestData dto, StorageChest chest)
    {
        chest.chestTitle = string.IsNullOrEmpty(dto.chestTitle) ? chest.chestTitle : dto.chestTitle;
        chest.slotCapacity = Mathf.Max(1, dto.slotCapacity);
        chest.EnsureSlotCount();

        for (int i = 0; i < chest.storedSlots.Count; i++)
            chest.storedSlots[i].Clear();

        if (dto.slots != null)
        {
            for (int i = 0; i < dto.slots.Count; i++)
            {
                SavedInventorySlot ss = dto.slots[i];
                if (ss == null || ss.index < 0 || ss.index >= chest.storedSlots.Count) continue;
                DeserializeSlotInto(ss, chest.storedSlots[ss.index]);
            }
        }
    }

    private static string GetHierarchyPath(Transform t)
    {
        if (t == null) return string.Empty;
        string path = t.name;
        while (t.parent != null)
        {
            t = t.parent;
            path = t.name + "/" + path;
        }
        return path;
    }

    private static void ShowToast(string message)
    {
        if (PauseSettingsUI.Instance != null)
            PauseSettingsUI.Instance.ShowToast(message);
        else if (PlayerHUDController.Instance != null)
            PlayerHUDController.Instance.ShowWarning(message);
    }
}
