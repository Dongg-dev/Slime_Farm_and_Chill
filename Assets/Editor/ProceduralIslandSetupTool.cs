using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Editor Tool 1-click dựng trọn bộ chế độ "Mỗi Người 1 Đảo Ngẫu Nhiên (kiểu Petit Planet)":
/// 1. Nhân bản CropMutationTestMap.unity -> Assets/Scenes/ProceduralIsland.unity (giữ 100% Player/UI/Hệ thống, thay địa hình tĩnh bằng ProceduralIslandGenerator + IslandCreatureSpawner)
/// 2. Dựng lại MainMenu.unity có màn hình "TẠO ĐẢO MỚI" (Tên Đảo / Seed / 4 Quần Xã)
/// 3. Cập nhật Build Settings: [0] MainMenu, [1] ProceduralIsland, [2] CropMutationTestMap, [3] SampleScene
/// </summary>
public static class ProceduralIslandSetupTool
{
    private const string BaseGameScenePath = "Assets/Scenes/CropMutationTestMap.unity";
    private const string ProceduralScenePath = "Assets/Scenes/ProceduralIsland.unity";
    private const string MainMenuScenePath = "Assets/Scenes/MainMenu.unity";
    private const string SampleScenePath = "Assets/Scenes/SampleScene.unity";

    private static readonly string[] StaticRootsToRemove =
    {
        "--- ENVIRONMENT ---",
        "--- FARM_ZONE ---",
        "--- WATER ---",
        "--- PROPS ---",
        "--- ENEMIES ---",
        "--- FOREST_ZONE ---",
        "--- BEACH_ZONE ---",
        "--- HORIZON_BACKDROP ---",
        "--- MARKET_ZONE ---",
        "--- MINING_CAVE ---"
    };

    [MenuItem("Tools/SlimeGame/Build ProceduralIsland Scene & Upgrade MainMenu (Petit Planet Mode)")]
    public static void BuildProceduralIslandAndMenu()
    {
        if (!File.Exists(BaseGameScenePath))
        {
            Debug.LogError($"Không tìm thấy scene gốc: {BaseGameScenePath}");
            return;
        }

        // 1. Nhân bản CropMutationTestMap -> ProceduralIsland.unity để bảo toàn 100% Player/HUD/Managers/UI
        if (File.Exists(ProceduralScenePath))
            AssetDatabase.DeleteAsset(ProceduralScenePath);
        AssetDatabase.CopyAsset(BaseGameScenePath, ProceduralScenePath);
        AssetDatabase.Refresh();

        Scene procScene = EditorSceneManager.OpenScene(ProceduralScenePath, OpenSceneMode.Single);

        // 2. Xóa các cụm địa hình/vật thể tĩnh cũ, giữ nguyên toàn bộ Player, Camera, UI, Systems, Structures, Market
        foreach (string rootName in StaticRootsToRemove)
        {
            GameObject go = GameObject.Find(rootName);
            if (go != null) Object.DestroyImmediate(go);
        }

        // 3. Tạo cụm --- PROCEDURAL_ISLAND --- với Generator, CreatureSpawner, Curvature, StarseaVoyage & IslandSettlerManager
        GameObject islandRoot = new GameObject("--- PROCEDURAL_ISLAND ---");
        ProceduralIslandGenerator gen = islandRoot.AddComponent<ProceduralIslandGenerator>();
        IslandCreatureSpawner spawner = islandRoot.AddComponent<IslandCreatureSpawner>();
        islandRoot.AddComponent<PetitPlanetCurvatureController>();
        islandRoot.AddComponent<StarseaVoyageManager>();
        islandRoot.AddComponent<IslandSettlerManager>();

        // 3b. Dựng Canvas UI cho Du Hành Biển Sao (StarseaVoyageUI)
        BuildStarseaVoyageUI();

        // Tự động gắn toàn bộ Material/Shader/Prefab chuẩn của dự án
        gen.terrainMaterialTemplate = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Terrain/Mat_ForestTerrainSnow.mat");
        gen.oceanMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Water/Mat_AdvancedOceanWater.mat")
            ?? AssetDatabase.LoadAssetAtPath<Material>("Assets/Data/Beach/Materials/OceanMat.mat");
        gen.sandLayerTemplate = null; // Để ProceduralIslandGenerator tự sinh texture Cát Bãi Biển vàng gợn sóng thật!
        gen.grassLayerTemplate = AssetDatabase.LoadAssetAtPath<TerrainLayer>("Assets/Materials/Blockout/TL_ForestGrass.terrainlayer");
        gen.rockLayerTemplate = AssetDatabase.LoadAssetAtPath<TerrainLayer>("Assets/Materials/Blockout/TL_ForestRock.terrainlayer");

        gen.treePrefabA = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/TreeV2(Clone).prefab")
            ?? AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/moitruong/TreeV2.fbx");
        gen.treePrefabB = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/TreeV2(Clone).prefab")
            ?? AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/moitruong/TreeAnime.fbx");
        gen.palmTreePrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Beach/PalmTreePrefab.prefab");
        gen.rockPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Rock.prefab")
            ?? AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/moitruong/Rock.fbx");
        gen.grassTuftPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/grass/Grass_v2.prefab")
            ?? AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/grass/grass.prefab");

        List<GameObject> forage = new List<GameObject>();
        string[] foragePaths =
        {
            "Assets/Data/Beach/Prefabs/Pickup_Coconut.prefab",
            "Assets/Data/Beach/Prefabs/Pickup_Seashell.prefab",
            "Assets/Data/Beach/Prefabs/Pickup_Starfish.prefab",
            "Assets/Data/Beach/Prefabs/Pickup_Pearl.prefab"
        };
        foreach (string fp in foragePaths)
        {
            GameObject pf = AssetDatabase.LoadAssetAtPath<GameObject>(fp);
            if (pf != null) forage.Add(pf);
        }
        gen.beachForagePrefabs = forage.ToArray();

        gen.woodItemData = AssetDatabase.LoadAssetAtPath<ItemData>("Assets/Items/Item_Wood.asset");
        gen.copperOreItem = AssetDatabase.LoadAssetAtPath<ItemData>("Assets/Items/Item_CopperOre.asset");
        gen.ironOreItem = AssetDatabase.LoadAssetAtPath<ItemData>("Assets/Items/Item_IronOre.asset");
        gen.silverOreItem = AssetDatabase.LoadAssetAtPath<ItemData>("Assets/Items/Item_SilverOre.asset");
        gen.mythrilOreItem = AssetDatabase.LoadAssetAtPath<ItemData>("Assets/Items/Item_MythrilOre.asset");
        gen.stoneItem = AssetDatabase.LoadAssetAtPath<ItemData>("Assets/Items/Item_StoneChunk.asset");

        spawner.baseCreaturePrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Slime.prefab");

        EditorSceneManager.MarkSceneDirty(procScene);
        EditorSceneManager.SaveScene(procScene, ProceduralScenePath);

        // 4. Dựng lại MainMenu.unity có màn hình Tạo Đảo Mới (Tên Đảo / Seed / 4 Quần Xã)
        BuildUpgradedMainMenuScene();

        // 5. Cập nhật Build Settings
        ConfigureBuildSettings();

        // 6. Mở sẵn ProceduralIsland.unity để người dùng bấm Play test ngay
        EditorSceneManager.OpenScene(ProceduralScenePath, OpenSceneMode.Single);
        AssetDatabase.SaveAssets();
        Debug.Log("[ProceduralIslandSetup] Đã tạo xong Assets/Scenes/ProceduralIsland.unity và nâng cấp MainMenu.unity (Petit Planet Mode: Curved Horizon + Starsea Voyage)!");
    }

