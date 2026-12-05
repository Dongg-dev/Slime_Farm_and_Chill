using System;
using System.Collections.Generic;
using UnityEngine;

public enum CropMutationType
{
    Giant,       // Khổng lồ: phóng to kích thước cây trên ô đất
    HighYield,   // Năng suất cao: tăng sản lượng khi thu hoạch
    SpecialStat  // Trái cây tăng chỉ số đặc biệt khi thu hoạch vào Hotbar
}

public enum MutationRarity
{
    Common,
    Uncommon,
    Rare,
    Epic,
    Legendary
}

public static class MutationRarityUtility
{
    public static Color GetColor(MutationRarity rarity)
    {
        return rarity switch
        {
            MutationRarity.Common => new Color32(168, 176, 189, 255),    // Xám (#A8B0BD)
            MutationRarity.Uncommon => new Color32(76, 217, 100, 255),   // Xanh lá (#4CD964)
            MutationRarity.Rare => new Color32(56, 160, 255, 255),       // Xanh dương (#38A0FF)
            MutationRarity.Epic => new Color32(184, 89, 245, 255),       // Tím (#B859F5)
            MutationRarity.Legendary => new Color32(255, 179, 0, 255),   // Vàng cam (#FFB300)
            _ => new Color32(168, 176, 189, 255)
        };
    }

    public static string GetHexColor(MutationRarity rarity)
    {
        return ColorUtility.ToHtmlStringRGB(GetColor(rarity));
    }

    public static string GetDisplayName(MutationRarity rarity)
    {
        return rarity switch
        {
            MutationRarity.Common => "Thường",
            MutationRarity.Uncommon => "Khá",
            MutationRarity.Rare => "Hiếm",
            MutationRarity.Epic => "Sử Thi",
            MutationRarity.Legendary => "Huyền Thoại",
            _ => "Thường"
        };
    }

    public static string GetRichTextTag(MutationRarity rarity)
    {
        return $"<color=#{GetHexColor(rarity)}>[{GetDisplayName(rarity)}]</color>";
    }

    public static MutationRarity EvaluateRarity(float qualityScore)
    {
        float clamped = Mathf.Clamp01(qualityScore);
        if (clamped >= 0.92f) return MutationRarity.Legendary;
        if (clamped >= 0.75f) return MutationRarity.Epic;
        if (clamped >= 0.45f) return MutationRarity.Rare;
        return MutationRarity.Uncommon;
    }
}

public enum MutationEffectType
{
    None,
    HealHP,         // Hồi máu khi sử dụng
    RestoreStamina, // Hồi thể lực khi sử dụng
    SpeedBoost,     // Tăng tốc độ di chuyển (theo thời gian)
    JumpBoost,      // Tăng lực nhảy (theo thời gian)
    LuckBoost,      // Tăng may mắn (theo thời gian)
    EnergyRegen,    // Hồi năng lượng theo thời gian
    BonusSellValue, // Cộng thêm giá bán (%)
    BonusYield      // Cộng thêm sản lượng thu hoạch
}

[Serializable]
public struct MutationEffectRange
{
    public MutationEffectType effectType;
    [Tooltip("Tên hiển thị tùy chọn (để trống sẽ tự dùng tên theo loại hiệu ứng)")]
    public string customLabel;
    public float minValue;
    public float maxValue;
    [Tooltip("Thời gian hiệu lực tối thiểu (giây, 0 = tức thì)")]
    [Min(0f)]
    public float minDuration;
    [Tooltip("Thời gian hiệu lực tối đa (giây, 0 = tức thì)")]
    [Min(0f)]
    public float maxDuration;
    [Tooltip("Xác suất xuất hiện hiệu ứng này khi cây đột biến (0 - 1)")]
    [Range(0f, 1f)]
    public float triggerChance;
    public bool isPercent;
}

[Serializable]
public struct RolledMutationEffect : IEquatable<RolledMutationEffect>
{
    public MutationEffectType effectType;
    public string displayName;
    public float rolledValue;
    public float rolledDuration;
    public bool isPercent;

    public bool Equals(RolledMutationEffect other)
    {
        return effectType == other.effectType
            && string.Equals(displayName, other.displayName, StringComparison.Ordinal)
            && Mathf.Approximately(rolledValue, other.rolledValue)
            && Mathf.Approximately(rolledDuration, other.rolledDuration)
            && isPercent == other.isPercent;
    }

    public override bool Equals(object obj) => obj is RolledMutationEffect other && Equals(other);

    public override int GetHashCode()
    {
        return HashCode.Combine((int)effectType, displayName ?? string.Empty, rolledValue, rolledDuration, isPercent);
    }

    public string FormatLabel()
    {
        string name = string.IsNullOrWhiteSpace(displayName) ? GetDefaultEffectName(effectType) : displayName;
        string sign = rolledValue >= 0f ? "+" : string.Empty;
        string unit = isPercent ? "%" : string.Empty;
        string dur = rolledDuration > 0.05f ? $" ({rolledDuration:0.#}s)" : string.Empty;
        return $"{sign}{rolledValue:0.#}{unit} {name}{dur}".Trim();
    }

