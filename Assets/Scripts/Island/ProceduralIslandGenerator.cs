using System;
using System.Collections.Generic;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Bộ sinh Địa Hình Đảo 3D Ngẫu Nhiên theo Seed & 4 Quần Xã (kiểu Petit Planet):
/// - Đảo rộng rãi (260x260m, đường kính đất liền ~190m) với đồi cỏ, bãi cát, mỏ đá, rừng cây & bờ biển hữu cơ
/// - Dùng đúng URP Terrain Shader (Mat_ForestTerrainSnow / URP Terrain Lit) & Advanced Ocean Water
/// - Tự bake NavMeshSurface runtime để mọi sinh vật di chuyển mượt không báo lỗi NavMesh
/// - Rải Cây thật (chặt được), Đá/Mỏ Quặng, Cỏ Anime, Tinh thể & Đồ bãi biển theo Seed.
/// </summary>
public class ProceduralIslandGenerator : MonoBehaviour
{
    public static ProceduralIslandGenerator Instance { get; private set; }

    [Header("Hồ sơ Đảo hiện tại")]
    public IslandProfile activeProfile = new IslandProfile();
    public bool generateOnAwake = true;

    [Header("Kích thước & Địa hình Đảo")]
    public float islandSize = 420f;
    public float maxTerrainHeight = 32f;
    public float waterLevel = 4.2f;
    public int heightmapResolution = 513;
    public int alphamapResolution = 512;

    [Header("Shader & Material chuẩn của dự án (tự gán bởi Editor Tool)")]
    public Material terrainMaterialTemplate;
    public Material oceanMaterial;
    public TerrainLayer sandLayerTemplate;
    public TerrainLayer grassLayerTemplate;
    public TerrainLayer rockLayerTemplate;

    [Header("Prefab Môi Trường có sẵn Material/Shader chuẩn")]
    public GameObject treePrefabA;
    public GameObject treePrefabB;
    public GameObject palmTreePrefab;
    public GameObject rockPrefab;
    public GameObject grassTuftPrefab;
    public GameObject[] beachForagePrefabs;

    [Header("Dữ liệu Vật phẩm rơi")]
    public ItemData woodItemData;
    public ItemData copperOreItem;
    public ItemData ironOreItem;
    public ItemData silverOreItem;
    public ItemData mythrilOreItem;
    public ItemData stoneItem;

    [Header("Số lượng Tài nguyên rải trên Đảo")]
    [Range(30, 260)] public int treeCount = 145;
    [Range(20, 120)] public int oreNodeCount = 58;
    [Range(20, 160)] public int grassClusterCount = 95;
    [Range(15, 90)] public int beachForageCount = 48;
    [Range(0, 50)] public int crystalSpireCount = 24;

    public Terrain GeneratedTerrain { get; private set; }
    public Vector3 HomesteadCenter { get; private set; }
    public Vector3 MarketCenter { get; private set; }
    public Vector3 DockPosition { get; private set; }
    public Vector2 DockDirection { get; private set; } = new Vector2(0f, -1f);
    public bool IsGenerated { get; private set; }

    public bool IsWildIsletMode { get; private set; }
    public event Action<IslandProfile> OnIslandGenerated;

    private GameObject generatedPropsRoot;
    private GameObject oceanObject;
    private NavMeshSurface runtimeNavSurface;
    private readonly List<UnityEngine.Object> runtimeOwnedAssets = new List<UnityEngine.Object>();
    private readonly Dictionary<string, GameObject> cachedHomeLandmarks = new Dictionary<string, GameObject>();

    private static readonly string[] HomeLandmarkNames =
    {
        "--- STRUCTURES ---",
        "Bed",
        "CraftingBench_Farm",
        "WoodenChest_Farm",
        "FarmCookingStation",
        "FarmSlimeSanctuary"
    };

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        if (SceneBootContext.TryGetIslandProfile(out IslandProfile bootProfile))
            activeProfile = bootProfile.Clone();
        else if (activeProfile == null || activeProfile.islandSeed == 0)
            activeProfile = new IslandProfile
            {
                islandName = "Đảo Slime Xanh",
                islandSeed = IslandProfile.GenerateRandomSeed(),
                biome = IslandBiome.Meadow
            };

