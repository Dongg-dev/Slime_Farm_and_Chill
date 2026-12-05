using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class FarmMarketBlockoutBuilder
{
    private const string MatFolder = "Assets/Materials/Blockout";
    private const string TreeV2PrefabPath = "Assets/Prefabs/TreeV2(Clone).prefab";
    private const string GrassPrefab1Path = "Assets/Art/grass/grass.prefab";
    private const string GrassPrefab2Path = "Assets/Art/grass/Grass_v2.prefab";
    private const string CloudMaterialPath = "Assets/Shaders/Mat_AnimeCloud.mat";

    private static readonly string[] GroupNames =
    {
        "--- ENVIRONMENT ---",
        "--- STRUCTURES ---",
        "--- FARM_ZONE ---",
        "--- WATER ---",
        "--- MARKET_ZONE ---",
        "--- PROPS ---"
    };

    [MenuItem("Tools/Farming/Tạo Blockout Map Nông Trại & Chợ")]
    public static void BuildBlockoutInCurrentScene()
    {
        if (EditorApplication.isPlaying)
        {
            Debug.LogWarning("Vui lòng tắt Play Mode trước khi tạo Blockout Map.");
            return;
        }

        Scene activeScene = SceneManager.GetActiveScene();
        if (!activeScene.IsValid())
        {
            Debug.LogError("Không tìm thấy Scene đang mở.");
            return;
        }

        EnsureFolder("Assets", "Materials");
        EnsureFolder("Assets/Materials", "Blockout");

        // 1. Tạo các Material URP Lit phân biệt rõ từng khu vực
        Material matGrass = CreateOrUpdateLitMat($"{MatFolder}/Mat_Blockout_Grass.mat", new Color(0.28f, 0.56f, 0.24f, 1f), 0.12f);
        Material matFarmSoil = CreateOrUpdateLitMat($"{MatFolder}/Mat_Blockout_FarmSoil.mat", new Color(0.45f, 0.29f, 0.16f, 1f), 0.08f);
        Material matPath = CreateOrUpdateLitMat($"{MatFolder}/Mat_Blockout_Path.mat", new Color(0.72f, 0.60f, 0.40f, 1f), 0.10f);
        Material matStone = CreateOrUpdateLitMat($"{MatFolder}/Mat_Blockout_Stone.mat", new Color(0.55f, 0.57f, 0.60f, 1f), 0.18f);
        Material matWood = CreateOrUpdateLitMat($"{MatFolder}/Mat_Blockout_Wood.mat", new Color(0.46f, 0.28f, 0.14f, 1f), 0.15f);
        Material matDarkWood = CreateOrUpdateLitMat($"{MatFolder}/Mat_Blockout_DarkWood.mat", new Color(0.32f, 0.19f, 0.10f, 1f), 0.20f);
        Material matWater = CreateOrUpdateWaterMat($"{MatFolder}/Mat_Blockout_Water.mat", new Color(0.12f, 0.58f, 0.92f, 0.55f));
        Material matHouseWall = CreateOrUpdateLitMat($"{MatFolder}/Mat_Blockout_HouseWall.mat", new Color(0.92f, 0.88f, 0.78f, 1f), 0.10f);
        Material matHouseRoof = CreateOrUpdateLitMat($"{MatFolder}/Mat_Blockout_HouseRoof.mat", new Color(0.68f, 0.24f, 0.18f, 1f), 0.15f);
        Material matStallGreen = CreateOrUpdateLitMat($"{MatFolder}/Mat_Blockout_StallGreen.mat", new Color(0.22f, 0.68f, 0.28f, 1f), 0.15f);
        Material matStallOrange = CreateOrUpdateLitMat($"{MatFolder}/Mat_Blockout_StallOrange.mat", new Color(0.95f, 0.62f, 0.14f, 1f), 0.15f);
        Material matStallBlue = CreateOrUpdateLitMat($"{MatFolder}/Mat_Blockout_StallBlue.mat", new Color(0.20f, 0.52f, 0.90f, 1f), 0.15f);
        Material matNpc = CreateOrUpdateLitMat($"{MatFolder}/Mat_Blockout_NPC.mat", new Color(0.88f, 0.82f, 0.35f, 1f), 0.20f);
        Material matBedBlanket = CreateOrUpdateLitMat($"{MatFolder}/Mat_Blockout_Bed.mat", new Color(0.82f, 0.26f, 0.26f, 1f), 0.10f);
        Material matMattress = CreateOrUpdateLitMat($"{MatFolder}/Mat_Blockout_Mattress.mat", new Color(0.96f, 0.95f, 0.92f, 1f), 0.05f);
        Material matLeaf = CreateOrUpdateLitMat($"{MatFolder}/Mat_Blockout_TreeLeaf.mat", new Color(0.18f, 0.46f, 0.18f, 1f), 0.10f);

        // 2. Lấy hoặc tạo 6 Empty GameObject nhóm gốc
        Dictionary<string, GameObject> groups = new Dictionary<string, GameObject>();
        foreach (string groupName in GroupNames)
        {
            GameObject groupObj = GameObject.Find(groupName);
            if (groupObj == null)
            {
                groupObj = new GameObject(groupName);
            }
            else
            {
                ClearGeneratedChildren(groupObj.transform);
            }
            groupObj.transform.position = Vector3.zero;
            groupObj.transform.rotation = Quaternion.identity;
            groupObj.transform.localScale = Vector3.one;
            groups[groupName] = groupObj;
        }

        // Bảo toàn các SoilPlot test đột biến đang có (nếu mở từ CropMutationTestMap)
        List<Transform> preservedPlots = ExtractExistingTestPlots();

        // 3. --- ENVIRONMENT ---: Nền đất phẳng 100x100m (chừa hố hồ nước), Hàng rào 4 cạnh, Cỏ & Mây
        Transform envRoot = groups["--- ENVIRONMENT ---"].transform;
        Terrain existingTerrain = Object.FindAnyObjectByType<Terrain>();
        if (existingTerrain == null)
        {
            BuildGroundWithLakeBasin(envRoot, matGrass);
        }
        BuildPerimeterFence(envRoot, matWood, matStone);
        BuildCloudLayer(envRoot);
        BuildGrassPatches(envRoot);

        // 4. --- STRUCTURES ---: Khu nhà ở (Tây Bắc), PlayerSpawn trước cửa & Giường ngủ chi tiết
        Transform structRoot = groups["--- STRUCTURES ---"].transform;
        Vector3 houseCenter = new Vector3(-20f, 0f, 24f);
        BuildFarmHouse(structRoot, houseCenter, matWood, matStone, matHouseWall, matHouseRoof);
        SetupInteractiveOrBlockoutBed(structRoot, houseCenter, matDarkWood, matMattress, matBedBlanket);

        GameObject playerSpawn = new GameObject("PlayerSpawn");
        playerSpawn.transform.SetParent(structRoot, false);
        playerSpawn.transform.position = new Vector3(-20f, 1.1f, 17.5f);
        playerSpawn.transform.rotation = Quaternion.Euler(0f, 180f, 0f);

        GameObject player = GameObject.Find("Player");
        if (player != null)
        {
            player.transform.position = playerSpawn.transform.position;
            player.transform.rotation = playerSpawn.transform.rotation;
            EditorUtility.SetDirty(player);
        }

        // 5. --- FARM_ZONE ---: Vùng đất phẳng 20x20m (Tây - Giữa) & đường mòn nối từ cửa nhà xuống
        Transform farmRoot = groups["--- FARM_ZONE ---"].transform;
        GameObject farmGround = CreateCube(
            "FarmGround_20x20",
            farmRoot,
            new Vector3(-12f, -0.49f, 0f),
            new Vector3(20f, 1f, 20f),
            matFarmSoil
        );
        farmGround.layer = 0;
        Renderer farmRenderer = farmGround.GetComponent<Renderer>();
        if (farmRenderer != null) farmRenderer.renderingLayerMask = 9u;

        BuildFarmBorder(farmRoot, matWood);
        BuildPaths(farmRoot, matPath);

        if (preservedPlots.Count > 0)
        {
            GameObject testPlotsContainer = new GameObject("TestSoilPlots");
            testPlotsContainer.transform.SetParent(farmRoot, false);
            RepositionPreservedTestPlots(preservedPlots, testPlotsContainer.transform);
        }
        else
        {
            Transform existingPlots = farmRoot.Find("TestSoilPlots");
            if (existingPlots != null)
                EnsureProximityLabelsOnPlots(existingPlots);
        }

        // 6. --- WATER ---: Hồ/Suối sâu 15x20m có WaterVolume (không đi trên mặt nước) & Cầu gỗ nhỏ bắc qua
        Transform waterRoot = groups["--- WATER ---"].transform;
        BuildWaterArea(waterRoot, matWater, matStone, matWood, matPath);

        // 7. --- MARKET_ZONE ---: Sân lát đá 30x20m (Phía Nam), Market Gate, 3 sạp hàng & 3 NPC
        Transform marketRoot = groups["--- MARKET_ZONE ---"].transform;
        BuildMarketZone(
            marketRoot,
            matStone,
            matWood,
            matStallGreen,
            matStallOrange,
            matStallBlue,
            matNpc
        );

        // 8. --- PROPS ---: TreeV2, thùng gỗ, biển chỉ dẫn & đá trang trí
        Transform propsRoot = groups["--- PROPS ---"].transform;
        BuildProps(propsRoot, matWood, matStone, matLeaf);

        // 8b. --- FOREST_ZONE --- (250x250m map với Khu Rừng Phía Bắc >= 150x150m & 4 Trại Slime)
        BuildNorthForestZoneInternal(matGrass, matPath, matStone, matWood);

        // 9. Tạo/Cập nhật Inventory UI 2 cột, Shop UI, Pickup Notification UI & Player Stats HUD trên Canvas
        BuildTwoColumnInventoryUIInternal();
        BuildShopUIInternal();
        BuildPickupNotificationUIInternal();
        BuildPlayerStatsHUDInternal();

        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(activeScene);
        EditorSceneManager.SaveScene(activeScene);
        AssetDatabase.Refresh();

        Debug.Log($"Đã cập nhật Blockout Map (Cỏ dày hơn + Inventory UI 2 cột) trong Scene '{activeScene.name}'!");
    }

    [MenuItem("Tools/Farming/Tạo Inventory UI 2 Cột")]
    public static void BuildTwoColumnInventoryUI()
    {
        if (EditorApplication.isPlaying)
        {
            Debug.LogWarning("Vui lòng tắt Play Mode trước khi tạo Inventory UI.");
            return;
        }

        Scene activeScene = SceneManager.GetActiveScene();
        BuildTwoColumnInventoryUIInternal();
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(activeScene);
        EditorSceneManager.SaveScene(activeScene);
        AssetDatabase.Refresh();
        Debug.Log("Đã tạo xong giao diện Inventory 2 cột trên Canvas!");
    }

    private static List<Transform> ExtractExistingTestPlots()
    {
        List<Transform> extracted = new List<Transform>();
        GameObject oldContainer = GameObject.Find("MutationTestMap");
        if (oldContainer == null) return extracted;

        List<Transform> toMove = new List<Transform>();
        for (int i = 0; i < oldContainer.transform.childCount; i++)
        {
            Transform child = oldContainer.transform.GetChild(i);
            if (child.name.StartsWith("Plot_") || child.name.StartsWith("Sign_Plot_"))
                toMove.Add(child);
        }

        foreach (Transform t in toMove)
        {
            t.SetParent(null, true);
            extracted.Add(t);
        }

        Object.DestroyImmediate(oldContainer);
        return extracted;
    }

    private static void RepositionPreservedTestPlots(List<Transform> preserved, Transform container)
    {
        Vector3 offset = new Vector3(-13.5f, 0.01f, 0f);
        foreach (Transform t in preserved)
        {
            t.SetParent(container, true);
            t.position += offset;
            if (t.name.StartsWith("Sign_"))
                AttachProximityLabel(t.gameObject, 8f);
            EditorUtility.SetDirty(t.gameObject);
        }
    }

    private static void EnsureProximityLabelsOnPlots(Transform testPlotsContainer)
    {
        for (int i = 0; i < testPlotsContainer.childCount; i++)
        {
            Transform child = testPlotsContainer.GetChild(i);
            if (child.name.StartsWith("Sign_"))
                AttachProximityLabel(child.gameObject, 8f);
        }
    }

    private static void ClearGeneratedChildren(Transform parent)
    {
        for (int i = parent.childCount - 1; i >= 0; i--)
        {
            Transform child = parent.GetChild(i);
            if (child.name == "TestSoilPlots") continue;
            Object.DestroyImmediate(child.gameObject);
        }
    }

    private static void BuildGroundWithLakeBasin(Transform envRoot, Material matGrass)
    {
        // Chừa hố hồ nước x in [-0.5, 19.5], z in [-7.5, 7.5] trong nền đất 100x100m (x,z in [-50, 50])
        GameObject groundGroup = new GameObject("Ground_100x100");
        groundGroup.transform.SetParent(envRoot, false);

        CreateGroundSlice("Ground_West", groundGroup.transform, new Vector3(-25.25f, -0.5f, 0f), new Vector3(49.5f, 1f, 100f), matGrass);
        CreateGroundSlice("Ground_East", groundGroup.transform, new Vector3(34.75f, -0.5f, 0f), new Vector3(30.5f, 1f, 100f), matGrass);
        CreateGroundSlice("Ground_North", groundGroup.transform, new Vector3(9.5f, -0.5f, 28.75f), new Vector3(20f, 1f, 42.5f), matGrass);
        CreateGroundSlice("Ground_South", groundGroup.transform, new Vector3(9.5f, -0.5f, -28.75f), new Vector3(20f, 1f, 42.5f), matGrass);
    }

    private static void CreateGroundSlice(string name, Transform parent, Vector3 pos, Vector3 scale, Material mat)
    {
        GameObject slice = CreateCube(name, parent, pos, scale, mat);
        slice.layer = 0;
        Renderer r = slice.GetComponent<Renderer>();
        if (r != null) r.renderingLayerMask = 9u;
    }

    private static void BuildCloudLayer(Transform envRoot)
    {
        Material cloudMat = AssetDatabase.LoadAssetAtPath<Material>(CloudMaterialPath);
        if (cloudMat == null) return;

        GameObject cloud = GameObject.CreatePrimitive(PrimitiveType.Plane);
        cloud.name = "CloudLayer";
        Object.DestroyImmediate(cloud.GetComponent<Collider>());
        cloud.transform.SetParent(envRoot, false);
        cloud.transform.position = new Vector3(0f, 75f, 0f);
        cloud.transform.localScale = new Vector3(110f, 1f, 110f);

        Renderer r = cloud.GetComponent<Renderer>();
        if (r != null)
        {
            r.sharedMaterial = cloudMat;
            r.shadowCastingMode = ShadowCastingMode.Off;
        }

        TimeManager timeManager = Object.FindAnyObjectByType<TimeManager>();
        if (timeManager != null && timeManager.cloudMaterial == null)
        {
            timeManager.cloudMaterial = cloudMat;
            EditorUtility.SetDirty(timeManager);
        }
    }

    private static void BuildGrassPatches(Transform envRoot)
    {
        GameObject grass1 = AssetDatabase.LoadAssetAtPath<GameObject>(GrassPrefab1Path);
        GameObject grass2 = AssetDatabase.LoadAssetAtPath<GameObject>(GrassPrefab2Path);
        if (grass1 == null && grass2 == null) return;

        GameObject grassRoot = new GameObject("GrassPatches");
        grassRoot.transform.SetParent(envRoot, false);

        float scale1 = ComputeTargetGrassScale(grass1, 0.55f);
        float scale2 = ComputeTargetGrassScale(grass2, 0.60f);

        System.Random rng = new System.Random(20261202);
        int spawned = 0;
        int attempts = 0;

        while (spawned < 260 && attempts < 2200)
        {
            attempts++;
            float x = -46f + (float)rng.NextDouble() * 92f;
            float z = -46f + (float)rng.NextDouble() * 92f;

            // Tránh vùng nhà, ruộng, hồ nước, sân chợ và đường mòn
            if (IsInsideZoneExclusion(x, z))
                continue;

            bool useSecond = (grass2 != null) && (grass1 == null || rng.NextDouble() > 0.45);
            GameObject prefab = useSecond ? grass2 : grass1;
            float baseScale = useSecond ? scale2 : scale1;

            SpawnGrassInstance(prefab, grassRoot.transform, x, z, baseScale, rng, ++spawned);

            // Tạo thêm 1-2 khóm phụ ngay sát cạnh để thảm cỏ trông dày và tự nhiên hơn
            int subCount = rng.Next(1, 3);
            for (int s = 0; s < subCount; s++)
            {
                float sx = x + ((float)rng.NextDouble() - 0.5f) * 2.2f;
                float sz = z + ((float)rng.NextDouble() - 0.5f) * 2.2f;
                if (!IsInsideZoneExclusion(sx, sz))
                {
                    GameObject subPrefab = (grass2 != null && rng.NextDouble() > 0.5) ? grass2 : (grass1 ?? grass2);
                    float subScale = (subPrefab == grass2) ? scale2 : scale1;
                    SpawnGrassInstance(subPrefab, grassRoot.transform, sx, sz, subScale * 0.85f, rng, ++spawned);
                }
            }
        }
    }

    private static void SpawnGrassInstance(
        GameObject prefab,
        Transform parent,
        float x,
        float z,
        float baseScale,
        System.Random rng,
        int index)
    {
        GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        inst.name = $"GrassPatch_{index:000}";
        inst.transform.position = new Vector3(x, 0f, z);
        inst.transform.rotation = Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f);
        float randomFactor = 0.8f + (float)rng.NextDouble() * 0.55f;
        inst.transform.localScale = Vector3.one * (baseScale * randomFactor);

        Collider[] cols = inst.GetComponentsInChildren<Collider>(true);
        for (int c = 0; c < cols.Length; c++)
            Object.DestroyImmediate(cols[c]);
    }

    private static float ComputeTargetGrassScale(GameObject prefab, float targetHeight)
    {
        if (prefab == null) return 1f;
        GameObject temp = Object.Instantiate(prefab);
        Renderer[] renderers = temp.GetComponentsInChildren<Renderer>(true);
        Bounds b = new Bounds(temp.transform.position, Vector3.zero);
        bool hasBounds = false;
        foreach (Renderer r in renderers)
        {
            if (!hasBounds)
            {
                b = r.bounds;
                hasBounds = true;
            }
            else
            {
                b.Encapsulate(r.bounds);
            }
        }
        Object.DestroyImmediate(temp);

        if (!hasBounds || b.size.y <= 0.001f)
            return 1f;

        return Mathf.Clamp(targetHeight / b.size.y, 0.05f, 3f);
    }

    private static bool IsInsideZoneExclusion(float x, float z)
    {
        // Khu nhà ở Tây Bắc
        if (x >= -26.5f && x <= -13.5f && z >= 18.5f && z <= 29.5f) return true;
        // Khu ruộng 20x20m
        if (x >= -23.5f && x <= -0.5f && z >= -11.5f && z <= 11.5f) return true;
        // Khu hồ nước 15x20m
        if (x >= -2.0f && x <= 21.5f && z >= -9.5f && z <= 9.5f) return true;
        // Khu chợ 30x20m
        if (x >= -17.0f && x <= 17.0f && z >= -42.0f && z <= -18.5f) return true;
        // Đường mòn chính
        if (x >= -22.5f && x <= -9.5f && z >= 10.0f && z <= 18.5f) return true;
        if (x >= -14.5f && x <= 8.5f && z >= -20.5f && z <= -9.5f) return true;
        if (x >= -11.0f && x <= 8.5f && z >= 8.5f && z <= 13.5f) return true;
        return false;
    }

    private static void BuildPerimeterFence(Transform parent, Material matWood, Material matStone)
    {
        Transform oldFence = parent.Find("PerimeterFence");
        if (oldFence != null)
            Object.DestroyImmediate(oldFence.gameObject);

        GameObject fenceRoot = new GameObject("PerimeterFence");
        fenceRoot.transform.SetParent(parent, false);

        float half = 49f;
        float step = 7f;
        float gateHalfWidth = 4.5f;

        for (float p = -half; p <= half + 0.01f; p += step)
        {
            if (Mathf.Abs(p) >= gateHalfWidth - 0.1f)
                CreateCube("Post_N", fenceRoot.transform, new Vector3(p, 0.75f, half), new Vector3(0.55f, 1.5f, 0.55f), matStone);

            CreateCube("Post_S", fenceRoot.transform, new Vector3(p, 0.75f, -half), new Vector3(0.55f, 1.5f, 0.55f), matStone);
            if (Mathf.Abs(p) < half - 0.1f)
            {
                CreateCube("Post_W", fenceRoot.transform, new Vector3(-half, 0.75f, p), new Vector3(0.55f, 1.5f, 0.55f), matStone);
                CreateCube("Post_E", fenceRoot.transform, new Vector3(half, 0.75f, p), new Vector3(0.55f, 1.5f, 0.55f), matStone);
            }
        }

        // Lối đi & Cổng vào Khu Rừng Phía Bắc tại x in [-4.5, 4.5], z = 49
        CreateCube("ForestGate_Post_L", fenceRoot.transform, new Vector3(-gateHalfWidth, 1.45f, half), new Vector3(0.9f, 2.9f, 0.9f), matStone);
        CreateCube("ForestGate_Post_R", fenceRoot.transform, new Vector3(gateHalfWidth, 1.45f, half), new Vector3(0.9f, 2.9f, 0.9f), matStone);
        CreateCube("ForestGate_TopBeam", fenceRoot.transform, new Vector3(0f, 3.05f, half), new Vector3(gateHalfWidth * 2f + 1.2f, 0.42f, 0.55f), matWood);
        CreateWorldSign(fenceRoot.transform, "Sign_ForestGate", new Vector3(0f, 3.85f, half), "KHU RỪNG LỚN PHÍA BẮC", new Color(0.75f, 1f, 0.55f), 4.2f, 22f);

        float wingWidth = half - gateHalfWidth;
        float wingCenterX = gateHalfWidth + wingWidth * 0.5f;

        float[] railHeights = { 0.55f, 1.10f };
        foreach (float h in railHeights)
        {
            CreateCube($"Rail_N_L_{h:0.0}", fenceRoot.transform, new Vector3(-wingCenterX, h, half), new Vector3(wingWidth, 0.16f, 0.18f), matWood);
            CreateCube($"Rail_N_R_{h:0.0}", fenceRoot.transform, new Vector3(wingCenterX, h, half), new Vector3(wingWidth, 0.16f, 0.18f), matWood);
            CreateCube($"Rail_S_{h:0.0}", fenceRoot.transform, new Vector3(0f, h, -half), new Vector3(98f, 0.16f, 0.18f), matWood);
            CreateCube($"Rail_W_{h:0.0}", fenceRoot.transform, new Vector3(-half, h, 0f), new Vector3(0.18f, 0.16f, 98f), matWood);
            CreateCube($"Rail_E_{h:0.0}", fenceRoot.transform, new Vector3(half, h, 0f), new Vector3(0.18f, 0.16f, 98f), matWood);
        }
    }

    private static void BuildFarmHouse(
        Transform parent,
        Vector3 center,
        Material matWood,
        Material matStone,
        Material matWall,
        Material matRoof)
    {
        GameObject house = new GameObject("FarmHouse");
        house.transform.SetParent(parent, false);
        house.transform.position = center;

        CreateCube("House_Floor", house.transform, new Vector3(0f, 0.1f, 0f), new Vector3(10f, 0.2f, 8f), matStone, true);

        // Chừa cửa rộng 3.0m (x in [-1.5, 1.5]) để Player ra vào giường ngủ dễ dàng
        CreateCube("Wall_North", house.transform, new Vector3(0f, 1.9f, 3.85f), new Vector3(10f, 3.4f, 0.3f), matWall, true);
        CreateCube("Wall_West", house.transform, new Vector3(-4.85f, 1.9f, 0f), new Vector3(0.3f, 3.4f, 8f), matWall, true);
        CreateCube("Wall_East", house.transform, new Vector3(4.85f, 1.9f, 0f), new Vector3(0.3f, 3.4f, 8f), matWall, true);
        CreateCube("Wall_South_Left", house.transform, new Vector3(-3.25f, 1.9f, -3.85f), new Vector3(3.5f, 3.4f, 0.3f), matWall, true);
        CreateCube("Wall_South_Right", house.transform, new Vector3(3.25f, 1.9f, -3.85f), new Vector3(3.5f, 3.4f, 0.3f), matWall, true);
        CreateCube("Wall_South_Top", house.transform, new Vector3(0f, 3.15f, -3.85f), new Vector3(3.0f, 0.9f, 0.3f), matWall, true);

        CreateCube("DoorFrame_Left", house.transform, new Vector3(-1.55f, 1.4f, -3.85f), new Vector3(0.2f, 2.6f, 0.4f), matWood, true);
        CreateCube("DoorFrame_Right", house.transform, new Vector3(1.55f, 1.4f, -3.85f), new Vector3(0.2f, 2.6f, 0.4f), matWood, true);
        CreateCube("DoorStep", house.transform, new Vector3(0f, 0.08f, -4.45f), new Vector3(3.4f, 0.16f, 1.2f), matStone, true);

        GameObject roofLeft = CreateCube("Roof_Left", house.transform, new Vector3(-2.7f, 4.3f, 0f), new Vector3(6.2f, 0.25f, 9.2f), matRoof, true);
        roofLeft.transform.localRotation = Quaternion.Euler(0f, 0f, 25f);
        GameObject roofRight = CreateCube("Roof_Right", house.transform, new Vector3(2.7f, 4.3f, 0f), new Vector3(6.2f, 0.25f, 9.2f), matRoof, true);
        roofRight.transform.localRotation = Quaternion.Euler(0f, 0f, -25f);
        CreateCube("Roof_Ridge", house.transform, new Vector3(0f, 5.55f, 0f), new Vector3(0.4f, 0.35f, 9.3f), matWood, true);

        CreateWorldSign(house.transform, "Sign_House", new Vector3(0f, 6.4f, -4.6f), "NHÀ Ở (TÂY BẮC)", Color.white, 4f, 14f);
    }

    private static void SetupInteractiveOrBlockoutBed(
        Transform structRoot,
        Vector3 houseCenter,
        Material matWood,
        Material matMattress,
        Material matBlanket)
    {
        Vector3 bedWorldPos = houseCenter + new Vector3(-2.8f, 0.2f, 1.8f);
        GameObject existingBed = GameObject.Find("Bed");

        if (existingBed != null)
        {
            existingBed.transform.position = bedWorldPos;
            existingBed.transform.rotation = Quaternion.Euler(0f, 180f, 0f);

            // Ẩn Cube thô cũ của Bed nhưng giữ nguyên BoxCollider để BedInteract hoạt động
            Transform oldCube = existingBed.transform.Find("Cube");
            if (oldCube != null)
            {
                Renderer r = oldCube.GetComponent<Renderer>();
                if (r != null) r.enabled = false;
                oldCube.localPosition = new Vector3(0f, 0.4f, 0f);
                oldCube.localScale = new Vector3(1.6f, 0.8f, 2.4f);
            }

            Transform oldModel = existingBed.transform.Find("Bed_DetailedModel");
            if (oldModel != null)
                Object.DestroyImmediate(oldModel.gameObject);

            BuildDetailedBedMesh(existingBed.transform, "Bed_DetailedModel", matWood, matMattress, matBlanket);
            EditorUtility.SetDirty(existingBed);
        }
        else
        {
            GameObject bedRoot = new GameObject("House_Bed");
            bedRoot.transform.SetParent(structRoot, false);
            bedRoot.transform.position = bedWorldPos;
            bedRoot.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            BuildDetailedBedMesh(bedRoot.transform, "Bed_DetailedModel", matWood, matMattress, matBlanket);
        }
    }

    private static void BuildDetailedBedMesh(
        Transform parent,
        string name,
        Material matWood,
        Material matMattress,
        Material matBlanket)
    {
        GameObject model = new GameObject(name);
        model.transform.SetParent(parent, false);

        // 4 chân giường gỗ
        Vector3[] legPositions =
        {
            new Vector3(-0.72f, 0.14f, -1.08f),
            new Vector3(0.72f, 0.14f, -1.08f),
            new Vector3(-0.72f, 0.14f, 1.08f),
            new Vector3(0.72f, 0.14f, 1.08f)
        };
        for (int i = 0; i < legPositions.Length; i++)
            CreatePartWithoutCollider(PrimitiveType.Cylinder, $"Leg_{i + 1}", model.transform, legPositions[i], new Vector3(0.14f, 0.14f, 0.14f), matWood);

        // Khung giường & vạt gỗ
        CreatePartWithoutCollider(PrimitiveType.Cube, "Frame_Base", model.transform, new Vector3(0f, 0.30f, 0f), new Vector3(1.62f, 0.16f, 2.38f), matWood);

        // Thành đầu giường cao & thanh trang trí
        CreatePartWithoutCollider(PrimitiveType.Cube, "Headboard_Panel", model.transform, new Vector3(0f, 0.72f, 1.12f), new Vector3(1.66f, 0.85f, 0.14f), matWood);
        CreatePartWithoutCollider(PrimitiveType.Cylinder, "Headboard_TopRail", model.transform, new Vector3(0f, 1.16f, 1.12f), new Vector3(0.14f, 0.86f, 0.14f), matWood, new Vector3(0f, 0f, 90f));

        // Thành đuôi giường thấp
        CreatePartWithoutCollider(PrimitiveType.Cube, "Footboard_Panel", model.transform, new Vector3(0f, 0.48f, -1.12f), new Vector3(1.64f, 0.42f, 0.12f), matWood);

        // Nệm trắng dày
        CreatePartWithoutCollider(PrimitiveType.Cube, "Mattress", model.transform, new Vector3(0f, 0.47f, 0f), new Vector3(1.48f, 0.22f, 2.16f), matMattress);

        // Chăn đỏ gấp mép
        CreatePartWithoutCollider(PrimitiveType.Cube, "Blanket_Body", model.transform, new Vector3(0f, 0.56f, -0.32f), new Vector3(1.52f, 0.14f, 1.50f), matBlanket);
        CreatePartWithoutCollider(PrimitiveType.Cube, "Blanket_Fold", model.transform, new Vector3(0f, 0.62f, 0.36f), new Vector3(1.53f, 0.08f, 0.24f), matMattress);

        // 2 chiếc gối mềm bo tròn
        CreatePartWithoutCollider(PrimitiveType.Capsule, "Pillow_Left", model.transform, new Vector3(-0.36f, 0.64f, 0.78f), new Vector3(0.32f, 0.30f, 0.22f), matMattress, new Vector3(15f, 0f, 90f));
        CreatePartWithoutCollider(PrimitiveType.Capsule, "Pillow_Right", model.transform, new Vector3(0.36f, 0.64f, 0.78f), new Vector3(0.32f, 0.30f, 0.22f), matMattress, new Vector3(15f, 0f, 90f));
    }

    private static void BuildFarmBorder(Transform parent, Material matWood)
    {
        GameObject border = new GameObject("FarmBorder");
        border.transform.SetParent(parent, false);

        CreateCube("Border_West", border.transform, new Vector3(-22.15f, 0.18f, 0f), new Vector3(0.3f, 0.36f, 20.6f), matWood);
        CreateCube("Border_East", border.transform, new Vector3(-1.85f, 0.18f, 0f), new Vector3(0.3f, 0.36f, 20.6f), matWood);

        CreateCube("Border_North_L", border.transform, new Vector3(-18.0f, 0.18f, 10.15f), new Vector3(8.0f, 0.36f, 0.3f), matWood);
        CreateCube("Border_North_R", border.transform, new Vector3(-6.0f, 0.18f, 10.15f), new Vector3(8.0f, 0.36f, 0.3f), matWood);

        CreateCube("Border_South_L", border.transform, new Vector3(-18.0f, 0.18f, -10.15f), new Vector3(8.0f, 0.36f, 0.3f), matWood);
        CreateCube("Border_South_R", border.transform, new Vector3(-6.0f, 0.18f, -10.15f), new Vector3(8.0f, 0.36f, 0.3f), matWood);

        CreateWorldSign(parent, "Sign_FarmZone", new Vector3(-12f, 2.8f, 10.6f), "KHU TRỒNG TRỌT (20x20m)", new Color(0.75f, 1f, 0.55f), 4f, 14f);
    }

    private static void BuildPaths(Transform parent, Material matPath)
    {
        GameObject paths = new GameObject("FarmPaths");
        paths.transform.SetParent(parent, false);

        CreateCube("Path_HouseExit", paths.transform, new Vector3(-20f, 0.005f, 15.5f), new Vector3(3.2f, 0.02f, 5.2f), matPath);
        CreateCube("Path_HouseTurn", paths.transform, new Vector3(-16f, 0.005f, 13.0f), new Vector3(11.2f, 0.02f, 3.2f), matPath);
        CreateCube("Path_FarmNorthEntry", paths.transform, new Vector3(-12f, 0.005f, 11.4f), new Vector3(3.2f, 0.02f, 3.2f), matPath);

        CreateCube("Path_FarmSouthExit", paths.transform, new Vector3(-12f, 0.005f, -12.5f), new Vector3(3.4f, 0.02f, 5.4f), matPath);
        CreateCube("Path_FarmToMarket_Horiz", paths.transform, new Vector3(-6f, 0.005f, -15.2f), new Vector3(15.4f, 0.02f, 3.4f), matPath);
        CreateCube("Path_MarketApproach", paths.transform, new Vector3(0f, 0.005f, -17.6f), new Vector3(4.2f, 0.02f, 5.2f), matPath);
    }

    private static void BuildWaterArea(
        Transform parent,
        Material matWater,
        Material matStone,
        Material matWood,
        Material matPath)
    {
        // Hố nước sâu 1.8m (x in [-0.5, 19.5], z in [-7.5, 7.5]) - không có nền đất phẳng ở y = 0 bên dưới
        Vector3 lakeCenter = new Vector3(9.5f, 0f, 0f);
        GameObject lakeBed = CreateCube("WaterBed_15x20", parent, new Vector3(lakeCenter.x, -1.85f, lakeCenter.z), new Vector3(20.6f, 0.2f, 15.6f), matStone);
        lakeBed.layer = 0;

        // Thành đá bao hố nước dưới mặt đất để không lọt ra ngoài map
        CreateCube("BasinWall_West", parent, new Vector3(-0.6f, -0.95f, 0f), new Vector3(0.3f, 1.9f, 15.4f), matStone);
        CreateCube("BasinWall_East", parent, new Vector3(19.6f, -0.95f, 0f), new Vector3(0.3f, 1.9f, 15.4f), matStone);
        CreateCube("BasinWall_North", parent, new Vector3(9.5f, -0.95f, 7.6f), new Vector3(20.4f, 1.9f, 0.3f), matStone);
        CreateCube("BasinWall_South", parent, new Vector3(9.5f, -0.95f, -7.6f), new Vector3(20.4f, 1.9f, 0.3f), matStone);

        // Thể tích nước sâu 1.9m (từ -1.75 lên +0.15) gắn WaterVolume + Layer Water để bơi/chìm thật
        GameObject water = CreateCube("WaterLake_15x20", parent, new Vector3(lakeCenter.x, -0.80f, lakeCenter.z), new Vector3(20f, 1.90f, 15f), matWater);
        int waterLayer = LayerMask.NameToLayer("Water");
        if (waterLayer >= 0) water.layer = waterLayer;

        BoxCollider waterCol = water.GetComponent<BoxCollider>();
        if (waterCol != null) waterCol.isTrigger = true;
        WaterVolume volume = water.AddComponent<WaterVolume>();
        volume.surfaceOffsetY = 0f;

        // Bờ đá trên mặt đất quanh hồ (chừa khe cầu tại x = 6.0)
        CreateCube("Bank_East", parent, new Vector3(19.75f, 0.12f, 0f), new Vector3(0.5f, 0.3f, 16f), matStone);
        CreateCube("Bank_West", parent, new Vector3(-0.75f, 0.12f, 0f), new Vector3(0.5f, 0.3f, 16f), matStone);
        CreateCube("Bank_North_L", parent, new Vector3(1.7f, 0.12f, 7.75f), new Vector3(5.4f, 0.3f, 0.5f), matStone);
        CreateCube("Bank_North_R", parent, new Vector3(13.8f, 0.12f, 7.75f), new Vector3(12.4f, 0.3f, 0.5f), matStone);
        CreateCube("Bank_South_L", parent, new Vector3(1.7f, 0.12f, -7.75f), new Vector3(5.4f, 0.3f, 0.5f), matStone);
        CreateCube("Bank_South_R", parent, new Vector3(13.8f, 0.12f, -7.75f), new Vector3(12.4f, 0.3f, 0.5f), matStone);

        // Cây cầu gỗ bắc qua mặt nước hướng Bắc -> Nam (tại x = 6.0)
        GameObject bridge = new GameObject("WoodenBridge");
        bridge.transform.SetParent(parent, false);
        bridge.transform.position = new Vector3(6.0f, 0f, 0f);

        CreateCube("Bridge_Deck", bridge.transform, new Vector3(0f, 0.42f, 0f), new Vector3(3.0f, 0.18f, 15.6f), matWood, true);

        GameObject rampN = CreateCube("Bridge_Ramp_North", bridge.transform, new Vector3(0f, 0.22f, 8.6f), new Vector3(3.0f, 0.16f, 2.0f), matWood, true);
        rampN.transform.localRotation = Quaternion.Euler(12f, 0f, 0f);
        GameObject rampS = CreateCube("Bridge_Ramp_South", bridge.transform, new Vector3(0f, 0.22f, -8.6f), new Vector3(3.0f, 0.16f, 2.0f), matWood, true);
        rampS.transform.localRotation = Quaternion.Euler(-12f, 0f, 0f);

        CreateCube("Bridge_Rail_Left", bridge.transform, new Vector3(-1.38f, 0.88f, 0f), new Vector3(0.14f, 0.14f, 15.8f), matWood, true);
        CreateCube("Bridge_Rail_Right", bridge.transform, new Vector3(1.38f, 0.88f, 0f), new Vector3(0.14f, 0.14f, 15.8f), matWood, true);
        float[] postZs = { -7.0f, -2.5f, 2.5f, 7.0f };
        foreach (float pz in postZs)
        {
            CreateCube($"Bridge_Post_L_{pz:0.0}", bridge.transform, new Vector3(-1.38f, 0.52f, pz), new Vector3(0.22f, 0.9f, 0.22f), matWood, true);
            CreateCube($"Bridge_Post_R_{pz:0.0}", bridge.transform, new Vector3(1.38f, 0.52f, pz), new Vector3(0.22f, 0.9f, 0.22f), matWood, true);
        }

        CreateCube("Path_FarmToBridge_N", parent, new Vector3(-4.0f, 0.005f, 11.4f), new Vector3(13.0f, 0.02f, 2.8f), matPath);
        CreateCube("Path_FarmToBridge_Entry", parent, new Vector3(6.0f, 0.005f, 10.9f), new Vector3(3.0f, 0.02f, 3.8f), matPath);
        CreateCube("Path_BridgeToMarket_S", parent, new Vector3(6.0f, 0.005f, -12.8f), new Vector3(3.2f, 0.02f, 6.8f), matPath);
        CreateCube("Path_BridgeToMarket_Turn", parent, new Vector3(3.0f, 0.005f, -15.2f), new Vector3(9.2f, 0.02f, 3.2f), matPath);

        CreateWorldSign(parent, "Sign_WaterZone", new Vector3(12.0f, 2.5f, 8.2f), "NGUỒN NƯỚC (15x20m)", new Color(0.45f, 0.88f, 1f), 4f, 14f);
    }

    private static void BuildMarketZone(
        Transform parent,
        Material matStone,
        Material matWood,
        Material matGreen,
        Material matOrange,
        Material matBlue,
        Material matNpc)
    {
        GameObject plaza = CreateCube(
            "MarketPlaza_30x20",
            parent,
            new Vector3(0f, -0.49f, -30f),
            new Vector3(30f, 1f, 20f),
            matStone
        );
        plaza.layer = 0;

        GameObject gate = new GameObject("Market Gate");
        gate.transform.SetParent(parent, false);
        gate.transform.position = new Vector3(0f, 0f, -20f);
        CreateCube("Gate_Pillar_Left", gate.transform, new Vector3(-2.6f, 2.0f, 0f), new Vector3(0.55f, 4.0f, 0.55f), matWood, true);
        CreateCube("Gate_Pillar_Right", gate.transform, new Vector3(2.6f, 2.0f, 0f), new Vector3(0.55f, 4.0f, 0.55f), matWood, true);
        CreateCube("Gate_TopBeam", gate.transform, new Vector3(0f, 3.85f, 0f), new Vector3(6.4f, 0.45f, 0.7f), matWood, true);
        CreateCube("Gate_SignBoard", gate.transform, new Vector3(0f, 3.35f, 0.1f), new Vector3(3.4f, 0.6f, 0.2f), matStone, true);
        CreateWorldSign(gate.transform, "Gate_Title", new Vector3(0f, 4.8f, 0f), "KHU CHỢ (MARKET)", new Color(1f, 0.88f, 0.35f), 4.5f, 15f);

        BuildMarketStall(parent, "Stall_Seeds", new Vector3(-9f, 0f, -33.5f), matWood, matGreen, "HẠT GIỐNG");
        BuildMarketStall(parent, "Stall_SellProduce", new Vector3(0f, 0f, -33.5f), matWood, matOrange, "THU MUA NÔNG SẢN");
        BuildMarketStall(parent, "Stall_Tools", new Vector3(9f, 0f, -33.5f), matWood, matBlue, "CÔNG CỤ");

        ShopNPC seedShop = CreateNpcPlaceholder(parent, "NPC_SeedVendor", new Vector3(-9f, 0.85f, -30.8f), matNpc, "Seed Vendor");
        ConfigureShopNpc(seedShop, "Sạp Hạt Giống", ShopMode.BuyOnly, new[]
        {
            "Assets/Items/Item_CarrotSeeed.asset",
            "Assets/Items/Item_TomatoSeed.asset",
            "Assets/Items/Item_CrystalMelonSeed.asset",
            "Assets/Items/Item_RiceSeed.asset",
            "Assets/Items/Item_MutationTestSeed.asset",
            "Assets/Items/Item_AppleSapling.asset",
            "Assets/Items/Item_GoldenPeachSapling.asset",
            "Assets/Items/Item_StarBerrySapling.asset",
            "Assets/Items/Item_FertSpeed.asset",
            "Assets/Items/Item_FertWater.asset",
            "Assets/Items/Item_FertInstantTest.asset"
        });

        ShopNPC merchantShop = CreateNpcPlaceholder(parent, "NPC_Merchant", new Vector3(0f, 0.85f, -30.8f), matNpc, "Merchant");
        ConfigureShopNpc(merchantShop, "Thu Mua Nông Sản", ShopMode.SellOnly, null);

        ShopNPC blacksmithShop = CreateNpcPlaceholder(parent, "NPC_Blacksmith", new Vector3(9f, 0.85f, -30.8f), matNpc, "Blacksmith");
        ConfigureShopNpc(blacksmithShop, "Tiệm Công Cụ", ShopMode.Both, new[]
        {
            "Assets/Items/Items_Hoe.asset",
            "Assets/Items/Item_WateringCan.asset",
            "Assets/Items/Item_Axe.asset",
            "Assets/Items/Item_Scythe.asset",
            "Assets/Items/Item_Shovel.asset",
            "Assets/Items/Item_WoodenSword.asset",
            "Assets/Items/Item_WoodenPickaxe.asset"
        });

        if (Object.FindAnyObjectByType<EconomyManager>() == null)
        {
            GameObject ecoObj = new GameObject("EconomyManager");
            ecoObj.AddComponent<EconomyManager>();
        }
    }

    private static void BuildMarketStall(
        Transform parent,
        string stallName,
        Vector3 pos,
        Material matWood,
        Material matRoof,
        string signText)
    {
        GameObject stall = new GameObject(stallName);
        stall.transform.SetParent(parent, false);
        stall.transform.position = pos;

        CreateCube("Counter", stall.transform, new Vector3(0f, 0.55f, 1.0f), new Vector3(4.2f, 1.1f, 1.0f), matWood, true);
        CreateCube("Pillar_FL", stall.transform, new Vector3(-2.0f, 1.6f, 1.4f), new Vector3(0.24f, 3.2f, 0.24f), matWood, true);
        CreateCube("Pillar_FR", stall.transform, new Vector3(2.0f, 1.6f, 1.4f), new Vector3(0.24f, 3.2f, 0.24f), matWood, true);
        CreateCube("Pillar_BL", stall.transform, new Vector3(-2.0f, 1.4f, -1.4f), new Vector3(0.24f, 2.8f, 0.24f), matWood, true);
        CreateCube("Pillar_BR", stall.transform, new Vector3(2.0f, 1.4f, -1.4f), new Vector3(0.24f, 2.8f, 0.24f), matWood, true);

        GameObject roof = CreateCube("Roof_Sloped", stall.transform, new Vector3(0f, 3.15f, 0f), new Vector3(4.8f, 0.18f, 3.6f), matRoof, true);
        roof.transform.localRotation = Quaternion.Euler(-12f, 0f, 0f);

        CreateWorldSign(stall.transform, "Stall_Sign", new Vector3(0f, 3.9f, 1.4f), signText, Color.white, 3.2f, 11f);
    }

    private static ShopNPC CreateNpcPlaceholder(Transform parent, string name, Vector3 pos, Material matNpc, string label)
    {
        GameObject npc = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        npc.name = name;
        npc.transform.SetParent(parent, false);
        npc.transform.position = pos;
        npc.transform.localScale = new Vector3(0.75f, 0.85f, 0.75f);
        npc.GetComponent<Renderer>().sharedMaterial = matNpc;

        CreateWorldSign(npc.transform, "NPC_Label", new Vector3(0f, 1.45f, 0f), label, new Color(1f, 0.95f, 0.65f), 2.5f, 7.5f);
        return npc.AddComponent<ShopNPC>();
    }

    private static void ConfigureShopNpc(ShopNPC shop, string title, ShopMode mode, string[] itemAssetPaths)
    {
        if (shop == null) return;
        shop.shopTitle = title;
        shop.shopMode = mode;
        shop.interactRadius = 3f;
        shop.interactKey = KeyCode.F;
        shop.EnsurePromptUI();
        if (shop.interactPromptUI != null)
            shop.interactPromptUI.SetActive(false);
        shop.itemsForSale = new List<ItemData>();

        if (itemAssetPaths != null)
        {
            for (int i = 0; i < itemAssetPaths.Length; i++)
            {
                ItemData item = AssetDatabase.LoadAssetAtPath<ItemData>(itemAssetPaths[i]);
                if (item != null)
                    shop.itemsForSale.Add(item);
            }
        }
        EditorUtility.SetDirty(shop);
    }

    private static void BuildProps(Transform parent, Material matWood, Material matStone, Material matLeaf)
    {
        GameObject signPost = new GameObject("Signpost_Crossroads");
        signPost.transform.SetParent(parent, false);
        signPost.transform.position = new Vector3(-9.5f, 0f, -13.0f);
        CreateCube("Post", signPost.transform, new Vector3(0f, 0.9f, 0f), new Vector3(0.22f, 1.8f, 0.22f), matWood, true);
        CreateCube("Board", signPost.transform, new Vector3(0f, 1.55f, 0f), new Vector3(1.5f, 0.45f, 0.15f), matWood, true);

        Vector3[] cratePositions =
        {
            new Vector3(-14.2f, 0.45f, 21.0f),
            new Vector3(-13.1f, 0.45f, 21.3f),
            new Vector3(-12.5f, 0.45f, -23.5f),
            new Vector3(12.5f, 0.45f, -23.5f)
        };
        for (int i = 0; i < cratePositions.Length; i++)
            CreateCube($"Prop_Crate_{i + 1}", parent, cratePositions[i], Vector3.one * 0.9f, matWood);

        // Dùng Prefab TreeV2(Clone) thay thế các cây khối hộp
        GameObject treeV2Prefab = AssetDatabase.LoadAssetAtPath<GameObject>(TreeV2PrefabPath);
        Vector3[] treePositions =
        {
            new Vector3(-40f, 0f, 40f),
            new Vector3(-34f, 0f, 30f),
            new Vector3(-42f, 0f, 14f),
            new Vector3(-40f, 0f, -12f),
            new Vector3(-36f, 0f, -34f),
            new Vector3(-24f, 0f, -42f),
            new Vector3(26f, 0f, -40f),
            new Vector3(38f, 0f, -26f),
            new Vector3(40f, 0f, -4f),
            new Vector3(36f, 0f, 20f),
            new Vector3(32f, 0f, 36f),
            new Vector3(10f, 0f, 38f)
        };

        GameObject woodLogPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/WoodLog.prefab");
        ItemData woodItem = AssetDatabase.LoadAssetAtPath<ItemData>("Assets/Items/Item_Wood.asset");
        GameObject chipVfx = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/WoodChipVFX.prefab");
        GameObject leafVfx = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/LeafFallVFX.prefab");

        System.Random rng = new System.Random(12345);
        for (int i = 0; i < treePositions.Length; i++)
        {
            GameObject tree;
            if (treeV2Prefab != null)
            {
                tree = (GameObject)PrefabUtility.InstantiatePrefab(treeV2Prefab, parent);
                tree.name = $"Prop_TreeV2_{i + 1:00}";
                tree.transform.position = treePositions[i];
                tree.transform.rotation = Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f);
                float s = 0.9f + (float)rng.NextDouble() * 0.35f;
                tree.transform.localScale = Vector3.one * s;
            }
            else
            {
                tree = new GameObject($"Prop_Tree_{i + 1:00}");
                tree.transform.SetParent(parent, false);
                tree.transform.position = treePositions[i];
                CreateCube("Trunk", tree.transform, new Vector3(0f, 1.4f, 0f), new Vector3(0.65f, 2.8f, 0.65f), matWood, true);
                CreateCube("Canopy", tree.transform, new Vector3(0f, 3.6f, 0f), new Vector3(3.0f, 2.8f, 3.0f), matLeaf, true);
            }

            if (tree.GetComponentInChildren<Collider>() == null)
            {
                CapsuleCollider col = tree.AddComponent<CapsuleCollider>();
                col.center = new Vector3(0f, 3f, 0f);
                col.radius = 0.35f;
                col.height = 6f;
            }

            FallingTree ft = tree.GetComponent<FallingTree>();
            if (ft == null) ft = tree.AddComponent<FallingTree>();
            ft.maxHealth = 3;
            ft.minWoodDrop = 2;
            ft.maxWoodDrop = 3;
            ft.woodLogPrefab = woodLogPrefab;
            ft.woodItemData = woodItem;
            ft.woodChipVFX = chipVfx;
            ft.leafFallVFX = leafVfx;
            EditorUtility.SetDirty(ft);
        }

        Vector3[] rockPositions =
        {
            new Vector3(25f, 0.6f, 14f),
            new Vector3(26f, 0.4f, -14f),
            new Vector3(-32f, 0.6f, -6f)
        };
        for (int i = 0; i < rockPositions.Length; i++)
            CreateCube($"Prop_Rock_{i + 1}", parent, rockPositions[i], new Vector3(1.8f, 1.2f, 1.5f), matStone);
    }

    private static GameObject CreateCube(
        string name,
        Transform parent,
        Vector3 position,
        Vector3 scale,
        Material mat,
        bool localPos = false)
    {
        GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
        cube.name = name;
        cube.transform.SetParent(parent, false);
        if (localPos)
            cube.transform.localPosition = position;
        else
            cube.transform.position = position;
        cube.transform.localScale = scale;
        if (mat != null)
            cube.GetComponent<Renderer>().sharedMaterial = mat;
        return cube;
    }

    private static void CreatePartWithoutCollider(
        PrimitiveType type,
        string name,
        Transform parent,
        Vector3 localPos,
        Vector3 localScale,
        Material mat,
        Vector3 localEuler = default)
    {
        GameObject part = GameObject.CreatePrimitive(type);
        part.name = name;
        Object.DestroyImmediate(part.GetComponent<Collider>());
        part.transform.SetParent(parent, false);
        part.transform.localPosition = localPos;
        part.transform.localScale = localScale;
        part.transform.localEulerAngles = localEuler;
        if (mat != null)
            part.GetComponent<Renderer>().sharedMaterial = mat;
    }

    private static void CreateWorldSign(
        Transform parent,
        string name,
        Vector3 localPos,
        string text,
        Color color,
        float fontSize,
        float showDistance = 12f)
    {
        GameObject signObj = new GameObject(name);
        signObj.transform.SetParent(parent, false);
        signObj.transform.localPosition = localPos;
        // Hướng mặc định quay về Bắc (+Z) để nhìn từ phía Bắc vào không bị ngược chữ trong Edit Mode
        signObj.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);

        TextMeshPro tmp = signObj.AddComponent<TextMeshPro>();
        tmp.text = text;
        tmp.fontSize = fontSize;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = color;
        tmp.rectTransform.sizeDelta = new Vector2(6.5f, 1.5f);

        AttachProximityLabel(signObj, showDistance);
    }

    private static void AttachProximityLabel(GameObject signObj, float showDistance)
    {
        ProximityBillboardLabel label = signObj.GetComponent<ProximityBillboardLabel>();
        if (label == null)
            label = signObj.AddComponent<ProximityBillboardLabel>();
        label.showDistance = showDistance;
        label.onlyShowWhenNear = true;
        label.keepUpright = true;
    }

    private static void EnsureFolder(string parent, string folderName)
    {
        string fullPath = $"{parent}/{folderName}";
        if (!AssetDatabase.IsValidFolder(fullPath))
            AssetDatabase.CreateFolder(parent, folderName);
    }

    private static Material CreateOrUpdateLitMat(string path, Color color, float smoothness)
    {
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, path);
        }

        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static Material CreateOrUpdateWaterMat(string path, Color color)
    {
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, path);
        }

        if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
        if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", 0f);
        if (mat.HasProperty("_SrcBlend")) mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        if (mat.HasProperty("_DstBlend")) mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 0f);
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.85f);
        mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        mat.renderQueue = (int)RenderQueue.Transparent;
        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static void BuildTwoColumnInventoryUIInternal()
    {
        Canvas canvas = null;
        HotbarManager hotbar = Object.FindAnyObjectByType<HotbarManager>();
        if (hotbar != null)
            canvas = hotbar.GetComponentInParent<Canvas>();
        if (canvas == null)
        {
            GameObject canvasObj = GameObject.Find("Canvas");
            if (canvasObj != null)
                canvas = canvasObj.GetComponent<Canvas>();
        }
        if (canvas == null)
        {
            Debug.LogError("Không tìm thấy Canvas chính trong Scene để tạo Inventory UI.");
            return;
        }

        // Xóa TẤT CẢ InventoryPanel & InventoryUIController cũ trên mọi Canvas (kể cả BedPromptCanvas nếu có)
        Canvas[] allCanvases = Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (Canvas c in allCanvases)
        {
            for (int i = c.transform.childCount - 1; i >= 0; i--)
            {
                Transform child = c.transform.GetChild(i);
                if (child.name == "InventoryPanel")
                    Object.DestroyImmediate(child.gameObject);
            }
        }

        InventoryUIController[] existingControllers = Object.FindObjectsByType<InventoryUIController>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (InventoryUIController oldCtrl in existingControllers)
            Object.DestroyImmediate(oldCtrl);

        // 1. Tạo RenderTexture & Camera xem trước nhân vật 3D
        EnsureFolder("Assets", "Materials");
        EnsureFolder("Assets/Materials", "Blockout");
        string rtPath = $"{MatFolder}/RT_CharacterPreview.renderTexture";
        RenderTexture previewRT = AssetDatabase.LoadAssetAtPath<RenderTexture>(rtPath);
        if (previewRT == null)
        {
            previewRT = new RenderTexture(512, 640, 16, RenderTextureFormat.ARGB32);
            previewRT.name = "RT_CharacterPreview";
            AssetDatabase.CreateAsset(previewRT, rtPath);
        }
        if (!previewRT.IsCreated())
            previewRT.Create();

        Camera previewCamera = null;
        GameObject player = GameObject.Find("Player");
        if (player != null)
        {
            for (int i = player.transform.childCount - 1; i >= 0; i--)
            {
                Transform child = player.transform.GetChild(i);
                if (child.name == "InventoryPreviewCamera")
                    Object.DestroyImmediate(child.gameObject);
            }

            GameObject camObj = new GameObject("InventoryPreviewCamera");
            camObj.transform.SetParent(player.transform, false);
            camObj.transform.localPosition = new Vector3(0f, 0.25f, 3.2f);
            camObj.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);

            previewCamera = camObj.AddComponent<Camera>();
            previewCamera.clearFlags = CameraClearFlags.SolidColor;
            previewCamera.backgroundColor = new Color(0.11f, 0.13f, 0.17f, 1f);
            previewCamera.cullingMask = 1 << player.layer;
            previewCamera.depth = -10f;
            previewCamera.allowHDR = false;
            previewCamera.allowMSAA = false;
            previewCamera.fieldOfView = 38f;
            previewCamera.nearClipPlane = 0.1f;
            previewCamera.farClipPlane = 15f;
            previewCamera.targetTexture = previewRT;
            previewCamera.enabled = false;
        }

        // 2. Tạo InventoryPanel (ẩn mặc định khi vào game) + Dim Background
        GameObject inventoryPanel = CreateUIRect("InventoryPanel", canvas.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        Image dimBg = inventoryPanel.AddComponent<Image>();
        dimBg.color = new Color(0f, 0f, 0f, 0.65f);
        dimBg.raycastTarget = true;

        // Khung chính ở giữa (1180 x 680)
        GameObject mainWindow = CreateUIRect("MainWindow", inventoryPanel.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1180f, 680f));
        Image windowBg = mainWindow.AddComponent<Image>();
        windowBg.color = new Color(0.12f, 0.14f, 0.18f, 0.96f);

        // ================= LEFT PANEL (40% chiều rộng) =================
        GameObject leftPanel = CreateUIRect("LeftPanel", mainWindow.transform, new Vector2(0f, 0f), new Vector2(0.4f, 1f), Vector2.zero, Vector2.zero);
        RectTransform leftRect = leftPanel.GetComponent<RectTransform>();
        leftRect.offsetMin = new Vector2(16f, 16f);
        leftRect.offsetMax = new Vector2(-8f, -16f);
        Image leftBg = leftPanel.AddComponent<Image>();
        leftBg.color = new Color(0.16f, 0.19f, 0.24f, 0.95f);

        TMP_Text leftTitle = CreateUIText("LeftTitle", leftPanel.transform, "NHÂN VẬT & TRANG BỊ", 22, TextAlignmentOptions.Center, new Color(1f, 0.9f, 0.55f));
        RectTransform leftTitleRect = leftTitle.rectTransform;
        leftTitleRect.anchorMin = new Vector2(0f, 1f);
        leftTitleRect.anchorMax = new Vector2(1f, 1f);
        leftTitleRect.pivot = new Vector2(0.5f, 1f);
        leftTitleRect.anchoredPosition = new Vector2(0f, -14f);
        leftTitleRect.sizeDelta = new Vector2(0f, 36f);

        // Vùng nhân vật 3D + 4 ô trang bị 2 bên
        GameObject charArea = CreateUIRect("CharacterArea", leftPanel.transform, new Vector2(0f, 0f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero);
        RectTransform charAreaRect = charArea.GetComponent<RectTransform>();
        charAreaRect.offsetMin = new Vector2(12f, 84f);
        charAreaRect.offsetMax = new Vector2(-12f, -56f);

        GameObject previewFrame = CreateUIRect("CharacterPreviewFrame", charArea.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(214f, 414f));
        Image previewFrameBg = previewFrame.AddComponent<Image>();
        previewFrameBg.color = new Color(0.10f, 0.12f, 0.16f, 1f);
        previewFrameBg.raycastTarget = false;

        GameObject previewObj = CreateUIRect("CharacterPreviewRawImage", previewFrame.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        previewObj.GetComponent<RectTransform>().offsetMin = new Vector2(2f, 2f);
        previewObj.GetComponent<RectTransform>().offsetMax = new Vector2(-2f, -2f);
        RawImage previewRaw = previewObj.AddComponent<RawImage>();
        previewRaw.texture = previewRT;
        previewRaw.color = Color.white;
        previewRaw.raycastTarget = false;

        EquipmentSlotUI slotHat = CreateEquipmentSlot("Slot_Hat", charArea.transform, new Vector2(0f, 0.5f), new Vector2(56f, 95f), EquipmentSlotType.Hat, "Mũ");
        EquipmentSlotUI slotShirt = CreateEquipmentSlot("Slot_Shirt", charArea.transform, new Vector2(0f, 0.5f), new Vector2(56f, -95f), EquipmentSlotType.Shirt, "Áo");
        EquipmentSlotUI slotPants = CreateEquipmentSlot("Slot_Pants", charArea.transform, new Vector2(1f, 0.5f), new Vector2(-56f, 95f), EquipmentSlotType.Pants, "Quần");
        EquipmentSlotUI slotAccessory = CreateEquipmentSlot("Slot_Accessory", charArea.transform, new Vector2(1f, 0.5f), new Vector2(-56f, -95f), EquipmentSlotType.Accessory, "Phụ kiện");

        // Thanh chỉ số HP, Stamina, Gold phía dưới LeftPanel
        GameObject statsBar = CreateUIRect("StatsBar", leftPanel.transform, new Vector2(0f, 0f), new Vector2(1f, 0f), Vector2.zero, Vector2.zero);
        RectTransform statsRect = statsBar.GetComponent<RectTransform>();
        statsRect.pivot = new Vector2(0.5f, 0f);
        statsRect.anchoredPosition = new Vector2(0f, 12f);
        statsRect.sizeDelta = new Vector2(-24f, 60f);
        Image statsBg = statsBar.AddComponent<Image>();
        statsBg.color = new Color(0.10f, 0.12f, 0.15f, 0.95f);

        HorizontalLayoutGroup statsLayout = statsBar.AddComponent<HorizontalLayoutGroup>();
        statsLayout.padding = new RectOffset(10, 10, 6, 6);
        statsLayout.spacing = 8f;
        statsLayout.childControlWidth = true;
        statsLayout.childControlHeight = true;
        statsLayout.childForceExpandWidth = true;
        statsLayout.childForceExpandHeight = true;

        TMP_Text hpText = CreateUIText("HPText", statsBar.transform, "HP: 100/100", 16, TextAlignmentOptions.Center, new Color(1f, 0.45f, 0.45f));
        TMP_Text staminaText = CreateUIText("StaminaText", statsBar.transform, "Stamina: 100/100", 16, TextAlignmentOptions.Center, new Color(0.45f, 0.95f, 0.55f));
        TMP_Text goldText = CreateUIText("GoldText", statsBar.transform, "Gold: 500 G", 16, TextAlignmentOptions.Center, new Color(1f, 0.85f, 0.3f));

        // ================= RIGHT PANEL (60% chiều rộng) =================
        GameObject rightPanel = CreateUIRect("RightPanel", mainWindow.transform, new Vector2(0.4f, 0f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero);
        RectTransform rightRect = rightPanel.GetComponent<RectTransform>();
        rightRect.offsetMin = new Vector2(8f, 16f);
        rightRect.offsetMax = new Vector2(-16f, -16f);
        Image rightBg = rightPanel.AddComponent<Image>();
        rightBg.color = new Color(0.16f, 0.19f, 0.24f, 0.95f);

        TMP_Text rightTitle = CreateUIText("RightTitle", rightPanel.transform, "BALO VẬT PHẨM (20 Ô)", 22, TextAlignmentOptions.Left, new Color(1f, 0.9f, 0.55f));
        RectTransform rightTitleRect = rightTitle.rectTransform;
        rightTitleRect.anchorMin = new Vector2(0f, 1f);
        rightTitleRect.anchorMax = new Vector2(1f, 1f);
        rightTitleRect.pivot = new Vector2(0.5f, 1f);
        rightTitleRect.anchoredPosition = new Vector2(-20f, -14f);
        rightTitleRect.sizeDelta = new Vector2(-80f, 36f);

        // Nút đóng Balo
        Button closeBtn = CreateUIButton("CloseButton", rightPanel.transform, "X", new Color(0.75f, 0.22f, 0.22f, 1f), Color.white, 18);
        RectTransform closeRect = closeBtn.GetComponent<RectTransform>();
        closeRect.anchorMin = new Vector2(1f, 1f);
        closeRect.anchorMax = new Vector2(1f, 1f);
        closeRect.pivot = new Vector2(1f, 1f);
        closeRect.anchoredPosition = new Vector2(-14f, -12f);
        closeRect.sizeDelta = new Vector2(36f, 36f);

        // GridLayoutGroup 5 cột x 4 hàng = 20 ô balo
        GameObject gridObj = CreateUIRect("BackpackGrid", rightPanel.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -60f), new Vector2(620f, 415f));
        gridObj.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 1f);
        GridLayoutGroup grid = gridObj.AddComponent<GridLayoutGroup>();
        grid.cellSize = new Vector2(96f, 92f);
        grid.spacing = new Vector2(12f, 12f);
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = 5;
        grid.childAlignment = TextAnchor.UpperCenter;

        GameObject slotPrefabObj = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/HotbarSlot.prefab");
        List<HotbarSlotUI> backpackSlots = new List<HotbarSlotUI>();
        for (int i = 0; i < 20; i++)
        {
            HotbarSlotUI slotUI = CreateBackpackSlot(slotPrefabObj, gridObj.transform, i);
            backpackSlots.Add(slotUI);
        }

        // Khung ItemDetailPanel ở phía dưới RightPanel
        GameObject detailPanel = CreateUIRect("ItemDetailPanel", rightPanel.transform, new Vector2(0f, 0f), new Vector2(1f, 0f), Vector2.zero, Vector2.zero);
        RectTransform detailRect = detailPanel.GetComponent<RectTransform>();
        detailRect.pivot = new Vector2(0.5f, 0f);
        detailRect.anchoredPosition = new Vector2(0f, 12f);
        detailRect.sizeDelta = new Vector2(-24f, 148f);
        Image detailBg = detailPanel.AddComponent<Image>();
        detailBg.color = new Color(0.10f, 0.12f, 0.15f, 0.95f);

        GameObject detailIconBox = CreateUIRect("DetailIconBg", detailPanel.transform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(64f, 0f), new Vector2(96f, 96f));
        detailIconBox.AddComponent<Image>().color = new Color(0.20f, 0.23f, 0.28f, 1f);
        GameObject detailIconObj = CreateUIRect("DetailIcon", detailIconBox.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        detailIconObj.GetComponent<RectTransform>().offsetMin = new Vector2(8f, 8f);
        detailIconObj.GetComponent<RectTransform>().offsetMax = new Vector2(-8f, -8f);
        Image detailIcon = detailIconObj.AddComponent<Image>();
        detailIcon.preserveAspect = true;
        detailIcon.enabled = false;

        TMP_Text detailName = CreateUIText("DetailNameText", detailPanel.transform, "Chưa chọn vật phẩm", 20, TextAlignmentOptions.TopLeft, new Color(1f, 0.92f, 0.55f));
        RectTransform dnRect = detailName.rectTransform;
        dnRect.anchorMin = new Vector2(0f, 0f);
        dnRect.anchorMax = new Vector2(1f, 1f);
        dnRect.offsetMin = new Vector2(126f, 92f);
        dnRect.offsetMax = new Vector2(-180f, -14f);

        TMP_Text detailDesc = CreateUIText("DetailDescriptionText", detailPanel.transform, "Nhấp vào một ô trong Balo để xem chi tiết, sử dụng hoặc trang bị.", 15, TextAlignmentOptions.TopLeft, new Color(0.86f, 0.90f, 0.95f));
        detailDesc.enableAutoSizing = true;
        detailDesc.fontSizeMin = 11f;
        detailDesc.fontSizeMax = 15f;
        RectTransform ddRect = detailDesc.rectTransform;
        ddRect.anchorMin = new Vector2(0f, 0f);
        ddRect.anchorMax = new Vector2(1f, 1f);
        ddRect.offsetMin = new Vector2(126f, 12f);
        ddRect.offsetMax = new Vector2(-180f, -46f);

        Button useEquipBtn = CreateUIButton("UseEquipButton", detailPanel.transform, "Use / Equip", new Color(0.20f, 0.58f, 0.34f, 1f), Color.white, 17);
        RectTransform btnRect = useEquipBtn.GetComponent<RectTransform>();
        btnRect.anchorMin = new Vector2(1f, 0.5f);
        btnRect.anchorMax = new Vector2(1f, 0.5f);
        btnRect.pivot = new Vector2(1f, 0.5f);
        btnRect.anchoredPosition = new Vector2(-18f, 24f);
        btnRect.sizeDelta = new Vector2(148f, 42f);
        TMP_Text useEquipBtnText = useEquipBtn.GetComponentInChildren<TMP_Text>();

        Button dropBtn = CreateUIButton("DropButton", detailPanel.transform, "Drop", new Color(0.75f, 0.28f, 0.22f, 1f), Color.white, 17);
        RectTransform dropBtnRect = dropBtn.GetComponent<RectTransform>();
        dropBtnRect.anchorMin = new Vector2(1f, 0.5f);
        dropBtnRect.anchorMax = new Vector2(1f, 0.5f);
        dropBtnRect.pivot = new Vector2(1f, 0.5f);
        dropBtnRect.anchoredPosition = new Vector2(-18f, -26f);
        dropBtnRect.sizeDelta = new Vector2(148f, 42f);
        TMP_Text dropBtnText = dropBtn.GetComponentInChildren<TMP_Text>();

        // 3. Gắn InventoryUIController lên Canvas (luôn bật để nhận B / Tab) & liên kết HotbarManager
        InventoryUIController controller = canvas.GetComponent<InventoryUIController>();
        if (controller == null)
            controller = canvas.gameObject.AddComponent<InventoryUIController>();

        CameraFollow camFollow = Object.FindAnyObjectByType<CameraFollow>();

        controller.inventoryPanel = inventoryPanel;
        controller.primaryToggleKey = KeyCode.B;
        controller.secondaryToggleKey = KeyCode.Tab;
        controller.closeButton = closeBtn;
        controller.hotbarManager = hotbar;
        controller.cameraFollow = camFollow;
        controller.characterPreviewImage = previewRaw;
        controller.characterPreviewCamera = previewCamera;
        controller.characterPreviewRT = previewRT;
        controller.slotHat = slotHat;
        controller.slotShirt = slotShirt;
        controller.slotPants = slotPants;
        controller.slotAccessory = slotAccessory;
        controller.hpText = hpText;
        controller.staminaText = staminaText;
        controller.goldText = goldText;
        controller.itemDetailPanel = detailPanel;
        controller.detailIcon = detailIcon;
        controller.detailNameText = detailName;
        controller.detailDescriptionText = detailDesc;
        controller.useEquipButton = useEquipBtn;
        controller.useEquipButtonText = useEquipBtnText;
        controller.dropButton = dropBtn;
        controller.dropButtonText = dropBtnText;
        EditorUtility.SetDirty(controller);

        if (hotbar != null)
        {
            hotbar.inventoryPanel = inventoryPanel;
            hotbar.backpackContainer = gridObj.transform;
            hotbar.initialBackpackSlots = 20;
            hotbar.backpackSlotUIs = backpackSlots;
            hotbar.inventoryController = controller;

            int requiredSlots = hotbar.hotbarSize + 20;
            while (hotbar.slots.Count < requiredSlots)
                hotbar.slots.Add(new InventorySlot());

            for (int i = 0; i < backpackSlots.Count; i++)
            {
                if (backpackSlots[i] != null)
                {
                    backpackSlots[i].slotIndex = hotbar.hotbarSize + i;
                    backpackSlots[i].manager = hotbar;
                    EditorUtility.SetDirty(backpackSlots[i]);
                }
            }
            EditorUtility.SetDirty(hotbar);
            // Giữ HotbarPanel nằm trên InventoryPanel (DimBackground) để luôn kéo thả qua lại được
            if (hotbar.transform.parent == canvas.transform)
                hotbar.transform.SetAsLastSibling();
        }

        // Ẩn InventoryPanel mặc định khi vào game
        inventoryPanel.SetActive(false);
        EditorUtility.SetDirty(canvas.gameObject);
    }

    private static HotbarSlotUI CreateBackpackSlot(GameObject slotPrefab, Transform parent, int index)
    {
        GameObject slotObj;
        HotbarSlotUI slotUI;

        if (slotPrefab != null)
        {
            slotObj = (GameObject)PrefabUtility.InstantiatePrefab(slotPrefab, parent);
            slotObj.name = $"BackpackSlot_{index + 1:00}";
            slotUI = slotObj.GetComponent<HotbarSlotUI>();
        }
        else
        {
            slotObj = CreateUIRect($"BackpackSlot_{index + 1:00}", parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(96f, 92f));
            Image bg = slotObj.AddComponent<Image>();
            bg.color = new Color(1f, 1f, 1f, 0.35f);
            slotUI = slotObj.AddComponent<HotbarSlotUI>();
            slotUI.backgroundImage = bg;
        }

        if (slotUI != null && slotUI.backgroundImage != null && slotUI.borderOutline == null)
        {
            Outline outline = slotUI.backgroundImage.GetComponent<Outline>();
            if (outline == null)
                outline = slotUI.backgroundImage.gameObject.AddComponent<Outline>();
            outline.effectDistance = new Vector2(3f, -3f);
            outline.useGraphicAlpha = false;
            outline.effectColor = slotUI.defaultBorderColor;
            slotUI.borderOutline = outline;
        }

        if (slotUI.iconImage == null)
        {
            GameObject iconObj = CreateUIRect("Icon", slotObj.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            iconObj.GetComponent<RectTransform>().offsetMin = new Vector2(10f, 10f);
            iconObj.GetComponent<RectTransform>().offsetMax = new Vector2(-10f, -10f);
            Image iconImg = iconObj.AddComponent<Image>();
            iconImg.preserveAspect = true;
            iconImg.raycastTarget = false;
            iconImg.enabled = false;
            slotUI.iconImage = iconImg;
        }

        if (slotUI.labelText == null)
        {
            slotUI.labelText = CreateUIText("Label", slotObj.transform, string.Empty, 14, TextAlignmentOptions.Center, Color.white);
            RectTransform lblRect = slotUI.labelText.rectTransform;
            lblRect.anchorMin = Vector2.zero;
            lblRect.anchorMax = Vector2.one;
            lblRect.offsetMin = new Vector2(4f, 4f);
            lblRect.offsetMax = new Vector2(-4f, -4f);
        }
        else
        {
            slotUI.labelText.fontSize = 13f;
            slotUI.labelText.color = Color.white;
            slotUI.labelText.text = string.Empty;
            slotUI.labelText.raycastTarget = false;
            RectTransform lblRect = slotUI.labelText.rectTransform;
            lblRect.anchorMin = Vector2.zero;
            lblRect.anchorMax = Vector2.one;
            lblRect.offsetMin = new Vector2(4f, 4f);
            lblRect.offsetMax = new Vector2(-4f, -4f);
        }

        return slotUI;
    }

    private static EquipmentSlotUI CreateEquipmentSlot(
        string name,
        Transform parent,
        Vector2 anchor,
        Vector2 anchoredPos,
        EquipmentSlotType slotType,
        string emptyLabel)
    {
        GameObject slotObj = CreateUIRect(name, parent, anchor, anchor, anchoredPos, new Vector2(88f, 88f));
        Image bg = slotObj.AddComponent<Image>();
        bg.color = new Color(1f, 1f, 1f, 0.35f);

        GameObject iconObj = CreateUIRect("Icon", slotObj.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        iconObj.GetComponent<RectTransform>().offsetMin = new Vector2(10f, 10f);
        iconObj.GetComponent<RectTransform>().offsetMax = new Vector2(-10f, -10f);
        Image iconImg = iconObj.AddComponent<Image>();
        iconImg.preserveAspect = true;
        iconImg.raycastTarget = false;
        iconImg.enabled = false;

        TMP_Text label = CreateUIText("Label", slotObj.transform, emptyLabel, 15, TextAlignmentOptions.Center, Color.white);
        RectTransform lblRect = label.rectTransform;
        lblRect.anchorMin = Vector2.zero;
        lblRect.anchorMax = Vector2.one;
        lblRect.offsetMin = new Vector2(4f, 4f);
        lblRect.offsetMax = new Vector2(-4f, -4f);

        EquipmentSlotUI eq = slotObj.AddComponent<EquipmentSlotUI>();
        eq.slotType = slotType;
        eq.emptyLabel = emptyLabel;
        eq.backgroundImage = bg;
        eq.iconImage = iconImg;
        eq.labelText = label;
        return eq;
    }

    private static GameObject CreateUIRect(
        string name,
        Transform parent,
        Vector2 anchorMin,
        Vector2 anchorMax,
        Vector2 anchoredPos,
        Vector2 sizeDelta)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform));
        obj.layer = LayerMask.NameToLayer("UI");
        obj.transform.SetParent(parent, false);
        RectTransform rect = obj.GetComponent<RectTransform>();
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.anchoredPosition = anchoredPos;
        rect.sizeDelta = sizeDelta;
        return obj;
    }

    private static TMP_Text CreateUIText(
        string name,
        Transform parent,
        string text,
        float fontSize,
        TextAlignmentOptions alignment,
        Color color)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform));
        obj.layer = LayerMask.NameToLayer("UI");
        obj.transform.SetParent(parent, false);
        TextMeshProUGUI tmp = obj.AddComponent<TextMeshProUGUI>();
        tmp.text = text;
        tmp.fontSize = fontSize;
        tmp.alignment = alignment;
        tmp.color = color;
        tmp.textWrappingMode = TextWrappingModes.Normal;
        tmp.raycastTarget = false;
        return tmp;
    }

    private static Button CreateUIButton(
        string name,
        Transform parent,
        string label,
        Color bgColor,
        Color textColor,
        float fontSize)
    {
        GameObject btnObj = new GameObject(name, typeof(RectTransform));
        btnObj.layer = LayerMask.NameToLayer("UI");
        btnObj.transform.SetParent(parent, false);
        Image img = btnObj.AddComponent<Image>();
        img.color = bgColor;
        Button btn = btnObj.AddComponent<Button>();

        TMP_Text txt = CreateUIText("Text", btnObj.transform, label, fontSize, TextAlignmentOptions.Center, textColor);
        RectTransform txtRect = txt.rectTransform;
        txtRect.anchorMin = Vector2.zero;
        txtRect.anchorMax = Vector2.one;
        txtRect.offsetMin = Vector2.zero;
        txtRect.offsetMax = Vector2.zero;
        return btn;
    }

    [MenuItem("Tools/Farming/Tạo hoặc Cập nhật Shop UI")]
    public static void BuildOrUpdateShopUI()
    {
        if (EditorApplication.isPlaying)
        {
            Debug.LogWarning("Vui lòng tắt Play Mode trước khi tạo Shop UI.");
            return;
        }

        BuildShopUIInternal();
        EnsureMarketNpcsAndEconomy();
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveOpenScenes();
        AssetDatabase.SaveAssets();
        Debug.Log("Đã tạo/cập nhật ShopPanel, ShopUIController, ShopNPC và EconomyManager thành công!");
    }

    private static void EnsureMarketNpcsAndEconomy()
    {
        if (Object.FindAnyObjectByType<EconomyManager>() == null)
        {
            GameObject ecoObj = new GameObject("EconomyManager");
            ecoObj.AddComponent<EconomyManager>();
        }

        GameObject seedVendor = GameObject.Find("NPC_SeedVendor");
        if (seedVendor != null)
        {
            ShopNPC shop = seedVendor.GetComponent<ShopNPC>() ?? seedVendor.AddComponent<ShopNPC>();
            ConfigureShopNpc(shop, "Sạp Hạt Giống", ShopMode.BuyOnly, new[]
            {
                "Assets/Items/Item_CarrotSeeed.asset",
                "Assets/Items/Item_TomatoSeed.asset",
                "Assets/Items/Item_CrystalMelonSeed.asset",
                "Assets/Items/Item_RiceSeed.asset",
                "Assets/Items/Item_MutationTestSeed.asset",
                "Assets/Items/Item_AppleSapling.asset",
                "Assets/Items/Item_GoldenPeachSapling.asset",
                "Assets/Items/Item_StarBerrySapling.asset",
                "Assets/Items/Item_FertSpeed.asset",
                "Assets/Items/Item_FertWater.asset",
                "Assets/Items/Item_FertInstantTest.asset"
            });
        }

        GameObject merchant = GameObject.Find("NPC_Merchant");
        if (merchant != null)
        {
            ShopNPC shop = merchant.GetComponent<ShopNPC>() ?? merchant.AddComponent<ShopNPC>();
            ConfigureShopNpc(shop, "Thu Mua Nông Sản", ShopMode.SellOnly, null);
        }
    }

    private static void BuildShopUIInternal()
    {
        HotbarManager hotbar = Object.FindAnyObjectByType<HotbarManager>();
        InventoryUIController invController = Object.FindAnyObjectByType<InventoryUIController>(FindObjectsInactive.Include);
        Canvas canvas = null;
        if (hotbar != null) canvas = hotbar.GetComponentInParent<Canvas>();
        if (canvas == null && invController != null) canvas = invController.GetComponentInParent<Canvas>();
        if (canvas == null)
        {
            foreach (Canvas c in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include))
            {
                if (c.renderMode == RenderMode.ScreenSpaceOverlay)
                {
                    canvas = c;
                    break;
                }
            }
        }
        if (canvas == null)
        {
            Debug.LogWarning("Không tìm thấy Main Canvas để tạo ShopPanel!");
            return;
        }

        Transform oldShop = canvas.transform.Find("ShopPanel");
        if (oldShop != null)
            Object.DestroyImmediate(oldShop.gameObject);

        // 1. Nền mờ toàn màn hình (ẩn mặc định)
        GameObject shopPanel = CreateUIRect("ShopPanel", canvas.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        Image dimBg = shopPanel.AddComponent<Image>();
        dimBg.color = new Color(0.04f, 0.06f, 0.09f, 0.72f);

        // 2. Cửa sổ chính ở giữa
        GameObject window = CreateUIRect("ShopWindow", shopPanel.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(840f, 600f));
        Image windowImg = window.AddComponent<Image>();
        windowImg.color = new Color(0.11f, 0.13f, 0.17f, 0.98f);

        // HeaderBar
        GameObject header = CreateUIRect("HeaderBar", window.transform, new Vector2(0f, 1f), new Vector2(1f, 1f), Vector2.zero, new Vector2(0f, 64f));
        RectTransform headerRect = header.GetComponent<RectTransform>();
        headerRect.pivot = new Vector2(0.5f, 1f);
        headerRect.anchoredPosition = Vector2.zero;
        header.AddComponent<Image>().color = new Color(0.08f, 0.10f, 0.13f, 1f);

        TMP_Text titleText = CreateUIText("ShopTitleText", header.transform, "CỬA HÀNG", 22, TextAlignmentOptions.MidlineLeft, new Color(1f, 0.92f, 0.55f));
        titleText.fontStyle = FontStyles.Bold;
        RectTransform titleRect = titleText.rectTransform;
        titleRect.anchorMin = new Vector2(0f, 0f);
        titleRect.anchorMax = new Vector2(0.62f, 1f);
        titleRect.offsetMin = new Vector2(20f, 6f);
        titleRect.offsetMax = new Vector2(0f, -6f);

        TMP_Text goldText = CreateUIText("GoldText", header.transform, "Vàng: 100 G", 20, TextAlignmentOptions.MidlineRight, new Color(1f, 0.82f, 0.28f));
        goldText.fontStyle = FontStyles.Bold;
        RectTransform goldRect = goldText.rectTransform;
        goldRect.anchorMin = new Vector2(0.60f, 0f);
        goldRect.anchorMax = new Vector2(1f, 1f);
        goldRect.offsetMin = new Vector2(0f, 6f);
        goldRect.offsetMax = new Vector2(-68f, -6f);

        Button closeBtn = CreateUIButton("CloseButton", header.transform, "X", new Color(0.75f, 0.22f, 0.22f, 1f), Color.white, 20);
        RectTransform closeRect = closeBtn.GetComponent<RectTransform>();
        closeRect.anchorMin = new Vector2(1f, 0.5f);
        closeRect.anchorMax = new Vector2(1f, 0.5f);
        closeRect.pivot = new Vector2(1f, 0.5f);
        closeRect.anchoredPosition = new Vector2(-14f, 0f);
        closeRect.sizeDelta = new Vector2(40f, 40f);

        // TabBar (cho ShopMode.Both)
        GameObject tabBar = CreateUIRect("TabBar", window.transform, new Vector2(0f, 1f), new Vector2(1f, 1f), Vector2.zero, new Vector2(-32f, 42f));
        RectTransform tabRect = tabBar.GetComponent<RectTransform>();
        tabRect.pivot = new Vector2(0.5f, 1f);
        tabRect.anchoredPosition = new Vector2(0f, -72f);

        Button buyTabBtn = CreateUIButton("BuyTabButton", tabBar.transform, "Mua hàng", new Color(0.22f, 0.52f, 0.78f, 1f), Color.white, 17);
        RectTransform btRect = buyTabBtn.GetComponent<RectTransform>();
        btRect.anchorMin = new Vector2(0f, 0f);
        btRect.anchorMax = new Vector2(0.5f, 1f);
        btRect.offsetMin = new Vector2(0f, 2f);
        btRect.offsetMax = new Vector2(-6f, -2f);

        Button sellTabBtn = CreateUIButton("SellTabButton", tabBar.transform, "Bán đồ", new Color(0.22f, 0.25f, 0.30f, 1f), Color.white, 17);
        RectTransform stRect = sellTabBtn.GetComponent<RectTransform>();
        stRect.anchorMin = new Vector2(0.5f, 0f);
        stRect.anchorMax = new Vector2(1f, 1f);
        stRect.offsetMin = new Vector2(6f, 2f);
        stRect.offsetMax = new Vector2(0f, -2f);

        // 3. ScrollView
        GameObject scrollObj = CreateUIRect("ShopScrollView", window.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        RectTransform scrollRectTransform = scrollObj.GetComponent<RectTransform>();
        scrollRectTransform.offsetMin = new Vector2(16f, 16f);
        scrollRectTransform.offsetMax = new Vector2(-16f, -122f);
        Image scrollBg = scrollObj.AddComponent<Image>();
        scrollBg.color = new Color(0.08f, 0.09f, 0.12f, 0.92f);
        ScrollRect scrollRect = scrollObj.AddComponent<ScrollRect>();
        scrollRect.horizontal = false;
        scrollRect.vertical = true;
        scrollRect.movementType = ScrollRect.MovementType.Clamped;
        scrollRect.scrollSensitivity = 35f;

        GameObject viewport = CreateUIRect("Viewport", scrollObj.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        viewport.GetComponent<RectTransform>().offsetMin = new Vector2(4f, 4f);
        viewport.GetComponent<RectTransform>().offsetMax = new Vector2(-18f, -4f);
        viewport.AddComponent<RectMask2D>();
        Image vpBg = viewport.AddComponent<Image>();
        vpBg.color = new Color(0f, 0f, 0f, 0.01f);

        GameObject content = CreateUIRect("Content", viewport.transform, new Vector2(0f, 1f), new Vector2(1f, 1f), Vector2.zero, new Vector2(0f, 0f));
        RectTransform contentRect = content.GetComponent<RectTransform>();
        contentRect.pivot = new Vector2(0.5f, 1f);
        VerticalLayoutGroup vlg = content.AddComponent<VerticalLayoutGroup>();
        vlg.spacing = 8f;
        vlg.padding = new RectOffset(8, 8, 8, 8);
        vlg.childAlignment = TextAnchor.UpperCenter;
        vlg.childControlWidth = true;
        vlg.childControlHeight = false;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;
        ContentSizeFitter csf = content.AddComponent<ContentSizeFitter>();
        csf.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        // Scrollbar dọc
        GameObject sbObj = CreateUIRect("ScrollbarVertical", scrollObj.transform, new Vector2(1f, 0f), new Vector2(1f, 1f), Vector2.zero, new Vector2(12f, -8f));
        RectTransform sbRect = sbObj.GetComponent<RectTransform>();
        sbRect.pivot = new Vector2(1f, 0.5f);
        sbRect.anchoredPosition = new Vector2(-3f, 0f);
        sbObj.AddComponent<Image>().color = new Color(0.14f, 0.16f, 0.20f, 1f);
        GameObject sbSlide = CreateUIRect("Sliding Area", sbObj.transform, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-2f, -4f));
        GameObject sbHandle = CreateUIRect("Handle", sbSlide.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        Image handleImg = sbHandle.AddComponent<Image>();
        handleImg.color = new Color(0.45f, 0.52f, 0.62f, 1f);
        Scrollbar scrollbar = sbObj.AddComponent<Scrollbar>();
        scrollbar.direction = Scrollbar.Direction.BottomToTop;
        scrollbar.handleRect = sbHandle.GetComponent<RectTransform>();
        scrollbar.targetGraphic = handleImg;

        scrollRect.viewport = viewport.GetComponent<RectTransform>();
        scrollRect.content = contentRect;
        scrollRect.verticalScrollbar = scrollbar;
        scrollRect.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHideAndExpandViewport;

        TMP_Text emptyText = CreateUIText("EmptyStateText", viewport.transform, "Không có vật phẩm nào.", 18, TextAlignmentOptions.Center, new Color(0.70f, 0.74f, 0.80f));
        RectTransform emptyRect = emptyText.rectTransform;
        emptyRect.anchorMin = Vector2.zero;
        emptyRect.anchorMax = Vector2.one;
        emptyRect.offsetMin = new Vector2(24f, 24f);
        emptyRect.offsetMax = new Vector2(-24f, -24f);
        emptyText.gameObject.SetActive(false);

        // 4. Template dòng vật phẩm
        GameObject rowTplObj = CreateUIRect("ShopItemRowTemplate", shopPanel.transform, new Vector2(0f, 1f), new Vector2(1f, 1f), Vector2.zero, new Vector2(0f, 80f));
        Image rowBg = rowTplObj.AddComponent<Image>();
        rowBg.color = new Color(0.16f, 0.19f, 0.24f, 0.96f);
        LayoutElement rowLayout = rowTplObj.AddComponent<LayoutElement>();
        rowLayout.minHeight = 80f;
        rowLayout.preferredHeight = 80f;

        GameObject iconBox = CreateUIRect("IconBg", rowTplObj.transform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(42f, 0f), new Vector2(60f, 60f));
        Image iconBgImg = iconBox.AddComponent<Image>();
        iconBgImg.color = new Color(0.22f, 0.25f, 0.31f, 1f);
        Outline iconOutline = iconBox.AddComponent<Outline>();
        iconOutline.effectDistance = new Vector2(3f, -3f);
        iconOutline.useGraphicAlpha = false;
        iconOutline.enabled = false;

        GameObject iconObj = CreateUIRect("Icon", iconBox.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        iconObj.GetComponent<RectTransform>().offsetMin = new Vector2(6f, 6f);
        iconObj.GetComponent<RectTransform>().offsetMax = new Vector2(-6f, -6f);
        Image iconImg = iconObj.AddComponent<Image>();
        iconImg.preserveAspect = true;
        iconImg.raycastTarget = false;

        TMP_Text rowName = CreateUIText("NameText", rowTplObj.transform, "Tên vật phẩm", 17, TextAlignmentOptions.TopLeft, Color.white);
        rowName.fontStyle = FontStyles.Bold;
        RectTransform rnRect = rowName.rectTransform;
        rnRect.anchorMin = new Vector2(0f, 0.48f);
        rnRect.anchorMax = new Vector2(1f, 1f);
        rnRect.offsetMin = new Vector2(86f, 2f);
        rnRect.offsetMax = new Vector2(-285f, -10f);

        TMP_Text rowInfo = CreateUIText("InfoText", rowTplObj.transform, "Thông tin chi tiết", 13, TextAlignmentOptions.TopLeft, new Color(0.76f, 0.80f, 0.86f));
        RectTransform riRect = rowInfo.rectTransform;
        riRect.anchorMin = new Vector2(0f, 0f);
        riRect.anchorMax = new Vector2(1f, 0.50f);
        riRect.offsetMin = new Vector2(86f, 8f);
        riRect.offsetMax = new Vector2(-285f, -2f);

        TMP_Text rowPrice = CreateUIText("PriceText", rowTplObj.transform, "100 G", 17, TextAlignmentOptions.MidlineRight, new Color(1f, 0.82f, 0.28f));
        rowPrice.fontStyle = FontStyles.Bold;
        RectTransform rpRect = rowPrice.rectTransform;
        rpRect.anchorMin = new Vector2(1f, 0f);
        rpRect.anchorMax = new Vector2(1f, 1f);
        rpRect.pivot = new Vector2(1f, 0.5f);
        rpRect.anchoredPosition = new Vector2(-190f, 0f);
        rpRect.sizeDelta = new Vector2(110f, 0f);

        Button sellAllBtn = CreateUIButton("SellAllButton", rowTplObj.transform, "Hết", new Color(0.56f, 0.34f, 0.14f, 1f), Color.white, 13);
        RectTransform sabRect = sellAllBtn.GetComponent<RectTransform>();
        sabRect.anchorMin = new Vector2(1f, 0.5f);
        sabRect.anchorMax = new Vector2(1f, 0.5f);
        sabRect.pivot = new Vector2(1f, 0.5f);
        sabRect.anchoredPosition = new Vector2(-98f, 0f);
        sabRect.sizeDelta = new Vector2(84f, 44f);
        TMP_Text sellAllBtnText = sellAllBtn.GetComponentInChildren<TMP_Text>();
        sellAllBtn.gameObject.SetActive(false);

        Button actionBtn = CreateUIButton("ActionButton", rowTplObj.transform, "Mua", new Color(0.18f, 0.56f, 0.34f, 1f), Color.white, 16);
        RectTransform abRect = actionBtn.GetComponent<RectTransform>();
        abRect.anchorMin = new Vector2(1f, 0.5f);
        abRect.anchorMax = new Vector2(1f, 0.5f);
        abRect.pivot = new Vector2(1f, 0.5f);
        abRect.anchoredPosition = new Vector2(-12f, 0f);
        abRect.sizeDelta = new Vector2(80f, 44f);
        TMP_Text actionBtnText = actionBtn.GetComponentInChildren<TMP_Text>();

        ShopItemRowUI rowUI = rowTplObj.AddComponent<ShopItemRowUI>();
        rowUI.rowBackground = rowBg;
        rowUI.iconBackground = iconBgImg;
        rowUI.iconOutline = iconOutline;
        rowUI.iconImage = iconImg;
        rowUI.nameText = rowName;
        rowUI.infoText = rowInfo;
        rowUI.priceText = rowPrice;
        rowUI.actionButton = actionBtn;
        rowUI.actionButtonText = actionBtnText;
        rowUI.sellAllButton = sellAllBtn;
        rowUI.sellAllButtonText = sellAllBtnText;
        rowTplObj.SetActive(false);

        // 5. Gắn ShopUIController lên Main Canvas
        ShopUIController shopCtrl = canvas.GetComponent<ShopUIController>() ?? canvas.gameObject.AddComponent<ShopUIController>();
        shopCtrl.shopPanel = shopPanel;
        shopCtrl.shopTitleText = titleText;
        shopCtrl.goldText = goldText;
        shopCtrl.closeButton = closeBtn;
        shopCtrl.tabBar = tabBar;
        shopCtrl.buyTabButton = buyTabBtn;
        shopCtrl.sellTabButton = sellTabBtn;
        shopCtrl.listContainer = content.transform;
        shopCtrl.rowTemplate = rowUI;
        shopCtrl.emptyStateText = emptyText;
        shopCtrl.economyManager = Object.FindAnyObjectByType<EconomyManager>();
        shopCtrl.hotbarManager = hotbar;
        shopCtrl.cameraFollow = Object.FindAnyObjectByType<CameraFollow>();
        shopCtrl.inventoryController = invController;
        EditorUtility.SetDirty(shopCtrl);

        // Ẩn ShopPanel mặc định khi vào game
        shopPanel.SetActive(false);
        EditorUtility.SetDirty(canvas.gameObject);
    }

    [MenuItem("Tools/Farming/Tạo Pickup Notification UI")]
    public static void BuildOrUpdatePickupNotificationUI()
    {
        if (EditorApplication.isPlaying)
        {
            Debug.LogWarning("Vui lòng tắt Play Mode trước khi tạo Pickup Notification UI.");
            return;
        }

        BuildPickupNotificationUIInternal();
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveOpenScenes();
        AssetDatabase.SaveAssets();
        Debug.Log("Đã tạo Prefab PickupToastItem và PickupNotificationContainer trên Canvas thành công!");
    }

    private static void BuildPickupNotificationUIInternal()
    {
        HotbarManager hotbar = Object.FindAnyObjectByType<HotbarManager>();
        InventoryUIController invController = Object.FindAnyObjectByType<InventoryUIController>(FindObjectsInactive.Include);
        Canvas canvas = null;
        if (hotbar != null) canvas = hotbar.GetComponentInParent<Canvas>();
        if (canvas == null && invController != null) canvas = invController.GetComponentInParent<Canvas>();
        if (canvas == null)
        {
            foreach (Canvas c in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include))
            {
                if (c.renderMode == RenderMode.ScreenSpaceOverlay)
                {
                    canvas = c;
                    break;
                }
            }
        }
        if (canvas == null)
        {
            Debug.LogWarning("Không tìm thấy Main Canvas để tạo PickupNotificationContainer!");
            return;
        }

        EnsureFolder("Assets", "Prefabs");

        // 1. Tạo hoặc cập nhật Prefab PickupToastItem (bo góc bán trong suốt + Icon + TMP_Text + CanvasGroup)
        string toastPrefabPath = "Assets/Prefabs/PickupToastItem.prefab";
        GameObject toastTemp = CreateUIRect("PickupToastItem", null, new Vector2(0f, 0f), new Vector2(1f, 0f), Vector2.zero, new Vector2(360f, 46f));
        LayoutElement le = toastTemp.AddComponent<LayoutElement>();
        le.minHeight = 46f;
        le.preferredHeight = 46f;

        Image bgImg = toastTemp.AddComponent<Image>();
        Sprite roundedSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Background.psd");
        if (roundedSprite != null)
        {
            bgImg.sprite = roundedSprite;
            bgImg.type = Image.Type.Sliced;
        }
        bgImg.color = new Color(0.08f, 0.10f, 0.14f, 0.82f);
        bgImg.raycastTarget = false;

        CanvasGroup cg = toastTemp.AddComponent<CanvasGroup>();
        cg.alpha = 1f;
        cg.interactable = false;
        cg.blocksRaycasts = false;

        GameObject iconObj = CreateUIRect("Icon", toastTemp.transform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(26f, 0f), new Vector2(34f, 34f));
        Image iconImg = iconObj.AddComponent<Image>();
        iconImg.preserveAspect = true;
        iconImg.raycastTarget = false;

        TMP_Text labelTmp = CreateUIText("Label", toastTemp.transform, "+1 Vật phẩm", 17, TextAlignmentOptions.MidlineLeft, Color.white);
        labelTmp.richText = true;
        RectTransform lblRect = labelTmp.rectTransform;
        lblRect.anchorMin = Vector2.zero;
        lblRect.anchorMax = Vector2.one;
        lblRect.offsetMin = new Vector2(52f, 4f);
        lblRect.offsetMax = new Vector2(-12f, -4f);

        GameObject toastPrefabAsset = PrefabUtility.SaveAsPrefabAsset(toastTemp, toastPrefabPath);
        Object.DestroyImmediate(toastTemp);

        // 2. Tạo PickupNotificationContainer ở góc dưới phải màn hình
        Transform oldContainer = canvas.transform.Find("PickupNotificationContainer");
        if (oldContainer != null)
            Object.DestroyImmediate(oldContainer.gameObject);

        GameObject containerObj = CreateUIRect(
            "PickupNotificationContainer",
            canvas.transform,
            new Vector2(1f, 0f),
            new Vector2(1f, 0f),
            new Vector2(-24f, 24f),
            new Vector2(360f, 420f));
        RectTransform containerRect = containerObj.GetComponent<RectTransform>();
        containerRect.pivot = new Vector2(1f, 0f);
        containerRect.anchoredPosition = new Vector2(-24f, 24f);
        containerRect.sizeDelta = new Vector2(360f, 420f);

        VerticalLayoutGroup vlg = containerObj.AddComponent<VerticalLayoutGroup>();
        vlg.childAlignment = TextAnchor.LowerRight;
        vlg.spacing = 6f;
        vlg.padding = new RectOffset(0, 0, 0, 0);
        vlg.childControlWidth = true;
        vlg.childControlHeight = false;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;

        // Đặt thứ tự sibling dưới InventoryPanel / ShopPanel để không che popup toàn màn hình
        if (hotbar != null && hotbar.transform.parent == canvas.transform)
            containerObj.transform.SetSiblingIndex(hotbar.transform.GetSiblingIndex());

        // 3. Gắn và kết nối PickupNotificationUI
        PickupNotificationUI notifUI = containerObj.AddComponent<PickupNotificationUI>();
        notifUI.hotbarManager = hotbar;
        notifUI.notificationContainer = containerObj.transform;
        notifUI.toastPrefab = toastPrefabAsset;
        notifUI.stackWindowSeconds = 1.5f;
        notifUI.toastDuration = 2.5f;
        notifUI.fadeOutDuration = 0.6f;
        EditorUtility.SetDirty(notifUI);
        EditorUtility.SetDirty(canvas.gameObject);
    }

    [MenuItem("Tools/Farming/Tạo Player Stats HUD")]
    public static void BuildOrUpdatePlayerStatsHUD()
    {
        if (EditorApplication.isPlaying)
        {
            Debug.LogWarning("Vui lòng tắt Play Mode trước khi tạo Player Stats HUD.");
            return;
        }

        BuildPlayerStatsHUDInternal();
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveOpenScenes();
        AssetDatabase.SaveAssets();
        Debug.Log("Đã tạo PlayerStats, PlayerHUDController và thanh HP/Stamina/Gold trên Canvas!");
    }

    private static void BuildPlayerStatsHUDInternal()
    {
        HotbarManager hotbar = Object.FindAnyObjectByType<HotbarManager>();
        InventoryUIController invController = Object.FindAnyObjectByType<InventoryUIController>(FindObjectsInactive.Include);
        Canvas canvas = null;
        if (hotbar != null) canvas = hotbar.GetComponentInParent<Canvas>();
        if (canvas == null && invController != null) canvas = invController.GetComponentInParent<Canvas>();
        if (canvas == null)
        {
            foreach (Canvas c in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include))
            {
                if (c.renderMode == RenderMode.ScreenSpaceOverlay)
                {
                    canvas = c;
                    break;
                }
            }
        }
        if (canvas == null)
        {
            Debug.LogWarning("Không tìm thấy Main Canvas để tạo Player Stats HUD!");
            return;
        }

        // 1. Gắn PlayerStats lên Player và kết nối vào PlayerFarming
        PlayerFarming pf = Object.FindAnyObjectByType<PlayerFarming>();
        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj == null && pf != null)
            playerObj = pf.gameObject;

        PlayerStats stats = null;
        if (playerObj != null)
        {
            stats = playerObj.GetComponent<PlayerStats>() ?? playerObj.AddComponent<PlayerStats>();
            stats.maxHP = 100f;
            stats.currentHP = 100f;
            stats.maxStamina = 100f;
            stats.currentStamina = 100f;
            EditorUtility.SetDirty(stats);

            if (pf != null)
            {
                pf.playerStats = stats;
                pf.toolStaminaCost = 3f;
                EditorUtility.SetDirty(pf);
            }
        }

        EconomyManager eco = Object.FindAnyObjectByType<EconomyManager>();
        if (eco == null)
        {
            GameObject ecoObj = new GameObject("EconomyManager");
            eco = ecoObj.AddComponent<EconomyManager>();
            EditorUtility.SetDirty(eco);
        }

        // 2. Xóa HUD cũ nếu đang cập nhật lại
        Transform oldHud = canvas.transform.Find("PlayerStatsHUD");
        if (oldHud != null)
            Object.DestroyImmediate(oldHud.gameObject);

        GameObject hudRoot = CreateUIRect("PlayerStatsHUD", canvas.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

        // Đặt PlayerStatsHUD nằm dưới InventoryPanel / ShopPanel để màn hình tối phủ đúng khi mở Balo/Shop
        Transform invTr = canvas.transform.Find("InventoryPanel");
        if (invTr != null)
            hudRoot.transform.SetSiblingIndex(invTr.GetSiblingIndex());

        Sprite roundedSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Background.psd");
        Sprite knobSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");

        // 3. Góc dưới trái: HPBar & StaminaBar
        CreateStatusBar(
            hudRoot.transform,
            "HPBar",
            new Vector2(24f, 22f),
            new Vector2(230f, 32f),
            new Color(0.86f, 0.22f, 0.22f, 1f),
            "HP: 100/100",
            roundedSprite,
            out Image hpFill,
            out TMP_Text hpText);

        CreateStatusBar(
            hudRoot.transform,
            "StaminaBar",
            new Vector2(24f, 60f),
            new Vector2(230f, 32f),
            new Color(0.28f, 0.82f, 0.36f, 1f),
            "Stamina: 100/100",
            roundedSprite,
            out Image staminaFill,
            out TMP_Text staminaText);

        // 4. Góc trên trái (ngay dưới cụm ngày giờ): GoldHUD
        GameObject goldHud = CreateUIRect("GoldHUD", hudRoot.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(100f, -106f), new Vector2(210f, 44f));
        RectTransform goldRect = goldHud.GetComponent<RectTransform>();
        goldRect.pivot = new Vector2(0f, 1f);
        goldRect.anchoredPosition = new Vector2(100f, -106f);
        Image goldBg = goldHud.AddComponent<Image>();
        if (roundedSprite != null)
        {
            goldBg.sprite = roundedSprite;
            goldBg.type = Image.Type.Sliced;
        }
        goldBg.color = new Color(0.08f, 0.10f, 0.14f, 0.86f);
        goldBg.raycastTarget = false;
        Outline goldOutline = goldHud.AddComponent<Outline>();
        goldOutline.effectColor = new Color(1f, 0.82f, 0.28f, 0.55f);
        goldOutline.effectDistance = new Vector2(2f, -2f);
        goldOutline.useGraphicAlpha = false;

        GameObject coinObj = CreateUIRect("GoldIcon", goldHud.transform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(26f, 0f), new Vector2(28f, 28f));
        Image coinImg = coinObj.AddComponent<Image>();
        if (knobSprite != null) coinImg.sprite = knobSprite;
        coinImg.color = new Color(1f, 0.82f, 0.22f, 1f);
        coinImg.raycastTarget = false;
        TMP_Text coinBadge = CreateUIText("G", coinObj.transform, "G", 15, TextAlignmentOptions.Center, new Color(0.24f, 0.15f, 0.02f, 1f));
        coinBadge.fontStyle = FontStyles.Bold;
        RectTransform cbRect = coinBadge.rectTransform;
        cbRect.anchorMin = Vector2.zero;
        cbRect.anchorMax = Vector2.one;
        cbRect.offsetMin = Vector2.zero;
        cbRect.offsetMax = Vector2.zero;

        TMP_Text goldText = CreateUIText("GoldText", goldHud.transform, $"{eco.currentGold:N0} G", 19, TextAlignmentOptions.MidlineRight, new Color(1f, 0.85f, 0.30f, 1f));
        goldText.fontStyle = FontStyles.Bold;
        RectTransform gtRect = goldText.rectTransform;
        gtRect.anchorMin = Vector2.zero;
        gtRect.anchorMax = Vector2.one;
        gtRect.offsetMin = new Vector2(48f, 4f);
        gtRect.offsetMax = new Vector2(-14f, -4f);

        // 5. Banner cảnh báo ngắn khi thiếu Thể lực
        GameObject warningBanner = CreateUIRect("StaminaWarningBanner", hudRoot.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 118f), new Vector2(360f, 40f));
        RectTransform wbRect = warningBanner.GetComponent<RectTransform>();
        wbRect.pivot = new Vector2(0.5f, 0f);
        Image wbBg = warningBanner.AddComponent<Image>();
        if (roundedSprite != null)
        {
            wbBg.sprite = roundedSprite;
            wbBg.type = Image.Type.Sliced;
        }
        wbBg.color = new Color(0.55f, 0.12f, 0.12f, 0.90f);
        wbBg.raycastTarget = false;
        TMP_Text warningText = CreateUIText("WarningText", warningBanner.transform, "Không đủ Thể lực!", 16, TextAlignmentOptions.Center, Color.white);
        warningText.fontStyle = FontStyles.Bold;
        RectTransform wtRect = warningText.rectTransform;
        wtRect.anchorMin = Vector2.zero;
        wtRect.anchorMax = Vector2.one;
        wtRect.offsetMin = new Vector2(10f, 4f);
        wtRect.offsetMax = new Vector2(-10f, -4f);
        warningBanner.SetActive(false);

        // 5b. Overlay chớp đỏ toàn màn hình khi nhân vật mất máu (tắt Raycast Target)
        GameObject damageFlashObj = CreateUIRect("DamageFlashOverlay", hudRoot.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        damageFlashObj.transform.SetAsFirstSibling();
        Image damageFlashImg = damageFlashObj.AddComponent<Image>();
        damageFlashImg.color = new Color(0.90f, 0.12f, 0.12f, 0f);
        damageFlashImg.raycastTarget = false;

        // 6. Gắn & nối PlayerHUDController trên Main Canvas
        PlayerHUDController hudCtrl = canvas.GetComponent<PlayerHUDController>() ?? canvas.gameObject.AddComponent<PlayerHUDController>();
        hudCtrl.playerStats = stats;
        hudCtrl.economyManager = eco;
        hudCtrl.hpFillImage = hpFill;
        hudCtrl.hpText = hpText;
        hudCtrl.staminaFillImage = staminaFill;
        hudCtrl.staminaText = staminaText;
        hudCtrl.goldText = goldText;
        hudCtrl.warningBanner = warningBanner;
        hudCtrl.warningText = warningText;
        hudCtrl.damageFlashOverlay = damageFlashImg;
        EditorUtility.SetDirty(hudCtrl);

        // 7. Gắn PlayerBuffManager lên Player & tạo BuffHUDContainer ngay dưới StaminaBar
        PlayerBuffManager buffMgr = null;
        if (playerObj != null)
        {
            buffMgr = playerObj.GetComponent<PlayerBuffManager>() ?? playerObj.AddComponent<PlayerBuffManager>();
            buffMgr.playerStats = stats;
            buffMgr.movement = playerObj.GetComponent<ThirdPersonMovement>();
            EditorUtility.SetDirty(buffMgr);
        }

        EnsureFolder("Assets", "Prefabs");
        string buffPrefabPath = "Assets/Prefabs/BuffSlotItem.prefab";
        GameObject buffTpl = CreateUIRect("BuffSlotItem", null, new Vector2(0f, 1f), new Vector2(0f, 1f), Vector2.zero, new Vector2(50f, 56f));
        Image buffBg = buffTpl.AddComponent<Image>();
        if (roundedSprite != null)
        {
            buffBg.sprite = roundedSprite;
            buffBg.type = Image.Type.Sliced;
        }
        buffBg.color = new Color(0.08f, 0.10f, 0.14f, 0.88f);
        buffBg.raycastTarget = false;

        GameObject bIconObj = CreateUIRect("Icon", buffTpl.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -4f), new Vector2(28f, 28f));
        bIconObj.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 1f);
        Image bIconImg = bIconObj.AddComponent<Image>();
        bIconImg.preserveAspect = true;
        bIconImg.raycastTarget = false;

        TMP_Text bBadge = CreateUIText("BadgeText", buffTpl.transform, "BUF", 13, TextAlignmentOptions.Center, Color.cyan);
        bBadge.fontStyle = FontStyles.Bold;
        RectTransform bbRect = bBadge.rectTransform;
        bbRect.anchorMin = new Vector2(0f, 0.36f);
        bbRect.anchorMax = new Vector2(1f, 1f);
        bbRect.offsetMin = Vector2.zero;
        bbRect.offsetMax = Vector2.zero;

        TMP_Text bTimer = CreateUIText("TimerText", buffTpl.transform, "45s", 13, TextAlignmentOptions.Center, Color.white);
        bTimer.fontStyle = FontStyles.Bold;
        RectTransform btRect = bTimer.rectTransform;
        btRect.anchorMin = new Vector2(0f, 0f);
        btRect.anchorMax = new Vector2(1f, 0.42f);
        btRect.offsetMin = Vector2.zero;
        btRect.offsetMax = Vector2.zero;

        GameObject buffPrefabAsset = PrefabUtility.SaveAsPrefabAsset(buffTpl, buffPrefabPath);
        Object.DestroyImmediate(buffTpl);

        GameObject buffContainer = CreateUIRect("BuffHUDContainer", hudRoot.transform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(24f, 102f), new Vector2(360f, 58f));
        RectTransform bcRect = buffContainer.GetComponent<RectTransform>();
        bcRect.pivot = new Vector2(0f, 0f);
        bcRect.anchoredPosition = new Vector2(24f, 102f);

        HorizontalLayoutGroup hlg = buffContainer.AddComponent<HorizontalLayoutGroup>();
        hlg.spacing = 8f;
        hlg.childAlignment = TextAnchor.LowerLeft;
        hlg.childControlWidth = false;
        hlg.childControlHeight = false;
        hlg.childForceExpandWidth = false;
        hlg.childForceExpandHeight = false;

        BuffHUDUI buffHud = buffContainer.AddComponent<BuffHUDUI>();
        buffHud.buffManager = buffMgr;
        buffHud.buffContainer = buffContainer.transform;
        buffHud.buffSlotPrefab = buffPrefabAsset;
        EditorUtility.SetDirty(buffHud);

        EditorUtility.SetDirty(canvas.gameObject);
    }

    private static void CreateStatusBar(
        Transform parent,
        string name,
        Vector2 bottomLeftPos,
        Vector2 size,
        Color fillColor,
        string initialLabel,
        Sprite roundedSprite,
        out Image fillImage,
        out TMP_Text labelText)
    {
        GameObject barObj = CreateUIRect(name, parent, new Vector2(0f, 0f), new Vector2(0f, 0f), bottomLeftPos, size);
        RectTransform barRect = barObj.GetComponent<RectTransform>();
        barRect.pivot = new Vector2(0f, 0f);
        barRect.anchoredPosition = bottomLeftPos;

        Image bgImg = barObj.AddComponent<Image>();
        if (roundedSprite != null)
        {
            bgImg.sprite = roundedSprite;
            bgImg.type = Image.Type.Sliced;
        }
        bgImg.color = new Color(0.08f, 0.10f, 0.14f, 0.86f);
        bgImg.raycastTarget = false;

        GameObject fillObj = CreateUIRect("Fill", barObj.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        RectTransform fillRect = fillObj.GetComponent<RectTransform>();
        fillRect.offsetMin = new Vector2(4f, 4f);
        fillRect.offsetMax = new Vector2(-4f, -4f);
        fillImage = fillObj.AddComponent<Image>();
        if (roundedSprite != null)
            fillImage.sprite = roundedSprite;
        fillImage.type = Image.Type.Filled;
        fillImage.fillMethod = Image.FillMethod.Horizontal;
        fillImage.fillOrigin = (int)Image.OriginHorizontal.Left;
        fillImage.fillAmount = 1f;
        fillImage.color = fillColor;
        fillImage.raycastTarget = false;

        labelText = CreateUIText("Label", barObj.transform, initialLabel, 14, TextAlignmentOptions.Center, Color.white);
        labelText.fontStyle = FontStyles.Bold;
        RectTransform lblRect = labelText.rectTransform;
        lblRect.anchorMin = Vector2.zero;
        lblRect.anchorMax = Vector2.one;
        lblRect.offsetMin = new Vector2(6f, 2f);
        lblRect.offsetMax = new Vector2(-6f, -2f);
    }

    private struct ForestCampSpec
    {
        public string name;
        public float x;
        public float z;
        public float clearingRadius;
        public int maxSlimes;
        public float spawnRadius;
        public float maxHP;
        public float attackDamage;
        public float scaleMultiplier;
        public int bonusLoot;
    }

    private static readonly ForestCampSpec[] ForestCamps =
    {
        new ForestCampSpec
        {
            name = "SlimeCamp_1_GateClearing",
            x = 12f,
            z = 74f,
            clearingRadius = 11f,
            maxSlimes = 3,
            spawnRadius = 6.5f,
            maxHP = 30f,
            attackDamage = 10f,
            scaleMultiplier = 1.0f,
            bonusLoot = 0
        },
        new ForestCampSpec
        {
            name = "SlimeCamp_2_EastHollow",
            x = 36f,
            z = 108f,
            clearingRadius = 12f,
            maxSlimes = 4,
            spawnRadius = 7.5f,
            maxHP = 45f,
            attackDamage = 14f,
            scaleMultiplier = 1.1f,
            bonusLoot = 1
        },
        new ForestCampSpec
        {
            name = "SlimeCamp_3_WestGlade",
            x = -34f,
            z = 142f,
            clearingRadius = 12f,
            maxSlimes = 4,
            spawnRadius = 7.5f,
            maxHP = 65f,
            attackDamage = 18f,
            scaleMultiplier = 1.2f,
            bonusLoot = 1
        },
        new ForestCampSpec
        {
            name = "SlimeCamp_4_DeepHeart",
            x = -8f,
            z = 176f,
            clearingRadius = 14f,
            maxSlimes = 5,
            spawnRadius = 8.5f,
            maxHP = 90f,
            attackDamage = 24f,
            scaleMultiplier = 1.35f,
            bonusLoot = 2
        }
    };

    [MenuItem("Tools/Farming/Mở Rộng Khu Rừng Phía Bắc (250x250m)")]
    public static void ExpandNorthForestInCurrentScene()
    {
        if (EditorApplication.isPlaying)
        {
            Debug.LogWarning("Vui lòng tắt Play Mode trước khi mở rộng Khu Rừng.");
            return;
        }

        EnsureFolder("Assets", "Materials");
        EnsureFolder("Assets/Materials", "Blockout");

        Material matGrass = CreateOrUpdateLitMat($"{MatFolder}/Mat_Blockout_Grass.mat", new Color(0.28f, 0.56f, 0.24f, 1f), 0.12f);
        Material matPath = CreateOrUpdateLitMat($"{MatFolder}/Mat_Blockout_Path.mat", new Color(0.72f, 0.60f, 0.40f, 1f), 0.10f);
        Material matStone = CreateOrUpdateLitMat($"{MatFolder}/Mat_Blockout_Stone.mat", new Color(0.55f, 0.57f, 0.60f, 1f), 0.18f);
        Material matWood = CreateOrUpdateLitMat($"{MatFolder}/Mat_Blockout_Wood.mat", new Color(0.46f, 0.28f, 0.14f, 1f), 0.15f);

        GameObject envRoot = GameObject.Find("--- ENVIRONMENT ---") ?? new GameObject("--- ENVIRONMENT ---");
        BuildPerimeterFence(envRoot.transform, matWood, matStone);
        BuildNorthForestZoneInternal(matGrass, matPath, matStone, matWood);

        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        EditorSceneManager.SaveOpenScenes();
        AssetDatabase.Refresh();
        Debug.Log("Đã mở rộng map lên 250x250m và tạo Khu Rừng Phía Bắc (--- FOREST_ZONE ---) cùng 4 trại Slime!");
    }

    private static void BuildNorthForestZoneInternal(Material matGrass, Material matPath, Material matStone, Material matWood)
    {
        GameObject envRoot = GameObject.Find("--- ENVIRONMENT ---") ?? new GameObject("--- ENVIRONMENT ---");

        // 1. Mở rộng cánh Tây/Đông cho phần nông trại để tổng map đạt 250x250m (X: -125..125, Z: -50..200)
        Transform oldOuter = envRoot.transform.Find("OuterMeadow_250m");
        if (oldOuter != null)
            Object.DestroyImmediate(oldOuter.gameObject);

        GameObject outerRoot = new GameObject("OuterMeadow_250m");
        outerRoot.transform.SetParent(envRoot.transform, false);
        CreateGroundSlice("Ground_OuterWest", outerRoot.transform, new Vector3(-87.5f, -0.5f, -0.5f), new Vector3(75f, 1f, 99f), matGrass);
        CreateGroundSlice("Ground_OuterEast", outerRoot.transform, new Vector3(87.5f, -0.5f, -0.5f), new Vector3(75f, 1f, 99f), matGrass);

        // Chặn đá & bờ đồi ở ranh giới ngoài 250m (West -123, East +123, South -50)
        CreateCube("OuterRim_West", outerRoot.transform, new Vector3(-123.5f, 2.2f, 0f), new Vector3(3f, 4.8f, 102f), matStone);
        CreateCube("OuterRim_East", outerRoot.transform, new Vector3(123.5f, 2.2f, 0f), new Vector3(3f, 4.8f, 102f), matStone);
        CreateCube("OuterRim_South", outerRoot.transform, new Vector3(0f, 2.2f, -50.5f), new Vector3(250f, 4.8f, 3f), matStone);

        // Mở rộng CloudLayer bao phủ toàn map 250x250m
        Transform cloudTr = envRoot.transform.Find("CloudLayer");
        if (cloudTr != null)
        {
            cloudTr.position = new Vector3(0f, 75f, 75f);
            cloudTr.localScale = new Vector3(280f, 1f, 280f);
        }

        // Đường nối từ khu ruộng phía Bắc ra thẳng Cổng Rừng (0, 49)
        GameObject farmRoot = GameObject.Find("--- FARM_ZONE ---");
        if (farmRoot != null)
        {
            Transform pathsTr = farmRoot.transform.Find("FarmPaths") ?? farmRoot.transform;
            Transform oldGatePath = pathsTr.Find("Path_FarmToForestGate");
            if (oldGatePath != null)
                Object.DestroyImmediate(oldGatePath.gameObject);
            CreateCube("Path_FarmToForestGate", pathsTr, new Vector3(0f, 0.008f, 30f), new Vector3(4.2f, 0.02f, 38f), matPath);
        }

        // 2. Tạo/Làm mới nhóm --- FOREST_ZONE --- (X: -125..125, Z: 49..200 -> 250x151m)
        GameObject forestRoot = GameObject.Find("--- FOREST_ZONE ---");
        if (forestRoot != null)
            Object.DestroyImmediate(forestRoot);
        forestRoot = new GameObject("--- FOREST_ZONE ---");

        Terrain forestTerrain = CreateForestTerrain(forestRoot.transform);

        // 3. Bật GPU Instancing cho toàn bộ material cây, cỏ và đá
        GameObject treePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(TreeV2PrefabPath);
        GameObject grass1 = AssetDatabase.LoadAssetAtPath<GameObject>(GrassPrefab1Path);
        GameObject grass2 = AssetDatabase.LoadAssetAtPath<GameObject>(GrassPrefab2Path);
        GameObject rockPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Rock.prefab");

        EnableInstancingOnPrefabMaterials(treePrefab);
        EnableInstancingOnPrefabMaterials(grass1);
        EnableInstancingOnPrefabMaterials(grass2);
        EnableInstancingOnPrefabMaterials(rockPrefab);
        if (matGrass != null) { matGrass.enableInstancing = true; EditorUtility.SetDirty(matGrass); }
        if (matStone != null) { matStone.enableInstancing = true; EditorUtility.SetDirty(matStone); }

        // 4. Rải 100 cây chặt được (80-120 cây) với xoay Y ngẫu nhiên và scale 0.85-1.3
        ScatterForestTrees(forestRoot.transform, forestTerrain, treePrefab, matWood);

        // 5. Rải cỏ rậm tự nhiên trong rừng
        ScatterForestGrass(forestRoot.transform, forestTerrain, grass1, grass2);

        // 6. Rải đá tự nhiên + vách đá ranh giới quanh khu rừng
        ScatterForestRocks(forestRoot.transform, forestTerrain, rockPrefab, matStone);

        // 7. Bố trí 4 SlimeSpawner tại các bãi đất trống tăng dần độ khó từ cửa rừng vào sâu bên trong
        BuildForestSlimeCamps(forestRoot.transform, forestTerrain);

        // Gỡ SlimeSpawner tạm cũ nằm trong sân nông trại (nếu có) để tránh xung đột với 4 trại rừng
        GameObject oldFarmSpawner = GameObject.Find("SlimeSpawner_NorthForest");
        if (oldFarmSpawner != null)
            Object.DestroyImmediate(oldFarmSpawner);

        // 8. Bake lại NavMesh toàn bản đồ 250x250m (loại trừ vùng nước)
        RebuildFullMapNavMesh(envRoot);
    }

    private static float GetForestTrailCenterX(float worldZ)
    {
        return Mathf.Sin((worldZ - 49f) * 0.042f) * 24f;
    }

    private static float EvaluateForestHeight(float wx, float wz)
    {
        float seamBlend = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((wz - 49f) / 14f));

        // Đồi thấp nhấp nhô tự nhiên
        float hill = (Mathf.PerlinNoise((wx + 310f) * 0.025f, (wz + 120f) * 0.025f) - 0.25f) * 2.6f
                   + (Mathf.PerlinNoise((wx + 720f) * 0.06f, (wz + 440f) * 0.06f) - 0.35f) * 0.8f;
        hill = Mathf.Max(0f, hill) * seamBlend;

        // Hạ dịu dọc con đường mòn uốn lượn
        float trailDist = Mathf.Abs(wx - GetForestTrailCenterX(wz));
        if (trailDist < 8f)
        {
            float pathWeight = Mathf.SmoothStep(0.35f, 1f, Mathf.Clamp01(trailDist / 8f));
            hill *= pathWeight;
        }

        // Làm phẳng nhẹ ở các bãi đất trống đặt trại Slime
        for (int i = 0; i < ForestCamps.Length; i++)
        {
            float dCamp = Vector2.Distance(new Vector2(wx, wz), new Vector2(ForestCamps[i].x, ForestCamps[i].z));
            if (dCamp < ForestCamps[i].clearingRadius + 3f)
            {
                float campWeight = Mathf.SmoothStep(0.25f, 1f, Mathf.Clamp01(dCamp / (ForestCamps[i].clearingRadius + 3f)));
                hill *= campWeight;
            }
        }

        // Đồi bao quanh ranh giới Tây/Đông/Bắc của khu rừng
        float rimDistW = Mathf.Clamp01((-106f - wx) / 19f);
        float rimDistE = Mathf.Clamp01((wx - 106f) / 19f);
        float rimDistN = Mathf.Clamp01((wz - 182f) / 18f);
        float rimFactor = Mathf.Max(rimDistW, Mathf.Max(rimDistE, rimDistN));
        float rimHeight = rimFactor > 0f
            ? (Mathf.SmoothStep(0f, 1f, rimFactor) * 9.5f + Mathf.PerlinNoise(wx * 0.08f, wz * 0.08f) * 2.0f * rimFactor) * seamBlend
            : 0f;

        return Mathf.Clamp(hill + rimHeight, 0f, 18f);
    }

    private static Terrain CreateForestTerrain(Transform parent)
    {
        TerrainData tData = AssetDatabase.LoadAssetAtPath<TerrainData>($"{MatFolder}/ForestTerrainData.asset");
        if (tData == null)
        {
            tData = new TerrainData();
            AssetDatabase.CreateAsset(tData, $"{MatFolder}/ForestTerrainData.asset");
        }

        tData.heightmapResolution = 257;
        tData.alphamapResolution = 256;
        tData.size = new Vector3(250f, 20f, 151f);

        TerrainLayer grassLayer = CreateOrUpdateTerrainLayer(
            $"{MatFolder}/TL_ForestGrass.terrainlayer",
            $"{MatFolder}/Tex_ForestGrass.png",
            new Color(0.28f, 0.56f, 0.24f, 1f),
            new Color(0.24f, 0.49f, 0.20f, 1f));
        TerrainLayer pathLayer = CreateOrUpdateTerrainLayer(
            $"{MatFolder}/TL_ForestPath.terrainlayer",
            $"{MatFolder}/Tex_ForestPath.png",
            new Color(0.72f, 0.60f, 0.40f, 1f),
            new Color(0.60f, 0.48f, 0.31f, 1f));
        TerrainLayer rockLayer = CreateOrUpdateTerrainLayer(
            $"{MatFolder}/TL_ForestRock.terrainlayer",
            $"{MatFolder}/Tex_ForestRock.png",
            new Color(0.45f, 0.47f, 0.49f, 1f),
            new Color(0.35f, 0.36f, 0.38f, 1f));
        tData.terrainLayers = new[] { grassLayer, pathLayer, rockLayer };

        int hRes = tData.heightmapResolution;
        float[,] heights = new float[hRes, hRes];
        float maxHeight = tData.size.y;
        for (int z = 0; z < hRes; z++)
        {
            float wz = 49f + ((float)z / (hRes - 1)) * 151f;
            for (int x = 0; x < hRes; x++)
            {
                float wx = -125f + ((float)x / (hRes - 1)) * 250f;
                heights[z, x] = EvaluateForestHeight(wx, wz) / maxHeight;
            }
        }
        tData.SetHeights(0, 0, heights);

        int aRes = tData.alphamapResolution;
        float[,,] alpha = new float[aRes, aRes, 3];
        for (int z = 0; z < aRes; z++)
        {
            float wz = 49f + ((float)z / (aRes - 1)) * 151f;
            for (int x = 0; x < aRes; x++)
            {
                float wx = -125f + ((float)x / (aRes - 1)) * 250f;
                float trailDist = Mathf.Abs(wx - GetForestTrailCenterX(wz));

                float pathW = 0f;
                if (wz <= 185f)
                    pathW = Mathf.Clamp01(1f - Mathf.InverseLerp(2.8f, 5.4f, trailDist));

                for (int c = 0; c < ForestCamps.Length; c++)
                {
                    float dCamp = Vector2.Distance(new Vector2(wx, wz), new Vector2(ForestCamps[c].x, ForestCamps[c].z));
                    float campDirt = Mathf.Clamp01(1f - Mathf.InverseLerp(ForestCamps[c].clearingRadius * 0.45f, ForestCamps[c].clearingRadius * 0.88f, dCamp));
                    pathW = Mathf.Max(pathW, campDirt * 0.72f);
                }

                float rim = Mathf.Max(
                    Mathf.Clamp01((-108f - wx) / 14f),
                    Mathf.Max(Mathf.Clamp01((wx - 108f) / 14f), Mathf.Clamp01((wz - 183f) / 14f)));
                float rockW = Mathf.SmoothStep(0f, 1f, rim);
                float grassW = Mathf.Max(0.01f, (1f - pathW) * (1f - rockW));
                float sum = grassW + pathW + rockW;

                alpha[z, x, 0] = grassW / sum;
                alpha[z, x, 1] = pathW / sum;
                alpha[z, x, 2] = rockW / sum;
            }
        }
        tData.SetAlphamaps(0, 0, alpha);
        EditorUtility.SetDirty(tData);

        GameObject terrainObj = Terrain.CreateTerrainGameObject(tData);
        terrainObj.name = "ForestTerrain_250x151";
        terrainObj.transform.SetParent(parent, false);
        terrainObj.transform.position = new Vector3(-125f, 0f, 49f);
        terrainObj.layer = 0;

        Terrain terrain = terrainObj.GetComponent<Terrain>();
        terrain.drawInstanced = true;
        return terrain;
    }

    private static TerrainLayer CreateOrUpdateTerrainLayer(string layerPath, string texPath, Color colA, Color colB)
    {
        Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
        if (tex == null)
        {
            tex = new Texture2D(64, 64, TextureFormat.RGBA32, true);
            for (int y = 0; y < 64; y++)
            {
                for (int x = 0; x < 64; x++)
                {
                    float n = Mathf.PerlinNoise(x * 0.18f, y * 0.18f);
                    tex.SetPixel(x, y, Color.Lerp(colA, colB, n));
                }
            }
            tex.Apply();
            System.IO.File.WriteAllBytes(texPath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(texPath, ImportAssetOptions.ForceUpdate);
            tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
        }

        TerrainLayer layer = AssetDatabase.LoadAssetAtPath<TerrainLayer>(layerPath);
        if (layer == null)
        {
            layer = new TerrainLayer();
            AssetDatabase.CreateAsset(layer, layerPath);
        }
        layer.diffuseTexture = tex;
        layer.tileSize = new Vector2(12f, 12f);
        layer.smoothness = 0.08f;
        EditorUtility.SetDirty(layer);
        return layer;
    }

    private static void EnableInstancingOnPrefabMaterials(GameObject prefab)
    {
        if (prefab == null) return;
        Renderer[] renderers = prefab.GetComponentsInChildren<Renderer>(true);
        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i] == null) continue;
            Material[] mats = renderers[i].sharedMaterials;
            for (int m = 0; m < mats.Length; m++)
            {
                if (mats[m] != null && !mats[m].enableInstancing)
                {
                    mats[m].enableInstancing = true;
                    EditorUtility.SetDirty(mats[m]);
                }
            }
        }
    }

    private static void ScatterForestTrees(Transform forestRoot, Terrain forestTerrain, GameObject treePrefab, Material matWood)
    {
        GameObject treesRoot = new GameObject("ForestTrees");
        treesRoot.transform.SetParent(forestRoot, false);

        GameObject woodLogPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/WoodLog.prefab");
        ItemData woodItem = AssetDatabase.LoadAssetAtPath<ItemData>("Assets/Items/Item_Wood.asset");
        GameObject chipVfx = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/WoodChipVFX.prefab");
        GameObject leafVfx = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/LeafFallVFX.prefab");

        List<Vector2> placedXZ = new List<Vector2>();
        System.Random rng = new System.Random(20261203);
        int targetCount = 100;
        int attempts = 0;

        while (placedXZ.Count < targetCount && attempts < 4500)
        {
            attempts++;
            float wx = -102f + (float)rng.NextDouble() * 204f;
            float wz = 56f + (float)rng.NextDouble() * 126f;

            if (Mathf.Abs(wx - GetForestTrailCenterX(wz)) < 5.2f)
                continue;
            if (wz < 62f && Mathf.Abs(wx) < 8f)
                continue;
            if (IsInsideAnyForestCamp(wx, wz, 1.5f))
                continue;

            bool tooClose = false;
            Vector2 cand = new Vector2(wx, wz);
            for (int i = 0; i < placedXZ.Count; i++)
            {
                if (Vector2.Distance(cand, placedXZ[i]) < 6.8f)
                {
                    tooClose = true;
                    break;
                }
            }
            if (tooClose) continue;

            placedXZ.Add(cand);
            float wy = forestTerrain != null ? forestTerrain.SampleHeight(new Vector3(wx, 0f, wz)) + forestTerrain.transform.position.y : 0f;

            GameObject tree = treePrefab != null
                ? (GameObject)PrefabUtility.InstantiatePrefab(treePrefab, treesRoot.transform)
                : new GameObject();
            tree.name = $"Forest_Tree_{placedXZ.Count:000}";
            tree.transform.position = new Vector3(wx, wy, wz);
            tree.transform.rotation = Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f);
            float scale = 0.85f + (float)rng.NextDouble() * 0.45f; // 0.85 .. 1.30
            tree.transform.localScale = Vector3.one * scale;

            if (treePrefab == null)
                CreateCube("Trunk", tree.transform, new Vector3(0f, 2f, 0f), new Vector3(0.7f, 4f, 0.7f), matWood, true);

            if (tree.GetComponentInChildren<Collider>() == null)
            {
                CapsuleCollider col = tree.AddComponent<CapsuleCollider>();
                col.center = new Vector3(0f, 3f, 0f);
                col.radius = 0.35f;
                col.height = 6f;
            }

            FallingTree ft = tree.GetComponent<FallingTree>();
            if (ft == null) ft = tree.AddComponent<FallingTree>();
            ft.maxHealth = 3;
            ft.canRespawn = true;
            ft.respawnTime = 60f;
            ft.regrowDuration = 1.5f;
            ft.minWoodDrop = 2;
            ft.maxWoodDrop = 3;
            ft.woodLogPrefab = woodLogPrefab;
            ft.woodItemData = woodItem;
            ft.woodChipVFX = chipVfx;
            ft.leafFallVFX = leafVfx;
            EditorUtility.SetDirty(ft);
        }
    }

    private static void ScatterForestGrass(Transform forestRoot, Terrain forestTerrain, GameObject grass1, GameObject grass2)
    {
        if (grass1 == null && grass2 == null) return;

        GameObject grassRoot = new GameObject("ForestGrass");
        grassRoot.transform.SetParent(forestRoot, false);

        float scale1 = ComputeTargetGrassScale(grass1, 0.62f);
        float scale2 = ComputeTargetGrassScale(grass2, 0.68f);

        System.Random rng = new System.Random(20261204);
        int spawned = 0;
        int attempts = 0;

        while (spawned < 320 && attempts < 4000)
        {
            attempts++;
            float wx = -108f + (float)rng.NextDouble() * 216f;
            float wz = 52f + (float)rng.NextDouble() * 136f;

            if (Mathf.Abs(wx - GetForestTrailCenterX(wz)) < 3.4f)
                continue;
            if (IsInsideAnyForestCamp(wx, wz, -3.5f))
                continue;

            bool useSecond = (grass2 != null) && (grass1 == null || rng.NextDouble() > 0.45);
            GameObject prefab = useSecond ? grass2 : grass1;
            float baseScale = useSecond ? scale2 : scale1;
            float wy = forestTerrain != null ? forestTerrain.SampleHeight(new Vector3(wx, 0f, wz)) + forestTerrain.transform.position.y : 0f;

            GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, grassRoot.transform);
            inst.name = $"ForestGrass_{++spawned:000}";
            inst.transform.position = new Vector3(wx, wy, wz);
            inst.transform.rotation = Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f);
            inst.transform.localScale = Vector3.one * (baseScale * (0.85f + (float)rng.NextDouble() * 0.5f));

            Collider[] cols = inst.GetComponentsInChildren<Collider>(true);
            for (int c = 0; c < cols.Length; c++)
                Object.DestroyImmediate(cols[c]);
        }
    }

    private static void ScatterForestRocks(Transform forestRoot, Terrain forestTerrain, GameObject rockPrefab, Material matStone)
    {
        GameObject rocksRoot = new GameObject("ForestRocks");
        rocksRoot.transform.SetParent(forestRoot, false);

        System.Random rng = new System.Random(20261205);
        int index = 0;

        // Vòng đá tự nhiên dọc ranh giới Tây, Đông, Bắc
        for (float z = 54f; z <= 192f; z += 14f)
        {
            SpawnForestRock(rocksRoot.transform, forestTerrain, rockPrefab, matStone, -112f + (float)(rng.NextDouble() - 0.5) * 5f, z, 2.2f + (float)rng.NextDouble() * 1.8f, rng, ++index);
            SpawnForestRock(rocksRoot.transform, forestTerrain, rockPrefab, matStone, 112f + (float)(rng.NextDouble() - 0.5) * 5f, z, 2.2f + (float)rng.NextDouble() * 1.8f, rng, ++index);
        }
        for (float x = -104f; x <= 104f; x += 14f)
        {
            SpawnForestRock(rocksRoot.transform, forestTerrain, rockPrefab, matStone, x, 190f + (float)(rng.NextDouble() - 0.5) * 5f, 2.4f + (float)rng.NextDouble() * 1.9f, rng, ++index);
        }

        // Đá trang trí rải rác trong rừng (tránh đường mòn & bãi trại)
        int decorCount = 0;
        int attempts = 0;
        while (decorCount < 20 && attempts < 400)
        {
            attempts++;
            float wx = -96f + (float)rng.NextDouble() * 192f;
            float wz = 58f + (float)rng.NextDouble() * 120f;
            if (Mathf.Abs(wx - GetForestTrailCenterX(wz)) < 6.5f) continue;
            if (IsInsideAnyForestCamp(wx, wz, 2f)) continue;

            SpawnForestRock(rocksRoot.transform, forestTerrain, rockPrefab, matStone, wx, wz, 1.0f + (float)rng.NextDouble() * 1.1f, rng, ++index);
            decorCount++;
        }
    }

    private static void SpawnForestRock(
        Transform parent,
        Terrain terrain,
        GameObject rockPrefab,
        Material matStone,
        float wx,
        float wz,
        float scale,
        System.Random rng,
        int index)
    {
        float wy = terrain != null ? terrain.SampleHeight(new Vector3(wx, 0f, wz)) + terrain.transform.position.y : 0f;
        GameObject rock;
        if (rockPrefab != null)
        {
            rock = (GameObject)PrefabUtility.InstantiatePrefab(rockPrefab, parent);
        }
        else
        {
            rock = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            rock.GetComponent<Renderer>().sharedMaterial = matStone;
        }
        rock.name = $"ForestRock_{index:000}";
        rock.transform.position = new Vector3(wx, wy + scale * 0.2f, wz);
        rock.transform.rotation = Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f);
        rock.transform.localScale = Vector3.one * scale;
    }

    private static void BuildForestSlimeCamps(Transform forestRoot, Terrain forestTerrain)
    {
        GameObject campsRoot = new GameObject("ForestSlimeCamps");
        campsRoot.transform.SetParent(forestRoot, false);

        GameObject slimePrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Slime.prefab");

        for (int i = 0; i < ForestCamps.Length; i++)
        {
            ForestCampSpec spec = ForestCamps[i];
            float wy = forestTerrain != null ? forestTerrain.SampleHeight(new Vector3(spec.x, 0f, spec.z)) + forestTerrain.transform.position.y : 0f;

            GameObject campObj = new GameObject(spec.name);
            campObj.transform.SetParent(campsRoot.transform, false);
            campObj.transform.position = new Vector3(spec.x, wy, spec.z);

            SlimeSpawner spawner = campObj.AddComponent<SlimeSpawner>();
            spawner.campLabel = $"Camp{i + 1}_Slime";
            spawner.slimePrefab = slimePrefab;
            spawner.maxSlimes = spec.maxSlimes;
            spawner.spawnRadius = spec.spawnRadius;
            spawner.respawnDelay = 45f;
            spawner.spawnHeightOffset = 0.45f;
            spawner.spawnInitialBatchOnStart = true;
            spawner.overrideEnemyStats = true;
            spawner.enemyMaxHP = spec.maxHP;
            spawner.enemyAttackDamage = spec.attackDamage;
            spawner.enemyScaleMultiplier = spec.scaleMultiplier;
            spawner.bonusLootMaxAmount = spec.bonusLoot;
            EditorUtility.SetDirty(spawner);
        }
    }

    private static bool IsInsideAnyForestCamp(float wx, float wz, float extraPadding)
    {
        for (int i = 0; i < ForestCamps.Length; i++)
        {
            if (Vector2.Distance(new Vector2(wx, wz), new Vector2(ForestCamps[i].x, ForestCamps[i].z)) < ForestCamps[i].clearingRadius + extraPadding)
                return true;
        }
        return false;
    }

    private static void RebuildFullMapNavMesh(GameObject envRoot)
    {
        // Gỡ NavMeshSurface cũ trên Ground_100x100 nếu có
        GameObject oldGround = GameObject.Find("Ground_100x100");
        if (oldGround != null)
        {
            NavMeshSurface oldSurface = oldGround.GetComponent<NavMeshSurface>();
            if (oldSurface != null)
                Object.DestroyImmediate(oldSurface);
        }

        // Đánh dấu vùng nước không đi bộ được cho NavMesh
        GameObject waterRoot = GameObject.Find("--- WATER ---");
        if (waterRoot != null)
        {
            foreach (string waterName in new[] { "WaterLake_15x20", "WaterBed_15x20" })
            {
                Transform wt = waterRoot.transform.Find(waterName);
                if (wt != null)
                {
                    NavMeshModifier mod = wt.GetComponent<NavMeshModifier>();
                    if (mod == null) mod = wt.gameObject.AddComponent<NavMeshModifier>();
                    mod.overrideArea = true;
                    mod.area = 1; // Not Walkable
                    EditorUtility.SetDirty(mod);
                }
            }
        }

        NavMeshSurface surface = envRoot.GetComponent<NavMeshSurface>();
        if (surface == null) surface = envRoot.AddComponent<NavMeshSurface>();
        surface.collectObjects = CollectObjects.All;
        surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
        surface.BuildNavMesh();
        EditorUtility.SetDirty(surface);
    }
}