    public static string GetDefaultEffectName(MutationEffectType type)
    {
        return type switch
        {
            MutationEffectType.HealHP => "HP",
            MutationEffectType.RestoreStamina => "Stamina",
            MutationEffectType.SpeedBoost => "Tốc độ",
            MutationEffectType.JumpBoost => "Nhảy cao",
            MutationEffectType.LuckBoost => "May mắn",
            MutationEffectType.EnergyRegen => "Hồi năng lượng",
            MutationEffectType.BonusSellValue => "Giá bán",
            MutationEffectType.BonusYield => "Sản lượng",
            _ => "Hiệu ứng"
        };
    }
}

[Serializable]
public class MutationInstance
{
    public CropMutationData sourceData;
    public string mutationName;
    public CropMutationType mutationType;
    public Color badgeColor = new Color(1f, 0.85f, 0.2f, 1f);

    [Header("Kết quả đã random cho cá thể")]
    public float rolledScale = 1f;
    public int fixedHarvestAmount = 0;
    public float yieldScaleMultiplier = 1f;
    public int bonusYieldAmount = 0;
    public float sellScaleMultiplier = 1f;
    [Tooltip("Hệ số nhân giá bán tổng hợp đã random (gồm độ to + hiệu ứng Giá bán)")]
    public float rolledPriceMultiplier = 1f;
    public int finalSellValue = 0;
    public float finalNutrition = 0f;
    public float finalHealAmount = 0f;
    public List<RolledMutationEffect> effects = new List<RolledMutationEffect>();

    [Header("Phẩm chất tự động (Rarity)")]
    [Range(0f, 1f)]
    public float qualityScore = 0f;
    public MutationRarity rarity = MutationRarity.Common;

    public bool IsValid => sourceData != null || !string.IsNullOrEmpty(mutationName);

    public MutationInstance Clone()
    {
        MutationInstance copy = new MutationInstance
        {
            sourceData = sourceData,
            mutationName = mutationName,
            mutationType = mutationType,
            badgeColor = badgeColor,
            rolledScale = rolledScale,
            fixedHarvestAmount = fixedHarvestAmount,
            yieldScaleMultiplier = yieldScaleMultiplier,
            bonusYieldAmount = bonusYieldAmount,
            sellScaleMultiplier = sellScaleMultiplier,
            rolledPriceMultiplier = rolledPriceMultiplier,
            finalSellValue = finalSellValue,
            finalNutrition = finalNutrition,
            finalHealAmount = finalHealAmount,
            qualityScore = qualityScore,
            rarity = rarity,
            effects = new List<RolledMutationEffect>()
        };

        if (effects != null)
        {
            for (int i = 0; i < effects.Count; i++)
                copy.effects.Add(effects[i]);
        }

        return copy;
    }

    public void EnsureQualityEvaluated()
    {
        if (!IsValid)
        {
            qualityScore = 0f;
            rarity = MutationRarity.Common;
            return;
        }

        if (rarity == MutationRarity.Common)
            EvaluateQuality(sourceData);
    }

