using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class AppleTreeQuickSetup
{
    [MenuItem("Tools/Farming/Tạo nhanh Cây Táo Test")]
    public static void CreateAppleTreeTestAssets()
    {
        EnsureFolder("Assets/Materials", "AppleTest");
        EnsureFolder("Assets/Prefabs", "AppleTest");
        EnsureFolder("Assets/Items", "Crops");

        // 1. Tạo Material màu URP
        Material matTrunk = CreateOrLoadMat("Assets/Materials/AppleTest/Mat_AppleTrunk.mat", new Color(0.38f, 0.23f, 0.12f));
        Material matLeaves = CreateOrLoadMat("Assets/Materials/AppleTest/Mat_AppleLeaves.mat", new Color(0.18f, 0.58f, 0.2f));
        Material matApple = CreateOrLoadMat("Assets/Materials/AppleTest/Mat_AppleRed.mat", new Color(0.92f, 0.16f, 0.14f));

        // 2. Tạo ItemData Quả Táo (Item_Apple)
        ItemData appleItem = CreateOrLoadAsset<ItemData>("Assets/Items/Item_Apple.asset");
        appleItem.itemName = "Táo";
        appleItem.toolType = ToolType.Hand;
        appleItem.isStackable = true;
        appleItem.isConsumable = true;
        if (appleItem.baseNutrition <= 0f) appleItem.baseNutrition = 12f;
        if (appleItem.baseHealAmount <= 0f) appleItem.baseHealAmount = 8f;
        if (appleItem.healAmount <= 0f) appleItem.healAmount = appleItem.baseHealAmount;
        if (appleItem.staminaRestoreAmount <= 0f) appleItem.staminaRestoreAmount = appleItem.baseNutrition;
        if (appleItem.baseSellValue <= 0) appleItem.baseSellValue = 20;
        EditorUtility.SetDirty(appleItem);

        // 3. Tạo Prefab quả rơi vật lý (ApplePickup) có Rigidbody + PickupItem
        GameObject pickupTemp = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        pickupTemp.name = "ApplePickup";
        pickupTemp.transform.localScale = Vector3.one * 0.28f;
        pickupTemp.GetComponent<Renderer>().sharedMaterial = matApple;
        pickupTemp.AddComponent<Rigidbody>();

        PickupItem pickup = pickupTemp.AddComponent<PickupItem>();
        pickup.itemData = appleItem;
        pickup.amount = 1;

        GameObject applePickupPrefab = PrefabUtility.SaveAsPrefabAsset(pickupTemp, "Assets/Prefabs/AppleTest/ApplePickup.prefab");
        Object.DestroyImmediate(pickupTemp);

        // 4. Tạo Prefab mô hình Cây Táo (AppleTree_Placeholder)
        GameObject treeTemp = new GameObject("AppleTree_Placeholder");

        GameObject trunk = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        trunk.name = "Trunk";
        Object.DestroyImmediate(trunk.GetComponent<Collider>());
        trunk.transform.SetParent(treeTemp.transform, false);
        trunk.transform.localPosition = new Vector3(0f, 1.1f, 0f);
        trunk.transform.localScale = new Vector3(0.42f, 1.1f, 0.42f);
        trunk.GetComponent<Renderer>().sharedMaterial = matTrunk;

        GameObject canopy = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        canopy.name = "Canopy";
        Object.DestroyImmediate(canopy.GetComponent<Collider>());
        canopy.transform.SetParent(treeTemp.transform, false);
        canopy.transform.localPosition = new Vector3(0f, 2.65f, 0f);
        canopy.transform.localScale = new Vector3(2.1f, 1.85f, 2.1f);
        canopy.GetComponent<Renderer>().sharedMaterial = matLeaves;

        GameObject treePrefab = PrefabUtility.SaveAsPrefabAsset(treeTemp, "Assets/Prefabs/AppleTest/AppleTree_Placeholder.prefab");
        Object.DestroyImmediate(treeTemp);

        // 5. Tạo FruitTreeData (Tree_Apple) với thông số test nhanh
        FruitTreeData treeData = CreateOrLoadAsset<FruitTreeData>("Assets/Items/Crops/Tree_Apple.asset");
        treeData.treeName = "Cây Táo";
        treeData.minTreeSpacing = 3.0f;
        treeData.baseExpPerHour = 1f;
        treeData.stagePrefabs = new[] { treePrefab };
        treeData.expPerStage = new[] { 10f, 10f }; // Test nhanh: 20 giờ là trưởng thành
        treeData.maxFruits = 3;
        treeData.hoursPerFruit = 6f;               // Cứ 6 giờ mọc thêm 1 quả
        treeData.fruitPickupPrefab = applePickupPrefab;
        treeData.canopyHeight = 2.5f;
        treeData.canopyRadius = 0.95f;
        treeData.harvestItem = appleItem;
        treeData.baseMutationChance = 0.06f;
        treeData.woodLogPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/WoodLog.prefab");
        treeData.woodDropAmount = 2;

        CropMutationData giant = AssetDatabase.LoadAssetAtPath<CropMutationData>("Assets/Items/Mutations/Mutation_Giant.asset");
        CropMutationData highYield = AssetDatabase.LoadAssetAtPath<CropMutationData>("Assets/Items/Mutations/Mutation_HighYield.asset");
        CropMutationData specialStat = AssetDatabase.LoadAssetAtPath<CropMutationData>("Assets/Items/Mutations/Mutation_SpecialStat.asset");
        System.Collections.Generic.List<CropMutationData> mutList = new System.Collections.Generic.List<CropMutationData>();
        if (giant != null) mutList.Add(giant);
        if (highYield != null) mutList.Add(highYield);
        if (specialStat != null) mutList.Add(specialStat);
        treeData.possibleMutations = mutList.ToArray();

        EditorUtility.SetDirty(treeData);

        // 6. Tạo ItemData Cây giống (Item_AppleSapling)
        ItemData saplingItem = CreateOrLoadAsset<ItemData>("Assets/Items/Item_AppleSapling.asset");
        saplingItem.itemName = "Cây giống Táo";
        saplingItem.toolType = ToolType.Sapling;
        saplingItem.isStackable = true;
        saplingItem.fruitTreeData = treeData;
        EditorUtility.SetDirty(saplingItem);

        // 7. Tự bỏ 5 Cây giống Táo vào ô trống đầu tiên trên HotbarManager (nếu có trong Scene)
        HotbarManager hotbar = Object.FindFirstObjectByType<HotbarManager>();
        if (hotbar != null)
        {
            while (hotbar.slots.Count < hotbar.hotbarSize)
                hotbar.slots.Add(new InventorySlot());

            bool alreadyInHotbar = false;
            for (int i = 0; i < hotbar.hotbarSize; i++)
            {
                if (hotbar.slots[i] != null && hotbar.slots[i].item == saplingItem)
                {
                    alreadyInHotbar = true;
                    break;
                }
            }

            if (!alreadyInHotbar)
            {
                for (int i = 0; i < hotbar.hotbarSize; i++)
                {
                    if (hotbar.slots[i] == null || hotbar.slots[i].IsEmpty)
                    {
                        hotbar.slots[i] = new InventorySlot { item = saplingItem, amount = 5 };
                        EditorUtility.SetDirty(hotbar);
                        EditorSceneManager.MarkSceneDirty(hotbar.gameObject.scene);
                        break;
                    }
                }
            }
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        EditorGUIUtility.PingObject(saplingItem);

        Debug.Log("Đã tạo xong trọn bộ Cây Táo Test! Kéo Item_AppleSapling vào Hotbar (nếu chưa tự thêm) và bấm Play.");
    }

    [MenuItem("Tools/Farming/Tạo bộ giống test (Cây & Cây ăn quả)")]
    public static void CreateAndEquipTestVarieties()
    {
        EnsureFolder("Assets/Materials", "TestSeeds");
        EnsureFolder("Assets/Prefabs", "TestSeeds");
        EnsureFolder("Assets/Items", "Crops");

        CropMutationData giant = AssetDatabase.LoadAssetAtPath<CropMutationData>("Assets/Items/Mutations/Mutation_Giant.asset");
        CropMutationData highYield = AssetDatabase.LoadAssetAtPath<CropMutationData>("Assets/Items/Mutations/Mutation_HighYield.asset");
        CropMutationData special = AssetDatabase.LoadAssetAtPath<CropMutationData>("Assets/Items/Mutations/Mutation_SpecialStat.asset");

        System.Collections.Generic.List<CropMutationData> all3List = new System.Collections.Generic.List<CropMutationData>();
        if (giant != null) all3List.Add(giant);
        if (highYield != null) all3List.Add(highYield);
        if (special != null) all3List.Add(special);
        CropMutationData[] all3 = all3List.ToArray();

        System.Collections.Generic.List<CropMutationData> fruitOnlyList = new System.Collections.Generic.List<CropMutationData>();
        if (giant != null) fruitOnlyList.Add(giant);
        if (special != null) fruitOnlyList.Add(special);
        CropMutationData[] fruitOnly = fruitOnlyList.ToArray();

        FruitTreeData appleTree = AssetDatabase.LoadAssetAtPath<FruitTreeData>("Assets/Items/Crops/Tree_Apple.asset");
        GameObject[] treeStagePrefabs = appleTree != null && appleTree.stagePrefabs != null && appleTree.stagePrefabs.Length > 0
            ? appleTree.stagePrefabs
            : new[] { AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/AppleTest/AppleTree_Placeholder.prefab") };
        ItemData appleSapling = AssetDatabase.LoadAssetAtPath<ItemData>("Assets/Items/Item_AppleSapling.asset");

        // 1. Cây ăn quả Đào Tiên (tỉ lệ đột biến 12%, ra quả nhanh)
        ItemData peachSapling = CreateFruitTreeTestVariety(
            "GoldenPeach",
            "Đào Tiên",
            "Cây Đào Tiên",
            "Cây giống Đào Tiên",
            new Color(1f, 0.62f, 0.42f, 1f),
            0.30f,
            18f,
            14f,
            35,
            4,
            3f,
            0.12f,
            all3,
            treeStagePrefabs,
            "Cây ăn quả test: lớn nhanh, tỉ lệ đột biến mỗi quả 12%."
        );

        // 2. Cây ăn quả Dâu Tinh Tú (tỉ lệ đột biến mỗi quả 18% Khổng lồ hoặc Tinh Tú)
        ItemData starBerrySapling = CreateFruitTreeTestVariety(
            "StarBerry",
            "Dâu Tinh Tú",
            "Cây Dâu Tinh Tú",
            "Cây giống Dâu Tinh Tú",
            new Color(0.55f, 0.42f, 1f, 1f),
            0.28f,
            22f,
            16f,
            45,
            3,
            2.5f,
            0.18f,
            fruitOnly,
            treeStagePrefabs,
            "Cây ăn quả test: tỉ lệ đột biến mỗi quả 18% (Khổng lồ hoặc Tinh Tú)."
        );

        // 3. Cây trồng ô đất tái thu hoạch dễ đột biến: Dưa Pha Lê
        ItemData melonItem = CreateOrLoadAsset<ItemData>("Assets/Items/Item_CrystalMelon.asset");
        melonItem.itemName = "Dưa Pha Lê";
        melonItem.toolType = ToolType.Hand;
        melonItem.isStackable = true;
        melonItem.isConsumable = true;
        melonItem.baseNutrition = 25f;
        melonItem.baseHealAmount = 18f;
        melonItem.baseSellValue = 50;
        melonItem.description = "Nông sản test thu hoạch nhiều lứa.";
        EditorUtility.SetDirty(melonItem);

        CropData tomatoCrop = AssetDatabase.LoadAssetAtPath<CropData>("Assets/Items/Crops/Crop_Tomato.asset");
        CropData melonCrop = CreateOrLoadAsset<CropData>("Assets/Items/Crops/Crop_CrystalMelon.asset");
        melonCrop.cropName = "Dưa Pha Lê";
        melonCrop.needsWater = true;
        melonCrop.baseExpPerHour = 4f;
        melonCrop.dryGrowthMultiplier = 0.25f;
        melonCrop.stagePrefabs = tomatoCrop != null ? tomatoCrop.stagePrefabs : null;
        melonCrop.expPerStage = new[] { 4f, 4f };
        melonCrop.canRegrow = true;
        melonCrop.regrowStageIndex = 1;
        melonCrop.regrowExp = 10f;
        melonCrop.isWaterCrop = false;
        melonCrop.blocksPlayer = false;
        melonCrop.harvestTool = ToolType.Hand;
        melonCrop.harvestItem = melonItem;
        melonCrop.minYield = 1;
        melonCrop.maxYield = 2;
        melonCrop.mutationChanceMultiplier = 1.5f;
        melonCrop.possibleMutations = all3;
        EditorUtility.SetDirty(melonCrop);

        ItemData melonSeed = CreateOrLoadAsset<ItemData>("Assets/Items/Item_CrystalMelonSeed.asset");
        melonSeed.itemName = "Hạt Dưa Pha Lê";
        melonSeed.toolType = ToolType.Seed;
        melonSeed.isStackable = true;
        melonSeed.cropData = melonCrop;
        melonSeed.description = "Trồng trên SoilPlot: chín nhanh, tái thu hoạch và x1.5 tỉ lệ đột biến.";
        EditorUtility.SetDirty(melonSeed);

        // 4. Hoàn thiện Hạt Lúa Nước có sẵn để test cây ngập nước
        ItemData riceItem = CreateOrLoadAsset<ItemData>("Assets/Items/Item_Rice.asset");
        riceItem.itemName = "Bông Lúa";
        riceItem.toolType = ToolType.Hand;
        riceItem.isStackable = true;
        riceItem.isConsumable = true;
        riceItem.baseNutrition = 8f;
        riceItem.baseHealAmount = 4f;
        riceItem.baseSellValue = 18;
        EditorUtility.SetDirty(riceItem);

        CropData riceCrop = AssetDatabase.LoadAssetAtPath<CropData>("Assets/Items/Crops/Crop_Rice.asset");
        if (riceCrop != null)
        {
            riceCrop.cropName = "Cây Lúa Nước";
            riceCrop.harvestItem = riceItem;
            riceCrop.possibleMutations = all3;
            riceCrop.mutationChanceMultiplier = 1f;
            EditorUtility.SetDirty(riceCrop);
        }

        ItemData riceSeed = AssetDatabase.LoadAssetAtPath<ItemData>("Assets/Items/Item_RiceSeed.asset");
        if (riceSeed != null)
        {
            riceSeed.itemName = "Hạt Lúa Nước";
            riceSeed.description = "Trồng ở ô đất ngập nước, thu hoạch bằng Liềm.";
            EditorUtility.SetDirty(riceSeed);
        }

        ItemData axeItem = AssetDatabase.LoadAssetAtPath<ItemData>("Assets/Items/Item_Axe.asset");

        // 5. Đặt sẵn vào Hotbar (ô 8) & Balo (ô 9-13)
        HotbarManager hotbar = Object.FindAnyObjectByType<HotbarManager>();
        if (hotbar != null)
        {
            int targetMin = Mathf.Max(29, hotbar.hotbarSize + hotbar.initialBackpackSlots);
            while (hotbar.slots.Count < targetMin)
                hotbar.slots.Add(new InventorySlot());

            PutItemInSlotIfMissing(hotbar, 8, appleSapling, 10);
            PutItemInSlotIfMissing(hotbar, 9, peachSapling, 10);
            PutItemInSlotIfMissing(hotbar, 10, starBerrySapling, 10);
            PutItemInSlotIfMissing(hotbar, 11, melonSeed, 20);
            PutItemInSlotIfMissing(hotbar, 12, riceSeed, 20);
            PutItemInSlotIfMissing(hotbar, 13, axeItem, 1);

            EditorUtility.SetDirty(hotbar);
            EditorSceneManager.MarkSceneDirty(hotbar.gameObject.scene);
            EditorSceneManager.SaveOpenScenes();
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("Đã tạo & thêm 5 giống test (Táo, Đào Tiên, Dâu Tinh Tú, Dưa Pha Lê, Lúa Nước) + Rìu vào Hotbar/Balo!");
    }

    private static ItemData CreateFruitTreeTestVariety(
        string id,
        string fruitName,
        string treeName,
        string saplingName,
        Color fruitColor,
        float fruitSize,
        float baseNutrition,
        float baseHeal,
        int baseSell,
        int maxFruits,
        float hoursPerFruit,
        float baseMutationChance,
        CropMutationData[] possibleMutations,
        GameObject[] treeStagePrefabs,
        string saplingDescription)
    {
        Material fruitMat = CreateOrLoadMat($"Assets/Materials/TestSeeds/Mat_{id}.mat", fruitColor);

        ItemData fruitItem = CreateOrLoadAsset<ItemData>($"Assets/Items/Item_{id}.asset");
        fruitItem.itemName = fruitName;
        fruitItem.toolType = ToolType.Hand;
        fruitItem.isStackable = true;
        fruitItem.isConsumable = true;
        fruitItem.healAmount = baseHeal;
        fruitItem.staminaRestoreAmount = baseNutrition;
        fruitItem.baseNutrition = baseNutrition;
        fruitItem.baseHealAmount = baseHeal;
        fruitItem.baseSellValue = baseSell;
        EditorUtility.SetDirty(fruitItem);

        GameObject visTemp = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        visTemp.name = $"{id}Visual";
        Object.DestroyImmediate(visTemp.GetComponent<Collider>());
        visTemp.transform.localScale = Vector3.one * fruitSize;
        visTemp.GetComponent<Renderer>().sharedMaterial = fruitMat;
        GameObject visualPrefab = PrefabUtility.SaveAsPrefabAsset(visTemp, $"Assets/Prefabs/TestSeeds/{id}Visual.prefab");
        Object.DestroyImmediate(visTemp);

        GameObject pickTemp = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        pickTemp.name = $"{id}Pickup";
        pickTemp.transform.localScale = Vector3.one * fruitSize;
        pickTemp.GetComponent<Renderer>().sharedMaterial = fruitMat;
        pickTemp.AddComponent<Rigidbody>();
        PickupItem pickup = pickTemp.AddComponent<PickupItem>();
        pickup.itemData = fruitItem;
        pickup.amount = 1;
        GameObject pickupPrefab = PrefabUtility.SaveAsPrefabAsset(pickTemp, $"Assets/Prefabs/TestSeeds/{id}Pickup.prefab");
        Object.DestroyImmediate(pickTemp);

        FruitTreeData treeData = CreateOrLoadAsset<FruitTreeData>($"Assets/Items/Crops/Tree_{id}.asset");
        treeData.treeName = treeName;
        treeData.minTreeSpacing = 3f;
        treeData.baseExpPerHour = 2f;
        treeData.stagePrefabs = treeStagePrefabs;
        treeData.expPerStage = new[] { 3.5f, 3.5f };
        treeData.maxFruits = maxFruits;
        treeData.hoursPerFruit = hoursPerFruit;
        treeData.fruitVisualPrefab = visualPrefab;
        treeData.fruitPickupPrefab = pickupPrefab;
        treeData.canopyHeight = 2.5f;
        treeData.canopyRadius = 0.95f;
        treeData.harvestItem = fruitItem;
        treeData.baseMutationChance = baseMutationChance;
        treeData.possibleMutations = possibleMutations;
        treeData.woodLogPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/WoodLog.prefab");
        treeData.woodDropAmount = 2;
        EditorUtility.SetDirty(treeData);

        ItemData saplingItem = CreateOrLoadAsset<ItemData>($"Assets/Items/Item_{id}Sapling.asset");
        saplingItem.itemName = saplingName;
        saplingItem.toolType = ToolType.Sapling;
        saplingItem.isStackable = true;
        saplingItem.fruitTreeData = treeData;
        saplingItem.description = saplingDescription;
        EditorUtility.SetDirty(saplingItem);

        return saplingItem;
    }

    private static void PutItemInSlotIfMissing(HotbarManager hotbar, int preferredIdx, ItemData item, int amount)
    {
        if (hotbar == null || item == null) return;

        for (int i = 0; i < hotbar.slots.Count; i++)
        {
            if (hotbar.slots[i] != null && !hotbar.slots[i].IsEmpty && hotbar.slots[i].item == item)
            {
                hotbar.slots[i].amount = Mathf.Max(hotbar.slots[i].amount, amount);
                return;
            }
        }

        if (preferredIdx >= 0 && preferredIdx < hotbar.slots.Count && (hotbar.slots[preferredIdx] == null || hotbar.slots[preferredIdx].IsEmpty))
        {
            hotbar.slots[preferredIdx] = new InventorySlot { item = item, amount = amount };
            return;
        }

        for (int i = 0; i < hotbar.slots.Count; i++)
        {
            if (hotbar.slots[i] == null || hotbar.slots[i].IsEmpty)
            {
                hotbar.slots[i] = new InventorySlot { item = item, amount = amount };
                return;
            }
        }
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

    private static Material CreateOrLoadMat(string path, Color color)
    {
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            mat = new Material(shader);
            mat.SetColor("_BaseColor", color);
            mat.color = color;
            AssetDatabase.CreateAsset(mat, path);
        }
        return mat;
    }
}