    private static void BuildStarseaVoyageUI()
    {
        GameObject old = GameObject.Find("PetitPlanet_VoyageUI_Canvas");
        if (old != null) Object.DestroyImmediate(old);

        GameObject canvasGo = new GameObject("PetitPlanet_VoyageUI_Canvas");
        Canvas canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 182;

        CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;
        canvasGo.AddComponent<GraphicRaycaster>();

        StarseaVoyageUI ui = canvasGo.AddComponent<StarseaVoyageUI>();

        // 1. Banner góc trên khi đang thám hiểm Tiểu Đảo Hoang
        GameObject banner = CreatePanel(canvasGo.transform, "WildIsletBanner", new Color(0.10f, 0.14f, 0.24f, 0.90f));
        RectTransform brt = banner.GetComponent<RectTransform>();
        brt.anchorMin = new Vector2(0.5f, 1f);
        brt.anchorMax = new Vector2(0.5f, 1f);
        brt.pivot = new Vector2(0.5f, 1f);
        brt.anchoredPosition = new Vector2(0f, -18f);
        brt.sizeDelta = new Vector2(760f, 46f);
        AddOutline(banner, new Color(0.55f, 0.90f, 1f, 0.85f), 1.8f);
        ui.wildIsletBanner = banner;
        ui.wildIsletBannerText = CreateText(banner.transform, "BannerTxt", "★ ĐANG THÁM HIỂM TIỂU ĐẢO HOANG", 18, FontStyles.Bold, TextAlignmentOptions.Center, new Color(1f, 0.92f, 0.58f));
        StretchFull(ui.wildIsletBannerText.rectTransform, 14f, 4f);
        banner.SetActive(false);

        // 2. Bảng chọn Đảo Hoang Du Hành Biển Sao
        GameObject backdrop = CreatePanel(canvasGo.transform, "StarseaVoyagePanel", new Color(0.03f, 0.05f, 0.10f, 0.78f));
        StretchFull(backdrop.GetComponent<RectTransform>(), 0f, 0f);
        ui.voyagePanel = backdrop;

        GameObject card = CreateCenteredCard(backdrop.transform, "VoyageCard", new Vector2(960f, 610f));
        AddOutline(card, new Color(0.52f, 0.88f, 1f, 0.85f), 2.5f);
        ConfigureVLG(card, 30, 24, 12f);

        GameObject top = CreateHRow(card.transform, "TopBar", 48f);
        ui.headerText = CreateText(top.transform, "Title", "DU HÀNH BIỂN SAO (STARSEA VOYAGE)", 30, FontStyles.Bold, TextAlignmentOptions.MidlineLeft, new Color(0.62f, 0.94f, 1f));
        AddLayout(ui.headerText.gameObject, flexibleWidth: 1f);
        ui.closeButton = CreateButton(top.transform, "Btn_Close", "Đóng [ESC]", new Color(0.62f, 0.24f, 0.24f, 1f), 145f, 44f);

        ui.subtitleText = CreateText(card.transform, "Subtitle", "Chọn 1 Tiểu Đảo Hoang ngẫu nhiên để ra khơi!", 18, FontStyles.Italic, TextAlignmentOptions.MidlineLeft, new Color(0.84f, 0.92f, 0.96f));
        SetHeight(ui.subtitleText.gameObject, 42f);

        GameObject listBox = CreatePanel(card.transform, "DestinationList", new Color(0.07f, 0.09f, 0.15f, 0.88f));
        SetHeight(listBox, 330f);
        ConfigureVLG(listBox, 12, 12, 10f);
        ui.destinationListContainer = listBox.transform;

        GameObject botRow = CreateHRow(card.transform, "BottomRow", 54f);
        ui.rerollButton = CreateButton(botRow.transform, "Btn_Reroll", "Dò Tìm 3 Đảo Mới", new Color(0.28f, 0.42f, 0.64f, 1f), 240f, 50f);
        ui.returnHomeButton = CreateButton(botRow.transform, "Btn_ReturnHome", "★ Quay Về Đảo Nhà (Giữ Nguyên Đồ)", new Color(0.18f, 0.62f, 0.44f, 1f), -1f, 50f);
        AddLayout(ui.returnHomeButton.gameObject, flexibleWidth: 1f, preferredHeight: 50f);

        backdrop.SetActive(false);

        // 3. Bảng Trò chuyện & Mời Cư Dân trên Tiểu Đảo Hoang (SettlerRecruitUI)
        SettlerRecruitUI recruitUi = canvasGo.AddComponent<SettlerRecruitUI>();
        GameObject recruitBackdrop = CreatePanel(canvasGo.transform, "SettlerRecruitPanel", new Color(0.03f, 0.05f, 0.10f, 0.78f));
        StretchFull(recruitBackdrop.GetComponent<RectTransform>(), 0f, 0f);
        recruitUi.recruitPanel = recruitBackdrop;

        GameObject recruitCard = CreateCenteredCard(recruitBackdrop.transform, "RecruitCard", new Vector2(780f, 490f));
        AddOutline(recruitCard, new Color(1f, 0.86f, 0.46f, 0.88f), 2.5f);
        ConfigureVLG(recruitCard, 30, 26, 14f);

        recruitUi.nameText = CreateText(recruitCard.transform, "SettlerName", "Người Lữ Hành", 32, FontStyles.Bold, TextAlignmentOptions.MidlineLeft, new Color(1f, 0.90f, 0.52f));
        SetHeight(recruitUi.nameText.gameObject, 42f);

        recruitUi.roleText = CreateText(recruitCard.transform, "SettlerRole", "Nghề nghiệp: Thương nhân", 19, FontStyles.Italic, TextAlignmentOptions.MidlineLeft, new Color(0.65f, 0.92f, 1f));
        SetHeight(recruitUi.roleText.gameObject, 28f);

        GameObject dlgBox = CreatePanel(recruitCard.transform, "DialogueBox", new Color(0.07f, 0.10f, 0.15f, 0.92f));
        SetHeight(dlgBox, 128f);
        recruitUi.dialogueText = CreateText(dlgBox.transform, "DialogueTxt", "", 20, FontStyles.Normal, TextAlignmentOptions.MidlineLeft, Color.white);
        StretchFull(recruitUi.dialogueText.rectTransform, 18f, 12f);

        GameObject benefitBox = CreatePanel(recruitCard.transform, "BenefitBox", new Color(0.10f, 0.20f, 0.18f, 0.92f));
        AddOutline(benefitBox, new Color(0.35f, 0.82f, 0.62f, 0.7f), 1.5f);
        SetHeight(benefitBox, 98f);
        recruitUi.benefitText = CreateText(benefitBox.transform, "BenefitTxt", "", 19, FontStyles.Bold, TextAlignmentOptions.MidlineLeft, new Color(0.68f, 0.98f, 0.80f));
        StretchFull(recruitUi.benefitText.rectTransform, 18f, 10f);

        GameObject recruitBtnRow = CreateHRow(recruitCard.transform, "RecruitButtons", 54f);
        recruitUi.inviteButton = CreateButton(recruitBtnRow.transform, "Btn_Invite", "★ Mời về sống & làm việc tại Đảo Nhà", new Color(0.18f, 0.64f, 0.44f, 1f), -1f, 52f);
        AddLayout(recruitUi.inviteButton.gameObject, flexibleWidth: 1f, preferredHeight: 52f);
        recruitUi.inviteButtonText = recruitUi.inviteButton.GetComponentInChildren<TMP_Text>();
        recruitUi.closeButton = CreateButton(recruitBtnRow.transform, "Btn_CloseRecruit", "Để sau [ESC]", new Color(0.36f, 0.40f, 0.48f, 1f), 180f, 52f);

        recruitBackdrop.SetActive(false);
    }