    public void EvaluateQuality(CropMutationData data = null)
    {
        if (!IsValid)
        {
            qualityScore = 0f;
            rarity = MutationRarity.Common;
            return;
        }

        CropMutationData cfg = data != null ? data : sourceData;
        float scaleScore = -1f;

        if (cfg != null)
        {
            float lowScale = Mathf.Min(cfg.minScale, cfg.maxScale);
            float highScale = Mathf.Max(cfg.minScale, cfg.maxScale);
            if (highScale - lowScale > 0.001f)
                scaleScore = Mathf.InverseLerp(lowScale, highScale, rolledScale);
        }
        else if (rolledScale > 1.001f)
        {
            scaleScore = Mathf.InverseLerp(1f, 2.1f, rolledScale);
        }

        float avgEffectScore = -1f;
        int scoredEffects = 0;
        float effectScoreSum = 0f;
        int possibleCount = 0;

        if (effects != null && effects.Count > 0 && cfg != null && cfg.possibleEffects != null && cfg.possibleEffects.Count > 0)
        {
            for (int i = 0; i < cfg.possibleEffects.Count; i++)
            {
                if (cfg.possibleEffects[i].effectType != MutationEffectType.None)
                    possibleCount++;
            }

            float scaleDelta = Mathf.Max(0f, rolledScale - 1f);
            float currentEffectScale = Mathf.Max(0.1f, 1f + scaleDelta * cfg.sizeToEffectFactor);

            for (int i = 0; i < effects.Count; i++)
            {
                RolledMutationEffect fx = effects[i];
                if (TryFindEffectRange(cfg.possibleEffects, fx, out MutationEffectRange range))
                {
                    float minEff = Mathf.Min(range.minValue, range.maxValue) * currentEffectScale;
                    float maxEff = Mathf.Max(range.minValue, range.maxValue) * currentEffectScale;
                    if (maxEff - minEff > 0.001f)
                    {
                        float valScore = Mathf.InverseLerp(minEff, maxEff, fx.rolledValue);
                        float minDur = Mathf.Min(range.minDuration, range.maxDuration);
                        float maxDur = Mathf.Max(range.minDuration, range.maxDuration);
                        if (maxDur - minDur > 0.001f)
                        {
                            float durScore = Mathf.InverseLerp(minDur, maxDur, fx.rolledDuration);
                            valScore = valScore * 0.85f + durScore * 0.15f;
                        }
                        effectScoreSum += valScore;
                        scoredEffects++;
                    }
                }
            }

            if (scoredEffects > 0)
                avgEffectScore = effectScoreSum / scoredEffects;
        }

        float rawScore;
        if (cfg != null && cfg.minRolledEffects == 0 && effects != null && effects.Count > 0)
        {
            float bonus = avgEffectScore >= 0f ? (0.04f + 0.08f * avgEffectScore) : 0.04f;
            if (scaleScore >= 0f)
                rawScore = Mathf.Max(scaleScore, scaleScore * 0.70f + Mathf.Max(0f, avgEffectScore) * 0.30f) + bonus;
            else
                rawScore = Mathf.Max(0f, avgEffectScore) + bonus;
        }
        else
        {
            int baseMinEffects = cfg != null ? Mathf.Max(1, cfg.minRolledEffects) : 1;
            int extraCount = effects != null ? Mathf.Max(0, effects.Count - baseMinEffects) : 0;
            float extraBonus = (possibleCount > 1 && extraCount > 0) ? Mathf.Min(0.21f, extraCount * 0.07f) : 0f;

            if (scaleScore >= 0f && avgEffectScore >= 0f)
                rawScore = scaleScore * 0.40f + avgEffectScore * 0.60f + extraBonus;
            else if (avgEffectScore >= 0f)
                rawScore = avgEffectScore + extraBonus;
            else if (scaleScore >= 0f)
                rawScore = scaleScore;
            else
                rawScore = 0.25f;
        }

        qualityScore = Mathf.Round(Mathf.Clamp01(rawScore) * 1000f) / 1000f;
        rarity = MutationRarityUtility.EvaluateRarity(qualityScore);
    }

    private static bool TryFindEffectRange(List<MutationEffectRange> ranges, RolledMutationEffect fx, out MutationEffectRange matched)
    {
        for (int i = 0; i < ranges.Count; i++)
        {
            if (ranges[i].effectType != fx.effectType) continue;
            string expectedLabel = string.IsNullOrWhiteSpace(ranges[i].customLabel)
                ? RolledMutationEffect.GetDefaultEffectName(ranges[i].effectType)
                : ranges[i].customLabel.Trim();
            if (string.Equals(expectedLabel, fx.displayName, StringComparison.Ordinal))
            {
                matched = ranges[i];
                return true;
            }
        }

        for (int i = 0; i < ranges.Count; i++)
        {
            if (ranges[i].effectType == fx.effectType)
            {
                matched = ranges[i];
                return true;
            }
        }

        matched = default;
        return false;
    }

    public MutationRarity GetEffectiveRarity()
    {
        EnsureQualityEvaluated();
        return rarity;
    }

    public Color GetRarityColor()
    {
        return MutationRarityUtility.GetColor(GetEffectiveRarity());
    }

    public string GetRarityName()
    {
        return MutationRarityUtility.GetDisplayName(GetEffectiveRarity());
    }

    public string GetRarityRichTextTag()
    {
        return MutationRarityUtility.GetRichTextTag(GetEffectiveRarity());
    }

    public float GetEffectivePriceMultiplier()
    {
        if (rolledPriceMultiplier > 0.001f && !Mathf.Approximately(rolledPriceMultiplier, 1f))
            return rolledPriceMultiplier;

        float bonusSellPct = 0f;
        if (effects != null)
        {
            for (int i = 0; i < effects.Count; i++)
            {
                if (effects[i].effectType == MutationEffectType.BonusSellValue)
                    bonusSellPct += effects[i].rolledValue;
            }
        }

        float mult = Mathf.Max(1f, sellScaleMultiplier) * (1f + Mathf.Max(0f, bonusSellPct) / 100f);
        return Mathf.Round(mult * 100f) / 100f;
    }

