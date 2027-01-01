using UnityEngine;

public enum ToolType
{
    Hand,        // Tay không (Thu hoạch)
    Hoe,         // Cuốc đất
    Seed,        // Hạt giống
    WateringCan,  // Bình tưới
    Axe,         // Rìu (Chặt gỗ)
    Shovel,       // Xẻng (Đào / san phẳng đất)
    Scythe,      // Liềm (Cắt lúa/cỏ diện rộng)
    Fertilizer,   // Phân bón
    Sapling,     // Cây giống ăn quả
    Weapon,      // Vũ khí cận chiến
    Pickaxe,     // Cuốc chim khai thác quặng
    Ore,         // Quặng kim loại dùng để rèn hợp kim
    Mold,        // Khuôn đúc trang bị
    BlacksmithHammer, // Búa rèn thợ rèn
    FishingRod,  // Cần câu cá
    Fish,        // Cá câu được
    Trellis,     // Khung giàn leo (Trellis)
    Placeable,   // Vật phẩm đặt xuống thế giới (Rương, Đèn, Bàn chế tạo...)
    BuildingPiece, // Mảnh xây nhà (Sàn, Tường, Cửa, Mái...)
    Bow          // Cung tên bắn tầm xa (kéo tụ lực + ngắm bằng TileHighlight)
}

public enum WeaponTrait
{
    None,
    FireStrike,
    Vampiric,
    DoubleDrop,
    CriticalStrike
}

[System.Serializable]
public class ForgedEquipmentInstance
{
    [HideInInspector]
    public bool isForged = false;
    [Header("Phẩm chất Phôi & Hợp kim")]
    public MutationRarity blankRarity = MutationRarity.Common;
    [Range(0f, 1f)]
    public float blankScore = 0f;
    public string alloyName;
    public Color alloyColor = Color.white;
    public string customAlloyName;

    [Header("Cường hóa & Tỉ lệ")]
    [Min(0)]
    public int enhanceLevel = 0;
    [Min(1)]
    public int safeEnhanceLimit = 2;
    [Range(0f, 0.5f)]
    public float successRateBonus = 0f;

    [Header("Chỉ số Gốc & Đã Rèn")]
    [Min(0f)]
    public float baseDamage = 0f;
    [Min(0)]
    public int baseToolPower = 0;
    [Min(0f)]
    public float rolledDamage = 0f;
    [Min(0)]
    public int rolledToolPower = 0;
    [Min(0.25f)]
    public float rolledAttackSpeed = 1f;
    public WeaponTrait specialTrait = WeaponTrait.None;
    [Range(0f, 1f)]
    public float forgeScore = 0f;
    public MutationRarity rarity = MutationRarity.Common;

    public bool IsValid => isForged && (rolledDamage > 0f || baseDamage > 0f || rolledToolPower > 0 || baseToolPower > 0 || forgeScore > 0f || specialTrait != WeaponTrait.None);

    public MutationRarity EffectiveRarity => (MutationRarity)Mathf.Max((int)blankRarity, (int)rarity);

    public string EffectiveAlloyName => !string.IsNullOrWhiteSpace(alloyName) ? alloyName : customAlloyName;

    public string FormatDisplayName(ItemData baseItem)
    {
        string baseName = baseItem != null && !string.IsNullOrWhiteSpace(baseItem.itemName) ? baseItem.itemName : "Trang Bị";
        string alloy = EffectiveAlloyName;
        string plusSuffix = enhanceLevel > 0 ? $" +{enhanceLevel}" : string.Empty;

        if (string.IsNullOrWhiteSpace(alloy))
            return $"{baseName}{plusSuffix}";

        string cleanAlloy = alloy.Replace("Quặng ", string.Empty).Trim();
        string noun = baseName;
        if (baseItem != null)
        {
            switch (baseItem.toolType)
            {
                case ToolType.Weapon:
                    noun = "Kiếm";
                    break;
                case ToolType.Axe:
                    noun = "Rìu";
                    break;
                case ToolType.Pickaxe:
                    noun = "Cuốc Chim";
                    break;
                case ToolType.Hoe:
                    noun = "Cuốc";
                    break;
            }
        }

        return $"{noun} {cleanAlloy}{plusSuffix}";
    }

