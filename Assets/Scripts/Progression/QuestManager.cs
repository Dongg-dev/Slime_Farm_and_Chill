using System;
using System.Collections.Generic;
using UnityEngine;

public enum QuestCategory
{
    MainStory,
    DailyBoard
}

public enum QuestGoalType
{
    PlantAnyCrop,
    HarvestAnyCrop,
    HarvestMutatedCrop,
    CatchAnyFish,
    GatherOre,
    GatherWood,
    ForgeEquipment,
    DefeatEnemies,
    ReachGold,
    CookDish
}

[Serializable]
public class QuestEntry
{
    public string questId;
    public string title;
    public string description;
    public QuestCategory category = QuestCategory.MainStory;
    public QuestGoalType goalType;
    public int targetCount = 1;
    public int currentCount = 0;
    public int rewardGold = 100;
    public SkillType rewardSkillType = SkillType.Farming;
    public float rewardSkillExp = 40f;
    public string rewardItemId;
    public int rewardItemAmount = 0;
    public bool isCompleted;
    public bool isRewardClaimed;
    public int generatedDay = 1;

    public bool CanClaim => isCompleted && !isRewardClaimed;
    public float Progress01 => targetCount > 0 ? Mathf.Clamp01((float)currentCount / targetCount) : 1f;
}

[Serializable]
public class SavedQuestData
{
    public List<QuestEntry> quests = new List<QuestEntry>();
    public string trackedQuestId;
    public int lastDailyGeneratedDay = 0;
}

/// <summary>
/// Hệ thống Nhiệm Vụ (Chuỗi Hướng dẫn / Cốt truyện chính + Nhiệm vụ Hàng Ngày tự sinh mỗi sáng).
/// Tự động cập nhật tiến độ từ gameplay thực tế và phát thông báo khi hoàn thành.
/// </summary>
public class QuestManager : MonoBehaviour
{
    public static QuestManager Instance { get; private set; }

    [Header("Danh sách Nhiệm Vụ hiện tại")]
    public List<QuestEntry> quests = new List<QuestEntry>();
    public string trackedQuestId;

    public event Action OnQuestsChanged;
    public event Action<QuestEntry> OnQuestCompleted;