    private static void BuildUpgradedMainMenuScene()
    {
        Scene menuScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        GameObject camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        Camera cam = camGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.08f, 0.12f, 0.19f, 1f);
        camGo.AddComponent<AudioListener>();

        new GameObject("AudioManager").AddComponent<AudioManager>();

        GameObject es = new GameObject("EventSystem");
        es.AddComponent<EventSystem>();
        es.AddComponent<StandaloneInputModule>();

        GameObject canvasGo = new GameObject("MainMenu_Canvas");
        Canvas canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;
        canvasGo.AddComponent<GraphicRaycaster>();

        MainMenuController ctrl = canvasGo.AddComponent<MainMenuController>();

        GameObject bg = CreatePanel(canvasGo.transform, "Background", new Color(0.07f, 0.11f, 0.17f, 1f));
        StretchFull(bg.GetComponent<RectTransform>(), 0f, 0f);

        GameObject glowBand = CreatePanel(bg.transform, "HorizonGlow", new Color(0.14f, 0.28f, 0.34f, 0.45f));
        RectTransform grt = glowBand.GetComponent<RectTransform>();
        grt.anchorMin = new Vector2(0f, 0.55f);
        grt.anchorMax = new Vector2(1f, 1f);
        grt.offsetMin = Vector2.zero;
        grt.offsetMax = Vector2.zero;