    public ForgedEquipmentInstance Clone()
    {
        return new ForgedEquipmentInstance
        {
            isForged = isForged,
            blankRarity = blankRarity,
            blankScore = blankScore,
            alloyName = alloyName,
            alloyColor = alloyColor,
            customAlloyName = customAlloyName,
            enhanceLevel = enhanceLevel,
            safeEnhanceLimit = safeEnhanceLimit,
            successRateBonus = successRateBonus,
            baseDamage = baseDamage,
            baseToolPower = baseToolPower,
            rolledDamage = rolledDamage,
            rolledToolPower = rolledToolPower,
            rolledAttackSpeed = rolledAttackSpeed,
            specialTrait = specialTrait,
            forgeScore = forgeScore,
            rarity = rarity
        };
    }

    public static int GetDefaultSafeEnhanceLimit(MutationRarity targetRarity)
    {
        return targetRarity switch
        {
            MutationRarity.Common => 2,
            MutationRarity.Uncommon => 3,
            MutationRarity.Rare => 5,
            MutationRarity.Epic => 7,
            MutationRarity.Legendary => 10,
            _ => 2
        };
    }

    public static float GetDefaultSuccessRateBonus(MutationRarity targetRarity)
    {
        return targetRarity switch
        {
            MutationRarity.Common => 0f,
            MutationRarity.Uncommon => 0.05f,
            MutationRarity.Rare => 0.10f,
            MutationRarity.Epic => 0.16f,
            MutationRarity.Legendary => 0.25f,
            _ => 0f
        };
    }

    public static float GetRarityStatMultiplier(MutationRarity targetRarity)
    {
        return targetRarity switch
        {
            MutationRarity.Common => 1.00f,
            MutationRarity.Uncommon => 1.22f,
            MutationRarity.Rare => 1.48f,
            MutationRarity.Epic => 1.85f,
            MutationRarity.Legendary => 2.35f,
            _ => 1.00f
        };
    }

    public static float GetRarityPriceMultiplier(MutationRarity targetRarity)
    {
        return targetRarity switch
        {
            MutationRarity.Common => 1.15f,
            MutationRarity.Uncommon => 1.60f,
            MutationRarity.Rare => 2.40f,
            MutationRarity.Epic => 3.80f,
            MutationRarity.Legendary => 6.00f,
            _ => 1.15f
        };
    }

    public float GetEffectiveDamage()
    {
        float anchor = baseDamage > 0f ? baseDamage : rolledDamage;
        if (anchor <= 0f) return 0f;

        float rarityMult = baseDamage > 0f ? GetRarityStatMultiplier(EffectiveRarity) : 1f;
        float polishMult = baseDamage > 0f ? (0.90f + Mathf.Clamp01(forgeScore) * 0.35f) : 1f;
        int overFive = Mathf.Max(0, enhanceLevel - 5);
        float enhanceMult = 1f + (enhanceLevel * 0.18f) + (overFive * 0.04f);

        return Mathf.Round(anchor * rarityMult * polishMult * enhanceMult * 10f) * 0.1f;
    }

    public int GetEffectiveToolPower()
    {
        int anchor = baseToolPower > 0 ? baseToolPower : rolledToolPower;
        if (anchor <= 0) return 0;

        int rarityBonus = EffectiveRarity switch
        {
            MutationRarity.Uncommon => 1,
            MutationRarity.Rare => 2,
            MutationRarity.Epic => 3,
            MutationRarity.Legendary => 5,
            _ => 0
        };
        int polishBonus = forgeScore >= 0.75f ? 1 : 0;
        int enhanceBonus = Mathf.FloorToInt(enhanceLevel * 0.6f);

        return Mathf.Max(1, anchor + rarityBonus + polishBonus + enhanceBonus);
    }

    public float GetEffectiveAttackSpeed()
    {
        float baseSpd = Mathf.Max(0.25f, rolledAttackSpeed);
        float rarityBonus = (int)EffectiveRarity * 0.04f;
        float enhanceBonus = enhanceLevel * 0.025f;
        return Mathf.Round((baseSpd + rarityBonus + enhanceBonus) * 100f) * 0.01f;
    }

