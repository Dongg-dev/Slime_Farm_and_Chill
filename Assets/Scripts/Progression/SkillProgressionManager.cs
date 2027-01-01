using System;
using System.Collections.Generic;
using UnityEngine;

public enum SkillType
{
    Farming,
    Fishing,
    Blacksmithing,
    Combat,
    Foraging
}

[Serializable]
public class SkillProgress
{
    public SkillType skillType;
    public int level = 1;
    public float currentExp = 0f;
}

/// <summary>
/// Hệ thống Cấp độ Nghề & Perk thực tế (5 kỹ năng: Nông Nghiệp, Câu Cá, Rèn Đúc, Chiến Đấu, Thu Lượm).
/// Tự động lắng nghe hành động trong game, cộng EXP, lên cấp, cộng Max HP / Max Stamina / Tỉ lệ Đột biến.
/// </summary>
public class SkillProgressionManager : MonoBehaviour
{
    public static SkillProgressionManager Instance { get; private set; }

    public const int MaxSkillLevel = 10;

    [Header("Tiến trình 5 Kỹ năng Nghề")]
    public List<SkillProgress> skills = new List<SkillProgress>();

    [Header("Chỉ số gốc trước khi cộng Perk")]
    public float baseMaxHP = 100f;
    public float baseMaxStamina = 100f;
    private bool hasCapturedBaseStats = false;

    public event Action<SkillType, int> OnSkillLevelUp;
    public event Action OnSkillsChanged;