    public void ApplyBaseItemStats(ItemData baseItem)
    {
        float baseNutr = baseItem != null ? baseItem.GetBaseStaminaRestoreAmount() : 0f;
        float baseHeal = baseItem != null ? baseItem.GetBaseHealAmount() : 0f;
        int baseSell = baseItem != null ? baseItem.GetBaseSellPrice() : 0;

        float extraNutr = sourceData != null ? sourceData.baseBonusNutrition : 0f;
        float extraHeal = sourceData != null ? sourceData.baseBonusHealAmount : 0f;
        float bonusSellPct = 0f;

        if (effects != null)
        {
            for (int i = 0; i < effects.Count; i++)
            {
                RolledMutationEffect fx = effects[i];
                switch (fx.effectType)
                {
                    case MutationEffectType.HealHP:
                        extraHeal += fx.rolledValue;
                        break;
                    case MutationEffectType.RestoreStamina:
                        extraNutr += fx.rolledValue;
                        break;
                    case MutationEffectType.BonusSellValue:
                        bonusSellPct += fx.rolledValue;
                        break;
                }
            }
        }

        float scaleDelta = Mathf.Max(0f, rolledScale - 1f);
        float statScale = 1f + scaleDelta * (sourceData != null ? Mathf.Max(0f, sourceData.sizeToStatFactor) : 1f);
        finalHealAmount = Mathf.Round((baseHeal * statScale + extraHeal) * 10f) / 10f;
        finalNutrition = Mathf.Round((baseNutr * statScale + extraNutr) * 10f) / 10f;

        float totalSellMult = Mathf.Max(1f, sellScaleMultiplier) * (1f + Mathf.Max(0f, bonusSellPct) / 100f);
        rolledPriceMultiplier = Mathf.Round(totalSellMult * 100f) / 100f;
        finalSellValue = baseSell > 0
            ? Mathf.Max(1, Mathf.RoundToInt(baseSell * rolledPriceMultiplier))
            : Mathf.RoundToInt(10f * Mathf.Max(1f, rolledScale) * rolledPriceMultiplier);
    }

    public int CalculateYield(int baseAmount)
    {
        if (fixedHarvestAmount > 0)
            return fixedHarvestAmount;
        if (sourceData != null && sourceData.fixedHarvestAmount > 0)
            return sourceData.fixedHarvestAmount;

        int extraEffectYield = 0;
        if (effects != null)
        {
            for (int i = 0; i < effects.Count; i++)
            {
                if (effects[i].effectType == MutationEffectType.BonusYield)
                    extraEffectYield += Mathf.RoundToInt(effects[i].rolledValue);
            }
        }

        float scaled = Mathf.Max(0, baseAmount) * Mathf.Max(1f, yieldScaleMultiplier);
        return Mathf.Max(1, Mathf.RoundToInt(scaled) + Mathf.Max(0, bonusYieldAmount) + Mathf.Max(0, extraEffectYield));
    }

    public string GetMutationSummary()
    {
        return GetMutationSummary(true);
    }

    public string GetMutationSummary(bool includeRarityTag)
    {
        EnsureQualityEvaluated();
        List<string> lines = new List<string>();
        string header = includeRarityTag
            ? $"{GetRarityRichTextTag()} Đột biến: {mutationName} (Độ to x{rolledScale:0.00})"
            : $"Đột biến: {mutationName} (Độ to x{rolledScale:0.00})";
        lines.Add(header);

        List<string> valueParts = new List<string>();
        if (yieldScaleMultiplier > 1.01f || bonusYieldAmount > 0)
            valueParts.Add($"Sản lượng x{yieldScaleMultiplier:0.##}" + (bonusYieldAmount > 0 ? $" +{bonusYieldAmount}" : string.Empty));
        if (finalSellValue > 0)
            valueParts.Add($"Giá: {finalSellValue} Gold (x{sellScaleMultiplier:0.##})");
        if (valueParts.Count > 0)
            lines.Add(string.Join(" | ", valueParts));

        if (effects != null && effects.Count > 0)
        {
            List<string> effectLabels = new List<string>();
            for (int i = 0; i < effects.Count; i++)
                effectLabels.Add(effects[i].FormatLabel());
            lines.Add($"Hiệu ứng: {string.Join(", ", effectLabels)}");
        }

        return string.Join("\n", lines);
    }

    public static bool AreCompatible(MutationInstance a, MutationInstance b)
    {
        bool aValid = a != null && a.IsValid;
        bool bValid = b != null && b.IsValid;
        if (!aValid && !bValid) return true;
        if (aValid != bValid) return false;

        if (a.sourceData != b.sourceData) return false;
        if (!string.Equals(a.mutationName, b.mutationName, StringComparison.Ordinal)) return false;
        if (a.mutationType != b.mutationType) return false;
        if (!Mathf.Approximately(a.rolledScale, b.rolledScale)) return false;
        if (a.fixedHarvestAmount != b.fixedHarvestAmount) return false;
        if (!Mathf.Approximately(a.yieldScaleMultiplier, b.yieldScaleMultiplier)) return false;
        if (a.bonusYieldAmount != b.bonusYieldAmount) return false;
        if (!Mathf.Approximately(a.sellScaleMultiplier, b.sellScaleMultiplier)) return false;
        if (!Mathf.Approximately(a.GetEffectivePriceMultiplier(), b.GetEffectivePriceMultiplier())) return false;
        if (a.finalSellValue != b.finalSellValue) return false;
        if (!Mathf.Approximately(a.finalNutrition, b.finalNutrition)) return false;
        if (!Mathf.Approximately(a.finalHealAmount, b.finalHealAmount)) return false;
        if (a.GetEffectiveRarity() != b.GetEffectiveRarity()) return false;

        int countA = a.effects != null ? a.effects.Count : 0;
        int countB = b.effects != null ? b.effects.Count : 0;
        if (countA != countB) return false;

        for (int i = 0; i < countA; i++)
        {
            if (!a.effects[i].Equals(b.effects[i]))
                return false;
        }

        return true;
    }
}