    public int GetActualSellPrice(ItemData baseItem)
    {
        int rawSell = baseItem != null && baseItem.GetBaseSellPrice() > 0 ? baseItem.GetBaseSellPrice() : 100;
        float rarityMult = GetRarityPriceMultiplier(EffectiveRarity);
        float forgeMult = 1f + Mathf.Clamp01(forgeScore) * 0.65f;
        float enhanceMult = 1f + (enhanceLevel * 0.35f) + (enhanceLevel * enhanceLevel * 0.04f);
        float traitMult = specialTrait != WeaponTrait.None ? 1.25f : 1f;

        return Mathf.Max(1, Mathf.RoundToInt(rawSell * rarityMult * forgeMult * enhanceMult * traitMult));
    }

    public Color GetRarityColor()
    {
        return MutationRarityUtility.GetColor(EffectiveRarity);
    }

    public string GetRarityRichTextTag()
    {
        return MutationRarityUtility.GetRichTextTag(EffectiveRarity);
    }

    public float GetEffectiveCooldown(float baseCooldown)
    {
        return Mathf.Max(0.12f, baseCooldown / Mathf.Max(0.25f, GetEffectiveAttackSpeed()));
    }

    public static string GetTraitDisplayName(WeaponTrait trait)
    {
        return trait switch
        {
            WeaponTrait.FireStrike => "Đòn Lửa (+30% ST Hỏa)",
            WeaponTrait.Vampiric => "Hút Máu (Hồi 15% ST)",
            WeaponTrait.DoubleDrop => "Rơi Gấp Đôi",
            WeaponTrait.CriticalStrike => "Chí Mạng (25% x1.75)",
            _ => "Không"
        };
    }

    public string GetSummary(bool includeRarityTag = true)
    {
        System.Text.StringBuilder sb = new System.Text.StringBuilder();
        if (includeRarityTag)
        {
            string plusText = enhanceLevel > 0 ? $" +{enhanceLevel}" : string.Empty;
            sb.AppendLine($"{GetRarityRichTextTag()}{plusText} (Phôi: {MutationRarityUtility.GetDisplayName(blankRarity)} | Điểm: {Mathf.RoundToInt(forgeScore * 100f)}%)");
        }
        float dmg = GetEffectiveDamage();
        if (dmg > 0f)
            sb.AppendLine($"Sát thương thực tế: {dmg:0.#}");
        int toolPow = GetEffectiveToolPower();
        if (toolPow > 0)
        {
            sb.AppendLine($"Lực công cụ: {toolPow}");
            int areaTier = SkillProgressionManager.GetForgedToolAreaTier(this);
            if (areaTier >= 2)
                sb.AppendLine($"Phạm vi Cuốc/Tưới: {SkillProgressionManager.FormatAreaTierLabel(areaTier)}");
        }
        sb.AppendLine($"Tốc đánh: {GetEffectiveAttackSpeed():0.##}x | Cường hóa: +{enhanceLevel}/{safeEnhanceLimit}");
        if (successRateBonus > 0f)
            sb.AppendLine($"Tỉ lệ thành công cộng thêm: +{Mathf.RoundToInt(successRateBonus * 100f)}%");
        if (specialTrait != WeaponTrait.None)
            sb.AppendLine($"Nội tại: {GetTraitDisplayName(specialTrait)}");
        return sb.ToString().TrimEnd();
    }
}

[System.Serializable]
public class CaughtFishInstance
{
    [HideInInspector]
    public bool isCaught = false;
    [Min(0.05f)]
    public float weightKg = 0f;
    [Min(1f)]
    public float lengthCm = 0f;
    public MutationRarity rarity = MutationRarity.Common;

    public bool IsValid => isCaught && weightKg > 0f;

    public CaughtFishInstance Clone()
    {
        return new CaughtFishInstance
        {
            isCaught = isCaught,
            weightKg = weightKg,
            lengthCm = lengthCm,
            rarity = rarity
        };
    }

    public static bool AreCompatible(CaughtFishInstance a, CaughtFishInstance b)
    {
        bool aValid = a != null && a.IsValid;
        bool bValid = b != null && b.IsValid;
        if (!aValid && !bValid) return true;
        if (aValid != bValid) return false;
        return a.rarity == b.rarity &&
               Mathf.Abs(a.weightKg - b.weightKg) < 0.005f &&
               Mathf.Abs(a.lengthCm - b.lengthCm) < 0.05f;
    }

