using System;
using System.Collections.Generic;
using UnityEngine;

public enum SettlerWorkType
{
    MarketMerchant,     // Mở quầy thu mua nông sản + chăm bón giúp cây lớn nhanh nhẹ
    BeachFisherman,     // Mở quầy đồ biển + mỗi sáng tặng cá tươi
    MasterBlacksmith,   // Mở quầy quặng + mỗi sáng tặng quặng Đồng/Sắt
    SlimeResearcher,    // Chăm đàn Slime (+thân thiết) + mỗi sáng tặng Phân Đột Biến
    IslandCarpenter     // Mở quầy vật liệu + mỗi sáng tặng Gỗ xây dựng
}

[Serializable]
public class SettlerDefinition
{
    public string settlerId;
    public string displayName;
    public string roleTitle;
    public SettlerWorkType workType;
    public Color outfitColor = Color.white;
    public Color roofColor = Color.red;
    public string introDialogue;
    public string workBenefitSummary;
    public string[] shopItemIds;
    public string[] lovedItemIds;
    public string dailyGiftItemId;
    public int dailyGiftAmount = 1;
}

/// <summary>
/// Hệ thống Cư Dân Tiểu Hành Tinh (kiểu Petit Planet / Animal Crossing):
/// - Đảo Nhà bắt đầu mộc mạc (chỉ có 1 thương nhân hạt giống cơ bản ở bến cảng để khởi đầu).
/// - Khi ra khơi sang Tiểu Đảo Hoang, người chơi sẽ gặp ngẫu nhiên các cư dân đang cắm trại -> nhấn [F] trò chuyện & mời về sinh sống!
/// - Khi quay về Đảo Nhà, cư dân đã mời sẽ tự dựng sạp/nhà nhỏ ở Quảng Trường Làng, mở Shop riêng [F],
///   cho phép trò chuyện & tặng quà lên Tim [T], và MỖI SÁNG làm việc gửi tặng tài nguyên cho bạn!
/// </summary>
public class IslandSettlerManager : MonoBehaviour
{
    public static IslandSettlerManager Instance { get; private set; }

    [Header("Danh sách Cư Dân đã mời về Đảo Nhà")]
    public List<string> recruitedSettlerIds = new List<string>();

    public event Action OnSettlersChanged;

    private readonly List<SettlerDefinition> catalog = new List<SettlerDefinition>();
    private readonly List<GameObject> spawnedHomeResidents = new List<GameObject>();
    private GameObject spawnedWildVisitor;
    private SeasonWeatherManager boundWeather;

