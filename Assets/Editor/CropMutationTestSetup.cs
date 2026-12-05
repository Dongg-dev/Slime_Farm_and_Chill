using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class CropMutationTestSetup
{
    private const string SampleScenePath = "Assets/Scenes/SampleScene.unity";
    private const string TestScenePath = "Assets/Scenes/CropMutationTestMap.unity";

    [MenuItem("Tools/Farming/Tạo Map & Crop Mutation Test")]
    public static void CreateMutationTestMapAndAssets()
    {
        if (EditorApplication.isPlaying)
        {
            Debug.LogWarning("Vui lòng tắt Play Mode trước khi tạo Map & Crop Mutation Test.");
            return;
        }

        EnsureFolder("Assets", "Items");
        EnsureFolder("Assets/Items", "Crops");
        EnsureFolder("Assets/Items", "Mutations");
        EnsureFolder("Assets", "Materials");
        EnsureFolder("Assets/Materials", "Mutations");
        EnsureFolder("Assets", "Prefabs");
        EnsureFolder("Assets/Prefabs", "Mutations");

        // 1. Tạo Material & Prefab phục vụ test hình thái đột biến
        Material matGold = CreateOrLoadLitMat(
            "Assets/Materials/Mutations/Mat_MutationGold.mat",
            new Color(1f, 0.8f, 0.18f, 1f),
            true,
            new Color(1f, 0.68f, 0.1f, 1f) * 0.7f
        );

        Material matCrystal = CreateOrLoadLitMat(
            "Assets/Materials/Mutations/Mat_MutationCrystal.mat",
            new Color(0.35f, 0.85f, 1f, 1f),
            true,
            new Color(0.25f, 0.75f, 1f, 1f) * 1.4f
        );

        Material matStem = CreateOrLoadLitMat(
            "Assets/Materials/Mutations/Mat_MutationCrystalStem.mat",
            new Color(0.18f, 0.55f, 0.48f, 1f),
            false,
            Color.black
        );

        GameObject crystalCropPrefab = CreateOrUpdateCrystalCropPrefab(
            "Assets/Prefabs/Mutations/Prefab_CrystalMutationCrop.prefab",
            matStem,
            matCrystal
        );

        GameObject starVfxPrefab = CreateOrUpdateStarVfxPrefab(
            "Assets/Prefabs/Mutations/Prefab_MutationStarVFX.prefab",
            new Color(0.35f, 0.9f, 1f, 1f)
        );

        // 2. Tạo 3 CropMutationData mẫu theo cơ chế Instance-based Mutation
        CropMutationData[] allMutations = CreateOrUpdateThreeMutationAssets(matGold, crystalCropPrefab, starVfxPrefab);
        CropMutationData giantMutation = allMutations[0];
        CropMutationData highYieldMutation = allMutations[1];
        CropMutationData specialStatMutation = allMutations[2];

        // 3. Gắn đột biến vào Carrot & Tomato hiện có
        UpdateExistingCrop("Assets/Items/Crops/Crop_Carrot.asset", allMutations);
        UpdateExistingCrop("Assets/Items/Crops/Crop_Tomato.asset", allMutations);
        UpdateFruitBaseStats("Assets/Items/Item_Carrot.asset", 10f, 5f, 15);
        UpdateFruitBaseStats("Assets/Items/Item_Tomato.asset", 12f, 8f, 20);

        // 4. Tạo bộ cây test nhanh (chín rất nhanh + 100% ra 1 trong 3 đột biến) & phân bón chín ngay
        ItemData testFruitItem = CreateOrLoadAsset<ItemData>("Assets/Items/Item_MutationTestFruit.asset");
        testFruitItem.itemName = "Quả Thử Nghiệm";
        testFruitItem.toolType = ToolType.Hand;
        testFruitItem.isStackable = true;
        testFruitItem.isConsumable = true;
        testFruitItem.healAmount = 10f;
        testFruitItem.staminaRestoreAmount = 15f;
        testFruitItem.baseNutrition = 15f;
        testFruitItem.baseHealAmount = 10f;
        testFruitItem.baseSellValue = 25;
        EditorUtility.SetDirty(testFruitItem);

        CropData testCrop = CreateOrLoadAsset<CropData>("Assets/Items/Crops/Crop_MutationTest.asset");
        testCrop.cropName = "Cây Test Đột Biến";
        testCrop.needsWater = true;
        testCrop.baseExpPerHour = 6f;
        testCrop.dryGrowthMultiplier = 0.25f;
        testCrop.stagePrefabs = LoadStagePrefabs(
            "Assets/Prefabs/CropPlaceholders/Carrot_Stage0.prefab",
            "Assets/Prefabs/CropPlaceholders/Carrot_Stage1.prefab",
            "Assets/Prefabs/CropPlaceholders/Carrot_Stage2.prefab"
        );
        testCrop.expPerStage = new[] { 6f, 6f };
        testCrop.canRegrow = false;
        testCrop.isWaterCrop = false;
        testCrop.blocksPlayer = false;
        testCrop.harvestTool = ToolType.Hand;
        testCrop.harvestItem = testFruitItem;
        testCrop.minYield = 1;
        testCrop.maxYield = 2;
        testCrop.mutationChanceMultiplier = 1f;
        testCrop.possibleMutations = allMutations;
        EditorUtility.SetDirty(testCrop);

        ItemData testSeedItem = CreateOrLoadAsset<ItemData>("Assets/Items/Item_MutationTestSeed.asset");
        testSeedItem.itemName = "Hạt Test Đột Biến";
        testSeedItem.toolType = ToolType.Seed;
        testSeedItem.isStackable = true;
        testSeedItem.cropData = testCrop;
        EditorUtility.SetDirty(testSeedItem);

        ItemData instantFertItem = CreateOrLoadAsset<ItemData>("Assets/Items/Item_FertInstantTest.asset");
        instantFertItem.itemName = "Phân Bón Chín Ngay";
        instantFertItem.toolType = ToolType.Fertilizer;
        instantFertItem.isStackable = true;
        instantFertItem.fertilizerType = FertilizerType.InstantExp;
        instantFertItem.instantExpAmount = 50f;
        EditorUtility.SetDirty(instantFertItem);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        // 5. Tạo Scene Map Test riêng từ SampleScene (giữ nguyên SampleScene gốc)
        BuildMutationTestScene(
            testCrop,
            giantMutation,
            highYieldMutation,
            specialStatMutation,
            testSeedItem,
            instantFertItem
        );
    }

    private static void BuildMutationTestScene(
        CropData testCrop,
        CropMutationData giantMutation,
        CropMutationData highYieldMutation,
        CropMutationData specialStatMutation,
        ItemData testSeedItem,
        ItemData instantFertItem)
    {
        if (!AssetDatabase.CopyAsset(SampleScenePath, TestScenePath))
        {
            Debug.LogError($"Không thể copy {SampleScenePath} sang {TestScenePath}");
            return;
        }
        AssetDatabase.Refresh();

        Scene scene = EditorSceneManager.OpenScene(TestScenePath, OpenSceneMode.Single);

        // Dọn các đối tượng môi trường của SampleScene để tạo sân test phẳng gọn gàng
        string[] removeNames =
        {
            "slime", "slime (1)", "slime (2)", "Terrain", "grass", "Rock",
            "Grass_v2", "Plane", "Plane (1)", "WetRice", "CanalWaterManager", "CloudLayer"
        };
        foreach (string objName in removeNames)
        {
            GameObject target = GameObject.Find(objName);
            if (target != null)
                Object.DestroyImmediate(target);
        }

        GameObject mapRoot = new GameObject("MutationTestMap");

        // Mặt đất phẳng dùng URP Lit (Layer 0 = Default khớp groundLayer của PlayerFarming)
        Material groundMat = CreateOrLoadLitMat(
            "Assets/Materials/Mutations/Mat_TestGround.mat",
            new Color(0.28f, 0.56f, 0.24f, 1f),
            false,
            Color.black
        );
        if (groundMat.HasProperty("_Smoothness"))
            groundMat.SetFloat("_Smoothness", 0.12f);

        GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
        ground.name = "TestGround";
        ground.layer = 0;
        ground.transform.SetParent(mapRoot.transform, false);
        ground.transform.position = new Vector3(0f, -0.5f, 0f);
        ground.transform.localScale = new Vector3(60f, 1f, 60f);
        Renderer groundRenderer = ground.GetComponent<Renderer>();
        groundRenderer.sharedMaterial = groundMat;
        // Bật Rendering Layer Mask = 9 (1 | 8) khớp với Terrain & SoilDecal trong URP Decal Layers
        groundRenderer.renderingLayerMask = 9u;

        // Hàng rào gỗ trang trí quanh khu farm test
        Material woodMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Mat_Wood.mat");
        if (woodMat == null)
        {
            woodMat = CreateOrLoadLitMat(
                "Assets/Materials/Mutations/Mat_TestWood.mat",
                new Color(0.45f, 0.28f, 0.14f, 1f),
                false,
                Color.black
            );
        }
        BuildFencePerimeter(mapRoot.transform, woodMat);

        // Đặt Player và Bed vào vị trí trung tâm khu test
        GameObject player = GameObject.Find("Player");
        if (player != null)
        {
            player.transform.position = new Vector3(1.5f, 1.1f, -5.5f);
            player.transform.rotation = Quaternion.identity;
            PlayerFarming farming = player.GetComponent<PlayerFarming>();
            if (farming != null)
            {
                farming.terrainInteraction = null;
                EditorUtility.SetDirty(farming);
            }
        }

        GameObject bed = GameObject.Find("Bed");
        if (bed != null)
        {
            bed.transform.position = new Vector3(10.5f, 0f, -3.0f);
            bed.transform.rotation = Quaternion.Euler(0f, -90f, 0f);
        }

        // Đặt các ô SoilPlot (tọa độ bội số của gridSize = 1.5f)
        GameObject soilPlotPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/SoilPlot.prefab");
        if (soilPlotPrefab != null)
        {
            // Hàng A (z = -1.5): 4 ô đã chín sẵn để thu hoạch & kiểm chứng ngay
            CreateTestPlot(mapRoot.transform, soilPlotPrefab, "Plot_Ready_Giant", new Vector3(-3.0f, -0.12f, -1.5f),
                testCrop, true, 2, giantMutation, "KHỔNG LỒ\n(Scale 1.85x + Hạt Xanh)", new Color(0.55f, 1f, 0.55f), 1.65f);

            CreateTestPlot(mapRoot.transform, soilPlotPrefab, "Plot_Ready_HighYield", new Vector3(0f, -0.12f, -1.5f),
                testCrop, true, 2, highYieldMutation, "NĂNG SUẤT CAO\n(Vàng + x2.5 & +2 Quả)", new Color(1f, 0.88f, 0.3f), 1.65f);

            CreateTestPlot(mapRoot.transform, soilPlotPrefab, "Plot_Ready_SpecialStat", new Vector3(3.0f, -0.12f, -1.5f),
                testCrop, true, 2, specialStatMutation, "TINH TÚ (STAT)\n(Prefab Pha Lê + Buff)", new Color(0.45f, 0.9f, 1f), 1.65f);

            CreateTestPlot(mapRoot.transform, soilPlotPrefab, "Plot_Ready_Normal", new Vector3(6.0f, -0.12f, -1.5f),
                testCrop, true, 2, null, "CÂY THƯỜNG\n(Đối chứng)", Color.white, 1.65f);

            // Hàng B (z = 4.5): 4 ô trống để tự gieo hạt & bón Phân Bón Chín Ngay
            CreateTestPlot(mapRoot.transform, soilPlotPrefab, "Plot_Empty_1", new Vector3(-3.0f, -0.12f, 4.5f),
                null, false, 0, null, "Ô TRỐNG 1", new Color(0.85f, 0.95f, 0.85f), 2.1f);
            CreateTestPlot(mapRoot.transform, soilPlotPrefab, "Plot_Empty_2", new Vector3(0f, -0.12f, 4.5f),
                null, false, 0, null, "Ô TRỐNG 2", new Color(0.85f, 0.95f, 0.85f), 2.1f);
            CreateTestPlot(mapRoot.transform, soilPlotPrefab, "Plot_Empty_3", new Vector3(3.0f, -0.12f, 4.5f),
                null, false, 0, null, "Ô TRỐNG 3", new Color(0.85f, 0.95f, 0.85f), 2.1f);
            CreateTestPlot(mapRoot.transform, soilPlotPrefab, "Plot_Empty_4", new Vector3(6.0f, -0.12f, 4.5f),
                null, false, 0, null, "Ô TRỐNG 4", new Color(0.85f, 0.95f, 0.85f), 2.1f);
        }

        // Cấu hình sẵn đồ test vào HotbarManager
        HotbarManager hotbar = Object.FindAnyObjectByType<HotbarManager>();
        if (hotbar != null)
        {
            ItemData carrotSeed = AssetDatabase.LoadAssetAtPath<ItemData>("Assets/Items/Item_CarrotSeeed.asset");
            ItemData tomatoSeed = AssetDatabase.LoadAssetAtPath<ItemData>("Assets/Items/Item_TomatoSeed.asset");
            ItemData fertSpeed = AssetDatabase.LoadAssetAtPath<ItemData>("Assets/Items/Item_FertSpeed.asset");
            ItemData wateringCan = AssetDatabase.LoadAssetAtPath<ItemData>("Assets/Items/Item_WateringCan.asset");
            ItemData hoe = AssetDatabase.LoadAssetAtPath<ItemData>("Assets/Items/Items_Hoe.asset");
            ItemData scythe = AssetDatabase.LoadAssetAtPath<ItemData>("Assets/Items/Item_Scythe.asset");

            hotbar.slots = new List<InventorySlot>
            {
                new InventorySlot { item = testSeedItem, amount = 20 },
                new InventorySlot { item = carrotSeed, amount = 20 },
                new InventorySlot { item = tomatoSeed, amount = 20 },
                new InventorySlot { item = instantFertItem, amount = 20 },
                new InventorySlot { item = fertSpeed, amount = 10 },
                new InventorySlot { item = wateringCan, amount = 1 },
                new InventorySlot { item = hoe, amount = 1 },
                new InventorySlot { item = scythe, amount = 1 },
                new InventorySlot() // Ô trống để tay không thu hoạch & chứa trái cây đột biến
            };
            hotbar.selectedIndex = -1;
            EditorUtility.SetDirty(hotbar);
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, TestScenePath);
        AddSceneToBuildSettings(TestScenePath);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log($"Đã tạo xong Map Test tại {TestScenePath} cùng 3 CropMutationData và vật phẩm test! Bấm Play để thử nghiệm ngay.");
    }

    [MenuItem("Tools/Farming/Cập nhật 3 Asset Crop Mutation (Instance)")]
    public static void RefreshThreeMutationAssetsOnly()
    {
        Material matGold = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Mutations/Mat_MutationGold.mat");
        GameObject crystalCropPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Mutations/Prefab_CrystalMutationCrop.prefab");
        GameObject starVfxPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Mutations/Prefab_MutationStarVFX.prefab");

        CreateOrUpdateThreeMutationAssets(matGold, crystalCropPrefab, starVfxPrefab);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("Đã cập nhật 3 CropMutationData theo hệ thống chỉ số ngẫu nhiên (Instance-based Mutation)!");
    }

    private static CropMutationData[] CreateOrUpdateThreeMutationAssets(
        Material matGold,
        GameObject crystalCropPrefab,
        GameObject starVfxPrefab)
    {
        CropMutationData giantMutation = CreateOrLoadAsset<CropMutationData>("Assets/Items/Mutations/Mutation_Giant.asset");
        giantMutation.mutationName = "Khổng lồ";
        giantMutation.mutationType = CropMutationType.Giant;
        giantMutation.mutationChance = 0.03f;
        giantMutation.uiBadgeColor = new Color(0.45f, 1f, 0.45f, 1f);
        giantMutation.minVisibleStage = 0;
        giantMutation.minScale = 1.80f;
        giantMutation.maxScale = 5.00f;
        giantMutation.scaleRarityExponent = 3.2f;
        giantMutation.sizeToSellValueFactor = 1.1f;
        giantMutation.sizeToYieldFactor = 0f;
        giantMutation.sizeToStatFactor = 1.0f;
        giantMutation.sizeToEffectFactor = 0.4f;
        giantMutation.overrideMaterial = null;
        giantMutation.overrideColor = true;
        giantMutation.mutationColor = new Color(0.75f, 1f, 0.6f, 1f);
        giantMutation.enableEmission = true;
        giantMutation.emissionColor = new Color(0.2f, 0.85f, 0.25f, 1f) * 0.6f;
        giantMutation.replacementPrefab = null;
        giantMutation.replaceOnlyAtMatureStage = true;
        giantMutation.glowVfxPrefab = null;
        giantMutation.useProceduralGlowParticles = true;
        giantMutation.glowParticleColor = new Color(0.45f, 1f, 0.45f, 1f);
        giantMutation.glowParticleRate = 12f;
        giantMutation.harvestAsNormalItem = false;
        giantMutation.fixedHarvestAmount = 1;
        giantMutation.baseYieldMultiplier = 1f;
        giantMutation.bonusYieldAmount = 0;
        giantMutation.baseSellMultiplier = 1.6f;
        giantMutation.baseBonusNutrition = 5f;
        giantMutation.baseBonusHealAmount = 4f;
        giantMutation.minRolledEffects = 0;
        giantMutation.maxRolledEffects = 1;
        giantMutation.extraEffectBaseChance = 0.25f;
        giantMutation.extraEffectChanceDecay = 0.35f;
        giantMutation.possibleEffects = new List<MutationEffectRange>
        {
            new MutationEffectRange { effectType = MutationEffectType.HealHP, minValue = 3f, maxValue = 8f, minDuration = 0f, maxDuration = 0f, triggerChance = 0.6f },
            new MutationEffectRange { effectType = MutationEffectType.RestoreStamina, minValue = 4f, maxValue = 10f, minDuration = 0f, maxDuration = 0f, triggerChance = 0.7f }
        };
        EditorUtility.SetDirty(giantMutation);

        CropMutationData highYieldMutation = CreateOrLoadAsset<CropMutationData>("Assets/Items/Mutations/Mutation_HighYield.asset");
        highYieldMutation.mutationName = "Năng suất cao";
        highYieldMutation.mutationType = CropMutationType.HighYield;
        highYieldMutation.mutationChance = 0.05f;
        highYieldMutation.uiBadgeColor = new Color(1f, 0.85f, 0.2f, 1f);
        highYieldMutation.minVisibleStage = 0;
        highYieldMutation.minScale = 1.05f;
        highYieldMutation.maxScale = 1.25f;
        highYieldMutation.sizeToSellValueFactor = 0f;
        highYieldMutation.sizeToYieldFactor = 0.5f;
        highYieldMutation.sizeToStatFactor = 0f;
        highYieldMutation.sizeToEffectFactor = 0.25f;
        highYieldMutation.overrideMaterial = matGold;
        highYieldMutation.overrideColor = false;
        highYieldMutation.enableEmission = true;
        highYieldMutation.emissionColor = new Color(1f, 0.72f, 0.12f, 1f) * 0.75f;
        highYieldMutation.replacementPrefab = null;
        highYieldMutation.replaceOnlyAtMatureStage = true;
        highYieldMutation.glowVfxPrefab = null;
        highYieldMutation.useProceduralGlowParticles = true;
        highYieldMutation.glowParticleColor = new Color(1f, 0.88f, 0.2f, 1f);
        highYieldMutation.glowParticleRate = 16f;
        highYieldMutation.harvestAsNormalItem = true;
        highYieldMutation.fixedHarvestAmount = 0;
        highYieldMutation.baseYieldMultiplier = 1.5f;
        highYieldMutation.bonusYieldAmount = 1;
        highYieldMutation.baseSellMultiplier = 1f;
        highYieldMutation.baseBonusNutrition = 0f;
        highYieldMutation.baseBonusHealAmount = 0f;
        highYieldMutation.minRolledEffects = 0;
        highYieldMutation.maxRolledEffects = 1;
        highYieldMutation.extraEffectBaseChance = 0.2f;
        highYieldMutation.extraEffectChanceDecay = 0.3f;
        highYieldMutation.possibleEffects = new List<MutationEffectRange>
        {
            new MutationEffectRange { effectType = MutationEffectType.BonusYield, minValue = 1f, maxValue = 2f, minDuration = 0f, maxDuration = 0f, triggerChance = 0.45f }
        };
        EditorUtility.SetDirty(highYieldMutation);

        CropMutationData specialStatMutation = CreateOrLoadAsset<CropMutationData>("Assets/Items/Mutations/Mutation_SpecialStat.asset");
        specialStatMutation.mutationName = "Tinh Tú";
        specialStatMutation.mutationType = CropMutationType.SpecialStat;
        specialStatMutation.mutationChance = 0.02f;
        specialStatMutation.uiBadgeColor = new Color(0.45f, 0.88f, 1f, 1f);
        specialStatMutation.minVisibleStage = 0;
        specialStatMutation.minScale = 1.10f;
        specialStatMutation.maxScale = 1.45f;
        specialStatMutation.sizeToSellValueFactor = 0.75f;
        specialStatMutation.sizeToYieldFactor = 0f;
        specialStatMutation.sizeToStatFactor = 0.35f;
        specialStatMutation.sizeToEffectFactor = 0.4f;
        specialStatMutation.overrideMaterial = null;
        specialStatMutation.overrideColor = true;
        specialStatMutation.mutationColor = new Color(0.6f, 0.88f, 1f, 1f);
        specialStatMutation.enableEmission = true;
        specialStatMutation.emissionColor = new Color(0.3f, 0.8f, 1f, 1f) * 1.4f;
        specialStatMutation.replacementPrefab = crystalCropPrefab;
        specialStatMutation.replaceOnlyAtMatureStage = true;
        specialStatMutation.glowVfxPrefab = starVfxPrefab;
        specialStatMutation.useProceduralGlowParticles = false;
        specialStatMutation.glowParticleColor = new Color(0.35f, 0.9f, 1f, 1f);
        specialStatMutation.glowParticleRate = 18f;
        specialStatMutation.harvestAsNormalItem = false;
        specialStatMutation.fixedHarvestAmount = 1;
        specialStatMutation.baseYieldMultiplier = 1f;
        specialStatMutation.bonusYieldAmount = 0;
        specialStatMutation.baseSellMultiplier = 1.35f;
        specialStatMutation.baseBonusNutrition = 4f;
        specialStatMutation.baseBonusHealAmount = 3f;
        specialStatMutation.minRolledEffects = 1;
        specialStatMutation.maxRolledEffects = 0;
        specialStatMutation.extraEffectBaseChance = 0.35f;
        specialStatMutation.extraEffectChanceDecay = 0.32f;
        specialStatMutation.possibleEffects = new List<MutationEffectRange>
        {
            new MutationEffectRange { effectType = MutationEffectType.SpeedBoost, minValue = 5f, maxValue = 12f, minDuration = 8f, maxDuration = 18f, triggerChance = 0.85f, isPercent = true },
            new MutationEffectRange { effectType = MutationEffectType.JumpBoost, minValue = 5f, maxValue = 12f, minDuration = 8f, maxDuration = 16f, triggerChance = 0.75f, isPercent = true },
            new MutationEffectRange { effectType = MutationEffectType.LuckBoost, minValue = 3f, maxValue = 10f, minDuration = 10f, maxDuration = 20f, triggerChance = 0.85f, isPercent = false },
            new MutationEffectRange { effectType = MutationEffectType.EnergyRegen, minValue = 4f, maxValue = 10f, minDuration = 8f, maxDuration = 15f, triggerChance = 0.80f, isPercent = false },
            new MutationEffectRange { effectType = MutationEffectType.HealHP, minValue = 5f, maxValue = 12f, minDuration = 0f, maxDuration = 0f, triggerChance = 0.85f, isPercent = false },
            new MutationEffectRange { effectType = MutationEffectType.RestoreStamina, minValue = 6f, maxValue = 14f, minDuration = 0f, maxDuration = 0f, triggerChance = 0.85f, isPercent = false },
            new MutationEffectRange { effectType = MutationEffectType.BonusSellValue, minValue = 10f, maxValue = 25f, minDuration = 0f, maxDuration = 0f, triggerChance = 0.75f, isPercent = true }
        };
        EditorUtility.SetDirty(specialStatMutation);

        return new[] { giantMutation, highYieldMutation, specialStatMutation };
    }

    private static void CreateTestPlot(
        Transform parent,
        GameObject soilPlotPrefab,
        string name,
        Vector3 position,
        CropData cropData,
        bool isPlanted,
        int stage,
        CropMutationData mutation,
        string signLabel,
        Color signColor,
        float signHeight = 1.9f)
    {
        GameObject plotObj = (GameObject)PrefabUtility.InstantiatePrefab(soilPlotPrefab, parent);
        plotObj.name = name;
        plotObj.transform.position = position;
        plotObj.transform.rotation = Quaternion.identity;

        SoilPlot plot = plotObj.GetComponent<SoilPlot>();
        if (plot != null)
        {
            plot.currentCropData = cropData;
            plot.isPlanted = isPlanted;
            plot.isWatered = isPlanted;
            plot.waterRemainingHours = isPlanted ? plot.waterDurationHours : 0f;
            plot.currentStage = stage;
            plot.currentExp = 0f;
            plot.isRegrowing = false;
            plot.currentMutation = mutation;
            EditorUtility.SetDirty(plot);
        }

        CreateWorldSign(parent, $"Sign_{name}", position + new Vector3(0f, signHeight, 0.65f), signLabel, signColor);
    }

    private static void CreateWorldSign(Transform parent, string name, Vector3 pos, string text, Color color)
    {
        GameObject signObj = new GameObject(name);
        signObj.transform.SetParent(parent, false);
        signObj.transform.position = pos;

        TextMeshPro tmp = signObj.AddComponent<TextMeshPro>();
        tmp.text = text;
        tmp.fontSize = 2.6f;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = color;
        tmp.rectTransform.sizeDelta = new Vector2(3.2f, 1.2f);
    }

    private static void BuildFencePerimeter(Transform parent, Material woodMat)
    {
        GameObject fenceRoot = new GameObject("FenceBorder");
        fenceRoot.transform.SetParent(parent, false);

        Vector3[] rails =
        {
            new Vector3(1.5f, 0.45f, 7.5f),
            new Vector3(-7.0f, 0.45f, 0.0f),
            new Vector3(10.0f, 0.45f, 0.0f)
        };
        Vector3[] scales =
        {
            new Vector3(17.2f, 0.16f, 0.16f),
            new Vector3(0.16f, 0.16f, 15.2f),
            new Vector3(0.16f, 0.16f, 15.2f)
        };

        for (int i = 0; i < rails.Length; i++)
        {
            GameObject rail = GameObject.CreatePrimitive(PrimitiveType.Cube);
            rail.name = $"FenceRail_{i}";
            rail.transform.SetParent(fenceRoot.transform, false);
            rail.transform.position = rails[i];
            rail.transform.localScale = scales[i];
            rail.GetComponent<Renderer>().sharedMaterial = woodMat;
        }
    }

    private static GameObject CreateOrUpdateCrystalCropPrefab(string path, Material stemMat, Material crystalMat)
    {
        GameObject root = new GameObject("Prefab_CrystalMutationCrop");

        AddPart(root, PrimitiveType.Cylinder, stemMat, new Vector3(0f, 0.22f, 0f), new Vector3(0.16f, 0.22f, 0.16f), Vector3.zero);
        AddPart(root, PrimitiveType.Cube, crystalMat, new Vector3(0f, 0.58f, 0f), new Vector3(0.28f, 0.46f, 0.28f), new Vector3(12f, 30f, 10f));
        AddPart(root, PrimitiveType.Sphere, crystalMat, new Vector3(-0.22f, 0.44f, 0.14f), Vector3.one * 0.22f, Vector3.zero);
        AddPart(root, PrimitiveType.Sphere, crystalMat, new Vector3(0.22f, 0.46f, -0.12f), Vector3.one * 0.22f, Vector3.zero);

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
        Object.DestroyImmediate(root);
        return prefab;
    }

    private static GameObject CreateOrUpdateStarVfxPrefab(string path, Color color)
    {
        GameObject root = new GameObject("Prefab_MutationStarVFX");
        ParticleSystem ps = root.AddComponent<ParticleSystem>();

        var main = ps.main;
        main.loop = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(1.1f, 1.9f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.3f, 0.7f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.16f);
        main.startColor = color;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 80;

        var emission = ps.emission;
        emission.rateOverTime = 18f;

        var shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.45f;

        var velocity = ps.velocityOverLifetime;
        velocity.enabled = true;
        velocity.space = ParticleSystemSimulationSpace.World;
        velocity.x = new ParticleSystem.MinMaxCurve(0f, 0f);
        velocity.y = new ParticleSystem.MinMaxCurve(0.4f, 0.8f);
        velocity.z = new ParticleSystem.MinMaxCurve(0f, 0f);

        Material vfxMat = CreateOrLoadParticleMat("Assets/Materials/Mutations/Mat_MutationStarVFX.mat", color);
        ParticleSystemRenderer psRenderer = root.GetComponent<ParticleSystemRenderer>();
        if (psRenderer != null)
            psRenderer.sharedMaterial = vfxMat;

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
        Object.DestroyImmediate(root);
        return prefab;
    }

    private static void AddPart(GameObject parent, PrimitiveType type, Material mat, Vector3 localPos, Vector3 localScale, Vector3 localEuler)
    {
        GameObject part = GameObject.CreatePrimitive(type);
        Object.DestroyImmediate(part.GetComponent<Collider>());
        part.transform.SetParent(parent.transform, false);
        part.transform.localPosition = localPos;
        part.transform.localScale = localScale;
        part.transform.localEulerAngles = localEuler;
        part.GetComponent<Renderer>().sharedMaterial = mat;
    }

    private static void UpdateExistingCrop(string cropPath, CropMutationData[] mutations)
    {
        CropData crop = AssetDatabase.LoadAssetAtPath<CropData>(cropPath);
        if (crop == null) return;
        crop.mutationChanceMultiplier = 1f;
        crop.possibleMutations = mutations;
        EditorUtility.SetDirty(crop);
    }

    private static void UpdateFruitBaseStats(string itemPath, float nutrition, float heal, int sellValue)
    {
        ItemData item = AssetDatabase.LoadAssetAtPath<ItemData>(itemPath);
        if (item == null) return;
        item.baseNutrition = nutrition;
        item.baseHealAmount = heal;
        item.baseSellValue = sellValue;
        EditorUtility.SetDirty(item);
    }

    private static GameObject[] LoadStagePrefabs(params string[] paths)
    {
        List<GameObject> loaded = new List<GameObject>();
        foreach (string p in paths)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(p);
            if (prefab != null)
                loaded.Add(prefab);
        }
        return loaded.ToArray();
    }

    private static void AddSceneToBuildSettings(string scenePath)
    {
        List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        for (int i = 0; i < scenes.Count; i++)
        {
            if (scenes[i].path == scenePath)
                return;
        }
        scenes.Add(new EditorBuildSettingsScene(scenePath, true));
        EditorBuildSettings.scenes = scenes.ToArray();
    }

    private static void EnsureFolder(string parent, string folderName)
    {
        string fullPath = $"{parent}/{folderName}";
        if (!AssetDatabase.IsValidFolder(fullPath))
            AssetDatabase.CreateFolder(parent, folderName);
    }

    private static T CreateOrLoadAsset<T>(string path) where T : ScriptableObject
    {
        T asset = AssetDatabase.LoadAssetAtPath<T>(path);
        if (asset == null)
        {
            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
        }
        return asset;
    }

    private static Material CreateOrLoadLitMat(string path, Color baseColor, bool emission, Color emissionColor)
    {
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, path);
        }

        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", baseColor);
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", baseColor);

        if (emission)
        {
            mat.EnableKeyword("_EMISSION");
            if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", emissionColor);
        }
        else
        {
            mat.DisableKeyword("_EMISSION");
        }

        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static Material CreateOrLoadParticleMat(string path, Color color)
    {
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit")
                ?? Shader.Find("Particles/Standard Unlit")
                ?? Shader.Find("Sprites/Default");
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, path);
        }

        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
        EditorUtility.SetDirty(mat);
        return mat;
    }
}