        // 1. HOME PANEL
        GameObject home = CreateCenteredCard(canvasGo.transform, "HomePanel", new Vector2(580f, 690f));
        AddOutline(home, new Color(0.45f, 0.85f, 0.78f, 0.80f), 2.5f);
        ctrl.homePanel = home;
        ConfigureVLG(home, 36, 30, 12f);

        SetHeight(CreateText(home.transform, "GameTitle", "THUNG LŨNG SLIME", 46, FontStyles.Bold, TextAlignmentOptions.Center, new Color(1f, 0.90f, 0.52f)).gameObject, 60f);
        SetHeight(CreateText(home.transform, "GameSub", "Mỗi Người Một Hòn Đảo • Địa Hình & Sinh Vật Ngẫu Nhiên", 19, FontStyles.Italic, TextAlignmentOptions.Center, new Color(0.68f, 0.92f, 0.88f)).gameObject, 28f);

        ctrl.continueButton = CreateButton(home.transform, "Btn_Continue", "TIẾP TỤC CHƠI", new Color(0.18f, 0.60f, 0.44f, 1f), -1f, 58f);
        ctrl.continueSubtitleText = CreateText(home.transform, "ContinueSub", "Chưa có bản lưu", 16, FontStyles.Normal, TextAlignmentOptions.Center, new Color(0.80f, 0.86f, 0.90f));
        SetHeight(ctrl.continueSubtitleText.gameObject, 24f);

        ctrl.openCreateIslandButton = CreateButton(home.transform, "Btn_CreateIsland", "TẠO ĐẢO NGẪU NHIÊN MỚI ★", new Color(0.20f, 0.52f, 0.82f, 1f), -1f, 60f);
        ctrl.newGameButton = CreateButton(home.transform, "Btn_ClassicMap", "Chơi Map Gốc (Cố định)", new Color(0.26f, 0.38f, 0.54f, 1f), -1f, 50f);
        ctrl.openLoadButton = CreateButton(home.transform, "Btn_Load", "Tải Bản Lưu (3 Slot + Autosave)", new Color(0.28f, 0.34f, 0.46f, 1f), -1f, 50f);
        ctrl.openSettingsButton = CreateButton(home.transform, "Btn_Settings", "Cài Đặt", new Color(0.30f, 0.34f, 0.42f, 1f), -1f, 48f);
        ctrl.quitButton = CreateButton(home.transform, "Btn_Quit", "Thoát Game", new Color(0.64f, 0.24f, 0.24f, 1f), -1f, 48f);

        // 2. CREATE ISLAND PANEL
        GameObject createPanel = CreateCenteredCard(canvasGo.transform, "CreateIslandPanel", new Vector2(820f, 610f));
        AddOutline(createPanel, new Color(0.42f, 0.86f, 1f, 0.82f), 2.5f);
        ctrl.createIslandPanel = createPanel;
        ConfigureVLG(createPanel, 32, 26, 14f);