[CreateAssetMenu(fileName = "NewCropMutation", menuName = "Farming/Crop Mutation Data")]
public class CropMutationData : ScriptableObject
{
    [Header("Thông tin & Tỉ lệ đột biến")]
    public string mutationName = "Khổng lồ";
    public CropMutationType mutationType = CropMutationType.Giant;
    [Tooltip("Tỉ lệ xuất hiện đột biến này (0 = 0%, 1 = 100%)")]
    [Range(0f, 1f)]
    public float mutationChance = 0.15f;
    [Tooltip("Màu nhãn hiển thị cho vật phẩm đột biến trong Hotbar & Balo")]
    public Color uiBadgeColor = new Color(1f, 0.85f, 0.2f, 1f);

    [Header("Khoảng độ to ngẫu nhiên trên SoilPlot")]
    [Tooltip("Giai đoạn tối thiểu bắt đầu hiện hình thái đột biến (0 = ngay khi trồng)")]
    [Min(0)]
    public int minVisibleStage = 0;
    [Tooltip("Độ to tối thiểu khi random cho từng cá thể")]
    [Min(0.1f)]
    public float minScale = 1.25f;
    [Tooltip("Độ to tối đa khi random cho từng cá thể")]
    [Min(0.1f)]
    public float maxScale = 1.85f;
    [Tooltip("Độ dốc phân phối xác suất độ to (1 = đều, > 1 = càng to tỉ lệ càng thấp)")]
    [Min(1f)]
    public float scaleRarityExponent = 1f;

    [Header("Hệ số scale chỉ số theo độ to")]
    [Tooltip("Hệ số phóng đại giá bán theo phần độ to vượt quá 1 (VD: 1 = tỉ lệ thuận theo độ to)")]
    [Min(0f)]
    public float sizeToSellValueFactor = 1.0f;
    [Tooltip("Hệ số phóng đại sản lượng theo phần độ to vượt quá 1")]
    [Min(0f)]
    public float sizeToYieldFactor = 0.5f;
    [Tooltip("Hệ số phóng đại HP/Stamina cơ bản theo độ to")]
    [Min(0f)]
    public float sizeToStatFactor = 0.6f;
    [Tooltip("Hệ số phóng đại chỉ số hiệu ứng theo phần độ to vượt quá 1")]
    [Min(0f)]
    public float sizeToEffectFactor = 0.5f;

    [Header("Vật liệu, màu sắc & Prefab thay thế")]
    [Tooltip("Material thay thế tùy chọn cho toàn bộ renderer của cây")]
    public Material overrideMaterial;
    [Tooltip("Đổi màu sắc cây khi đột biến")]
    public bool overrideColor = false;
    public Color mutationColor = Color.white;
    [Tooltip("Bật hiệu ứng phát sáng (Emission) cho cây đột biến")]
    public bool enableEmission = false;
    [ColorUsage(true, true)]
    public Color emissionColor = new Color(1f, 0.8f, 0.2f, 1f);

    [Tooltip("Prefab model thay thế tùy chọn khi cây đột biến")]
    public GameObject replacementPrefab;
    [Tooltip("Chỉ thay bằng replacementPrefab khi cây đã chín; tắt nếu muốn thay từ minVisibleStage")]
    public bool replaceOnlyAtMatureStage = true;

    [Header("VFX hạt phát sáng trên SoilPlot")]
    [Tooltip("Prefab VFX hạt phát sáng tùy chọn (để trống sẽ tự tạo hạt phát sáng mặc định)")]
    public GameObject glowVfxPrefab;
    [Tooltip("Tự động tạo ParticleSystem phát sáng nếu chưa gán glowVfxPrefab")]
    public bool useProceduralGlowParticles = true;
    public Color glowParticleColor = new Color(1f, 0.9f, 0.35f, 1f);
    [Min(0f)]
    public float glowParticleRate = 12f;

    [Header("Năng suất & Giá bán nền")]
    [Tooltip("Nếu bật, khi thu hoạch sẽ trả về vật phẩm thường (giữ nguyên thưởng sản lượng, không giữ nhãn đột biến trong túi)")]
    public bool harvestAsNormalItem = false;
    [Tooltip("Ép cố định số lượng thu hoạch (0 = tính bình thường, 1 = luôn thu đúng 1 quả như cây Khổng lồ)")]
    [Min(0)]
    public int fixedHarvestAmount = 0;
    [Tooltip("Hệ số nhân sản lượng nền trước khi scale theo độ to")]
    [Min(1f)]
    public float baseYieldMultiplier = 1f;
    [Tooltip("Số lượng trái cộng thêm cố định khi thu hoạch")]
    [Min(0)]
    public int bonusYieldAmount = 0;
    [Tooltip("Hệ số nhân giá bán nền trước khi scale theo độ to")]
    [Min(1f)]
    public float baseSellMultiplier = 1f;
    public float baseBonusNutrition = 0f;
    public float baseBonusHealAmount = 0f;