    public string GetRarityDisplayName()
    {
        return MutationRarityUtility.GetDisplayName(rarity);
    }

    public Color GetRarityColor()
    {
        return MutationRarityUtility.GetColor(rarity);
    }

    public string GetRarityRichTextTag()
    {
        return MutationRarityUtility.GetRichTextTag(rarity);
    }

    public float GetWeightPriceMultiplier(ItemData baseFish)
    {
        float minW = baseFish != null ? Mathf.Max(0.05f, baseFish.minWeight) : 0.3f;
        float maxW = baseFish != null ? Mathf.Max(minW + 0.05f, baseFish.maxWeight) : 2.0f;
        float avgW = (minW + maxW) * 0.5f;
        return Mathf.Clamp(0.55f + (weightKg / Mathf.Max(0.1f, avgW)) * 0.65f, 0.60f, 2.50f);
    }

    public static float GetRarityPriceMultiplier(MutationRarity fishRarity)
    {
        return fishRarity switch
        {
            MutationRarity.Common => 1.00f,
            MutationRarity.Uncommon => 1.35f,
            MutationRarity.Rare => 1.85f,
            MutationRarity.Epic => 2.65f,
            MutationRarity.Legendary => 4.00f,
            _ => 1.00f
        };
    }

    public int GetActualSellPrice(ItemData baseFish)
    {
        int baseSell = baseFish != null && baseFish.GetBaseSellPrice() > 0 ? baseFish.GetBaseSellPrice() : 20;
        float weightMult = GetWeightPriceMultiplier(baseFish);
        float rarityMult = GetRarityPriceMultiplier(rarity);
        return Mathf.Max(1, Mathf.RoundToInt(baseSell * weightMult * rarityMult));
    }

    public string FormatDisplayName(ItemData baseFish)
    {
        string baseName = baseFish != null && !string.IsNullOrWhiteSpace(baseFish.itemName) ? baseFish.itemName : "Cá";
        return $"{baseName} — {weightKg:0.##} kg";
    }

    public string GetSummary(bool includeRarityTag = true)
    {
        System.Text.StringBuilder sb = new System.Text.StringBuilder();
        if (includeRarityTag)
            sb.AppendLine(GetRarityRichTextTag());
        sb.Append($"Cân nặng: <b>{weightKg:0.##} kg</b> | Chiều dài: <b>{lengthCm:0.#} cm</b>");
        return sb.ToString();
    }
}
public enum FertilizerType
{
    None,
    SpeedGrow,   // Nhân tốc độ nhận EXP theo giờ (Sơ cấp 1.25x, Trung cấp 1.5x, Cao cấp 2x...)
    RetainWater, // Giữ ẩm đất qua ngày mới
    InstantExp,  // Cộng thẳng EXP ngay lập tức (dùng được nhiều lần)
    Organic,     // Phân hữu cơ từ Thùng Ủ Phân (tăng tốc mọc & nhẹ đột biến)
    Mutation     // Phân đột biến (xúc tác Nhựa Slime, tăng mạnh tỉ lệ đột biến)
}
public enum EquipmentSlotType
{
    None,
    Hat,
    Shirt,
    Pants,
    Accessory
}
[CreateAssetMenu(fileName = "NewItem", menuName = "Farming/Item Data")]
public class ItemData : ScriptableObject
{
    public string itemName;
    public Sprite icon;
    public ToolType toolType;
    public bool isStackable = false;

    [Header("Mô tả & Trang bị")]
    [TextArea(2, 4)]
    public string description;
    public EquipmentSlotType equipmentSlot = EquipmentSlotType.None;
    [Tooltip("Cho phép dùng trực tiếp trong Balo (VD: hồi HP/Stamina)")]
    public bool isConsumable = false;
    [Tooltip("Sát thương chặt cây mỗi nhát (nếu là Rìu)")]
    [Min(1)]
    public int axeDamage = 1;
    [Header("Khai thác quặng (Pickaxe)")]
    [Tooltip("Sức đào quặng của Cuốc Chim (1 = Đá/Đồng, 2 = Quặng Sắt cứng...)")]
    [Min(0)]
    public int miningPower = 1;