    private HotbarManager boundHotbar;
    private PlayerStats boundStats;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        EnsureAllSkillsInitialized();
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
        CaptureAndApplyStatPerks();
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
        if (boundHotbar == null || boundStats == null)
            BindDynamicSystems();
    }

    public void EnsureAllSkillsInitialized()
    {
        SkillType[] all = (SkillType[])Enum.GetValues(typeof(SkillType));
        for (int i = 0; i < all.Length; i++)
        {
            SkillType st = all[i];
            if (GetSkill(st) == null)
            {
                skills.Add(new SkillProgress
                {
                    skillType = st,
                    level = 1,
                    currentExp = 0f
                });
            }
        }
    }

    public SkillProgress GetSkill(SkillType type)
    {
        for (int i = 0; i < skills.Count; i++)
        {
            if (skills[i] != null && skills[i].skillType == type)
                return skills[i];
        }
        return null;
    }

    public int GetLevel(SkillType type)
    {
        SkillProgress sp = GetSkill(type);
        return sp != null ? Mathf.Clamp(sp.level, 1, MaxSkillLevel) : 1;
    }

    public static float GetExpRequiredForNextLevel(int currentLevel)
    {
        int lv = Mathf.Max(1, currentLevel);
        return 100f + (lv - 1) * 75f;
    }

    public void AddExp(SkillType type, float amount)
    {
        if (amount <= 0f) return;
        EnsureAllSkillsInitialized();

        SkillProgress sp = GetSkill(type);
        if (sp == null || sp.level >= MaxSkillLevel) return;

        sp.currentExp += amount;
        bool leveledUp = false;

        while (sp.level < MaxSkillLevel)
        {
            float needed = GetExpRequiredForNextLevel(sp.level);
            if (sp.currentExp < needed) break;
            sp.currentExp -= needed;
            sp.level++;
            leveledUp = true;

            AudioManager.Play(SoundId.MutationSparkle, 0.9f, 0.02f);
            string toast = $"Lên cấp {GetSkillDisplayName(type)} Lv.{sp.level}! ({GetPerkSummary(type, sp.level)})";
            ShowToast(toast);
            OnSkillLevelUp?.Invoke(type, sp.level);
        }

        if (sp.level >= MaxSkillLevel)
            sp.currentExp = 0f;

        if (leveledUp)
            CaptureAndApplyStatPerks();

        OnSkillsChanged?.Invoke();
    }

    #region Perk Getters (tác động thực tế vào gameplay)
    public static float GetFarmingMutationBonus()
    {
        if (Instance == null) return 0f;
        int lv = Instance.GetLevel(SkillType.Farming);
        return Mathf.Max(0, lv - 1) * 0.02f; // +2% mỗi cấp (tối đa +18%)
    }

    public static float GetToolStaminaMultiplier(ForgedEquipmentInstance forged = null)
    {
        float mult = 1f;
        if (Instance != null)
        {
            int lv = Instance.GetLevel(SkillType.Farming);
            mult -= Mathf.Max(0, lv - 1) * 0.04f;
        }
        if (forged != null && forged.IsValid)
        {
            mult -= (int)forged.EffectiveRarity * 0.05f;
        }
        return Mathf.Clamp(mult, 0.45f, 1f);
    }

    /// <summary>
    /// Tính bậc phạm vi công cụ Hybrid (1 = 1x1, 2 = 1x3, 3 = 3x3):
    /// Lấy mức CAO HƠN giữa [Trục 1: Công cụ đã Rèn trên Đe] và [Trục 2: Cấp Kỹ năng Nông Nghiệp].
    /// </summary>
    public static int GetHybridToolAreaTier(ForgedEquipmentInstance forged)
    {
        int forgedTier = GetForgedToolAreaTier(forged);
        int skillTier = GetSkillToolAreaTier();
        return Mathf.Max(forgedTier, skillTier);
    }

    public static int GetForgedToolAreaTier(ForgedEquipmentInstance forged)
    {
        if (forged == null || !forged.IsValid) return 1;
        int effPower = forged.GetEffectiveToolPower();
        MutationRarity rarity = forged.EffectiveRarity;

        if (forged.enhanceLevel >= 6 || rarity >= MutationRarity.Epic || effPower >= 6)
            return 3; // 3x3
        if (forged.enhanceLevel >= 3 || rarity >= MutationRarity.Rare || effPower >= 3)
            return 2; // 1x3
        return 1;
    }

    public static int GetSkillToolAreaTier()
    {
        if (Instance == null) return 1;
        int lv = Instance.GetLevel(SkillType.Farming);
        if (lv >= 8) return 3; // Lv.8+ tự mở 3x3
        if (lv >= 4) return 2; // Lv.4+ tự mở 1x3
        return 1;
    }

    public static string FormatAreaTierLabel(int tier) => tier switch
    {
        3 => "3x3 (9 ô)",
        2 => "1x3 (3 ô)",
        _ => "1x1 (1 ô)"
    };

    public static float GetFishingRareBonus()
    {
        if (Instance == null) return 0f;
        int lv = Instance.GetLevel(SkillType.Fishing);
        return Mathf.Max(0, lv - 1) * 0.05f;
    }

    public static float GetForgeSuccessBonus()
    {
        if (Instance == null) return 0f;
        int lv = Instance.GetLevel(SkillType.Blacksmithing);
        return Mathf.Max(0, lv - 1) * 0.015f;
    }

    public static float GetCombatDamageMultiplier()
    {
        if (Instance == null) return 1f;
        int lv = Instance.GetLevel(SkillType.Combat);
        return 1f + Mathf.Max(0, lv - 1) * 0.05f;
    }
    #endregion

    public static string GetSkillDisplayName(SkillType type)
    {
        return type switch
        {
            SkillType.Farming => "Nông Nghiệp",
            SkillType.Fishing => "Câu Cá",
            SkillType.Blacksmithing => "Rèn Đúc",
            SkillType.Combat => "Chiến Đấu",
            SkillType.Foraging => "Thu Lượm",
            _ => type.ToString()
        };
    }

    public static string GetPerkSummary(SkillType type, int level)
    {
        int bonusLv = Mathf.Max(0, level - 1);
        string farmArea = level >= 8 ? " | Phạm vi 3x3" : (level >= 4 ? " | Phạm vi 1x3 (Lv.8 mở 3x3)" : " | Lv.4 mở 1x3");
        return type switch
        {
            SkillType.Farming => $"+{bonusLv * 2}% Đột biến | -{bonusLv * 4}% Stamina{farmArea}",
            SkillType.Fishing => $"+{bonusLv * 5}% May mắn cá hiếm",
            SkillType.Blacksmithing => $"+{bonusLv * 1.5f:0.#}% Tỉ lệ cường hóa đe rèn",
            SkillType.Combat => $"+{bonusLv * 10} Max HP | +{bonusLv * 5}% Sát thương",
            SkillType.Foraging => $"+{bonusLv * 8} Max Stamina",
            _ => string.Empty
        };
    }

    public List<SkillProgress> ExportSaveData()
    {
        EnsureAllSkillsInitialized();
        List<SkillProgress> copy = new List<SkillProgress>(skills.Count);
        for (int i = 0; i < skills.Count; i++)
        {
            copy.Add(new SkillProgress
            {
                skillType = skills[i].skillType,
                level = skills[i].level,
                currentExp = skills[i].currentExp
            });
        }
        return copy;
    }

    public void RestoreFromSave(List<SkillProgress> saved)
    {
        EnsureAllSkillsInitialized();
        if (saved == null || saved.Count == 0)
        {
            for (int i = 0; i < skills.Count; i++)
            {
                skills[i].level = 1;
                skills[i].currentExp = 0f;
            }
        }
        else
        {
            for (int i = 0; i < saved.Count; i++)
            {
                SkillProgress s = saved[i];
                if (s == null) continue;
                SkillProgress target = GetSkill(s.skillType);
                if (target != null)
                {
                    target.level = Mathf.Clamp(s.level, 1, MaxSkillLevel);
                    target.currentExp = Mathf.Max(0f, s.currentExp);
                }
            }
        }

        CaptureAndApplyStatPerks();
        OnSkillsChanged?.Invoke();
    }

    private void CaptureAndApplyStatPerks()
    {
        if (boundStats == null)
            boundStats = PlayerStats.Instance != null ? PlayerStats.Instance : FindAnyObjectByType<PlayerStats>();
        if (boundStats == null) return;

        if (!hasCapturedBaseStats)
        {
            baseMaxHP = Mathf.Max(50f, boundStats.maxHP);
            baseMaxStamina = Mathf.Max(50f, boundStats.maxStamina);
            hasCapturedBaseStats = true;
        }

        int combatBonusLv = Mathf.Max(0, GetLevel(SkillType.Combat) - 1);
        int forageBonusLv = Mathf.Max(0, GetLevel(SkillType.Foraging) - 1);

        float targetMaxHp = baseMaxHP + combatBonusLv * 10f;
        float targetMaxStam = baseMaxStamina + forageBonusLv * 8f;

        if (!Mathf.Approximately(boundStats.maxHP, targetMaxHp) || !Mathf.Approximately(boundStats.maxStamina, targetMaxStam))
        {
            float hpDelta = Mathf.Max(0f, targetMaxHp - boundStats.maxHP);
            float stamDelta = Mathf.Max(0f, targetMaxStam - boundStats.maxStamina);
            boundStats.SetStatsFromSave(
                boundStats.currentHP + hpDelta,
                targetMaxHp,
                boundStats.currentStamina + stamDelta,
                targetMaxStam);
        }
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

        if (boundStats == null)
            boundStats = PlayerStats.Instance != null ? PlayerStats.Instance : FindAnyObjectByType<PlayerStats>();
    }

    private void UnbindDynamicSystems()
    {
        if (boundHotbar != null)
        {
            boundHotbar.OnItemAddedDetailed -= HandleItemAddedDetailed;
            boundHotbar = null;
        }
    }

    private void HandleCropPlanted(CropData crop)
    {
        AddExp(SkillType.Farming, 10f);
    }

    private void HandleCropHarvested(CropData crop, MutationInstance mut, int amount)
    {
        float xp = 22f + Mathf.Max(0, amount - 1) * 6f;
        if (mut != null && mut.IsValid)
            xp += 25f + (int)mut.GetEffectiveRarity() * 15f;
        AddExp(SkillType.Farming, xp);
    }

    private void HandleEquipmentForged(ItemData baseItem, ForgedEquipmentInstance forged)
    {
        float xp = 55f;
        if (forged != null && forged.IsValid)
            xp += forged.enhanceLevel * 12f + (int)forged.EffectiveRarity * 15f;
        AddExp(SkillType.Blacksmithing, xp);
    }

    private void HandleEnemyDied(EnemyHealth enemy)
    {
        AddExp(SkillType.Combat, 35f);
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
        {
            float xp = 28f;
            if (fish != null && fish.IsValid)
                xp += (int)fish.rarity * 18f + fish.weightKg * 4f;
            AddExp(SkillType.Fishing, xp);
        }
        else if (item.toolType == ToolType.Ore)
        {
            AddExp(SkillType.Foraging, 12f * Mathf.Min(amount, 5));
            AddExp(SkillType.Blacksmithing, 5f * Mathf.Min(amount, 5));
        }
        else if (item.name.IndexOf("Wood", StringComparison.OrdinalIgnoreCase) >= 0 ||
                 item.name.IndexOf("Stone", StringComparison.OrdinalIgnoreCase) >= 0 ||
                 item.name.IndexOf("Coconut", StringComparison.OrdinalIgnoreCase) >= 0 ||
                 item.name.IndexOf("Pearl", StringComparison.OrdinalIgnoreCase) >= 0 ||
                 item.name.IndexOf("Seashell", StringComparison.OrdinalIgnoreCase) >= 0 ||
                 item.name.IndexOf("Starfish", StringComparison.OrdinalIgnoreCase) >= 0 ||
                 item.name.IndexOf("Seaweed", StringComparison.OrdinalIgnoreCase) >= 0)
        {
            AddExp(SkillType.Foraging, 10f * Mathf.Min(amount, 5));
        }
    }

    private static void ShowToast(string msg)
    {
        if (PauseSettingsUI.Instance != null)
            PauseSettingsUI.Instance.ShowToast(msg);
        else if (PlayerHUDController.Instance != null)
            PlayerHUDController.Instance.ShowWarning(msg);
    }
}