    public IReadOnlyList<SettlerDefinition> Catalog => catalog;
    public int RecruitedCount => recruitedSettlerIds.Count;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        BuildSettlerCatalog();
    }

    void OnEnable()
    {
        if (ProceduralIslandGenerator.Instance != null)
            ProceduralIslandGenerator.Instance.OnIslandGenerated += HandleIslandGenerated;
        BindWeather();
    }

    void Start()
    {
        BindWeather();
        if (ProceduralIslandGenerator.Instance != null)
        {
            ProceduralIslandGenerator.Instance.OnIslandGenerated -= HandleIslandGenerated;
            ProceduralIslandGenerator.Instance.OnIslandGenerated += HandleIslandGenerated;
            if (ProceduralIslandGenerator.Instance.IsGenerated)
                HandleIslandGenerated(ProceduralIslandGenerator.Instance.activeProfile);
        }
    }

    void OnDisable()
    {
        if (ProceduralIslandGenerator.Instance != null)
            ProceduralIslandGenerator.Instance.OnIslandGenerated -= HandleIslandGenerated;
        UnbindWeather();
    }

    void OnDestroy()
    {
        UnbindWeather();
        if (Instance == this) Instance = null;
    }

    public bool IsRecruited(string settlerId)
    {
        return !string.IsNullOrEmpty(settlerId) && recruitedSettlerIds.Contains(settlerId);
    }

    public SettlerDefinition GetDefinition(string settlerId)
    {
        for (int i = 0; i < catalog.Count; i++)
        {
            if (string.Equals(catalog[i].settlerId, settlerId, StringComparison.OrdinalIgnoreCase))
                return catalog[i];
        }
        return null;
    }

    public bool RecruitSettler(string settlerId)
    {
        SettlerDefinition def = GetDefinition(settlerId);
        if (def == null || IsRecruited(settlerId)) return false;

        recruitedSettlerIds.Add(def.settlerId);
        AudioManager.Play(SoundId.MutationSparkle, 0.9f, 0.02f);

        if (SkillProgressionManager.Instance != null)
            SkillProgressionManager.Instance.AddExp(SkillType.Foraging, 50f);

        ShowToast($"★ {def.displayName} đã đồng ý về sống tại Đảo Nhà của bạn! Quay về đảo để gặp họ nhé.");
        OnSettlersChanged?.Invoke();
        return true;
    }

    public List<string> ExportRecruitedIds()
    {
        return new List<string>(recruitedSettlerIds);
    }

    public void RestoreRecruitedIds(List<string> savedIds)
    {
        recruitedSettlerIds.Clear();
        if (savedIds != null)
        {
            for (int i = 0; i < savedIds.Count; i++)
            {
                if (!string.IsNullOrEmpty(savedIds[i]) && !recruitedSettlerIds.Contains(savedIds[i]))
                    recruitedSettlerIds.Add(savedIds[i]);
            }
        }

        if (ProceduralIslandGenerator.Instance != null &&
            ProceduralIslandGenerator.Instance.IsGenerated &&
            !ProceduralIslandGenerator.Instance.IsWildIsletMode)
        {
            SpawnHomeVillageResidents(ProceduralIslandGenerator.Instance);
        }

        OnSettlersChanged?.Invoke();
    }

    private void HandleIslandGenerated(IslandProfile profile)
    {
        ProceduralIslandGenerator gen = ProceduralIslandGenerator.Instance;
        if (gen == null) return;

        ClearSpawnedSettlers();

        if (gen.IsWildIsletMode)
            SpawnWildIsletCampVisitor(gen);
        else
            SpawnHomeVillageResidents(gen);
    }

    private void SpawnHomeVillageResidents(ProceduralIslandGenerator gen)
    {
        ClearSpawnedSettlers();

        Vector3 center = gen.MarketCenter;
        Vector3 dockFwd = new Vector3(gen.DockDirection.x, 0f, gen.DockDirection.y).normalized;
        if (dockFwd.sqrMagnitude < 0.01f) dockFwd = Vector3.back;
        Vector3 dockRight = new Vector3(-dockFwd.z, 0f, dockFwd.x).normalized;

        // 1. Luôn có 1 Chủ Quầy Hạt Giống khởi đầu bên cạnh Quảng Trường Làng (mở trống lối thẳng xuống Cầu Cảng!)
        SettlerDefinition starter = new SettlerDefinition
        {
            settlerId = "settler_starter_hai",
            displayName = "Bác Hai Hạt Giống",
            roleTitle = "Trạm Hạt Giống & Thu Mua Khởi Đầu",
            workType = SettlerWorkType.MarketMerchant,
            outfitColor = new Color(0.28f, 0.62f, 0.36f),
            roofColor = new Color(0.76f, 0.34f, 0.22f),
            shopItemIds = new[] { "Item_CarrotSeeed", "Item_TomatoSeed", "Item_RiceSeed", "Item_GrapeSeed", "Item_AppleSapling", "Item_BasicFertilizer", "Item_WoodenTrellis" },
            lovedItemIds = new[] { "Item_Carrot", "Item_Tomato", "Item_Rice" }
        };

        Vector3 starterPos = center - dockRight * 7.2f - dockFwd * 2.5f;
        starterPos.y = gen.SampleHeightAt(starterPos);
        Vector3 starterLook = center - starterPos;
        starterLook.y = 0f;
        Quaternion starterRot = starterLook.sqrMagnitude > 0.01f ? Quaternion.LookRotation(starterLook.normalized, Vector3.up) : Quaternion.identity;
        spawnedHomeResidents.Add(BuildHomeResidentStall(starter, starterPos, starterRot));

        // 2. Dựng sạp/nhà nhỏ vòng cung quanh Quảng Trường cho TẤT CẢ cư dân đã mời từ các Tiểu Đảo Hoang!
        // Bố trí vòng cung ở 2 bên & phía sau quảng trường để KHÔNG BAO GIỜ chắn lối đi ra Cầu Cảng biển!
        Vector2[] plazaSlots =
        {
            new Vector2( 8.2f, -2.5f),   // Bên phải quảng trường
            new Vector2(-9.6f,  3.8f),   // Bên trái gần biển
            new Vector2( 9.6f,  3.8f),   // Bên phải gần biển
            new Vector2(-6.4f, -8.8f),   // Phía sau trái
            new Vector2( 6.4f, -8.8f)    // Phía sau phải
        };

        for (int i = 0; i < recruitedSettlerIds.Count; i++)
        {
            SettlerDefinition def = GetDefinition(recruitedSettlerIds[i]);
            if (def == null) continue;

            Vector2 slot = plazaSlots[i % plazaSlots.Length];
            Vector3 pos = center + dockRight * slot.x + dockFwd * slot.y;
            pos.y = gen.SampleHeightAt(pos);
            Vector3 lookDir = center - pos;
            lookDir.y = 0f;
            Quaternion rot = lookDir.sqrMagnitude > 0.01f ? Quaternion.LookRotation(lookDir.normalized, Vector3.up) : Quaternion.identity;

            spawnedHomeResidents.Add(BuildHomeResidentStall(def, pos, rot));
        }

        WorldMapUIController mapUI = WorldMapUIController.Instance != null
            ? WorldMapUIController.Instance
            : FindAnyObjectByType<WorldMapUIController>(FindObjectsInactive.Include);
        if (mapUI != null)
            mapUI.DiscoverWorldLandmarks();
    }

    private void SpawnWildIsletCampVisitor(ProceduralIslandGenerator gen)
    {
        List<SettlerDefinition> unrecruited = new List<SettlerDefinition>();
        for (int i = 0; i < catalog.Count; i++)
        {
            if (!IsRecruited(catalog[i].settlerId))
                unrecruited.Add(catalog[i]);
        }

        if (unrecruited.Count == 0) return;

        System.Random rng = new System.Random(gen.activeProfile.islandSeed + 777);
        SettlerDefinition chosen = unrecruited[rng.Next(unrecruited.Count)];

        // Tìm bãi đất khô thoáng trên Tiểu Đảo Hoang để dựng trại lều + lửa trại gặp gỡ cư dân
        Vector3 campPos = Vector3.zero;
        bool found = false;
        for (int attempt = 0; attempt < 40; attempt++)
        {
            float ang = (float)rng.NextDouble() * Mathf.PI * 2f;
            float dist = Mathf.Lerp(18f, gen.islandSize * 0.30f, (float)rng.NextDouble());
            Vector3 p = new Vector3(Mathf.Cos(ang) * dist, 0f, Mathf.Sin(ang) * dist);
            float h = gen.SampleHeightAt(p);
            if (h < gen.waterLevel + 2.2f) continue;
            campPos = new Vector3(p.x, h, p.z);
            found = true;
            break;
        }
        if (!found)
        {
            campPos = new Vector3(0f, gen.SampleHeightAt(Vector3.zero), 0f);
        }

        spawnedWildVisitor = BuildWildCampSite(chosen, campPos);
    }

    private GameObject BuildHomeResidentStall(SettlerDefinition def, Vector3 pos, Quaternion rot)
    {
        GameObject root = new GameObject($"Resident_{def.settlerId}");
        root.transform.position = pos;
        root.transform.rotation = rot;

        Shader s = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        Material woodMat = CreateMat(s, new Color(0.50f, 0.32f, 0.16f));
        Material roofMat = CreateMat(s, def.roofColor);
        Material bodyMat = CreateMat(s, def.outfitColor);
        Material skinMat = CreateMat(s, new Color(0.98f, 0.84f, 0.72f));

        // Quầy gỗ ấm cúng + Mái che sắc màu riêng của cư dân
        CreateBox(root.transform, "Counter", new Vector3(0f, 0.55f, 0.65f), new Vector3(2.8f, 1.1f, 0.9f), woodMat, keepCollider: true);
        CreateBox(root.transform, "PostL", new Vector3(-1.35f, 1.45f, 0.95f), new Vector3(0.14f, 2.9f, 0.14f), woodMat, keepCollider: false);
        CreateBox(root.transform, "PostR", new Vector3(1.35f, 1.45f, 0.95f), new Vector3(0.14f, 2.9f, 0.14f), woodMat, keepCollider: false);
        CreateBox(root.transform, "PostBL", new Vector3(-1.35f, 1.45f, -0.85f), new Vector3(0.14f, 2.9f, 0.14f), woodMat, keepCollider: false);
        CreateBox(root.transform, "PostBR", new Vector3(1.35f, 1.45f, -0.85f), new Vector3(0.14f, 2.9f, 0.14f), woodMat, keepCollider: false);

        GameObject canopy = CreateBox(root.transform, "Canopy", new Vector3(0f, 2.95f, 0.05f), new Vector3(3.3f, 0.22f, 2.4f), roofMat, keepCollider: false);
        canopy.transform.localRotation = Quaternion.Euler(8f, 0f, 0f);

        // Nhân vật Cư dân dễ thương đứng sau quầy
        BuildStylizedCharacterMesh(root.transform, new Vector3(0f, 0f, -0.15f), bodyMat, skinMat, roofMat);

        // Gắn ShopNPC ([F] Mua/Bán)
        ShopNPC shop = root.AddComponent<ShopNPC>();
        shop.shopTitle = def.roleTitle;
        shop.shopMode = ShopMode.Both;
        shop.interactRadius = 3.6f;
        shop.promptMessage = $"[F] {def.roleTitle}  |  [T] Trò chuyện ({def.displayName})";
        shop.itemsForSale = ResolveShopItems(def.shopItemIds);

        // Gắn VillagerNPC ([T] Trò chuyện & Tặng quà lên 10 Tim)
        VillagerNPC villager = root.AddComponent<VillagerNPC>();
        villager.villagerId = def.settlerId;
        villager.villagerName = def.displayName;
        villager.roleTitle = def.roleTitle;
        villager.lovedItemIds = def.lovedItemIds;
        villager.interactRadius = 3.8f;
        villager.talkKey = KeyCode.T;

        return root;
    }

    private GameObject BuildWildCampSite(SettlerDefinition def, Vector3 pos)
    {
        GameObject camp = new GameObject($"WildSettlerCamp_{def.settlerId}");
        camp.transform.position = pos;

        Shader s = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        Material tentMat = CreateMat(s, def.roofColor);
        Material bodyMat = CreateMat(s, def.outfitColor);
        Material skinMat = CreateMat(s, new Color(0.98f, 0.84f, 0.72f));
        Material emberMat = CreateMat(s, new Color(1f, 0.52f, 0.14f), emissive: true);

        // Lều cắm trại tam giác ấm áp
        GameObject tent = CreateBox(camp.transform, "CampTent", new Vector3(-1.8f, 0.95f, -0.8f), new Vector3(2.2f, 1.9f, 2.4f), tentMat, keepCollider: true);
        tent.transform.localRotation = Quaternion.Euler(0f, 22f, 0f);

        // Đống lửa trại phát sáng giúp người chơi dễ nhìn thấy từ xa trên đảo hoang!
        GameObject fire = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        fire.name = "Campfire";
        fire.transform.SetParent(camp.transform, false);
        fire.transform.localPosition = new Vector3(1.1f, 0.28f, 0.6f);
        fire.transform.localScale = new Vector3(0.75f, 0.45f, 0.75f);
        fire.GetComponent<Renderer>().sharedMaterial = emberMat;
        Destroy(fire.GetComponent<Collider>());

        GameObject lightGo = new GameObject("CampBeaconLight");
        lightGo.transform.SetParent(camp.transform, false);
        lightGo.transform.localPosition = new Vector3(1.1f, 1.4f, 0.6f);
        Light pt = lightGo.AddComponent<Light>();
        pt.type = LightType.Point;
        pt.color = new Color(1f, 0.70f, 0.30f);
        pt.intensity = 3.2f;
        pt.range = 10f;

        // Cư dân đứng vẫy chào cạnh lửa trại
        BuildStylizedCharacterMesh(camp.transform, Vector3.zero, bodyMat, skinMat, tentMat);

        RecruitableSettlerNPC recruit = camp.AddComponent<RecruitableSettlerNPC>();
        recruit.definition = def;
        return camp;
    }

    private static void BuildStylizedCharacterMesh(Transform parent, Vector3 localPos, Material outfitMat, Material skinMat, Material hatMat)
    {
        GameObject charRoot = new GameObject("VillagerVisual");
        charRoot.transform.SetParent(parent, false);
        charRoot.transform.localPosition = localPos;

        GameObject body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        body.name = "Body";
        body.transform.SetParent(charRoot.transform, false);
        body.transform.localPosition = new Vector3(0f, 0.85f, 0f);
        body.transform.localScale = new Vector3(0.68f, 0.62f, 0.68f);
        body.GetComponent<Renderer>().sharedMaterial = outfitMat;
        Destroy(body.GetComponent<Collider>());

        GameObject head = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        head.name = "Head";
        head.transform.SetParent(charRoot.transform, false);
        head.transform.localPosition = new Vector3(0f, 1.62f, 0f);
        head.transform.localScale = Vector3.one * 0.62f;
        head.GetComponent<Renderer>().sharedMaterial = skinMat;
        Destroy(head.GetComponent<Collider>());

        GameObject hat = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        hat.name = "Hat";
        hat.transform.SetParent(charRoot.transform, false);
        hat.transform.localPosition = new Vector3(0f, 1.92f, 0f);
        hat.transform.localScale = new Vector3(0.82f, 0.12f, 0.82f);
        hat.GetComponent<Renderer>().sharedMaterial = hatMat;
        Destroy(hat.GetComponent<Collider>());
    }

    private void HandleNewDayWorkRewards(int newDay)
    {
        if (recruitedSettlerIds.Count == 0) return;

        HotbarManager hb = FindAnyObjectByType<HotbarManager>();
        GameAssetRegistry reg = GameAssetRegistry.GetOrLoad();
        int giftsGiven = 0;

        for (int i = 0; i < recruitedSettlerIds.Count; i++)
        {
            SettlerDefinition def = GetDefinition(recruitedSettlerIds[i]);
            if (def == null) continue;

            if (def.workType == SettlerWorkType.SlimeResearcher)
            {
                for (int s = 0; s < FarmSlimeCompanion.ActiveCompanions.Count; s++)
                {
                    if (FarmSlimeCompanion.ActiveCompanions[s] != null)
                        FarmSlimeCompanion.ActiveCompanions[s].FeedAndPet(4);
                }
            }

            if (hb != null && reg != null && !string.IsNullOrEmpty(def.dailyGiftItemId) && def.dailyGiftAmount > 0)
            {
                ItemData gift = reg.FindItem(def.dailyGiftItemId);
                if (gift != null && hb.AddItem(gift, def.dailyGiftAmount))
                    giftsGiven++;
            }
        }

        if (giftsGiven > 0)
            ShowToast($"Cư dân trên đảo đã làm việc buổi sáng và gửi tặng bạn {giftsGiven} phần quà!");
    }

    private void BuildSettlerCatalog()
    {
        catalog.Clear();

        catalog.Add(new SettlerDefinition
        {
            settlerId = "settler_mai",
            displayName = "Cô Mai Hoa Quả",
            roleTitle = "Gian Hàng Giống Hiếm & Nông Sản",
            workType = SettlerWorkType.MarketMerchant,
            outfitColor = new Color(0.92f, 0.42f, 0.56f),
            roofColor = new Color(0.92f, 0.48f, 0.62f),
            introDialogue = "Ôi, gặp được người đồng hành trên tiểu đảo hoang này thật may quá! Mình đang đi tìm hạt giống đột biến và một hòn đảo ấm áp để mở tiệm hoa quả.",
            workBenefitSummary = "Mở Gian Hàng Giống Hiếm (Dưa Pha Lê, Đào Vàng, Quả Sao) + Mỗi sáng tặng 1 Phân Tăng Tốc!",
            shopItemIds = new[] { "Item_CrystalMelonSeed", "Item_GoldenPeachSapling", "Item_StarBerrySapling", "Item_FertSpeed", "Item_FertWater" },
            lovedItemIds = new[] { "Item_Apple", "Item_Grape", "Item_GoldenPeach", "Item_StarBerry" },
            dailyGiftItemId = "Item_FertSpeed",
            dailyGiftAmount = 1
        });

        catalog.Add(new SettlerDefinition
        {
            settlerId = "settler_tam",
            displayName = "Chú Tám Làng Chài",
            roleTitle = "Quầy Ngư Dân & Đặc Sản Biển",
            workType = SettlerWorkType.BeachFisherman,
            outfitColor = new Color(0.22f, 0.54f, 0.84f),
            roofColor = new Color(0.20f, 0.64f, 0.86f),
            introDialogue = "Chào người trẻ! Ta dong thuyền ra đây câu cá biển mà sóng lớn quá. Nghe nói đảo của cháu có cầu cảng đẹp lắm phải không?",
            workBenefitSummary = "Mở Quầy Cần Câu & Đồ Biển ở bến cảng + Mỗi sáng đi câu tặng 2 con Cá tươi!",
            shopItemIds = new[] { "Item_BambooFishingRod", "Coconut", "Seashell", "Seaweed", "Pearl" },
            lovedItemIds = new[] { "Item_GoldenKoi", "Item_GiantCatfish", "OceanTuna", "Pearl" },
            dailyGiftItemId = "Item_CrucianCarp",
            dailyGiftAmount = 2
        });

        catalog.Add(new SettlerDefinition
        {
            settlerId = "settler_ba",
            displayName = "Bác Ba Thợ Rèn",
            roleTitle = "Tiệm Khoáng Sản & Khuôn Đúc",
            workType = SettlerWorkType.MasterBlacksmith,
            outfitColor = new Color(0.76f, 0.36f, 0.20f),
            roofColor = new Color(0.68f, 0.26f, 0.18f),
            introDialogue = "Haha! Ta đang đi tìm mạch quặng hiếm trên mấy hòn đảo nổi này. Nếu đảo của cháu cần thợ cung cấp quặng và khuôn đúc, ta dọn về ngay!",
            workBenefitSummary = "Mở Tiệm Quặng & Khuôn Đúc (Cuốc/Rìu/Kiếm/Cuốc Chim) + Mỗi sáng tặng 2 Quặng Đồng!",
            shopItemIds = new[] { "Item_CopperOre", "Item_IronOre", "Item_HoeMold", "Item_AxeMold", "Item_PickaxeMold", "Item_SwordMold" },
            lovedItemIds = new[] { "Item_IronOre", "Item_SilverOre", "Item_MythrilOre" },
            dailyGiftItemId = "Item_CopperOre",
            dailyGiftAmount = 2
        });

        catalog.Add(new SettlerDefinition
        {
            settlerId = "settler_na",
            displayName = "Bé Na Nhà Slime Học",
            roleTitle = "Trạm Nghiên Cứu Slime & Đột Biến",
            workType = SettlerWorkType.SlimeResearcher,
            outfitColor = new Color(0.64f, 0.38f, 0.90f),
            roofColor = new Color(0.56f, 0.32f, 0.86f),
            introDialogue = "Oa!! Bạn cũng thích nghiên cứu Slime và cây trồng đột biến hả? Cho mình về sống trên đảo của bạn với, mình sẽ chăm đàn Slime cực khéo luôn!",
            workBenefitSummary = "Bán Phân Đột Biến & Nhựa Slime + Mỗi sáng tự cho đàn Slime ăn (+Tim) & tặng 1 Phân Đột Biến!",
            shopItemIds = new[] { "Item_MutationFertilizer", "Item_SlimeGel", "Item_BasicFertilizer" },
            lovedItemIds = new[] { "Item_SlimeGel", "Item_CrystalMelon", "Item_StarBerry" },
            dailyGiftItemId = "Item_MutationFertilizer",
            dailyGiftAmount = 1
        });

        catalog.Add(new SettlerDefinition
        {
            settlerId = "settler_hung",
            displayName = "Anh Hùng Thợ Mộc",
            roleTitle = "Xưởng Gỗ & Vật Liệu Xây Đảo",
            workType = SettlerWorkType.IslandCarpenter,
            outfitColor = new Color(0.84f, 0.62f, 0.24f),
            roofColor = new Color(0.74f, 0.52f, 0.20f),
            introDialogue = "Chào bạn! Mình chuyên đốn gỗ và thiết kế nhà gỗ cho các tiểu hành tinh. Cho mình một góc nhỏ trên đảo nhà bạn nhé!",
            workBenefitSummary = "Bán Gỗ, Đá & Khung Giàn Leo + Mỗi sáng đốn gỗ gửi tặng bạn 4 khúc Gỗ!",
            shopItemIds = new[] { "Item_Wood", "Item_StoneChunk", "Item_WoodenTrellis" },
            lovedItemIds = new[] { "Item_Wood", "Item_StoneChunk", "Coconut" },
            dailyGiftItemId = "Item_Wood",
            dailyGiftAmount = 4
        });
    }

    private static List<ItemData> ResolveShopItems(string[] itemIds)
    {
        List<ItemData> list = new List<ItemData>();
        GameAssetRegistry reg = GameAssetRegistry.GetOrLoad();
        if (reg == null || itemIds == null) return list;

        for (int i = 0; i < itemIds.Length; i++)
        {
            ItemData it = reg.FindItem(itemIds[i]);
            if (it != null) list.Add(it);
        }
        return list;
    }

    private void ClearSpawnedSettlers()
    {
        for (int i = spawnedHomeResidents.Count - 1; i >= 0; i--)
        {
            if (spawnedHomeResidents[i] != null)
                Destroy(spawnedHomeResidents[i]);
        }
        spawnedHomeResidents.Clear();

        if (spawnedWildVisitor != null)
        {
            Destroy(spawnedWildVisitor);
            spawnedWildVisitor = null;
        }
    }

    private void BindWeather()
    {
        if (boundWeather != null) return;
        boundWeather = SeasonWeatherManager.Instance != null
            ? SeasonWeatherManager.Instance
            : FindAnyObjectByType<SeasonWeatherManager>();
        if (boundWeather != null)
        {
            boundWeather.OnNewDay -= HandleNewDayWorkRewards;
            boundWeather.OnNewDay += HandleNewDayWorkRewards;
        }
    }

    private void UnbindWeather()
    {
        if (boundWeather != null)
        {
            boundWeather.OnNewDay -= HandleNewDayWorkRewards;
            boundWeather = null;
        }
    }

    private static GameObject CreateBox(Transform parent, string name, Vector3 pos, Vector3 scale, Material mat, bool keepCollider)
    {
        GameObject g = GameObject.CreatePrimitive(PrimitiveType.Cube);
        g.name = name;
        g.transform.SetParent(parent, false);
        g.transform.localPosition = pos;
        g.transform.localScale = scale;
        g.GetComponent<Renderer>().sharedMaterial = mat;
        if (!keepCollider) Destroy(g.GetComponent<Collider>());
        return g;
    }

    private static Material CreateMat(Shader s, Color c, bool emissive = false)
    {
        Material m = new Material(s);
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
        if (m.HasProperty("_Color")) m.SetColor("_Color", c);
        if (emissive)
        {
            m.EnableKeyword("_EMISSION");
            if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", c * 2.0f);
        }
        return m;
    }

    private static void ShowToast(string msg)
    {
        if (PauseSettingsUI.Instance != null) PauseSettingsUI.Instance.ShowToast(msg);
        else if (PlayerHUDController.Instance != null) PlayerHUDController.Instance.ShowWarning(msg);
    }
}