    [Header("Thông số Quặng (Ore - dùng cho Rèn Hợp Kim)")]
    [Range(0f, 100f)]
    public float hardness = 10f;
    [Range(0f, 100f)]
    public float lightness = 10f;
    [Range(0f, 100f)]
    public float magicPurity = 5f;
    public Color oreColor = new Color(0.65f, 0.68f, 0.72f, 1f);
    [Header("Chiến đấu / Vũ khí")]
    [Tooltip("Sát thương gây ra lên quái vật (Weapon hoặc Công cụ chiến đấu)")]
    [Min(0f)]
    public float attackDamage = 0f;
    [Tooltip("Tầm đánh quét phía trước (mét)")]
    [Min(0.5f)]
    public float attackRange = 2.2f;
    [Tooltip("Thời gian hồi giữa 2 đòn đánh (giây)")]
    [Min(0.1f)]
    public float attackCooldown = 0.45f;
    [Tooltip("Lực đẩy lùi quái vật khi trúng đòn")]
    [Min(0f)]
    public float attackKnockback = 6f;
    [Tooltip("Prefab vật phẩm rơi 3D riêng (nếu trống sẽ dùng pickupPrefab mặc định của HotbarManager)")]
    public GameObject pickupPrefab;

    [Header("Chỉ dùng nếu là Hạt giống (Seed) / Cây Giàn Leo")]
    public CropData cropData;
    [Tooltip("Cây bắt buộc phải dựng giàn Trellis trước mới trồng được")]
    public bool requiresTrellis = false;
    [Tooltip("Cây thu hoạch nhiều đợt trên cùng giàn")]
    public bool isMultiHarvest = true;
    [Tooltip("Thời gian mọc lại đợt quả mới (giờ trong game)")]
    [Min(0f)]
    public float regrowTime = 24f;
    [Tooltip("Prefab khung giàn 3D dùng nếu vật phẩm là Khung giàn (Trellis)")]
    public GameObject trellisPrefab;

    [Header("Vật phẩm Đặt & Xây nhà (Placeable / BuildingPiece)")]
    public GameObject placeablePrefab;
    public bool snapToGrid = true;
    [Min(0.25f)]
    public float gridSize = 2f;
    [Tooltip("True cho Tường/Cửa/Mái cần nền móng; False cho Sàn/Rương/Đèn")]
    public bool requiresFoundation = false;

    [Header("Mùa sinh trưởng")]
    [Tooltip("Các mùa cây có thể trồng/lớn bình thường (mặc định Xuân, Hạ, Thu)")]
    public Season[] allowedSeasons = new Season[] { Season.Spring, Season.Summer, Season.Autumn };
    [Tooltip("Bật nếu cây vẫn sinh trưởng bình thường trong mùa Đông")]
    public bool canGrowInWinter = false;
    [Header("Chỉ dùng nếu là Cây giống (Sapling)")]
    public FruitTreeData fruitTreeData;
    public GameObject cropPrefab; // Cho phép mỗi loại hạt trồng ra 1 loại cây khác nhau
    [Header("Chỉ dùng nếu là Phân bón (Fertilizer)")]
    public FertilizerType fertilizerType = FertilizerType.None;
    [Tooltip("Hệ số nhân EXP nếu là SpeedGrow (VD: 1.5 = nhanh hơn 50%, 2 = gấp đôi)")]
    public float fertilizerExpMultiplier = 1.5f;
    [Tooltip("Tỉ lệ tăng thêm cho khả năng đột biến (VD: 0.25 = +25% đột biến)")]
    [Min(0f)]
    public float mutationChanceBonus = 0f;
    [Tooltip("Tốc độ sinh trưởng cộng thêm (VD: 0.25 = +25% tốc độ mọc)")]
    [Min(0f)]
    public float growthSpeedBonus = 0f;
    [Tooltip("Lượng EXP cộng thẳng nếu là InstantExp (VD: 24 = tương đương 1 ngày)")]
    public float instantExpAmount = 24f;
    [Tooltip("Thời gian hiệu lực tính theo giờ trong game (VD: 48 = 2 ngày). Đặt 0 = hiệu lực tới hết vụ.")]
    public float fertilizerDurationHours = 48f;

    [Header("Giá Mua / Bán (Khu Chợ)")]
    [Min(0)]
    public int buyPrice = 0;
    [Min(0)]
    public int sellPrice = 0;