    [Header("Danh sách hiệu ứng ngẫu nhiên (possibleEffects)")]
    [Tooltip("Số hiệu ứng tối thiểu luôn được chọn (nếu có trong possibleEffects)")]
    [Min(0)]
    public int minRolledEffects = 1;
    [Tooltip("Số hiệu ứng tối đa được chọn (0 = không giới hạn, giảm dần xác suất cho mỗi hiệu ứng thêm)")]
    [Min(0)]
    public int maxRolledEffects = 0;
    [Tooltip("Tỉ lệ gốc để xuất hiện thêm hiệu ứng kế tiếp sau hiệu ứng tối thiểu")]
    [Range(0f, 1f)]
    public float extraEffectBaseChance = 0.35f;
    [Tooltip("Hệ số giảm dần xác suất cho mỗi hiệu ứng thêm (càng nhiều hiệu ứng xác suất càng thấp)")]
    [Range(0.05f, 1f)]
    public float extraEffectChanceDecay = 0.32f;
    public List<MutationEffectRange> possibleEffects = new List<MutationEffectRange>();

    /// <summary>
    /// Bonus tỉ lệ đột biến theo thời tiết hiện tại: Storm (+0.15f), Snow (+0.10f).
    /// </summary>
    public static float GetWeatherMutationBonus()
    {
        SeasonWeatherManager swm = SeasonWeatherManager.Instance;
        if (swm == null) return 0f;

        switch (swm.currentWeather)
        {
            case WeatherType.Storm: return Mathf.Max(0f, swm.stormMutationBonus);
            case WeatherType.Snow: return Mathf.Max(0f, swm.snowMutationBonus);
            default: return 0f;
        }
    }

    public MutationInstance RollInstance(ItemData baseItem = null)
    {
        float lowScale = Mathf.Min(minScale, maxScale);
        float highScale = Mathf.Max(minScale, maxScale);
        float weightedT = Mathf.Pow(UnityEngine.Random.value, Mathf.Max(1f, scaleRarityExponent));
        float rolledScale = Mathf.Round(Mathf.Lerp(lowScale, highScale, weightedT) * 100f) / 100f;

        float scaleDelta = Mathf.Max(0f, rolledScale - 1f);
        float yieldMult = fixedHarvestAmount > 0
            ? 1f
            : Mathf.Round(Mathf.Max(1f, baseYieldMultiplier * (1f + scaleDelta * sizeToYieldFactor)) * 100f) / 100f;
        float sellMult = Mathf.Round(Mathf.Max(1f, baseSellMultiplier * (1f + scaleDelta * sizeToSellValueFactor)) * 100f) / 100f;
        float effectScale = 1f + scaleDelta * sizeToEffectFactor;

        MutationInstance instance = new MutationInstance
        {
            sourceData = this,
            mutationName = string.IsNullOrWhiteSpace(mutationName) ? mutationType.ToString() : mutationName,
            mutationType = mutationType,
            badgeColor = uiBadgeColor,
            rolledScale = rolledScale,
            fixedHarvestAmount = fixedHarvestAmount,
            yieldScaleMultiplier = yieldMult,
            bonusYieldAmount = fixedHarvestAmount > 0 ? 0 : Mathf.Max(0, bonusYieldAmount),
            sellScaleMultiplier = sellMult,
            effects = RollEffects(effectScale)
        };

        instance.ApplyBaseItemStats(baseItem);
        instance.EvaluateQuality(this);
        return instance;
    }

    private List<RolledMutationEffect> RollEffects(float effectScale)
    {
        List<RolledMutationEffect> rolled = new List<RolledMutationEffect>();
        if (possibleEffects == null || possibleEffects.Count == 0)
            return rolled;

        List<int> candidateIndices = new List<int>();
        for (int i = 0; i < possibleEffects.Count; i++)
        {
            if (possibleEffects[i].effectType != MutationEffectType.None)
                candidateIndices.Add(i);
        }

        if (candidateIndices.Count == 0)
            return rolled;

        // Xáo trộn thứ tự ứng viên để các lần random chọn được nhiều tổ hợp hiệu ứng đa dạng
        for (int i = candidateIndices.Count - 1; i > 0; i--)
        {
            int swapIdx = UnityEngine.Random.Range(0, i + 1);
            (candidateIndices[i], candidateIndices[swapIdx]) = (candidateIndices[swapIdx], candidateIndices[i]);
        }

        int limit = maxRolledEffects > 0
            ? Mathf.Min(maxRolledEffects, candidateIndices.Count)
            : candidateIndices.Count;
        int guaranteedMin = Mathf.Min(minRolledEffects, limit);

        // 1. Rút các hiệu ứng tối thiểu (theo trọng số triggerChance)
        List<int> remaining = new List<int>();
        for (int i = 0; i < candidateIndices.Count; i++)
        {
            int idx = candidateIndices[i];
            if (rolled.Count < guaranteedMin && UnityEngine.Random.value <= Mathf.Clamp01(possibleEffects[idx].triggerChance))
                rolled.Add(CreateRolledEffect(possibleEffects[idx], effectScale));
            else
                remaining.Add(idx);
        }

        for (int i = 0; i < remaining.Count && rolled.Count < guaranteedMin; i++)
        {
            rolled.Add(CreateRolledEffect(possibleEffects[remaining[i]], effectScale));
            remaining.RemoveAt(i);
            i--;
        }

        // 2. Rút thêm hiệu ứng với xác suất giảm dần theo cấp số nhân (càng nhiều hiệu ứng tỉ lệ càng thấp)
        int extraStep = 0;
        for (int i = 0; i < remaining.Count && rolled.Count < limit; i++)
        {
            MutationEffectRange range = possibleEffects[remaining[i]];
            float stepChance = Mathf.Clamp01(extraEffectBaseChance)
                * Mathf.Pow(Mathf.Clamp(extraEffectChanceDecay, 0.01f, 1f), extraStep)
                * Mathf.Clamp01(range.triggerChance);

            if (UnityEngine.Random.value > stepChance)
                break;

            rolled.Add(CreateRolledEffect(range, effectScale));
            extraStep++;
        }

        return rolled;
    }