        if (generateOnAwake)
            GenerateIsland(activeProfile);
    }

    void Start()
    {
        if (IsGenerated)
        {
            string msg = $"Chào mừng đến {activeProfile.islandName} ({IslandProfile.GetBiomeDisplayName(activeProfile.biome)} • Seed #{activeProfile.islandSeed})";
            if (PauseSettingsUI.Instance != null)
                PauseSettingsUI.Instance.ShowToast(msg);
            else if (PlayerHUDController.Instance != null)
                PlayerHUDController.Instance.ShowWarning(msg);
        }
    }

    void OnDestroy()
    {
        CleanupRuntimeAssets();
        if (Instance == this) Instance = null;
    }

    /// <summary>
    /// HLSL-style smoothstep(edge0, edge1, x) trả về [0..1] (khác với Mathf.SmoothStep của Unity!).
    /// </summary>
    private static float SmoothRange(float edge0, float edge1, float x)
    {
        float t = Mathf.InverseLerp(edge0, edge1, x);
        return t * t * (3f - 2f * t);
    }

    public void GenerateIsland(IslandProfile profile, bool isWildIslet = false)
    {
        if (profile == null) profile = new IslandProfile();
        activeProfile = profile.Clone();
        if (activeProfile.islandSeed == 0)
            activeProfile.islandSeed = IslandProfile.GenerateRandomSeed();

        IsWildIsletMode = isWildIslet;
        CacheHomeLandmarksOnce();
        SetHomeLandmarksActive(!isWildIslet);

        CleanupGeneratedWorld();
        System.Random rng = new System.Random(activeProfile.islandSeed);

        // Chọn hướng Quảng Trường Làng & Cầu Cảng bãi biển dựa trên Seed
        float dockAngleDeg = Mathf.Lerp(140f, 220f, (float)rng.NextDouble());
        float dockAngleRad = dockAngleDeg * Mathf.Deg2Rad;
        Vector2 dockDir = new Vector2(Mathf.Sin(dockAngleRad), Mathf.Cos(dockAngleRad)).normalized;
        DockDirection = dockDir;

        HomesteadCenter = new Vector3(0f, 0f, 0f);
        MarketCenter = new Vector3(dockDir.x * 68f, 0f, dockDir.y * 68f);
        DockPosition = new Vector3(dockDir.x * 145f, waterLevel + 0.92f, dockDir.y * 145f);

        // 1. Tạo TerrainData & Heightmap 260x260m
        BuildProceduralTerrain(rng, dockDir);

        // 2. Tạo Đại Dương lưới mịn 64x64 (uốn cong mượt theo đường chân trời Petit Planet!)
        BuildOceanSurface();

        // 3. Dựng Cầu Cảng gỗ + Con Thuyền Sao 3D (StarseaDockInteract)
        BuildCoastalDock(dockDir);

        // 4. Đặt các Công trình Đảo Nhà (hoặc đưa Player lên Cầu Cảng Tiểu Đảo Hoang)
        if (!isWildIslet)
            RepositionCoreLandmarks(dockDir);
        else
            PlacePlayerAtWildIsletDock(dockDir);

        // 5. Rải Cây (chặt được), Đá/Mỏ Quặng, Cỏ Anime, Tinh thể, Đồ bãi biển (+ Rương Kho Báu nếu là Đảo Hoang)
        PopulateIslandNature(rng);
        if (isWildIslet)
            SpawnWildIsletTreasure(rng);

        // 6. Bake NavMesh runtime trên địa hình mới để Slime di chuyển chuẩn 100%
        BuildRuntimeNavMesh();

        IsGenerated = true;

        WorldMapUIController mapUI = WorldMapUIController.Instance != null
            ? WorldMapUIController.Instance
            : FindAnyObjectByType<WorldMapUIController>(FindObjectsInactive.Include);
        if (mapUI != null)
            mapUI.DiscoverWorldLandmarks();

        OnIslandGenerated?.Invoke(activeProfile);
        Debug.Log($"[ProceduralIsland] Đã sinh xong '{activeProfile.islandName}' (Biome={activeProfile.biome}, Seed={activeProfile.islandSeed}, WildIslet={isWildIslet}).");
    }

    private void CacheHomeLandmarksOnce()
    {
        for (int i = 0; i < HomeLandmarkNames.Length; i++)
        {
            string n = HomeLandmarkNames[i];
            if (!cachedHomeLandmarks.ContainsKey(n) || cachedHomeLandmarks[n] == null)
            {
                GameObject go = GameObject.Find(n);
                if (go != null) cachedHomeLandmarks[n] = go;
            }
        }
    }

    private void SetHomeLandmarksActive(bool active)
    {
        foreach (var kv in cachedHomeLandmarks)
        {
            if (kv.Value != null)
                kv.Value.SetActive(active);
        }
    }

    private void PlacePlayerAtWildIsletDock(Vector2 dockDir)
    {
        ThirdPersonMovement player = FindAnyObjectByType<ThirdPersonMovement>();
        if (player == null) return;

        Vector3 spawn = DockPosition - new Vector3(dockDir.x, 0f, dockDir.y) * 5.2f;
        spawn.y = Mathf.Max(waterLevel + 1.35f, SampleHeightAt(spawn) + 0.6f);
        CharacterController cc = player.GetComponent<CharacterController>();
        if (cc != null) cc.enabled = false;
        player.transform.position = spawn;
        player.transform.rotation = Quaternion.LookRotation(new Vector3(-dockDir.x, 0f, -dockDir.y), Vector3.up);
        if (cc != null) cc.enabled = true;
    }

    private void SpawnWildIsletTreasure(System.Random rng)
    {
        for (int attempt = 0; attempt < 40; attempt++)
        {
            Vector3 pos = PickRandomIslandPoint(rng, 0.34f);
            float h = SampleHeightAt(pos);
            if (h < waterLevel + 3.2f) continue;

            GameObject chestGo = new GameObject("WildIsletTreasureChest");
            chestGo.transform.SetParent(generatedPropsRoot.transform, false);
            chestGo.transform.position = new Vector3(pos.x, h, pos.z);
            chestGo.transform.rotation = Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f);
            IsletTreasureChest chest = chestGo.AddComponent<IsletTreasureChest>();
            chest.isletBiome = activeProfile.biome;
            return;
        }
    }

    public float SampleHeightAt(Vector3 worldPos)
    {
        if (GeneratedTerrain != null)
            return GeneratedTerrain.SampleHeight(worldPos) + GeneratedTerrain.transform.position.y;
        return waterLevel + 3f;
    }

    public bool IsPositionOnWalkableLand(Vector3 worldPos, float minHeightAboveWater = 0.6f)
    {
        float half = islandSize * 0.47f;
        if (Mathf.Abs(worldPos.x) > half || Mathf.Abs(worldPos.z) > half) return false;
        return SampleHeightAt(worldPos) >= waterLevel + minHeightAboveWater;
    }

    public bool IsInsideSafePlaza(Vector3 worldPos, float extraMargin = 0f)
    {
        float dHome = Vector2.Distance(new Vector2(worldPos.x, worldPos.z), new Vector2(HomesteadCenter.x, HomesteadCenter.z));
        if (dHome < 28f + extraMargin) return true;

        float dMarket = Vector2.Distance(new Vector2(worldPos.x, worldPos.z), new Vector2(MarketCenter.x, MarketCenter.z));
        if (dMarket < 20f + extraMargin) return true;

        // Giữ thoáng hành lang lối đi cát từ Quảng Trường xuống Cầu Cảng
        Vector2 rel = new Vector2(worldPos.x, worldPos.z);
        float along = Vector2.Dot(rel, DockDirection);
        float perp = Mathf.Abs(Vector2.Dot(rel, new Vector2(-DockDirection.y, DockDirection.x)));
        if (along > 54f && along < 185f && perp < 11f + extraMargin) return true;

        return false;
    }

    private void BuildProceduralTerrain(System.Random rng, Vector2 dockDir)
    {
        TerrainData td = new TerrainData();
        td.heightmapResolution = heightmapResolution;
        td.alphamapResolution = alphamapResolution;
        td.size = new Vector3(islandSize, maxTerrainHeight, islandSize);
        runtimeOwnedAssets.Add(td);

        float offsetX = (float)rng.NextDouble() * 1000f;
        float offsetZ = (float)rng.NextDouble() * 1000f;
        float shapeSeed = (float)rng.NextDouble() * 500f;

        float[,] heights = new float[heightmapResolution, heightmapResolution];
        float half = islandSize * 0.5f;

        float biomeHillAmp = activeProfile.biome switch
        {
            IslandBiome.Tropical => 0.72f,
            IslandBiome.Crystal => 1.30f,
            IslandBiome.Frost => 1.12f,
            _ => 0.95f
        };

        float homesteadH = waterLevel + 6.8f; // 11.0m — đỉnh vòm tiểu hành tinh nhẹ, nhìn xuống toàn đảo & biển 360°!
        float marketH = waterLevel + 3.2f;    // 7.4m — quảng trường làng ven biển bằng phẳng

        for (int z = 0; z < heightmapResolution; z++)
        {
            float wz = ((float)z / (heightmapResolution - 1)) * islandSize - half;
            for (int x = 0; x < heightmapResolution; x++)
            {
                float wx = ((float)x / (heightmapResolution - 1)) * islandSize - half;

                float distNorm = Mathf.Sqrt(wx * wx + wz * wz) / (islandSize * 0.44f);
                float angle = Mathf.Atan2(wz, wx);

                // Đường bờ biển hữu cơ rộng rãi (đường kính đất liền ~315-345m, có vịnh cát & bán đảo)
                float coastWarp = (Mathf.PerlinNoise(Mathf.Cos(angle) * 1.6f + shapeSeed, Mathf.Sin(angle) * 1.6f + shapeSeed) - 0.5f) * 0.24f;
                float effectiveDist = distNorm + coastWarp;

                // Nội địa đồi cỏ (0..0.72) -> Thềm bãi biển cát vàng thoai thoải (0.68..0.90) -> Đáy biển sâu (0.90..1.05)
                float inlandMask = 1f - SmoothRange(0.58f, 0.78f, effectiveDist);
                float beachShelfMask = 1f - SmoothRange(0.84f, 1.03f, effectiveDist);

                // Độ vòm tự nhiên hình tiểu hành tinh 3D thật
                float planetDome = (1f - SmoothRange(0.15f, 0.85f, distNorm)) * 5.6f;

                // Đồi cỏ, cao nguyên mỏ đá & thung lũng tự nhiên
                float n1 = Mathf.PerlinNoise((wx + offsetX) * 0.011f, (wz + offsetZ) * 0.011f);
                float n2 = Mathf.PerlinNoise((wx + offsetX) * 0.028f, (wz + offsetZ) * 0.028f) * 0.38f;
                float n3 = Mathf.PerlinNoise((wx + offsetX) * 0.068f, (wz + offsetZ) * 0.068f) * 0.14f;
                float ridge = (n1 + n2 + n3) / 1.52f;

                // Chiều cao thềm bãi cát ven biển (rộng 22-35m bao quanh đảo, rất êm để dạo biển & nhặt vỏ sò!)
                float beachSlopeT = 1f - SmoothRange(0.70f, 0.92f, effectiveDist);
                float beachTargetH = Mathf.Lerp(waterLevel - 2.4f, waterLevel + 1.85f, beachShelfMask * Mathf.Lerp(0.42f, 1f, beachSlopeT));
                float inlandTargetH = waterLevel + 2.4f + planetDome + ridge * 11.5f * biomeHillAmp;
                float rawWorldH = Mathf.Lerp(beachTargetH, inlandTargetH, inlandMask);

                // Làm phẳng mượt khu Homestead (tâm đảo, rộng rãi cho nhà + sân + ruộng lớn)
                float dHome = Vector2.Distance(new Vector2(wx, wz), new Vector2(HomesteadCenter.x, HomesteadCenter.z));
                float homeBlend = 1f - SmoothRange(22f, 40f, dHome);
                rawWorldH = Mathf.Lerp(rawWorldH, homesteadH, homeBlend);

                // Làm phẳng mượt Quảng Trường Làng ven biển (đủ rộng cho toàn bộ cư dân dựng sạp)
                float dMarket = Vector2.Distance(new Vector2(wx, wz), new Vector2(MarketCenter.x, MarketCenter.z));
                float marketBlend = 1f - SmoothRange(19f, 32f, dMarket);
                rawWorldH = Mathf.Lerp(rawWorldH, marketH, marketBlend);

                // Bãi cát vịnh biển thoai thoải nối từ Quảng Trường Làng ra Cầu Cảng & vùng nước sâu cho thuyền neo
                Vector2 rel = new Vector2(wx, wz);
                float along = Vector2.Dot(rel, dockDir);
                float perp = Mathf.Abs(Vector2.Dot(rel, new Vector2(-dockDir.y, dockDir.x)));
                if (along > 74f && along < 192f && perp < 24f)
                {
                    float dockSlopeT = SmoothRange(80f, 162f, along);
                    float targetDockH = Mathf.Lerp(marketH, waterLevel - 2.8f, dockSlopeT);
                    float corridorWeight = 1f - SmoothRange(10f, 24f, perp);
                    rawWorldH = Mathf.Lerp(rawWorldH, targetDockH, corridorWeight * 0.94f);
                }

                heights[z, x] = Mathf.Clamp01(rawWorldH / maxTerrainHeight);
            }
        }

        td.SetHeights(0, 0, heights);
        ApplyBiomeTerrainLayers(td);

        GameObject terrainGo = Terrain.CreateTerrainGameObject(td);
        terrainGo.name = $"ProceduralTerrain_{activeProfile.biome}";
        terrainGo.transform.SetParent(transform, false);
        terrainGo.transform.position = new Vector3(-half, 0f, -half);
        terrainGo.layer = 0;

        GeneratedTerrain = terrainGo.GetComponent<Terrain>();
        GeneratedTerrain.drawInstanced = false;

        // Áp dụng đúng URP Terrain Material (không bao giờ rơi về Built-in pink/nhựa!)
        if (terrainMaterialTemplate != null)
        {
            GeneratedTerrain.materialTemplate = terrainMaterialTemplate;
        }
        else
        {
            Shader urpTerrainShader = Shader.Find("Universal Render Pipeline/Terrain/Lit");
            if (urpTerrainShader != null)
            {
                Material urpMat = new Material(urpTerrainShader);
                GeneratedTerrain.materialTemplate = urpMat;
                runtimeOwnedAssets.Add(urpMat);
            }
        }

        TerrainCollider tc = terrainGo.GetComponent<TerrainCollider>();
        if (tc != null) tc.terrainData = td;

        HomesteadCenter = new Vector3(HomesteadCenter.x, SampleHeightAt(HomesteadCenter), HomesteadCenter.z);
        MarketCenter = new Vector3(MarketCenter.x, SampleHeightAt(MarketCenter), MarketCenter.z);
    }

    private void ApplyBiomeTerrainLayers(TerrainData td)
    {
        GetBiomeColors(activeProfile.biome, out Color sandCol, out Color mainCol, out Color rockCol);

        // Layer Cát Bãi Biển luôn sinh texture cát gợn sóng vàng ấm thật (KHÔNG dùng texture đất nâu đường mòn!)
        TerrainLayer lSand = CreateBeachSandTerrainLayer("Layer_BeachSand", sandCol, 7f);
        TerrainLayer lMain = CreateBiomeTerrainLayer("Layer_Main", grassLayerTemplate, mainCol, 0.07f, 10f);
        TerrainLayer lRock = CreateBiomeTerrainLayer("Layer_Rock", rockLayerTemplate, rockCol, 0.09f, 12f);

        td.terrainLayers = new[] { lSand, lMain, lRock };

        int res = td.alphamapResolution;
        float[,,] alpha = new float[res, res, 3];

        for (int z = 0; z < res; z++)
        {
            float nz = (float)z / (res - 1);
            for (int x = 0; x < res; x++)
            {
                float nx = (float)x / (res - 1);

                float h = td.GetInterpolatedHeight(nx, nz);
                float steep = td.GetSteepness(nx, nz);

                // Bãi cát vàng rộng rãi bao quanh toàn bộ bờ biển (từ đáy biển lên tận waterLevel + 3.0m!)
                float sandW = 1f - SmoothRange(waterLevel + 1.45f, waterLevel + 3.15f, h);
                // Đá trên vách dốc & đỉnh đồi mỏ quặng
                float rockW = Mathf.Clamp01(SmoothRange(20f, 35f, steep) + SmoothRange(waterLevel + 11.5f, waterLevel + 16.5f, h) * 0.85f);
                // Nền cỏ / tuyết / pha lê chính
                float mainW = Mathf.Max(0.02f, 1f - Mathf.Max(sandW, rockW));

                float sum = sandW + mainW + rockW;
                alpha[z, x, 0] = sandW / sum;
                alpha[z, x, 1] = mainW / sum;
                alpha[z, x, 2] = rockW / sum;
            }
        }

        td.SetAlphamaps(0, 0, alpha);
    }

    private TerrainLayer CreateBeachSandTerrainLayer(string layerName, Color sandTint, float tileSize)
    {
        const int texSize = 128;
        Texture2D tex = new Texture2D(texSize, texSize, TextureFormat.RGBA32, true);
        tex.name = layerName + "_Tex";
        tex.wrapMode = TextureWrapMode.Repeat;

        Color[] pixels = new Color[texSize * texSize];
        for (int y = 0; y < texSize; y++)
        {
            float v = (float)y / texSize * Mathf.PI * 2f;
            for (int x = 0; x < texSize; x++)
            {
                float u = (float)x / texSize * Mathf.PI * 2f;
                // Gợn sóng cát biển nhẹ nhàng + hạt cát lấp lánh dưới nắng
                float ripple = Mathf.Sin(v * 5f + Mathf.Sin(u * 2f) * 1.4f) * 0.035f;
                float grain = (Mathf.PerlinNoise(x * 0.55f, y * 0.55f) - 0.5f) * 0.075f;
                float sparkle = Mathf.PerlinNoise(x * 1.3f + 37f, y * 1.3f + 19f) > 0.83f ? 0.055f : 0f;
                float delta = ripple + grain + sparkle;

                pixels[y * texSize + x] = new Color(
                    Mathf.Clamp01(sandTint.r + delta),
                    Mathf.Clamp01(sandTint.g + delta * 0.92f),
                    Mathf.Clamp01(sandTint.b + delta * 0.78f),
                    1f);
            }
        }
        tex.SetPixels(pixels);
        tex.Apply(true);
        runtimeOwnedAssets.Add(tex);

        TerrainLayer layer = new TerrainLayer
        {
            name = layerName,
            diffuseTexture = tex,
            tileSize = new Vector2(tileSize, tileSize),
            smoothness = 0.08f,
            metallic = 0f,
            specular = Color.black
        };
        runtimeOwnedAssets.Add(layer);
        return layer;
    }

    private TerrainLayer CreateBiomeTerrainLayer(string layerName, TerrainLayer template, Color tintColor, float noiseVariance, float tileSize)
    {
        // Nếu là Đảo Thảo Nguyên và có TerrainLayer vẽ tay của dự án -> dùng trực tiếp Texture vẽ tay cực đẹp!
        if (template != null && template.diffuseTexture != null && activeProfile.biome == IslandBiome.Meadow)
        {
            TerrainLayer copy = new TerrainLayer
            {
                name = layerName,
                diffuseTexture = template.diffuseTexture,
                normalMapTexture = template.normalMapTexture,
                tileSize = template.tileSize.sqrMagnitude > 0.1f ? template.tileSize : new Vector2(tileSize, tileSize),
                smoothness = 0.04f,
                metallic = 0f,
                specular = Color.black
            };
            runtimeOwnedAssets.Add(copy);
            return copy;
        }

        const int texSize = 128;
        Texture2D tex = new Texture2D(texSize, texSize, TextureFormat.RGBA32, true);
        tex.name = layerName + "_Tex";
        tex.wrapMode = TextureWrapMode.Repeat;

        Color[] pixels = new Color[texSize * texSize];
        for (int y = 0; y < texSize; y++)
        {
            for (int x = 0; x < texSize; x++)
            {
                float n = Mathf.PerlinNoise(x * 0.16f, y * 0.16f) * 0.65f + Mathf.PerlinNoise(x * 0.38f, y * 0.38f) * 0.35f;
                float delta = (n - 0.5f) * 2f * noiseVariance;
                pixels[y * texSize + x] = new Color(
                    Mathf.Clamp01(tintColor.r + delta),
                    Mathf.Clamp01(tintColor.g + delta),
                    Mathf.Clamp01(tintColor.b + delta),
                    1f);
            }
        }
        tex.SetPixels(pixels);
        tex.Apply(true);
        runtimeOwnedAssets.Add(tex);

        TerrainLayer layer = new TerrainLayer
        {
            name = layerName,
            diffuseTexture = tex,
            tileSize = new Vector2(tileSize, tileSize),
            smoothness = activeProfile.biome == IslandBiome.Frost ? 0.18f : 0.04f,
            metallic = 0f,
            specular = Color.black
        };
        runtimeOwnedAssets.Add(layer);
        return layer;
    }

    private void BuildOceanSurface()
    {
        // Dùng lưới 64x64 chia mịn để mặt đại dương uốn cong mượt mà theo hiệu ứng Tiểu Hành Tinh Petit Planet!
        oceanObject = new GameObject("ProceduralIslandOcean", typeof(MeshFilter), typeof(MeshRenderer));
        oceanObject.transform.SetParent(transform, false);
        oceanObject.transform.position = new Vector3(0f, waterLevel, 0f);

        float oceanExtent = islandSize * 2.4f;
        Mesh oceanMesh = CreateSubdividedPlaneMesh(oceanExtent, 64);
        oceanObject.GetComponent<MeshFilter>().sharedMesh = oceanMesh;
        runtimeOwnedAssets.Add(oceanMesh);

        int waterLayer = LayerMask.NameToLayer("Water");
        if (waterLayer >= 0) oceanObject.layer = waterLayer;

        Renderer rend = oceanObject.GetComponent<Renderer>();
        if (oceanMaterial != null)
        {
            rend.sharedMaterial = oceanMaterial;
        }
        else
        {
            Shader s = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material m = new Material(s);
            Color oceanCol = new Color(0.12f, 0.54f, 0.78f, 0.85f);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", oceanCol);
            if (m.HasProperty("_Color")) m.SetColor("_Color", oceanCol);
            rend.sharedMaterial = m;
            runtimeOwnedAssets.Add(m);
        }

        BoxCollider bc = oceanObject.AddComponent<BoxCollider>();
        bc.isTrigger = true;
        bc.center = new Vector3(0f, -2.5f, 0f);
        bc.size = new Vector3(oceanExtent, 5f, oceanExtent);

        WaterVolume wv = oceanObject.AddComponent<WaterVolume>();
        wv.surfaceOffsetY = 0f;
    }

    private static Mesh CreateSubdividedPlaneMesh(float size, int segments)
    {
        Mesh mesh = new Mesh { name = "SubdividedOceanMesh" };
        int vertsPerLine = segments + 1;
        Vector3[] verts = new Vector3[vertsPerLine * vertsPerLine];
        Vector2[] uvs = new Vector2[verts.Length];
        int[] tris = new int[segments * segments * 6];
        float half = size * 0.5f;

        for (int z = 0; z < vertsPerLine; z++)
        {
            float fz = (float)z / segments;
            for (int x = 0; x < vertsPerLine; x++)
            {
                float fx = (float)x / segments;
                int idx = z * vertsPerLine + x;
                verts[idx] = new Vector3(fx * size - half, 0f, fz * size - half);
                uvs[idx] = new Vector2(fx, fz);
            }
        }

        int ti = 0;
        for (int z = 0; z < segments; z++)
        {
            for (int x = 0; x < segments; x++)
            {
                int i = z * vertsPerLine + x;
                tris[ti++] = i;
                tris[ti++] = i + vertsPerLine;
                tris[ti++] = i + 1;
                tris[ti++] = i + 1;
                tris[ti++] = i + vertsPerLine;
                tris[ti++] = i + vertsPerLine + 1;
            }
        }

        mesh.vertices = verts;
        mesh.uv = uvs;
        mesh.triangles = tris;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    private void RepositionCoreLandmarks(Vector2 dockDir)
    {
        float homeY = SampleHeightAt(HomesteadCenter);

        GameObject structures = GameObject.Find("--- STRUCTURES ---");
        if (structures != null)
        {
            Vector3 housePos = new Vector3(HomesteadCenter.x, homeY, HomesteadCenter.z - 8f);
            housePos.y = SampleHeightAt(housePos);
            Transform farmHouse = structures.transform.Find("FarmHouse");
            if (farmHouse != null)
                structures.transform.position += (housePos - farmHouse.position);
            else
                structures.transform.position = housePos;
        }

        BedInteract bed = FindAnyObjectByType<BedInteract>();
        if (bed != null)
        {
            Vector3 bedPos = new Vector3(HomesteadCenter.x - 2.2f, homeY, HomesteadCenter.z - 8f);
            bedPos.y = SampleHeightAt(bedPos) + 0.1f;
            bed.transform.position = bedPos;
        }

        PlaceGrounded("CraftingBench_Farm", new Vector3(HomesteadCenter.x - 7.5f, 0f, HomesteadCenter.z - 3f));
        PlaceGrounded("WoodenChest_Farm", new Vector3(HomesteadCenter.x - 5.2f, 0f, HomesteadCenter.z - 3f));
        PlaceGrounded("FarmCookingStation", new Vector3(HomesteadCenter.x + 7.5f, 0f, HomesteadCenter.z - 3f));
        PlaceGrounded("FarmSlimeSanctuary", new Vector3(HomesteadCenter.x - 10.5f, 0f, HomesteadCenter.z + 5.5f));

        GameObject market = GameObject.Find("--- MARKET_ZONE ---");
        if (market != null)
        {
            ShopNPC[] shops = market.GetComponentsInChildren<ShopNPC>(true);
            if (shops.Length > 0)
            {
                Vector3 avgPos = Vector3.zero;
                for (int i = 0; i < shops.Length; i++) avgPos += shops[i].transform.position;
                avgPos /= shops.Length;
                Vector3 targetCenter = new Vector3(MarketCenter.x, SampleHeightAt(MarketCenter), MarketCenter.z);
                market.transform.position += (targetCenter - avgPos);
            }
            else
            {
                market.transform.position = new Vector3(MarketCenter.x, SampleHeightAt(MarketCenter), MarketCenter.z);
            }
        }

        ThirdPersonMovement player = FindAnyObjectByType<ThirdPersonMovement>();
        if (player != null)
        {
            Vector3 pSpawn = new Vector3(HomesteadCenter.x, 0f, HomesteadCenter.z + 3f);
            pSpawn.y = SampleHeightAt(pSpawn) + 0.6f;
            CharacterController cc = player.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;
            player.transform.position = pSpawn;
            player.transform.rotation = Quaternion.LookRotation(new Vector3(dockDir.x, 0f, dockDir.y), Vector3.up);
            if (cc != null) cc.enabled = true;
        }
    }

    private void PlaceGrounded(string objectName, Vector3 xzPos)
    {
        GameObject go = GameObject.Find(objectName);
        if (go == null) return;
        xzPos.y = SampleHeightAt(xzPos);
        go.transform.position = xzPos;
    }

    private void BuildCoastalDock(Vector2 dockDir)
    {
        generatedPropsRoot = new GameObject("GeneratedIslandProps");
        generatedPropsRoot.transform.SetParent(transform, false);

        Vector3 fwd = new Vector3(dockDir.x, 0f, dockDir.y).normalized;
        Vector3 right = new Vector3(-fwd.z, 0f, fwd.x).normalized;
        Quaternion dockRot = Quaternion.LookRotation(fwd, Vector3.up);

        // 1. Quét dọc bãi biển cát vàng để tìm đúng vạch mép nước (waterLevel + 0.15m)
        float waterlineDist = 135f;
        for (float d = 76f; d <= 194f; d += 1.0f)
        {
            Vector3 p = fwd * d;
            if (SampleHeightAt(p) <= waterLevel + 0.15f)
            {
                waterlineDist = d;
                break;
            }
        }

        // Bắt đầu phần sàn cầu cảng trên bãi cát khô, lùi vào 4.0m so với mép nước
        float pierStartDist = Mathf.Max(88f, waterlineDist - 4.0f);
        float deckY = waterLevel + 0.92f;
        Vector3 dockStart = fwd * pierStartDist + Vector3.up * deckY;

        GameObject dock = new GameObject("IslandCoastalDock");
        dock.transform.SetParent(generatedPropsRoot.transform, false);
        dock.transform.position = dockStart;
        dock.transform.rotation = dockRot;

        // Vật liệu gỗ cầu cảng + cột gỗ đậm + dây thừng + đèn lồng biển
        Shader s = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        Material plankLightMat = CreateDockMat(s, new Color(0.58f, 0.40f, 0.23f));
        Material plankDarkMat = CreateDockMat(s, new Color(0.47f, 0.31f, 0.17f));
        Material pilingMat = CreateDockMat(s, new Color(0.32f, 0.21f, 0.12f));
        Material ropeMat = CreateDockMat(s, new Color(0.76f, 0.66f, 0.45f));
        Material lanternMat = CreateDockMat(s, new Color(1f, 0.86f, 0.46f), emissive: true);

        // 2. Lối đi ván gỗ trên cát nối từ Quảng Trường Làng xuống đầu dốc Cầu Cảng
        float rampStartDist = pierStartDist - 3.6f;
        if (!IsWildIsletMode)
        {
            for (float d = 80f; d <= rampStartDist - 0.8f; d += 1.55f)
            {
                Vector3 wp = fwd * d;
                float yA = SampleHeightAt(wp - fwd * 0.4f);
                float yB = SampleHeightAt(wp + fwd * 0.4f);
                float h = (yA + yB) * 0.5f;
                float pitch = Mathf.Atan2(yA - yB, 0.8f) * Mathf.Rad2Deg;

                GameObject step = GameObject.CreatePrimitive(PrimitiveType.Cube);
                step.name = "BeachBoardwalkPlank";
                step.transform.SetParent(generatedPropsRoot.transform, false);
                step.transform.position = new Vector3(wp.x, h + 0.05f, wp.z);
                step.transform.rotation = dockRot * Quaternion.Euler(pitch, 0f, 0f);
                step.transform.localScale = new Vector3(3.1f, 0.10f, 0.92f);
                step.GetComponent<Renderer>().sharedMaterial = ((int)d % 2 == 0) ? plankLightMat : plankDarkMat;
                Destroy(step.GetComponent<Collider>());
            }
        }

        // 3. Dốc gỗ thoai thoải nối liền bãi cát khô lên mặt sàn Cầu Cảng (đi lên êm 100%, không bị hở bậc!)
        Vector3 rampBaseWorld = fwd * rampStartDist;
        float rampBaseY = SampleHeightAt(rampBaseWorld) - 0.06f;
        Vector3 rampStartLocal = new Vector3(0f, rampBaseY - deckY, -3.6f);
        Vector3 rampEndLocal = new Vector3(0f, 0f, 0.15f);
        Vector3 rampVec = rampEndLocal - rampStartLocal;
        float rampLen = rampVec.magnitude;
        float rampPitch = -Mathf.Atan2(rampVec.y, rampVec.z) * Mathf.Rad2Deg;

        GameObject ramp = GameObject.CreatePrimitive(PrimitiveType.Cube);
        ramp.name = "BeachEntryRamp";
        ramp.transform.SetParent(dock.transform, false);
        ramp.transform.localPosition = (rampStartLocal + rampEndLocal) * 0.5f + new Vector3(0f, -0.10f, 0f);
        ramp.transform.localRotation = Quaternion.Euler(rampPitch, 0f, 0f);
        ramp.transform.localScale = new Vector3(3.6f, 0.22f, rampLen + 0.25f);
        ramp.GetComponent<Renderer>().sharedMaterial = plankLightMat;

        // 4. Thân Cầu Cảng vươn dài ra mặt biển (0m..12m rộng 3.8m) + Sàn Bến Tàu hình chữ T ở mũi (12m..16.4m rộng 5.6m)
        const float mainLength = 12.0f;
        const float tHeadStart = 12.0f;
        const float tHeadEnd = 16.4f;
        const float mainWidth = 3.8f;
        const float tHeadWidth = 5.6f;

        // Collider đi bộ phẳng mượt cho thân cầu & sàn chữ T
        GameObject walkColliderMain = new GameObject("DockWalkCollider_Main");
        walkColliderMain.transform.SetParent(dock.transform, false);
        BoxCollider bcMain = walkColliderMain.AddComponent<BoxCollider>();
        bcMain.center = new Vector3(0f, -0.10f, mainLength * 0.5f);
        bcMain.size = new Vector3(mainWidth, 0.24f, mainLength + 0.2f);

        GameObject walkColliderHead = new GameObject("DockWalkCollider_Head");
        walkColliderHead.transform.SetParent(dock.transform, false);
        BoxCollider bcHead = walkColliderHead.AddComponent<BoxCollider>();
        bcHead.center = new Vector3(0f, -0.10f, (tHeadStart + tHeadEnd) * 0.5f);
        bcHead.size = new Vector3(tHeadWidth, 0.24f, (tHeadEnd - tHeadStart) + 0.2f);

        // Xà dọc đỡ dưới mặt sàn
        for (int side = -1; side <= 1; side += 2)
        {
            CreateDockPart(dock.transform, $"Stringer_{side}", new Vector3(side * 1.45f, -0.26f, tHeadEnd * 0.5f), new Vector3(0.24f, 0.26f, tHeadEnd + 0.2f), pilingMat, false);
        }

        // Lát từng tấm ván gỗ ngang tự nhiên dọc toàn bộ cầu cảng & mũi chữ T
        int plankIdx = 0;
        for (float z = 0.25f; z <= tHeadEnd - 0.15f; z += 0.62f)
        {
            float w = z >= tHeadStart ? tHeadWidth : mainWidth;
            Material m = (plankIdx % 2 == 0) ? plankLightMat : plankDarkMat;
            CreateDockPart(dock.transform, $"Plank_{plankIdx}", new Vector3(0f, -0.06f, z), new Vector3(w, 0.14f, 0.54f), m, false);
            plankIdx++;
        }

        // 5. Trụ cọc gỗ cắm sâu xuống đáy biển (không bao giờ lơ lửng!) + đầu cọc neo thuyền nhô lên
        float seabedBottomLocalY = (waterLevel - 3.6f) - deckY; // ~ -4.52m dưới mặt sàn
        float pilingTopLocalY = 0.88f;
        float pilingHeight = pilingTopLocalY - seabedBottomLocalY;
        float pilingCenterY = (pilingTopLocalY + seabedBottomLocalY) * 0.5f;

        float[] mainPostZs = { 0.4f, 3.6f, 6.8f, 10.0f };
        for (int i = 0; i < mainPostZs.Length; i++)
        {
            float z = mainPostZs[i];
            for (int side = -1; side <= 1; side += 2)
            {
                GameObject post = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                post.name = $"DockPiling_{i}_{side}";
                post.transform.SetParent(dock.transform, false);
                post.transform.localPosition = new Vector3(side * (mainWidth * 0.5f + 0.06f), pilingCenterY, z);
                post.transform.localScale = new Vector3(0.32f, pilingHeight * 0.5f, 0.32f);
                post.GetComponent<Renderer>().sharedMaterial = pilingMat;
                Destroy(post.GetComponent<Collider>());
            }

            // Thanh tay vịn gỗ + dây thừng nối giữa các cọc
            if (i < mainPostZs.Length - 1)
            {
                float zMid = (mainPostZs[i] + mainPostZs[i + 1]) * 0.5f;
                float segLen = mainPostZs[i + 1] - mainPostZs[i];
                for (int side = -1; side <= 1; side += 2)
                {
                    CreateDockPart(dock.transform, $"Rail_{i}_{side}", new Vector3(side * (mainWidth * 0.5f + 0.06f), 0.72f, zMid), new Vector3(0.10f, 0.09f, segLen), ropeMat, false);
                    CreateDockPart(dock.transform, $"RailLow_{i}_{side}", new Vector3(side * (mainWidth * 0.5f + 0.06f), 0.38f, zMid), new Vector3(0.08f, 0.07f, segLen), pilingMat, false);
                }
            }
        }

        // Cọc góc sàn chữ T (mở trống mép bên phải để lên Thuyền Sao thuận tiện)
        Vector3[] headCorners =
        {
            new Vector3(-tHeadWidth * 0.5f, 0f, tHeadStart + 0.35f),
            new Vector3(-tHeadWidth * 0.5f, 0f, tHeadEnd - 0.25f),
            new Vector3(tHeadWidth * 0.5f, 0f, tHeadStart + 0.35f),
            new Vector3(tHeadWidth * 0.5f, 0f, tHeadEnd - 0.25f)
        };
        for (int c = 0; c < headCorners.Length; c++)
        {
            GameObject post = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            post.name = $"HeadPiling_{c}";
            post.transform.SetParent(dock.transform, false);
            post.transform.localPosition = new Vector3(headCorners[c].x, pilingCenterY, headCorners[c].z);
            post.transform.localScale = new Vector3(0.36f, pilingHeight * 0.5f, 0.36f);
            post.GetComponent<Renderer>().sharedMaterial = pilingMat;
            Destroy(post.GetComponent<Collider>());
        }
        // Thanh chắn mép trái của sàn chữ T
        CreateDockPart(dock.transform, "HeadRail_Left", new Vector3(-tHeadWidth * 0.5f, 0.72f, (tHeadStart + tHeadEnd) * 0.5f), new Vector3(0.10f, 0.09f, tHeadEnd - tHeadStart - 0.5f), ropeMat, false);

        // 6. Hai trụ Đèn Lồng Cảng phát ánh sáng vàng ấm (đầu cầu & mũi cầu)
        BuildPierLanternPost(dock.transform, new Vector3(-mainWidth * 0.5f - 0.06f, 0f, 0.4f), pilingMat, lanternMat);
        BuildPierLanternPost(dock.transform, new Vector3(-tHeadWidth * 0.5f, 0f, tHeadEnd - 0.25f), pilingMat, lanternMat);

        // Tọa độ trung tâm bến tàu (dùng cho Bản Đồ & đặt nhân vật trên Đảo Hoang)
        DockPosition = dockStart + fwd * ((tHeadStart + tHeadEnd) * 0.5f);

        // 7. Neo Con Thuyền Sao 3D gọn gàng SONG SONG bên mạn phải sàn chữ T (lên thuyền cực tự nhiên!)
        GameObject boatGo = new GameObject("StarseaBoat");
        boatGo.transform.SetParent(generatedPropsRoot.transform, false);
        Vector3 boatPos = dockStart + fwd * (tHeadStart + 2.2f) + right * (tHeadWidth * 0.5f + 1.85f);
        boatPos.y = waterLevel + 0.04f;
        boatGo.transform.position = boatPos;
        boatGo.transform.rotation = dockRot * Quaternion.Euler(0f, 10f, 0f);
        boatGo.AddComponent<StarseaDockInteract>();
    }

    private Material CreateDockMat(Shader s, Color c, bool emissive = false)
    {
        Material m = new Material(s);
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
        if (m.HasProperty("_Color")) m.SetColor("_Color", c);
        if (emissive)
        {
            m.EnableKeyword("_EMISSION");
            if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", c * 2.2f);
        }
        runtimeOwnedAssets.Add(m);
        return m;
    }

    private static void CreateDockPart(Transform parent, string name, Vector3 localPos, Vector3 scale, Material mat, bool keepCollider)
    {
        GameObject g = GameObject.CreatePrimitive(PrimitiveType.Cube);
        g.name = name;
        g.transform.SetParent(parent, false);
        g.transform.localPosition = localPos;
        g.transform.localScale = scale;
        g.GetComponent<Renderer>().sharedMaterial = mat;
        if (!keepCollider) Destroy(g.GetComponent<Collider>());
    }

    private static void BuildPierLanternPost(Transform dockParent, Vector3 baseLocalPos, Material woodMat, Material glowMat)
    {
        GameObject root = new GameObject("PierLantern");
        root.transform.SetParent(dockParent, false);
        root.transform.localPosition = baseLocalPos;

        CreateDockPart(root.transform, "Pole", new Vector3(0f, 1.65f, 0f), new Vector3(0.18f, 2.1f, 0.18f), woodMat, false);
        CreateDockPart(root.transform, "CrossArm", new Vector3(0.32f, 2.62f, 0f), new Vector3(0.75f, 0.12f, 0.12f), woodMat, false);

        GameObject orb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        orb.name = "LanternGlobe";
        orb.transform.SetParent(root.transform, false);
        orb.transform.localPosition = new Vector3(0.58f, 2.36f, 0f);
        orb.transform.localScale = Vector3.one * 0.34f;
        orb.GetComponent<Renderer>().sharedMaterial = glowMat;
        Destroy(orb.GetComponent<Collider>());

        GameObject lGo = new GameObject("LanternLight");
        lGo.transform.SetParent(root.transform, false);
        lGo.transform.localPosition = new Vector3(0.58f, 2.30f, 0f);
        Light pt = lGo.AddComponent<Light>();
        pt.type = LightType.Point;
        pt.color = new Color(1f, 0.84f, 0.45f);
        pt.intensity = 2.4f;
        pt.range = 10f;
    }

    private void PopulateIslandNature(System.Random rng)
    {
        if (generatedPropsRoot == null)
        {
            generatedPropsRoot = new GameObject("GeneratedIslandProps");
            generatedPropsRoot.transform.SetParent(transform, false);
        }

        // 1. Cây rừng & Cọ bãi biển (dùng Prefab đã có Material/Shader lá Anime thật!)
        int spawnedTrees = 0;
        for (int attempt = 0; attempt < treeCount * 8 && spawnedTrees < treeCount; attempt++)
        {
            Vector3 pos = PickRandomIslandPoint(rng, 0.42f);
            float h = SampleHeightAt(pos);
            if (h < waterLevel + 0.7f || IsInsideSafePlaza(pos, 1.5f)) continue;

            pos.y = h;
            bool nearShore = h < waterLevel + 2.6f;
            GameObject prefab = ResolveTreePrefab(rng, nearShore);
            if (prefab == null) continue;

            Quaternion rot = Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f);
            GameObject tree = Instantiate(prefab, pos, rot, generatedPropsRoot.transform);
            float sc = Mathf.Lerp(0.88f, 1.30f, (float)rng.NextDouble());
            tree.transform.localScale *= sc;

            if (tree.GetComponent<FallingTree>() == null)
            {
                FallingTree ft = tree.AddComponent<FallingTree>();
                ft.woodItemData = woodItemData;
            }
            if (tree.GetComponentInChildren<Collider>() == null)
            {
                CapsuleCollider cc = tree.AddComponent<CapsuleCollider>();
                cc.center = new Vector3(0f, 2f, 0f);
                cc.radius = 0.45f;
                cc.height = 4f;
            }

            spawnedTrees++;
        }

        // 2. Cỏ gió Anime rải khắp đồng cỏ
        if (grassTuftPrefab != null && activeProfile.biome != IslandBiome.Frost)
        {
            int spawnedGrass = 0;
            for (int attempt = 0; attempt < grassClusterCount * 6 && spawnedGrass < grassClusterCount; attempt++)
            {
                Vector3 pos = PickRandomIslandPoint(rng, 0.40f);
                float h = SampleHeightAt(pos);
                if (h < waterLevel + 2.0f || h > waterLevel + 11f || IsInsideSafePlaza(pos, -4f)) continue;

                pos.y = h;
                GameObject g = Instantiate(grassTuftPrefab, pos, Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f), generatedPropsRoot.transform);
                float sc = Mathf.Lerp(0.9f, 1.45f, (float)rng.NextDouble());
                g.transform.localScale *= sc;
                spawnedGrass++;
            }
        }

        // 3. Mỏ Đá & Quặng Mặt Đất 4 Bậc (Thay thế hang động, tỉ lệ rơi kiểu Petit Planet!)
        int targetOres = activeProfile.biome == IslandBiome.Crystal
            ? Mathf.RoundToInt(oreNodeCount * 1.55f)
            : (IsWildIsletMode ? Mathf.RoundToInt(oreNodeCount * 1.25f) : oreNodeCount);

        Shader oreShader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        Material matCopperVein = CreateDockMat(oreShader, new Color(0.86f, 0.48f, 0.20f));
        Material matIronVein = CreateDockMat(oreShader, new Color(0.66f, 0.72f, 0.80f));
        Material matSilverVein = CreateDockMat(oreShader, new Color(0.76f, 0.92f, 1.00f), emissive: false);
        Material matMythrilVein = CreateDockMat(oreShader, new Color(0.68f, 0.42f, 1.00f), emissive: true);

        int spawnedOres = 0;
        for (int attempt = 0; attempt < targetOres * 10 && spawnedOres < targetOres; attempt++)
        {
            Vector3 pos = PickRandomIslandPoint(rng, 0.42f);
            float h = SampleHeightAt(pos);
            if (h < waterLevel + 2.2f || IsInsideSafePlaza(pos, 2.5f)) continue;

            pos.y = h;
            GameObject rockGo = rockPrefab != null
                ? Instantiate(rockPrefab, pos, Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f), generatedPropsRoot.transform)
                : GameObject.CreatePrimitive(PrimitiveType.Sphere);

            if (rockPrefab == null)
            {
                rockGo.transform.SetParent(generatedPropsRoot.transform, false);
                rockGo.transform.position = pos + Vector3.up * 0.45f;
                rockGo.transform.localScale = new Vector3(1.1f, 0.85f, 1.0f);
            }

            float rockScale = Mathf.Lerp(0.95f, 1.38f, (float)rng.NextDouble());
            rockGo.transform.localScale *= rockScale;

            if (rockGo.GetComponentInChildren<Collider>() == null)
                rockGo.AddComponent<SphereCollider>().radius = 0.75f;

            OreNode ore = rockGo.GetComponent<OreNode>() ?? rockGo.AddComponent<OreNode>();
            AssignPetitPlanetSurfaceOre(ore, rockGo.transform, h, rng, matCopperVein, matIronVein, matSilverVein, matMythrilVein, spawnedOres + 1);
            spawnedOres++;
        }

        // 4. Tinh thể phát sáng (đặc sản Đảo Pha Lê / Băng)
        int spires = activeProfile.biome == IslandBiome.Crystal ? crystalSpireCount : (activeProfile.biome == IslandBiome.Frost ? 10 : 4);
        SpawnCrystalSpires(rng, spires);

        // 5. Đồ bãi biển trên dải cát vàng rộng rãi (Dừa, Sò, Sao biển, Ngọc trai)
        if (beachForagePrefabs != null && beachForagePrefabs.Length > 0)
        {
            int targetForage = activeProfile.biome == IslandBiome.Tropical ? Mathf.RoundToInt(beachForageCount * 1.45f) : beachForageCount;
            int spawnedForage = 0;
            for (int attempt = 0; attempt < targetForage * 14 && spawnedForage < targetForage; attempt++)
            {
                Vector3 pos = PickRandomIslandPoint(rng, 0.45f);
                float h = SampleHeightAt(pos);
                if (h < waterLevel + 0.20f || h > waterLevel + 2.45f || IsInsideSafePlaza(pos, 1f)) continue;

                pos.y = h + 0.14f;
                GameObject pf = beachForagePrefabs[rng.Next(beachForagePrefabs.Length)];
                if (pf == null) continue;
                Instantiate(pf, pos, Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f), generatedPropsRoot.transform);
                spawnedForage++;
            }
        }
    }

    private void BuildRuntimeNavMesh()
    {
        if (GeneratedTerrain == null) return;
        runtimeNavSurface = GeneratedTerrain.gameObject.GetComponent<NavMeshSurface>();
        if (runtimeNavSurface == null)
            runtimeNavSurface = GeneratedTerrain.gameObject.AddComponent<NavMeshSurface>();

        runtimeNavSurface.collectObjects = CollectObjects.All;
        runtimeNavSurface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
        runtimeNavSurface.layerMask = 1 << 0; // Default layer (Terrain + sàn Hang Động)
        runtimeNavSurface.BuildNavMesh();
    }

    private void SpawnCrystalSpires(System.Random rng, int count)
    {
        if (count <= 0) return;
        Shader s = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        Material mat = new Material(s);
        Color c = activeProfile.biome == IslandBiome.Frost
            ? new Color(0.45f, 0.88f, 1.0f)
            : new Color(0.72f, 0.36f, 1.0f);
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", c);
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", c);
        mat.EnableKeyword("_EMISSION");
        if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", c * 1.5f);
        runtimeOwnedAssets.Add(mat);

        int spawned = 0;
        for (int attempt = 0; attempt < count * 8 && spawned < count; attempt++)
        {
            Vector3 pos = PickRandomIslandPoint(rng, 0.39f);
            float h = SampleHeightAt(pos);
            if (h < waterLevel + 3.5f || IsInsideSafePlaza(pos, 3f)) continue;

            GameObject spire = GameObject.CreatePrimitive(PrimitiveType.Cube);
            spire.name = $"BiomeCrystal_{spawned + 1}";
            spire.transform.SetParent(generatedPropsRoot.transform, false);
            float height = Mathf.Lerp(1.4f, 3.2f, (float)rng.NextDouble());
            spire.transform.position = new Vector3(pos.x, h + height * 0.42f, pos.z);
            spire.transform.rotation = Quaternion.Euler(
                Mathf.Lerp(-18f, 18f, (float)rng.NextDouble()),
                (float)rng.NextDouble() * 360f,
                Mathf.Lerp(-18f, 18f, (float)rng.NextDouble()));
            spire.transform.localScale = new Vector3(0.55f, height, 0.55f);
            spire.GetComponent<Renderer>().sharedMaterial = mat;
            spawned++;
        }
    }

    /// <summary>
    /// Phân bổ 4 bậc Mỏ Khoáng Sản Mặt Đất kiểu Petit Planet (thay thế hang động):
    /// - Đá Cuội Ven Đồi (Thường): chủ yếu Đá + Đồng + chút Sắt
    /// - Mỏ Đồng & Sắt: giàu Đồng + Sắt + tỉ lệ rơi Bạc
    /// - Mỏ Bạc Cao Nguyên (trên đồi cao): giàu Sắt + Bạc + cơ hội Mythril
    /// - Mạch Mythril Ánh Sao (hiếm trên Đảo Nhà, nhiều trên Đảo Pha Lê / Đảo Hoang): phát sáng tím, rơi Mythril & Bạc!
    /// Mỗi nhát đập rơi ngay 1 viên theo bảng tỉ lệ + vỡ hoàn toàn thưởng thêm 2-3 viên!
    /// </summary>
    private void AssignPetitPlanetSurfaceOre(
        OreNode ore,
        Transform rockTr,
        float worldHeight,
        System.Random rng,
        Material copperMat,
        Material ironMat,
        Material silverMat,
        Material mythrilMat,
        int index)
    {
        bool highHill = worldHeight >= waterLevel + 9.2f;
        double roll = rng.NextDouble();

        double mythrilChance = (activeProfile.biome == IslandBiome.Crystal ? 0.22 : (IsWildIsletMode ? 0.16 : 0.07)) + (highHill ? 0.05 : 0.0);
        double silverChance = (activeProfile.biome == IslandBiome.Frost ? 0.28 : (highHill ? 0.24 : 0.15));
        double copperIronChance = 0.34;

        ore.dropOnEachHit = true;
        ore.requiredMiningPower = 1;
        ore.weightedDropTable = new List<OreWeightedDrop>();

        if (roll < mythrilChance && mythrilOreItem != null)
        {
            // Bậc 4: Mạch Mythril Ánh Sao
            rockTr.name = $"Mỏ_Mythril_ÁnhSao_{index}";
            ore.maxHP = 5;
            ore.minDropAmount = 2;
            ore.maxDropAmount = 3;
            ore.sparkColor = new Color(0.75f, 0.50f, 1.0f);
            ore.oreItemData = mythrilOreItem;
            AddWeighted(ore, mythrilOreItem, 0.38f, isRare: true);
            AddWeighted(ore, silverOreItem, 0.34f, isRare: true);
            AddWeighted(ore, ironOreItem, 0.18f, isRare: false);
            AddWeighted(ore, copperOreItem, 0.10f, isRare: false);
            AttachOreCrystalStuds(rockTr, mythrilMat, 4, 0.24f, rng);
        }
        else if (roll < mythrilChance + silverChance && silverOreItem != null)
        {
            // Bậc 3: Mỏ Bạc Cao Nguyên
            rockTr.name = $"Mỏ_Bạc_CaoNguyên_{index}";
            ore.maxHP = 4;
            ore.minDropAmount = 2;
            ore.maxDropAmount = 3;
            ore.sparkColor = new Color(0.78f, 0.94f, 1.0f);
            ore.oreItemData = silverOreItem;
            AddWeighted(ore, silverOreItem, 0.38f, isRare: true);
            AddWeighted(ore, ironOreItem, 0.34f, isRare: false);
            AddWeighted(ore, copperOreItem, 0.14f, isRare: false);
            AddWeighted(ore, mythrilOreItem, 0.08f, isRare: true);
            AddWeighted(ore, stoneItem, 0.06f, isRare: false);
            AttachOreCrystalStuds(rockTr, silverMat, 3, 0.20f, rng);
        }
        else if (roll < mythrilChance + silverChance + copperIronChance && copperOreItem != null)
        {
            // Bậc 2: Mỏ Quặng Đồng & Sắt
            rockTr.name = $"Mỏ_ĐồngSắt_{index}";
            ore.maxHP = 4;
            ore.minDropAmount = 1;
            ore.maxDropAmount = 3;
            ore.sparkColor = new Color(1.0f, 0.66f, 0.30f);
            ore.oreItemData = copperOreItem;
            AddWeighted(ore, copperOreItem, 0.42f, isRare: false);
            AddWeighted(ore, ironOreItem, 0.34f, isRare: false);
            AddWeighted(ore, stoneItem, 0.16f, isRare: false);
            AddWeighted(ore, silverOreItem, 0.07f, isRare: true);
            AddWeighted(ore, mythrilOreItem, 0.01f, isRare: true);
            AttachOreCrystalStuds(rockTr, (index % 2 == 0) ? copperMat : ironMat, 3, 0.17f, rng);
        }
        else
        {
            // Bậc 1: Đá Cuội Ven Đồi (Thường)
            rockTr.name = $"Đá_KhoángSản_{index}";
            ore.maxHP = 3;
            ore.minDropAmount = 1;
            ore.maxDropAmount = 2;
            ore.sparkColor = new Color(0.92f, 0.86f, 0.72f);
            ore.oreItemData = stoneItem ?? copperOreItem;
            AddWeighted(ore, stoneItem, 0.54f, isRare: false);
            AddWeighted(ore, copperOreItem, 0.33f, isRare: false);
            AddWeighted(ore, ironOreItem, 0.11f, isRare: false);
            AddWeighted(ore, silverOreItem, 0.02f, isRare: true);
        }
    }

    private static void AddWeighted(OreNode ore, ItemData item, float weight, bool isRare)
    {
        if (item == null || weight <= 0f) return;
        ore.weightedDropTable.Add(new OreWeightedDrop
        {
            itemData = item,
            weight = weight,
            minMiningPower = 1,
            isRare = isRare
        });
    }

    private static void AttachOreCrystalStuds(Transform rockParent, Material veinMat, int count, float size, System.Random rng)
    {
        if (veinMat == null) return;
        for (int i = 0; i < count; i++)
        {
            float ang = (Mathf.PI * 2f / count) * i + (float)rng.NextDouble() * 0.5f;
            float rad = Mathf.Lerp(0.18f, 0.42f, (float)rng.NextDouble());
            GameObject chunk = GameObject.CreatePrimitive(PrimitiveType.Cube);
            chunk.name = $"OreVeinStud_{i}";
            chunk.transform.SetParent(rockParent, false);
            chunk.transform.localPosition = new Vector3(Mathf.Cos(ang) * rad, Mathf.Lerp(0.32f, 0.62f, (float)rng.NextDouble()), Mathf.Sin(ang) * rad);
            chunk.transform.localRotation = Quaternion.Euler(
                Mathf.Lerp(-35f, 35f, (float)rng.NextDouble()),
                (float)rng.NextDouble() * 360f,
                Mathf.Lerp(-35f, 35f, (float)rng.NextDouble()));
            chunk.transform.localScale = new Vector3(size, size * 1.45f, size);
            chunk.GetComponent<Renderer>().sharedMaterial = veinMat;
            Destroy(chunk.GetComponent<Collider>());
        }
    }

    private GameObject ResolveTreePrefab(System.Random rng, bool nearShore)
    {
        if ((activeProfile.biome == IslandBiome.Tropical || nearShore) && palmTreePrefab != null)
            return palmTreePrefab;
        if (treePrefabA != null && treePrefabB != null)
            return rng.NextDouble() < 0.5 ? treePrefabA : treePrefabB;
        return treePrefabA ?? treePrefabB ?? palmTreePrefab;
    }

    private Vector3 PickRandomIslandPoint(System.Random rng, float radiusFraction)
    {
        float maxR = islandSize * radiusFraction;
        float angle = (float)rng.NextDouble() * Mathf.PI * 2f;
        float dist = Mathf.Sqrt((float)rng.NextDouble()) * maxR;
        return new Vector3(Mathf.Cos(angle) * dist, 0f, Mathf.Sin(angle) * dist);
    }

    private static void GetBiomeColors(IslandBiome biome, out Color sand, out Color main, out Color rock)
    {
        switch (biome)
        {
            case IslandBiome.Tropical:
                sand = new Color(0.96f, 0.89f, 0.66f);
                main = new Color(0.32f, 0.68f, 0.28f);
                rock = new Color(0.52f, 0.48f, 0.43f);
                break;
            case IslandBiome.Crystal:
                sand = new Color(0.84f, 0.80f, 0.90f);
                main = new Color(0.38f, 0.46f, 0.58f);
                rock = new Color(0.42f, 0.32f, 0.55f);
                break;
            case IslandBiome.Frost:
                sand = new Color(0.84f, 0.90f, 0.95f);
                main = new Color(0.88f, 0.93f, 0.97f);
                rock = new Color(0.46f, 0.54f, 0.64f);
                break;
            default: // Meadow — cát biển vàng nắng ấm tự nhiên!
                sand = new Color(0.94f, 0.86f, 0.62f);
                main = new Color(0.34f, 0.64f, 0.28f);
                rock = new Color(0.48f, 0.48f, 0.50f);
                break;
        }
    }

    private void CleanupGeneratedWorld()
    {
        if (runtimeNavSurface != null)
        {
            runtimeNavSurface.RemoveData();
            runtimeNavSurface = null;
        }
        if (GeneratedTerrain != null)
        {
            Destroy(GeneratedTerrain.gameObject);
            GeneratedTerrain = null;
        }
        if (oceanObject != null)
        {
            Destroy(oceanObject);
            oceanObject = null;
        }
        if (generatedPropsRoot != null)
        {
            Destroy(generatedPropsRoot);
            generatedPropsRoot = null;
        }
        CleanupRuntimeAssets();
    }

    private void CleanupRuntimeAssets()
    {
        for (int i = 0; i < runtimeOwnedAssets.Count; i++)
        {
            if (runtimeOwnedAssets[i] != null)
                Destroy(runtimeOwnedAssets[i]);
        }
        runtimeOwnedAssets.Clear();
    }
}