        SetHeight(CreateText(createPanel.transform, "Title", "KIẾN TẠO HÒN ĐẢO CỦA RIÊNG BẠN", 32, FontStyles.Bold, TextAlignmentOptions.Center, new Color(0.58f, 0.92f, 1f)).gameObject, 44f);

        // Tên Đảo
        GameObject nameRow = CreateHRow(createPanel.transform, "NameRow", 50f);
        AddLayout(CreateText(nameRow.transform, "Lbl", "Tên Hòn Đảo:", 21, FontStyles.Bold, TextAlignmentOptions.MidlineLeft, Color.white).gameObject, preferredWidth: 185f);
        ctrl.islandNameInput = CreateInputField(nameRow.transform, "Input_IslandName", "Đảo Slime Xanh");
        AddLayout(ctrl.islandNameInput.gameObject, flexibleWidth: 1f, preferredHeight: 46f);

        // Mã Seed + Random
        GameObject seedRow = CreateHRow(createPanel.transform, "SeedRow", 50f);
        AddLayout(CreateText(seedRow.transform, "Lbl", "Mã Seed Đảo:", 21, FontStyles.Bold, TextAlignmentOptions.MidlineLeft, Color.white).gameObject, preferredWidth: 185f);
        ctrl.islandSeedInput = CreateInputField(seedRow.transform, "Input_IslandSeed", "102026");
        AddLayout(ctrl.islandSeedInput.gameObject, flexibleWidth: 1f, preferredHeight: 46f);
        ctrl.randomizeSeedButton = CreateButton(seedRow.transform, "Btn_RandSeed", "Ngẫu Nhiên", new Color(0.32f, 0.48f, 0.68f, 1f), 165f, 46f);

        // Chọn 4 Quần Xã
        SetHeight(CreateText(createPanel.transform, "BiomeLbl", "Chọn Quần Xã Khởi Đầu (ảnh hưởng địa hình & sinh vật spawn):", 19, FontStyles.Bold, TextAlignmentOptions.MidlineLeft, new Color(1f, 0.90f, 0.60f)).gameObject, 28f);

        GameObject biomeRow = CreateHRow(createPanel.transform, "BiomeRow", 62f);
        ctrl.biomeMeadowButton = CreateButton(biomeRow.transform, "B_Meadow", "Thảo Nguyên", new Color(0.20f, 0.62f, 0.46f, 1f), 180f, 58f);
        ctrl.biomeTropicalButton = CreateButton(biomeRow.transform, "B_Tropical", "Nhiệt Đới", new Color(0.20f, 0.25f, 0.34f, 1f), 180f, 58f);
        ctrl.biomeCrystalButton = CreateButton(biomeRow.transform, "B_Crystal", "Pha Lê", new Color(0.20f, 0.25f, 0.34f, 1f), 180f, 58f);
        ctrl.biomeFrostButton = CreateButton(biomeRow.transform, "B_Frost", "Băng Tuyết", new Color(0.20f, 0.25f, 0.34f, 1f), 180f, 58f);

        GameObject descBox = CreatePanel(createPanel.transform, "BiomeDescBox", new Color(0.08f, 0.11f, 0.16f, 0.92f));
        SetHeight(descBox, 84f);
        ctrl.biomeDescriptionText = CreateText(descBox.transform, "BiomeDesc", "", 19, FontStyles.Normal, TextAlignmentOptions.MidlineLeft, new Color(0.88f, 0.94f, 0.98f));
        StretchFull(ctrl.biomeDescriptionText.rectTransform, 18f, 8f);

        GameObject actionRow = CreateHRow(createPanel.transform, "ActionRow", 58f);
        ctrl.createIslandBackButton = CreateButton(actionRow.transform, "Btn_Back", "Quay Lại", new Color(0.32f, 0.36f, 0.44f, 1f), 180f, 54f);
        ctrl.launchIslandButton = CreateButton(actionRow.transform, "Btn_Launch", "KHỞI TẠO & VÀO ĐẢO NGAY!", new Color(0.18f, 0.64f, 0.44f, 1f), -1f, 54f);
        AddLayout(ctrl.launchIslandButton.gameObject, flexibleWidth: 1f, preferredHeight: 54f);

        createPanel.SetActive(false);

        // 3. LOAD PANEL
        GameObject loadPanel = CreateCenteredCard(canvasGo.transform, "LoadPanel", new Vector2(860f, 580f));
        ctrl.loadPanel = loadPanel;
        ConfigureVLG(loadPanel, 30, 24, 12f);
        SetHeight(CreateText(loadPanel.transform, "Title", "CHỌN BẢN LƯU ĐỂ TIẾP TỤC", 32, FontStyles.Bold, TextAlignmentOptions.Center, new Color(0.55f, 0.90f, 1f)).gameObject, 44f);