    private static RolledMutationEffect CreateRolledEffect(MutationEffectRange range, float effectScale)
    {
        float minV = Mathf.Min(range.minValue, range.maxValue);
        float maxV = Mathf.Max(range.minValue, range.maxValue);
        float rawVal = UnityEngine.Random.Range(minV, maxV) * Mathf.Max(0.1f, effectScale);

        float minD = Mathf.Min(range.minDuration, range.maxDuration);
        float maxD = Mathf.Max(range.minDuration, range.maxDuration);
        float rawDur = maxD > 0f ? UnityEngine.Random.Range(minD, maxD) : 0f;

        return new RolledMutationEffect
        {
            effectType = range.effectType,
            displayName = string.IsNullOrWhiteSpace(range.customLabel)
                ? RolledMutationEffect.GetDefaultEffectName(range.effectType)
                : range.customLabel.Trim(),
            rolledValue = Mathf.Round(rawVal * 10f) / 10f,
            rolledDuration = Mathf.Round(rawDur * 10f) / 10f,
            isPercent = range.isPercent
        };
    }
}

public static class CropMutationVisualUtility
{
    public static void ApplyAppearance(GameObject target, CropMutationData mutation, List<Material> createdMaterials = null)
    {
        if (target == null || mutation == null) return;

        bool needsOverrideMat = mutation.overrideMaterial != null;
        bool needsTintOrEmission = mutation.overrideColor || mutation.enableEmission;
        if (!needsOverrideMat && !needsTintOrEmission) return;

        Renderer[] renderers = target.GetComponentsInChildren<Renderer>(true);
        for (int i = 0; i < renderers.Length; i++)
        {
            Renderer r = renderers[i];
            if (r == null) continue;

            if (!needsTintOrEmission)
            {
                r.sharedMaterial = mutation.overrideMaterial;
                continue;
            }

            Material[] sourceMats = r.sharedMaterials;
            Material[] instancedMats = new Material[sourceMats.Length];
            Shader mutationAuraShader = Shader.Find("Custom/AnimeCrystalOreMutationURP");

            for (int m = 0; m < sourceMats.Length; m++)
            {
                Material baseMat = mutation.overrideMaterial != null ? mutation.overrideMaterial : sourceMats[m];
                Material matInstance = null;
                if (baseMat != null)
                {
                    matInstance = new Material(baseMat);
                }
                else
                {
                    Shader fallbackShader = mutationAuraShader ?? Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                    if (fallbackShader != null)
                        matInstance = new Material(fallbackShader);
                }

                if (matInstance == null) continue;

                // Automatically upgrade plain URP/Lit mutated crops to shimmering Anime Mutation Aura shader
                // while preserving their original crop texture & base tint!
                if (mutationAuraShader != null && matInstance.shader != mutationAuraShader)
                {
                    Texture origTex = matInstance.HasProperty("_BaseMap") ? matInstance.GetTexture("_BaseMap") : null;
                    Color origCol = matInstance.HasProperty("_BaseColor")
                        ? matInstance.GetColor("_BaseColor")
                        : (matInstance.HasProperty("_Color") ? matInstance.GetColor("_Color") : Color.white);

                    matInstance.shader = mutationAuraShader;
                    if (origTex != null && matInstance.HasProperty("_BaseMap"))
                        matInstance.SetTexture("_BaseMap", origTex);
                    if (matInstance.HasProperty("_BaseColor"))
                        matInstance.SetColor("_BaseColor", origCol);

                    // Sparkling golden / prismatic aura scaled by mutation type
                    Color auraCol = mutation.enableEmission
                        ? mutation.emissionColor
                        : (mutation.overrideColor ? mutation.mutationColor : mutation.glowParticleColor);
                    if (auraCol.maxColorComponent < 0.25f)
                        auraCol = new Color(1.0f, 0.86f, 0.35f, 1f);

                    matInstance.SetColor("_AuraColor", auraCol * 1.55f);
                    matInstance.SetFloat("_AuraPower", 2.2f);
                    matInstance.SetFloat("_AuraIntensity", mutation.mutationType == CropMutationType.SpecialStat ? 1.55f : 1.15f);
                    matInstance.SetColor("_SparkleColor", Color.Lerp(auraCol, Color.white, 0.55f) * 2.2f);
                    matInstance.SetFloat("_SparkleDensity", 20f);
                    matInstance.SetFloat("_SparkleThreshold", 0.935f);
                    matInstance.SetFloat("_SparkleIntensity", 2.1f);
                    matInstance.SetFloat("_ShimmerIntensity", 0.65f);
                    matInstance.SetFloat("_IridescenceStrength", mutation.mutationType == CropMutationType.SpecialStat ? 0.45f : 0.18f);
                    matInstance.SetFloat("_VertexPulse", 0.012f);
                }

                if (mutation.overrideColor)
                {
                    if (matInstance.HasProperty("_BaseColor"))
                        matInstance.SetColor("_BaseColor", mutation.mutationColor);
                    if (matInstance.HasProperty("_Color"))
                        matInstance.SetColor("_Color", mutation.mutationColor);
                }

                if (mutation.enableEmission)
                {
                    matInstance.EnableKeyword("_EMISSION");
                    if (matInstance.HasProperty("_EmissionColor"))
                        matInstance.SetColor("_EmissionColor", mutation.emissionColor);
                }

                createdMaterials?.Add(matInstance);
                instancedMats[m] = matInstance;
            }
            r.sharedMaterials = instancedMats;
        }
    }