    private int lastDailyGeneratedDay = 0;
    private HotbarManager boundHotbar;
    private EconomyManager boundEconomy;
    private SeasonWeatherManager boundWeather;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        EnsureDefaultStoryQuests();
    }

    void OnEnable()
    {
        SoilPlot.OnAnyCropPlanted += HandleCropPlanted;
        SoilPlot.OnAnyCropHarvested += HandleCropHarvested;
        BlacksmithAnvil.OnAnyEquipmentForged += HandleEquipmentForged;
        EnemyHealth.OnAnyEnemyDied += HandleEnemyDied;
        BindDynamicSystems();
    }

    void Start()
    {
        BindDynamicSystems();
        int today = GetCurrentDay();
        if (lastDailyGeneratedDay < today)
            GenerateDailyQuestsForDay(today);

        EnsureValidTrackedQuest();
        CheckReachGoldQuests();
        OnQuestsChanged?.Invoke();
    }

    void OnDisable()
    {
        SoilPlot.OnAnyCropPlanted -= HandleCropPlanted;
        SoilPlot.OnAnyCropHarvested -= HandleCropHarvested;
        BlacksmithAnvil.OnAnyEquipmentForged -= HandleEquipmentForged;
        EnemyHealth.OnAnyEnemyDied -= HandleEnemyDied;
        UnbindDynamicSystems();
    }

    void OnDestroy()
    {
        UnbindDynamicSystems();
        if (Instance == this)
            Instance = null;
    }

    void Update()
    {
        if (boundHotbar == null || boundEconomy == null || boundWeather == null)
            BindDynamicSystems();
    }

    public QuestEntry GetTrackedQuest()
    {
        if (!string.IsNullOrEmpty(trackedQuestId))
        {
            QuestEntry q = FindQuest(trackedQuestId);
            if (q != null && !q.isRewardClaimed)
                return q;
        }
        EnsureValidTrackedQuest();
        return FindQuest(trackedQuestId);
    }

    public void SetTrackedQuest(string questId)
    {
        if (string.IsNullOrEmpty(questId)) return;
        if (FindQuest(questId) == null) return;
        trackedQuestId = questId;
        OnQuestsChanged?.Invoke();
    }

    public int GetClaimableCount()
    {
        int count = 0;
        for (int i = 0; i < quests.Count; i++)
        {
            if (quests[i] != null && quests[i].CanClaim)
                count++;
        }
        return count;
    }

    public bool ClaimReward(string questId)
    {
        QuestEntry q = FindQuest(questId);
        if (q == null || !q.CanClaim) return false;

        q.isRewardClaimed = true;

        if (q.rewardGold > 0 && EconomyManager.Instance != null)
            EconomyManager.Instance.AddGold(q.rewardGold);

        if (q.rewardSkillExp > 0f && SkillProgressionManager.Instance != null)
            SkillProgressionManager.Instance.AddExp(q.rewardSkillType, q.rewardSkillExp);

        if (!string.IsNullOrEmpty(q.rewardItemId) && q.rewardItemAmount > 0 && boundHotbar != null)
        {
            GameAssetRegistry reg = GameAssetRegistry.GetOrLoad();
            ItemData rewardItem = reg != null ? reg.FindItem(q.rewardItemId) : null;
            if (rewardItem != null)
                boundHotbar.AddItem(rewardItem, q.rewardItemAmount);
        }

        AudioManager.Play(SoundId.SaveSuccess, 0.85f, 0.03f);
        ShowToast($"Nhận thưởng '{q.title}': +{q.rewardGold:N0} G!");

        EnsureValidTrackedQuest();
        OnQuestsChanged?.Invoke();
        return true;
    }

    public void NotifyDishCooked(int count = 1)
    {
        AdvanceGoal(QuestGoalType.CookDish, Mathf.Max(1, count));
    }

    public SavedQuestData ExportSaveData()
    {
        SavedQuestData data = new SavedQuestData
        {
            trackedQuestId = trackedQuestId,
            lastDailyGeneratedDay = lastDailyGeneratedDay
        };

        for (int i = 0; i < quests.Count; i++)
        {
            QuestEntry q = quests[i];
            if (q == null) continue;
            data.quests.Add(new QuestEntry
            {
                questId = q.questId,
                title = q.title,
                description = q.description,
                category = q.category,
                goalType = q.goalType,
                targetCount = q.targetCount,
                currentCount = q.currentCount,
                rewardGold = q.rewardGold,
                rewardSkillType = q.rewardSkillType,
                rewardSkillExp = q.rewardSkillExp,
                rewardItemId = q.rewardItemId,
                rewardItemAmount = q.rewardItemAmount,
                isCompleted = q.isCompleted,
                isRewardClaimed = q.isRewardClaimed,
                generatedDay = q.generatedDay
            });
        }

        return data;
    }

    public void RestoreFromSave(SavedQuestData data)
    {
        quests.Clear();
        if (data != null && data.quests != null && data.quests.Count > 0)
        {
            quests.AddRange(data.quests);
            trackedQuestId = data.trackedQuestId;
            lastDailyGeneratedDay = data.lastDailyGeneratedDay;
        }
        else
        {
            lastDailyGeneratedDay = 0;
            trackedQuestId = string.Empty;
        }

        EnsureDefaultStoryQuests();
        int today = GetCurrentDay();
        if (lastDailyGeneratedDay < today)
            GenerateDailyQuestsForDay(today);

        EnsureValidTrackedQuest();
        OnQuestsChanged?.Invoke();
    }

    private void EnsureDefaultStoryQuests()
    {
        AddStoryQuestIfMissing(new QuestEntry
        {
            questId = "main_01_plant",
            title = "Mầm Xanh Đầu Tiên",
            description = "Dùng cuốc làm đất và gieo trồng 3 hạt giống bất kỳ trên nông trại.",
            category = QuestCategory.MainStory,
            goalType = QuestGoalType.PlantAnyCrop,
            targetCount = 3,
            rewardGold = 150,
            rewardSkillType = SkillType.Farming,
            rewardSkillExp = 60f,
            rewardItemId = "Item_BasicFertilizer",
            rewardItemAmount = 2
        });

        AddStoryQuestIfMissing(new QuestEntry
        {
            questId = "main_02_harvest",
            title = "Mùa Vụ Bội Thu",
            description = "Chăm sóc, tưới nước và thu hoạch 3 lần nông sản từ ruộng của bạn.",
            category = QuestCategory.MainStory,
            goalType = QuestGoalType.HarvestAnyCrop,
            targetCount = 3,
            rewardGold = 220,
            rewardSkillType = SkillType.Farming,
            rewardSkillExp = 90f,
            rewardItemId = "Item_MutationFertilizer",
            rewardItemAmount = 2
        });

        AddStoryQuestIfMissing(new QuestEntry
        {
            questId = "main_03_mutation",
            title = "Bí Mật Đột Biến",
            description = "Dùng phân bón hoặc thời tiết đặc biệt để thu hoạch 1 nông sản đột biến hiếm.",
            category = QuestCategory.MainStory,
            goalType = QuestGoalType.HarvestMutatedCrop,
            targetCount = 1,
            rewardGold = 380,
            rewardSkillType = SkillType.Farming,
            rewardSkillExp = 140f
        });

        AddStoryQuestIfMissing(new QuestEntry
        {
            questId = "main_04_fishing",
            title = "Cần Thủ Của Thung Lũng",
            description = "Cầm cần câu ra bờ sông hoặc bãi biển và câu thành công 2 con cá.",
            category = QuestCategory.MainStory,
            goalType = QuestGoalType.CatchAnyFish,
            targetCount = 2,
            rewardGold = 240,
            rewardSkillType = SkillType.Fishing,
            rewardSkillExp = 100f
        });

        AddStoryQuestIfMissing(new QuestEntry
        {
            questId = "main_05_slime",
            title = "Bảo Vệ Nông Trại",
            description = "Dùng kiếm hoặc cung tên tiêu diệt 3 con Slime quanh khu vực nông trại.",
            category = QuestCategory.MainStory,
            goalType = QuestGoalType.DefeatEnemies,
            targetCount = 3,
            rewardGold = 260,
            rewardSkillType = SkillType.Combat,
            rewardSkillExp = 110f
        });

        AddStoryQuestIfMissing(new QuestEntry
        {
            questId = "main_06_cooking",
            title = "Đầu Bếp Đồng Quê",
            description = "Tương tác với Bếp Nấu Ăn (phím F) để chế biến 1 món ăn hồi lực.",
            category = QuestCategory.MainStory,
            goalType = QuestGoalType.CookDish,
            targetCount = 1,
            rewardGold = 200,
            rewardSkillType = SkillType.Foraging,
            rewardSkillExp = 80f
        });

        AddStoryQuestIfMissing(new QuestEntry
        {
            questId = "main_07_forge",
            title = "Nghệ Nhân Lò Rèn",
            description = "Nấu quặng, đúc khuôn và hoàn thành rèn 1 trang bị trên Đe Rèn.",
            category = QuestCategory.MainStory,
            goalType = QuestGoalType.ForgeEquipment,
            targetCount = 1,
            rewardGold = 450,
            rewardSkillType = SkillType.Blacksmithing,
            rewardSkillExp = 160f
        });

        AddStoryQuestIfMissing(new QuestEntry
        {
            questId = "main_08_wealth",
            title = "Nông Trại Thịnh Vượng",
            description = "Tích lũy ít nhất 1.000 G để chuẩn bị mở rộng nông trại.",
            category = QuestCategory.MainStory,
            goalType = QuestGoalType.ReachGold,
            targetCount = 1000,
            rewardGold = 350,
            rewardSkillType = SkillType.Farming,
            rewardSkillExp = 120f
        });
    }

    private void AddStoryQuestIfMissing(QuestEntry template)
    {
        if (FindQuest(template.questId) == null)
            quests.Add(template);
    }

    public void GenerateDailyQuestsForDay(int day)
    {
        lastDailyGeneratedDay = Mathf.Max(1, day);

        // Xóa nhiệm vụ ngày cũ đã hết hạn (giữ lại nếu đang chờ nhận thưởng)
        for (int i = quests.Count - 1; i >= 0; i--)
        {
            QuestEntry q = quests[i];
            if (q != null && q.category == QuestCategory.DailyBoard && q.generatedDay < day && !q.CanClaim)
                quests.RemoveAt(i);
        }

        QuestEntry[] pool = new QuestEntry[]
        {
            new QuestEntry
            {
                questId = $"daily_d{day}_wood",
                title = $"[Ngày {day}] Đơn Hàng Gỗ Xây Dựng",
                description = "Chặt cây và thu thập 4 khúc gỗ cho thợ mộc trong làng.",
                category = QuestCategory.DailyBoard,
                goalType = QuestGoalType.GatherWood,
                targetCount = 4,
                rewardGold = 140,
                rewardSkillType = SkillType.Foraging,
                rewardSkillExp = 55f,
                generatedDay = day
            },
            new QuestEntry
            {
                questId = $"daily_d{day}_fish",
                title = $"[Ngày {day}] Cá Tươi Buổi Chợ",
                description = "Câu 2 con cá bất kỳ để giao cho gian hàng chợ nông sản.",
                category = QuestCategory.DailyBoard,
                goalType = QuestGoalType.CatchAnyFish,
                targetCount = 2,
                rewardGold = 180,
                rewardSkillType = SkillType.Fishing,
                rewardSkillExp = 65f,
                generatedDay = day
            },
            new QuestEntry
            {
                questId = $"daily_d{day}_ore",
                title = $"[Ngày {day}] Tiếp Tế Quặng Lò Rèn",
                description = "Đào và thu thập 3 viên quặng bất kỳ trong hang động.",
                category = QuestCategory.DailyBoard,
                goalType = QuestGoalType.GatherOre,
                targetCount = 3,
                rewardGold = 190,
                rewardSkillType = SkillType.Blacksmithing,
                rewardSkillExp = 65f,
                generatedDay = day
            },
            new QuestEntry
            {
                questId = $"daily_d{day}_slime",
                title = $"[Ngày {day}] Tuần Tra Diệt Slime",
                description = "Hạ gục 2 con Slime đang lảng vảng quanh trang trại.",
                category = QuestCategory.DailyBoard,
                goalType = QuestGoalType.DefeatEnemies,
                targetCount = 2,
                rewardGold = 170,
                rewardSkillType = SkillType.Combat,
                rewardSkillExp = 60f,
                generatedDay = day
            },
            new QuestEntry
            {
                questId = $"daily_d{day}_crop",
                title = $"[Ngày {day}] Chăm Chỉ Đồng Áng",
                description = "Thu hoạch 2 lượt nông sản bất kỳ từ các ô đất trồng.",
                category = QuestCategory.DailyBoard,
                goalType = QuestGoalType.HarvestAnyCrop,
                targetCount = 2,
                rewardGold = 160,
                rewardSkillType = SkillType.Farming,
                rewardSkillExp = 60f,
                generatedDay = day
            }
        };

        int idx1 = Mathf.Abs(day * 3) % pool.Length;
        int idx2 = (idx1 + 2) % pool.Length;

        if (FindQuest(pool[idx1].questId) == null) quests.Add(pool[idx1]);
        if (FindQuest(pool[idx2].questId) == null) quests.Add(pool[idx2]);

        EnsureValidTrackedQuest();
        OnQuestsChanged?.Invoke();
    }

    private void AdvanceGoal(QuestGoalType goalType, int delta)
    {
        if (delta <= 0) return;
        bool changed = false;

        for (int i = 0; i < quests.Count; i++)
        {
            QuestEntry q = quests[i];
            if (q == null || q.isCompleted || q.goalType != goalType) continue;

            q.currentCount = Mathf.Min(q.targetCount, q.currentCount + delta);
            changed = true;

            if (q.currentCount >= q.targetCount)
                MarkCompleted(q);
        }

        if (changed)
            OnQuestsChanged?.Invoke();
    }

    private void CheckReachGoldQuests()
    {
        if (boundEconomy == null) return;
        int gold = boundEconomy.currentGold;
        bool changed = false;

        for (int i = 0; i < quests.Count; i++)
        {
            QuestEntry q = quests[i];
            if (q == null || q.isCompleted || q.goalType != QuestGoalType.ReachGold) continue;

            if (gold != q.currentCount)
            {
                q.currentCount = Mathf.Min(q.targetCount, gold);
                changed = true;
                if (q.currentCount >= q.targetCount)
                    MarkCompleted(q);
            }
        }

        if (changed)
            OnQuestsChanged?.Invoke();
    }

    private void MarkCompleted(QuestEntry q)
    {
        if (q.isCompleted) return;
        q.isCompleted = true;
        q.currentCount = q.targetCount;
        AudioManager.Play(SoundId.MutationSparkle, 0.85f, 0.02f);
        ShowToast($"Hoàn thành nhiệm vụ: '{q.title}'! Bấm [J] để nhận thưởng.");
        OnQuestCompleted?.Invoke(q);
    }

    private void EnsureValidTrackedQuest()
    {
        QuestEntry current = FindQuest(trackedQuestId);
        if (current != null && !current.isRewardClaimed)
            return;

        // Ưu tiên nhiệm vụ đã xong chưa nhận thưởng, tiếp theo là nhiệm vụ chính, cuối cùng là nhiệm vụ ngày
        for (int i = 0; i < quests.Count; i++)
        {
            if (quests[i] != null && quests[i].CanClaim)
            {
                trackedQuestId = quests[i].questId;
                return;
            }
        }
        for (int i = 0; i < quests.Count; i++)
        {
            if (quests[i] != null && !quests[i].isRewardClaimed && quests[i].category == QuestCategory.MainStory)
            {
                trackedQuestId = quests[i].questId;
                return;
            }
        }
        for (int i = 0; i < quests.Count; i++)
        {
            if (quests[i] != null && !quests[i].isRewardClaimed)
            {
                trackedQuestId = quests[i].questId;
                return;
            }
        }

        trackedQuestId = string.Empty;
    }

    private QuestEntry FindQuest(string id)
    {
        if (string.IsNullOrEmpty(id)) return null;
        for (int i = 0; i < quests.Count; i++)
        {
            if (quests[i] != null && string.Equals(quests[i].questId, id, StringComparison.Ordinal))
                return quests[i];
        }
        return null;
    }

    private int GetCurrentDay()
    {
        if (SeasonWeatherManager.Instance != null) return SeasonWeatherManager.Instance.currentDay;
        if (TimeManager.Instance != null) return TimeManager.Instance.currentDay;
        return 1;
    }

    private void BindDynamicSystems()
    {
        if (boundHotbar == null)
        {
            boundHotbar = FindAnyObjectByType<HotbarManager>();
            if (boundHotbar != null)
            {
                boundHotbar.OnItemAddedDetailed -= HandleItemAddedDetailed;
                boundHotbar.OnItemAddedDetailed += HandleItemAddedDetailed;
            }
        }

        if (boundEconomy == null)
        {
            boundEconomy = EconomyManager.Instance != null ? EconomyManager.Instance : FindAnyObjectByType<EconomyManager>();
            if (boundEconomy != null)
            {
                boundEconomy.OnGoldChanged -= HandleGoldChanged;
                boundEconomy.OnGoldChanged += HandleGoldChanged;
            }
        }

        if (boundWeather == null)
        {
            boundWeather = SeasonWeatherManager.Instance != null ? SeasonWeatherManager.Instance : FindAnyObjectByType<SeasonWeatherManager>();
            if (boundWeather != null)
            {
                boundWeather.OnNewDay -= HandleNewDay;
                boundWeather.OnNewDay += HandleNewDay;
            }
        }
    }

    private void UnbindDynamicSystems()
    {
        if (boundHotbar != null)
        {
            boundHotbar.OnItemAddedDetailed -= HandleItemAddedDetailed;
            boundHotbar = null;
        }
        if (boundEconomy != null)
        {
            boundEconomy.OnGoldChanged -= HandleGoldChanged;
            boundEconomy = null;
        }
        if (boundWeather != null)
        {
            boundWeather.OnNewDay -= HandleNewDay;
            boundWeather = null;
        }
    }

    private void HandleCropPlanted(CropData crop) => AdvanceGoal(QuestGoalType.PlantAnyCrop, 1);

    private void HandleCropHarvested(CropData crop, MutationInstance mut, int amount)
    {
        AdvanceGoal(QuestGoalType.HarvestAnyCrop, 1);
        if (mut != null && mut.IsValid)
            AdvanceGoal(QuestGoalType.HarvestMutatedCrop, 1);
    }

    private void HandleEquipmentForged(ItemData baseItem, ForgedEquipmentInstance forged)
    {
        AdvanceGoal(QuestGoalType.ForgeEquipment, 1);
    }

    private void HandleEnemyDied(EnemyHealth enemy)
    {
        AdvanceGoal(QuestGoalType.DefeatEnemies, 1);
    }

    private void HandleItemAddedDetailed(
        ItemData item,
        int amount,
        MutationInstance mut,
        ForgedEquipmentInstance forged,
        CaughtFishInstance fish)
    {
        if (item == null || amount <= 0) return;

        if (item.toolType == ToolType.Fish || (fish != null && fish.IsValid))
            AdvanceGoal(QuestGoalType.CatchAnyFish, amount);
        else if (item.toolType == ToolType.Ore)
            AdvanceGoal(QuestGoalType.GatherOre, amount);
        else if (item.name.IndexOf("Wood", StringComparison.OrdinalIgnoreCase) >= 0)
            AdvanceGoal(QuestGoalType.GatherWood, amount);
    }

    private void HandleGoldChanged(int _) => CheckReachGoldQuests();
    private void HandleNewDay(int newDay) => GenerateDailyQuestsForDay(newDay);

    private static void ShowToast(string msg)
    {
        if (PauseSettingsUI.Instance != null)
            PauseSettingsUI.Instance.ShowToast(msg);
        else if (PlayerHUDController.Instance != null)
            PlayerHUDController.Instance.ShowWarning(msg);
    }
}