        ctrl.slotRows = new MainMenuSaveRowRefs[4];
        for (int s = 0; s < 4; s++)
        {
            GameObject rGo = CreatePanel(loadPanel.transform, $"SlotRow_{s}", new Color(0.14f, 0.18f, 0.25f, 0.95f));
            SetHeight(rGo, 82f);
            HorizontalLayoutGroup hlg = rGo.AddComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(16, 16, 10, 10);
            hlg.spacing = 10f;
            hlg.childAlignment = TextAnchor.MiddleLeft;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;

            TMP_Text info = CreateText(rGo.transform, "Info", s == 0 ? "Autosave" : $"Ô Lưu {s}", 18, FontStyles.Normal, TextAlignmentOptions.MidlineLeft, Color.white);
            AddLayout(info.gameObject, flexibleWidth: 1f);
            Button bLoad = CreateButton(rGo.transform, "Btn_Load", "Vào Chơi", new Color(0.20f, 0.58f, 0.42f, 1f), 125f, 46f);
            Button bDel = CreateButton(rGo.transform, "Btn_Del", "Xóa", new Color(0.62f, 0.24f, 0.24f, 1f), 85f, 46f);
            ctrl.slotRows[s] = new MainMenuSaveRowRefs { slotIndex = s, infoText = info, loadButton = bLoad, deleteButton = bDel };
        }
        ctrl.loadBackButton = CreateButton(loadPanel.transform, "Btn_Back", "Quay Lại", new Color(0.32f, 0.36f, 0.44f, 1f), -1f, 50f);
        loadPanel.SetActive(false);

        // 4. SETTINGS PANEL
        GameObject setPanel = CreateCenteredCard(canvasGo.transform, "SettingsPanel", new Vector2(680f, 560f));
        ctrl.settingsPanel = setPanel;
        ConfigureVLG(setPanel, 32, 24, 14f);
        SetHeight(CreateText(setPanel.transform, "Title", "CÀI ĐẶT HỆ THỐNG", 32, FontStyles.Bold, TextAlignmentOptions.Center, new Color(1f, 0.90f, 0.58f)).gameObject, 44f);
        CreateSliderRow(setPanel.transform, "Âm lượng Tổng", 0.85f, out ctrl.masterSlider, out ctrl.masterValueText);
        CreateSliderRow(setPanel.transform, "Nhạc nền (BGM)", 0.55f, out ctrl.bgmSlider, out ctrl.bgmValueText);
        CreateSliderRow(setPanel.transform, "Hiệu ứng (SFX)", 0.85f, out ctrl.sfxSlider, out ctrl.sfxValueText);
        CreateSliderRow(setPanel.transform, "Môi trường (Mưa/Gió)", 0.50f, out ctrl.ambientSlider, out ctrl.ambientValueText);

        GameObject qRow = CreateHRow(setPanel.transform, "QualityRow", 48f);
        AddLayout(CreateText(qRow.transform, "Lbl", "Chất lượng Đồ họa", 22, FontStyles.Normal, TextAlignmentOptions.MidlineLeft, Color.white).gameObject, flexibleWidth: 1f);
        ctrl.qualityButton = CreateButton(qRow.transform, "Btn_Quality", "High", new Color(0.24f, 0.44f, 0.66f, 1f), 200f, 44f);
        ctrl.qualityValueText = ctrl.qualityButton.GetComponentInChildren<TMP_Text>();

        GameObject fsRow = CreateHRow(setPanel.transform, "FsRow", 44f);
        AddLayout(CreateText(fsRow.transform, "Lbl", "Toàn màn hình (Fullscreen)", 22, FontStyles.Normal, TextAlignmentOptions.MidlineLeft, Color.white).gameObject, flexibleWidth: 1f);
        ctrl.fullscreenToggle = CreateStyledToggle(fsRow.transform, "Toggle_FS");

        ctrl.settingsBackButton = CreateButton(setPanel.transform, "Btn_Back", "Lưu & Quay Lại", new Color(0.20f, 0.58f, 0.42f, 1f), -1f, 52f);
        setPanel.SetActive(false);

        // 5. LOADING PANEL
        GameObject loadOverlay = CreatePanel(canvasGo.transform, "LoadingPanel", new Color(0.05f, 0.08f, 0.12f, 0.98f));
        StretchFull(loadOverlay.GetComponent<RectTransform>(), 0f, 0f);
        ctrl.loadingPanel = loadOverlay;

        GameObject loadCard = CreateCenteredCard(loadOverlay.transform, "LoadBox", new Vector2(680f, 185f));
        ConfigureVLG(loadCard, 32, 28, 18f);
        ctrl.loadingStatusText = CreateText(loadCard.transform, "Status", "Đang kiến tạo hòn đảo...", 23, FontStyles.Bold, TextAlignmentOptions.Center, Color.white);
        SetHeight(ctrl.loadingStatusText.gameObject, 38f);