    public static GameObject CreateGlowVfx(
        CropMutationData mutation,
        Transform parent,
        Vector3 localOrWorldPos,
        float scaleForRadius,
        bool parentLocalSpace,
        out Material runtimeVfxMaterial)
    {
        runtimeVfxMaterial = null;
        if (mutation == null) return null;

        GameObject vfxObj;
        if (mutation.glowVfxPrefab != null)
        {
            vfxObj = parentLocalSpace && parent != null
                ? UnityEngine.Object.Instantiate(mutation.glowVfxPrefab, parent, false)
                : UnityEngine.Object.Instantiate(mutation.glowVfxPrefab, localOrWorldPos, Quaternion.identity);
            if (parentLocalSpace && parent != null)
                vfxObj.transform.localPosition = localOrWorldPos;
            return vfxObj;
        }

        if (!mutation.useProceduralGlowParticles || mutation.glowParticleRate <= 0f)
            return null;

        vfxObj = new GameObject($"MutationGlowVFX_{mutation.mutationName}");
        if (parentLocalSpace && parent != null)
        {
            vfxObj.transform.SetParent(parent, false);
            vfxObj.transform.localPosition = localOrWorldPos;
        }
        else
        {
            vfxObj.transform.position = localOrWorldPos;
        }

        ParticleSystem ps = vfxObj.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.loop = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(1.0f, 1.8f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.25f, 0.6f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.14f);
        main.startColor = mutation.glowParticleColor;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 64;

        var emission = ps.emission;
        emission.rateOverTime = mutation.glowParticleRate;

        var shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.35f * Mathf.Max(1f, scaleForRadius);

        var velocity = ps.velocityOverLifetime;
        velocity.enabled = true;
        velocity.space = ParticleSystemSimulationSpace.World;
        velocity.x = new ParticleSystem.MinMaxCurve(0f, 0f);
        velocity.y = new ParticleSystem.MinMaxCurve(0.35f, 0.65f);
        velocity.z = new ParticleSystem.MinMaxCurve(0f, 0f);

        ParticleSystemRenderer psRenderer = vfxObj.GetComponent<ParticleSystemRenderer>();
        Shader particleShader = Shader.Find("Universal Render Pipeline/Particles/Unlit")
            ?? Shader.Find("Particles/Standard Unlit")
            ?? Shader.Find("Sprites/Default");
        if (psRenderer != null && particleShader != null)
        {
            runtimeVfxMaterial = new Material(particleShader);
            if (runtimeVfxMaterial.HasProperty("_BaseColor")) runtimeVfxMaterial.SetColor("_BaseColor", mutation.glowParticleColor);
            if (runtimeVfxMaterial.HasProperty("_Color")) runtimeVfxMaterial.SetColor("_Color", mutation.glowParticleColor);
            psRenderer.sharedMaterial = runtimeVfxMaterial;
        }

        return vfxObj;
    }

    public static void SafeDestroy(UnityEngine.Object obj)
    {
        if (obj == null) return;
        if (Application.isPlaying)
            UnityEngine.Object.Destroy(obj);
        else
            UnityEngine.Object.DestroyImmediate(obj);
    }

    public static void DestroyMaterialList(List<Material> materials)
    {
        if (materials == null) return;
        for (int i = 0; i < materials.Count; i++)
        {
            SafeDestroy(materials[i]);
        }
        materials.Clear();
    }
}