    [Header("Cần câu (FishingRod)")]
    [Min(2f)]
    public float maxCastDistance = 12f;
    [Tooltip("Độ bền chịu lực căng dây tối đa")]
    [Min(1f)]
    public float lineStrength = 25f;
    [Min(0.5f)]
    public float reelSpeed = 6f;

    [Header("Cá (Fish)")]
    [Min(0.05f)]
    public float minWeight = 0.3f;
    [Min(0.1f)]
    public float maxWeight = 2.0f;
    [Tooltip("Sức vùng vẫy khi cắn câu (so với lineStrength cần câu)")]
    [Min(1f)]
    public float fightStrength = 10f;
    [Tooltip("Thời gian chịu đựng của cá trước khi thấm mệt")]
    [Min(1f)]
    public float staminaDuration = 12f;
    [Tooltip("Trọng số tỉ lệ bắt gặp khi câu (càng nhỏ càng hiếm)")]
    [Range(0.01f, 100f)]
    public float rarityWeight = 35f;

    [Header("Chỉ số cơ bản (nếu là Nông sản / Trái cây / Cá)")]
    [Min(0f)]
    public float healAmount = 0f;
    [Min(0f)]
    public float staminaRestoreAmount = 0f;
    public float baseNutrition = 0f;
    public float baseHealAmount = 0f;
    public int baseSellValue = 0;

    public bool IsEquippable => equipmentSlot != EquipmentSlotType.None;
    public bool CanUseInInventory => isConsumable;
    public bool IsWeapon => toolType == ToolType.Weapon;
    public bool IsBow => toolType == ToolType.Bow;
    public bool IsPickaxe => toolType == ToolType.Pickaxe;
    public bool IsOre => toolType == ToolType.Ore;
    public bool IsMold => toolType == ToolType.Mold;
    public bool IsBlacksmithHammer => toolType == ToolType.BlacksmithHammer;
    public bool IsFishingRod => toolType == ToolType.FishingRod;
    public bool IsFish => toolType == ToolType.Fish;
    public bool IsTrellis => toolType == ToolType.Trellis;
    public bool IsPlaceable => toolType == ToolType.Placeable || toolType == ToolType.BuildingPiece;
    public bool IsBuildingPiece => toolType == ToolType.BuildingPiece;

    public bool CanGrowInSeason(Season season)
    {
        if (season == Season.Winter && canGrowInWinter)
            return true;

        if (allowedSeasons == null || allowedSeasons.Length == 0)
            return season != Season.Winter;

        for (int i = 0; i < allowedSeasons.Length; i++)
        {
            if (allowedSeasons[i] == season)
                return true;
        }
        return false;
    }
    public bool IsWoodResource
    {
        get
        {
            if (isConsumable || toolType != ToolType.Hand) return false;
            string n = $"{name} {itemName}".ToLowerInvariant();
            return n.Contains("wood") || n.Contains("gỗ");
        }
    }

    public int GetMiningPower()
    {
        if (toolType != ToolType.Pickaxe)
            return Mathf.Max(0, miningPower);
        return Mathf.Max(1, miningPower);
    }

    public float GetCombatDamage()
    {
        if (attackDamage > 0f)
            return attackDamage;

        return toolType switch
        {
            ToolType.Weapon => 12f,
            ToolType.Bow => 18f,
            ToolType.Axe => Mathf.Max(8f, axeDamage * 8f),
            ToolType.Pickaxe => 6f,
            ToolType.Scythe => 6f,
            ToolType.Shovel => 5f,
            ToolType.Hoe => 5f,
            _ => 0f
        };
    }

    public float GetCombatRange(float fallback = 2.2f)
    {
        return attackRange > 0.1f ? attackRange : fallback;
    }

    public float GetCombatCooldown(float fallback = 0.45f)
    {
        return attackCooldown > 0.05f ? attackCooldown : fallback;
    }

    public float GetCombatKnockback(float fallback = 6f)
    {
        return attackKnockback > 0f ? attackKnockback : fallback;
    }

    public float GetBaseHealAmount()
    {
        return healAmount > 0f ? healAmount : Mathf.Max(0f, baseHealAmount);
    }

    public float GetBaseStaminaRestoreAmount()
    {
        return staminaRestoreAmount > 0f ? staminaRestoreAmount : Mathf.Max(0f, baseNutrition);
    }