        GameObject barBg = CreatePanel(loadCard.transform, "BarBg", new Color(0.16f, 0.20f, 0.28f, 1f));
        SetHeight(barBg, 28f);
        GameObject barFill = CreatePanel(barBg.transform, "BarFill", new Color(0.28f, 0.80f, 0.58f, 1f));
        StretchFull(barFill.GetComponent<RectTransform>(), 3f, 3f);
        Image fillImg = barFill.GetComponent<Image>();
        fillImg.type = Image.Type.Filled;
        fillImg.fillMethod = Image.FillMethod.Horizontal;
        fillImg.fillAmount = 0.2f;
        ctrl.loadingBarFill = fillImg;
        loadOverlay.SetActive(false);

        EditorSceneManager.SaveScene(menuScene, MainMenuScenePath);
    }

    private static void ConfigureBuildSettings()
    {
        List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>();
        if (File.Exists(MainMenuScenePath)) scenes.Add(new EditorBuildSettingsScene(MainMenuScenePath, true));
        if (File.Exists(ProceduralScenePath)) scenes.Add(new EditorBuildSettingsScene(ProceduralScenePath, true));
        if (File.Exists(BaseGameScenePath)) scenes.Add(new EditorBuildSettingsScene(BaseGameScenePath, true));
        if (File.Exists(SampleScenePath)) scenes.Add(new EditorBuildSettingsScene(SampleScenePath, true));
        EditorBuildSettings.scenes = scenes.ToArray();
    }

    #region UI Factory Helpers
    private static void ConfigureVLG(GameObject go, int padX, int padY, float spacing)
    {
        VerticalLayoutGroup vlg = go.AddComponent<VerticalLayoutGroup>();
        vlg.padding = new RectOffset(padX, padX, padY, padY);
        vlg.spacing = spacing;
        vlg.childAlignment = TextAnchor.UpperCenter;
        vlg.childControlWidth = true;
        vlg.childControlHeight = true;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;
    }

    private static TMP_InputField CreateInputField(Transform parent, string name, string defaultText)
    {
        GameObject go = CreatePanel(parent, name, new Color(0.07f, 0.10f, 0.15f, 1f));
        AddOutline(go, new Color(0.42f, 0.65f, 0.80f, 0.75f), 1.5f);

        GameObject textArea = new GameObject("TextArea", typeof(RectTransform), typeof(RectMask2D));
        textArea.transform.SetParent(go.transform, false);
        StretchFull(textArea.GetComponent<RectTransform>(), 14f, 6f);

        TMP_Text textComp = CreateText(textArea.transform, "Text", defaultText, 21, FontStyles.Normal, TextAlignmentOptions.MidlineLeft, Color.white);
        StretchFull(textComp.rectTransform, 0f, 0f);

        TMP_InputField input = go.AddComponent<TMP_InputField>();
        input.textViewport = textArea.GetComponent<RectTransform>();
        input.textComponent = textComp;
        input.text = defaultText;
        return input;
    }

    private static GameObject CreatePanel(Transform parent, string name, Color color)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.transform.SetParent(parent, false);
        go.GetComponent<Image>().color = color;
        return go;
    }

    private static GameObject CreateCenteredCard(Transform parent, string name, Vector2 size)
    {
        GameObject card = CreatePanel(parent, name, new Color(0.10f, 0.14f, 0.20f, 0.97f));
        RectTransform rt = card.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = size;
        AddOutline(card, new Color(0.45f, 0.65f, 0.80f, 0.65f), 2f);
        return card;
    }

    private static GameObject CreateHRow(Transform parent, string name, float height)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        SetHeight(go, height);
        HorizontalLayoutGroup hlg = go.AddComponent<HorizontalLayoutGroup>();
        hlg.spacing = 12f;
        hlg.childAlignment = TextAnchor.MiddleLeft;
        hlg.childControlWidth = true;
        hlg.childControlHeight = true;
        hlg.childForceExpandWidth = false;
        return go;
    }

    private static void CreateSliderRow(Transform parent, string label, float defVal, out Slider slider, out TMP_Text valText)
    {
        GameObject row = CreateHRow(parent, "Row_" + label, 44f);
        AddLayout(CreateText(row.transform, "Lbl", label, 21, FontStyles.Normal, TextAlignmentOptions.MidlineLeft, Color.white).gameObject, preferredWidth: 240f, preferredHeight: 40f);
        GameObject sGo = new GameObject("Slider", typeof(RectTransform));
        sGo.transform.SetParent(row.transform, false);
        AddLayout(sGo, flexibleWidth: 1f, preferredHeight: 28f);

        slider = sGo.AddComponent<Slider>();
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.value = defVal;

        GameObject bg = CreatePanel(sGo.transform, "Background", new Color(0.22f, 0.26f, 0.34f, 1f));
        RectTransform bgRt = bg.GetComponent<RectTransform>();
        bgRt.anchorMin = new Vector2(0f, 0.25f);
        bgRt.anchorMax = new Vector2(1f, 0.75f);
        bgRt.offsetMin = Vector2.zero;
        bgRt.offsetMax = Vector2.zero;

        GameObject fa = new GameObject("FillArea", typeof(RectTransform));
        fa.transform.SetParent(sGo.transform, false);
        RectTransform faRt = fa.GetComponent<RectTransform>();
        faRt.anchorMin = new Vector2(0f, 0.25f);
        faRt.anchorMax = new Vector2(1f, 0.75f);
        faRt.offsetMin = new Vector2(5f, 0f);
        faRt.offsetMax = new Vector2(-5f, 0f);

        GameObject fill = CreatePanel(fa.transform, "Fill", new Color(0.32f, 0.74f, 0.62f, 1f));
        StretchFull(fill.GetComponent<RectTransform>(), 0f, 0f);

        GameObject ha = new GameObject("HandleArea", typeof(RectTransform));
        ha.transform.SetParent(sGo.transform, false);
        StretchFull(ha.GetComponent<RectTransform>(), 10f, 0f);

        GameObject handle = CreatePanel(ha.transform, "Handle", Color.white);
        handle.GetComponent<RectTransform>().sizeDelta = new Vector2(22f, 26f);

        slider.fillRect = fill.GetComponent<RectTransform>();
        slider.handleRect = handle.GetComponent<RectTransform>();
        slider.targetGraphic = handle.GetComponent<Image>();

        valText = CreateText(row.transform, "Val", "", 20, FontStyles.Bold, TextAlignmentOptions.MidlineRight, new Color(0.85f, 0.94f, 0.98f));
        AddLayout(valText.gameObject, preferredWidth: 74f, preferredHeight: 40f);
    }

    private static Toggle CreateStyledToggle(Transform parent, string name)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Toggle));
        go.transform.SetParent(parent, false);
        AddLayout(go, preferredWidth: 36f, preferredHeight: 36f);
        GameObject bg = CreatePanel(go.transform, "Background", new Color(0.22f, 0.26f, 0.34f, 1f));
        StretchFull(bg.GetComponent<RectTransform>(), 0f, 0f);
        GameObject check = CreatePanel(bg.transform, "Checkmark", new Color(0.30f, 0.82f, 0.60f, 1f));
        StretchFull(check.GetComponent<RectTransform>(), 6f, 6f);
        Toggle tgl = go.GetComponent<Toggle>();
        tgl.targetGraphic = bg.GetComponent<Image>();
        tgl.graphic = check.GetComponent<Image>();
        tgl.isOn = Screen.fullScreen;
        return tgl;
    }

    private static Button CreateButton(Transform parent, string name, string label, Color bg, float width, float height)
    {
        GameObject go = CreatePanel(parent, name, bg);
        AddLayout(go, preferredWidth: width, preferredHeight: height);
        Button btn = go.AddComponent<Button>();
        TMP_Text txt = CreateText(go.transform, "Text", label, 20, FontStyles.Bold, TextAlignmentOptions.Center, Color.white);
        StretchFull(txt.rectTransform, 8f, 2f);
        return btn;
    }

    private static TMP_Text CreateText(Transform parent, string name, string content, float size, FontStyles style, TextAlignmentOptions align, Color color)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        TextMeshProUGUI tmp = go.GetComponent<TextMeshProUGUI>();
        tmp.text = content;
        tmp.fontSize = size;
        tmp.fontStyle = style;
        tmp.alignment = align;
        tmp.color = color;
        tmp.richText = true;
        tmp.textWrappingMode = TextWrappingModes.Normal;
        return tmp;
    }

    private static void StretchFull(RectTransform rt, float px, float py)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(px, py);
        rt.offsetMax = new Vector2(-px, -py);
    }

    private static void SetHeight(GameObject go, float h)
    {
        LayoutElement le = go.GetComponent<LayoutElement>() ?? go.AddComponent<LayoutElement>();
        le.preferredHeight = h;
        le.minHeight = h;
    }

    private static void AddLayout(GameObject go, float preferredWidth = -1f, float preferredHeight = -1f, float flexibleWidth = -1f)
    {
        LayoutElement le = go.GetComponent<LayoutElement>() ?? go.AddComponent<LayoutElement>();
        if (preferredWidth >= 0f) { le.preferredWidth = preferredWidth; le.minWidth = preferredWidth; }
        if (preferredHeight >= 0f) { le.preferredHeight = preferredHeight; le.minHeight = preferredHeight; }
        if (flexibleWidth >= 0f) le.flexibleWidth = flexibleWidth;
    }

    private static void AddOutline(GameObject go, Color color, float thickness)
    {
        Outline o = go.AddComponent<Outline>();
        o.effectColor = color;
        o.effectDistance = new Vector2(thickness, -thickness);
    }
    #endregion
}