    public int GetBaseSellPrice()
    {
        return sellPrice > 0 ? sellPrice : Mathf.Max(0, baseSellValue);
    }

    public int GetActualSellPrice(MutationInstance mutationInstance = null)
    {
        int baseUnitSell = GetBaseSellPrice();
        if (mutationInstance == null || !mutationInstance.IsValid)
            return baseUnitSell;

        float priceMult = Mathf.Max(0f, mutationInstance.GetEffectivePriceMultiplier());
        if (baseUnitSell > 0)
            return Mathf.Max(1, Mathf.RoundToInt(baseUnitSell * priceMult));

        if (mutationInstance.finalSellValue > 0)
            return Mathf.Max(1, Mathf.RoundToInt(mutationInstance.finalSellValue));

        return 0;
    }

    public static int CalculateSlotSellPrice(InventorySlot slot, bool wholeStack = false)
    {
        if (slot == null || slot.IsEmpty || slot.item == null)
            return 0;

        int unitPrice;
        if (slot.HasForgedData)
            unitPrice = slot.forgedData.GetActualSellPrice(slot.item);
        else if (slot.HasCaughtFish)
            unitPrice = slot.caughtFish.GetActualSellPrice(slot.item);
        else
            unitPrice = slot.item.GetActualSellPrice(slot.mutationInstance);

        return wholeStack ? unitPrice * Mathf.Max(0, slot.amount) : unitPrice;
    }

    public string GetDisplayDescription(MutationInstance mutationInstance = null)
    {
        return GetDisplayDescription(mutationInstance, true);
    }

    public string GetDisplayDescription(MutationInstance mutationInstance, bool includeRarityTagInSummary)
    {
        System.Text.StringBuilder sb = new System.Text.StringBuilder();

        if (!string.IsNullOrWhiteSpace(description))
            sb.AppendLine(description.Trim());

        if (IsEquippable)
            sb.AppendLine($"Trang bị: {equipmentSlot}");

        bool hasMutation = mutationInstance != null && mutationInstance.IsValid;
        float nutrition = hasMutation ? mutationInstance.finalNutrition : GetBaseStaminaRestoreAmount();
        float heal = hasMutation ? mutationInstance.finalHealAmount : GetBaseHealAmount();
        int sell = GetActualSellPrice(hasMutation ? mutationInstance : null);

        System.Collections.Generic.List<string> baseParts = new System.Collections.Generic.List<string>();
        float combatDmg = GetCombatDamage();
        if (combatDmg > 0f) baseParts.Add($"Sát thương: {combatDmg:0.#}");
        if (IsWeapon) baseParts.Add($"Tầm đánh: {GetCombatRange():0.#}m");
        if (IsPickaxe) baseParts.Add($"Sức đào: {GetMiningPower()}");
        if (IsFishingRod) baseParts.Add($"Quăng: {maxCastDistance:0.#}m | Sức dây: {lineStrength:0.#} | Kéo: {reelSpeed:0.#}");
        if (IsFish) baseParts.Add($"Nặng: {minWeight:0.##}-{maxWeight:0.##} kg | Sức vùng vẫy: {fightStrength:0.#}");
        if (IsOre) baseParts.Add($"Cứng: {hardness:0.#} | Nhẹ: {lightness:0.#} | Ma thuật: {magicPurity:0.#}");
        if (toolType == ToolType.Fertilizer)
        {
            if (mutationChanceBonus > 0f) baseParts.Add($"+{mutationChanceBonus * 100f:0.#}% Đột biến");
            if (growthSpeedBonus > 0f) baseParts.Add($"+{growthSpeedBonus * 100f:0.#}% Tốc độ mọc");
        }
        if (heal > 0f) baseParts.Add($"+{heal:0.#} HP");
        if (nutrition > 0f) baseParts.Add($"+{nutrition:0.#} Stamina");
        if (!hasMutation && sell > 0) baseParts.Add($"Giá: {sell} Gold");
        if (baseParts.Count > 0)
            sb.AppendLine(string.Join(" | ", baseParts));

        if (hasMutation)
        {
            sb.AppendLine(mutationInstance.GetMutationSummary(includeRarityTagInSummary));
        }
        else if (sb.Length == 0)
        {
            sb.Append($"Loại vật phẩm: {toolType}");
        }

        return sb.ToString().TrimEnd();
    }

}