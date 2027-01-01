using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Editor Tool 1-click cài đặt trọn gói Phase 3 vào Scene đang mở:
/// 1. Thêm FestivalManager vào --- CORE_SYSTEMS ---
/// 2. Gắn VillagerNPC (Hội thoại + Tặng quà lên Tim [T]) lên toàn bộ ShopNPC trong chợ
/// 3. Dựng Trạm Nuôi Slime 3D (FarmSlimeSanctuary) gắn sẵn Slime.prefab
/// 4. Dựng Phase3_WorldUI_Canvas (Minimap + Bản đồ toàn cảnh [M] + Fast Travel + Slime Ranch UI + Hộp thoại NPC)
/// </summary>
public static class Phase3WorldSetupTool
{
    private const string CoreRootName = "--- CORE_SYSTEMS ---";
    private const string WorldCanvasName = "Phase3_WorldUI_Canvas";
    private const string SanctuaryName = "FarmSlimeSanctuary";

    [MenuItem("Tools/SlimeGame/Setup Phase 3 World, Slime Ranch & Map (Full)")]
    public static void SetupPhase3Full()
    {
        SetupFestivalManager();
        UpgradeExistingShopNPCsToVillagers();
        SetupSlimeSanctuary3D();
        SetupWorldUI();

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        AssetDatabase.SaveAssets();
        Debug.Log("[Phase3Setup] Hoàn tất cài đặt Phase 3 (Slime Ranching, Villager Dialogue/Hearts, Seasonal Festivals, Minimap & World Map [M])!");
    }

    private static void SetupFestivalManager()
    {
        GameObject root = GameObject.Find(CoreRootName);
        if (root == null) root = new GameObject(CoreRootName);

        if (Object.FindAnyObjectByType<FestivalManager>(FindObjectsInactive.Include) == null)
        {
            GameObject go = new GameObject("FestivalManager");
            go.transform.SetParent(root.transform, false);
            go.AddComponent<FestivalManager>();
            EditorUtility.SetDirty(go);
        }
    }

    private static void UpgradeExistingShopNPCsToVillagers()
    {
        ShopNPC[] shops = Object.FindObjectsByType<ShopNPC>(FindObjectsInactive.Include);
        string[] presetNames = { "Bác Hai Hạt Giống", "Cô Mai Thu Mua", "Chú Tám Làng Chài", "Bác Ba Thợ Rèn" };
        string[] presetRoles = { "Chủ Gian Hàng Hạt Giống", "Thương Nhân Nông Sản", "Lão Ngư Dân Bãi Biển", "Nghệ Nhân Rèn Đúc" };
        string[][] presetLoved =
        {
            new[] { "Item_Carrot", "Item_Tomato", "Item_CrystalMelon" },
            new[] { "Item_Apple", "Item_Grape", "Item_GoldenPeach", "Item_StarBerry" },
            new[] { "Item_GoldenKoi", "Item_GiantCatfish", "Pearl", "Coconut" },
            new[] { "Item_IronOre", "Item_MythrilOre", "Item_SilverOre" }
        };

        for (int i = 0; i < shops.Length; i++)
        {
            ShopNPC shop = shops[i];
            if (shop == null) continue;

            VillagerNPC villager = shop.GetComponent<VillagerNPC>();
            if (villager == null)
                villager = shop.gameObject.AddComponent<VillagerNPC>();

            int pIdx = i % presetNames.Length;
            villager.villagerId = $"villager_{i + 1}_{shop.gameObject.name}";
            villager.villagerName = presetNames[pIdx];
            villager.roleTitle = !string.IsNullOrWhiteSpace(shop.shopTitle) ? shop.shopTitle : presetRoles[pIdx];
            villager.lovedItemIds = presetLoved[pIdx];
            villager.interactRadius = Mathf.Max(3.2f, shop.interactRadius);
            villager.talkKey = KeyCode.T;

            // Gợi ý nhẹ phím [T] ngay trên prompt Shop nếu muốn người chơi dễ thấy
            if (string.IsNullOrWhiteSpace(shop.promptMessage))
                shop.promptMessage = $"[F] {shop.shopTitle}  |  [T] Trò chuyện ({villager.villagerName})";

            EditorUtility.SetDirty(shop);
            EditorUtility.SetDirty(villager);
        }
    }

    private static void SetupSlimeSanctuary3D()
    {
        SlimeSanctuaryStation existing = Object.FindAnyObjectByType<SlimeSanctuaryStation>();
        if (existing != null)
        {
            AssignSlimePrefabIfMissing(existing);
            return;
        }

        Vector3 spawnPos = new Vector3(-6.5f, 0f, 3.5f);
        GameObject house = GameObject.Find("--- STRUCTURES ---/FarmHouse") ?? GameObject.Find("FarmHouse");
        if (house != null)
        {
            spawnPos = house.transform.position + new Vector3(-7.2f, 0f, 3.2f);
        }
        else
        {
            ThirdPersonMovement player = Object.FindAnyObjectByType<ThirdPersonMovement>();
            if (player != null)
                spawnPos = player.transform.position - player.transform.right * 4.5f + player.transform.forward * 4f;
        }

        if (Terrain.activeTerrain != null)
            spawnPos.y = Terrain.activeTerrain.SampleHeight(spawnPos) + Terrain.activeTerrain.transform.position.y;
        else if (Physics.Raycast(spawnPos + Vector3.up * 20f, Vector3.down, out RaycastHit hit, 50f))
            spawnPos.y = hit.point.y;

        GameObject go = new GameObject(SanctuaryName);
        go.transform.position = spawnPos;

        Shader lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        Material stoneMat = CreateMat(lit, new Color(0.46f, 0.50f, 0.56f));
        Material crystalMat = CreateMat(lit, new Color(0.30f, 0.88f, 1.00f), emissive: true);
        Material woodMat = CreateMat(lit, new Color(0.48f, 0.30f, 0.16f));

        // Bệ đá tròn trung tâm
        GameObject ped = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        ped.name = "SanctuaryPedestal";
        ped.transform.SetParent(go.transform, false);
        ped.transform.localPosition = new Vector3(0f, 0.18f, 0f);
        ped.transform.localScale = new Vector3(2.2f, 0.18f, 2.2f);
        ped.GetComponent<Renderer>().sharedMaterial = stoneMat;
        Object.DestroyImmediate(ped.GetComponent<Collider>());

        // Trụ tinh thể Slime phát sáng
        GameObject crystal = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        crystal.name = "SlimeBeaconOrb";
        crystal.transform.SetParent(go.transform, false);
        crystal.transform.localPosition = new Vector3(0f, 1.15f, 0f);
        crystal.transform.localScale = new Vector3(0.62f, 0.72f, 0.62f);
        crystal.GetComponent<Renderer>().sharedMaterial = crystalMat;
        Object.DestroyImmediate(crystal.GetComponent<Collider>());

        // 4 cột gỗ rào mini quanh trạm
        Vector3[] posts = { new(-1.1f, 0.45f, -1.1f), new(1.1f, 0.45f, -1.1f), new(-1.1f, 0.45f, 1.1f), new(1.1f, 0.45f, 1.1f) };
        for (int i = 0; i < posts.Length; i++)
        {
            GameObject p = GameObject.CreatePrimitive(PrimitiveType.Cube);
            p.name = $"FencePost_{i}";
            p.transform.SetParent(go.transform, false);
            p.transform.localPosition = posts[i];
            p.transform.localScale = new Vector3(0.16f, 0.90f, 0.16f);
            p.GetComponent<Renderer>().sharedMaterial = woodMat;
            Object.DestroyImmediate(p.GetComponent<Collider>());
        }

        // Ánh sáng xanh ngọc dịu nhẹ
        GameObject lightGo = new GameObject("SanctuaryLight");
        lightGo.transform.SetParent(go.transform, false);
        lightGo.transform.localPosition = new Vector3(0f, 1.35f, 0f);
        Light pt = lightGo.AddComponent<Light>();
        pt.type = LightType.Point;
        pt.color = new Color(0.35f, 0.90f, 1f);
        pt.intensity = 2.0f;
        pt.range = 6.5f;

        BoxCollider col = go.AddComponent<BoxCollider>();
        col.center = new Vector3(0f, 0.75f, 0f);
        col.size = new Vector3(2.2f, 1.5f, 2.2f);

        SlimeSanctuaryStation station = go.AddComponent<SlimeSanctuaryStation>();
        AssignSlimePrefabIfMissing(station);
        EditorUtility.SetDirty(go);
    }

    private static void AssignSlimePrefabIfMissing(SlimeSanctuaryStation station)
    {
        if (station == null || station.slimeVisualPrefab != null) return;
        GameObject pf = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Slime.prefab");
        if (pf != null)
        {
            station.slimeVisualPrefab = pf;
            EditorUtility.SetDirty(station);
        }
    }

    private static void SetupWorldUI()
    {
        GameObject old = GameObject.Find(WorldCanvasName);
        if (old != null) Object.DestroyImmediate(old);

        GameObject canvasGo = new GameObject(WorldCanvasName);
        Canvas canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 175;

        CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        canvasGo.AddComponent<GraphicRaycaster>();

        WorldMapUIController mapUI = canvasGo.AddComponent<WorldMapUIController>();
        SlimeRanchUIController ranchUI = canvasGo.AddComponent<SlimeRanchUIController>();
        DialogueUIController dialogueUI = canvasGo.AddComponent<DialogueUIController>();

        BuildMinimapAndWorldMap(canvasGo.transform, mapUI);
        BuildSlimeRanchWindow(canvasGo.transform, ranchUI);
        BuildDialogueWindow(canvasGo.transform, dialogueUI);

        EditorUtility.SetDirty(canvasGo);
    }

    private static void BuildMinimapAndWorldMap(Transform root, WorldMapUIController mapUI)
    {
        // 1. Minimap góc dưới bên phải
        GameObject mini = CreatePanel(root, "MinimapRoot", new Color(0.06f, 0.10f, 0.14f, 0.84f));
        RectTransform mrt = mini.GetComponent<RectTransform>();
        mrt.anchorMin = new Vector2(1f, 0f);
        mrt.anchorMax = new Vector2(1f, 0f);
        mrt.pivot = new Vector2(1f, 0f);
        mrt.anchoredPosition = new Vector2(-24f, 24f);
        mrt.sizeDelta = new Vector2(196f, 224f);
        AddOutline(mini, new Color(0.45f, 0.82f, 0.78f, 0.72f), 2f);
        mapUI.minimapRoot = mini;

        GameObject area = CreatePanel(mini.transform, "RadarArea", new Color(0.10f, 0.17f, 0.16f, 0.92f));
        RectTransform art = area.GetComponent<RectTransform>();
        art.anchorMin = new Vector2(0f, 0f);
        art.anchorMax = new Vector2(1f, 1f);
        art.offsetMin = new Vector2(8f, 34f);
        art.offsetMax = new Vector2(-8f, -8f);
        mapUI.minimapArea = art;

        // Player arrow ở tâm Radar
        GameObject arrow = CreatePanel(area.transform, "PlayerArrow", new Color(1f, 1f, 1f, 1f));
        RectTransform prt = arrow.GetComponent<RectTransform>();
        prt.anchorMin = new Vector2(0.5f, 0.5f);
        prt.anchorMax = new Vector2(0.5f, 0.5f);
        prt.sizeDelta = new Vector2(10f, 14f);
        mapUI.minimapPlayerArrow = prt;

        TMP_Text coords = CreateText(mini.transform, "CoordsText", "[M] Bản đồ", 15, FontStyles.Bold, TextAlignmentOptions.Center, new Color(0.85f, 0.95f, 0.98f));
        RectTransform crt = coords.rectTransform;
        crt.anchorMin = new Vector2(0f, 0f);
        crt.anchorMax = new Vector2(1f, 0f);
        crt.pivot = new Vector2(0.5f, 0f);
        crt.anchoredPosition = new Vector2(0f, 6f);
        crt.sizeDelta = new Vector2(0f, 24f);
        mapUI.minimapCoordsText = coords;

        // 2. Full World Map Overlay (Phím M)
        GameObject backdrop = CreatePanel(root, "FullWorldMapPanel", new Color(0.03f, 0.05f, 0.08f, 0.80f));
        StretchFull(backdrop.GetComponent<RectTransform>(), 0f, 0f);
        mapUI.fullMapPanel = backdrop;

        GameObject card = CreatePanel(backdrop.transform, "MapCard", new Color(0.09f, 0.13f, 0.18f, 0.98f));
        RectTransform cardRt = card.GetComponent<RectTransform>();
        cardRt.anchorMin = new Vector2(0.5f, 0.5f);
        cardRt.anchorMax = new Vector2(0.5f, 0.5f);
        cardRt.sizeDelta = new Vector2(960f, 700f);
        AddOutline(card, new Color(0.45f, 0.82f, 0.78f, 0.80f), 2f);

        VerticalLayoutGroup vlg = card.AddComponent<VerticalLayoutGroup>();
        vlg.padding = new RectOffset(26, 26, 20, 20);
        vlg.spacing = 12f;
        vlg.childControlWidth = true;
        vlg.childControlHeight = true;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;

        GameObject top = CreateHRow(card.transform, "TopBar", 48f);
        mapUI.fullMapHeaderText = CreateText(top.transform, "Title", "BẢN ĐỒ THUNG LŨNG SLIME", 30, FontStyles.Bold, TextAlignmentOptions.MidlineLeft, new Color(1f, 0.90f, 0.58f));
        AddLayout(mapUI.fullMapHeaderText.gameObject, flexibleWidth: 1f);
        mapUI.fastTravelHomeButton = CreateButton(top.transform, "Btn_FastTravel", "Về Nhà Nhanh (-5 ST)", new Color(0.20f, 0.58f, 0.44f, 1f), 220f, 44f);
        mapUI.closeMapButton = CreateButton(top.transform, "Btn_CloseMap", "Đóng [M]", new Color(0.62f, 0.24f, 0.24f, 1f), 130f, 44f);

        GameObject fullArea = CreatePanel(card.transform, "FullMapArea", new Color(0.11f, 0.19f, 0.17f, 0.96f));
        SetHeight(fullArea, 540f);
        AddOutline(fullArea, new Color(0.32f, 0.55f, 0.50f, 0.65f), 1.5f);
        mapUI.fullMapArea = fullArea.GetComponent<RectTransform>();

        GameObject fullArrow = CreatePanel(fullArea.transform, "FullPlayerArrow", new Color(1f, 0.35f, 0.35f, 1f));
        RectTransform fart = fullArrow.GetComponent<RectTransform>();
        fart.anchorMin = new Vector2(0.5f, 0.5f);
        fart.anchorMax = new Vector2(0.5f, 0.5f);
        fart.sizeDelta = new Vector2(14f, 20f);
        mapUI.fullMapPlayerArrow = fart;

        TMP_Text legend = CreateText(card.transform, "Legend",
            "<color=#59EB8C>■ Nhà</color>   <color=#FFD647>■ Chợ/NPC</color>   <color=#AD8FF2>■ Hang Động</color>   <color=#FF7347>■ Lò Rèn</color>   <color=#FFA640>■ Bếp Ăn</color>   <color=#52DBFF>■ Trạm Slime</color>   <color=#3DADFF>■ Bãi Biển</color>   <color=#FF5959>■ Bạn</color>",
            17, FontStyles.Normal, TextAlignmentOptions.Center, Color.white);
        SetHeight(legend.gameObject, 28f);

        backdrop.SetActive(false);
    }

    private static void BuildSlimeRanchWindow(Transform root, SlimeRanchUIController ranchUI)
    {
        GameObject backdrop = CreatePanel(root, "SlimeRanchPanel", new Color(0.04f, 0.06f, 0.10f, 0.74f));
        StretchFull(backdrop.GetComponent<RectTransform>(), 0f, 0f);
        ranchUI.ranchPanel = backdrop;

        GameObject card = CreatePanel(backdrop.transform, "RanchCard", new Color(0.10f, 0.14f, 0.21f, 0.98f));
        RectTransform crt = card.GetComponent<RectTransform>();
        crt.anchorMin = new Vector2(0.5f, 0.5f);
        crt.anchorMax = new Vector2(0.5f, 0.5f);
        crt.sizeDelta = new Vector2(960f, 650f);
        AddOutline(card, new Color(0.38f, 0.86f, 1f, 0.78f), 2f);

        VerticalLayoutGroup vlg = card.AddComponent<VerticalLayoutGroup>();
        vlg.padding = new RectOffset(28, 28, 24, 24);
        vlg.spacing = 12f;
        vlg.childControlWidth = true;
        vlg.childControlHeight = true;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;

        GameObject top = CreateHRow(card.transform, "TopBar", 48f);
        ranchUI.titleText = CreateText(top.transform, "Title", "TRẠM THUẦN HÓA SLIME", 31, FontStyles.Bold, TextAlignmentOptions.MidlineLeft, new Color(0.55f, 0.92f, 1f));
        AddLayout(ranchUI.titleText.gameObject, flexibleWidth: 1f);
        ranchUI.closeButton = CreateButton(top.transform, "Btn_Close", "Đóng [ESC]", new Color(0.62f, 0.24f, 0.24f, 1f), 140f, 44f);

        ranchUI.resourceSummaryText = CreateText(card.transform, "Summary", "Đàn Slime: 0/6", 20, FontStyles.Normal, TextAlignmentOptions.MidlineLeft, Color.white);
        SetHeight(ranchUI.resourceSummaryText.gameObject, 30f);

        GameObject adoptRow = CreateHRow(card.transform, "AdoptRow", 66f);
        ranchUI.adoptWatererButton = CreateButton(adoptRow.transform, "Btn_Waterer", "Slime Nước (Tưới)\n180 G + 2 Gel", new Color(0.18f, 0.52f, 0.78f, 1f), 290f, 64f);
        ranchUI.adoptFertilizerButton = CreateButton(adoptRow.transform, "Btn_Fertilizer", "Slime Tinh Thể (Đột biến)\n260 G + 2 Gel", new Color(0.50f, 0.28f, 0.76f, 1f), 295f, 64f);
        ranchUI.adoptHarvesterButton = CreateButton(adoptRow.transform, "Btn_Harvester", "Slime Mật Ong (Thu hoạch)\n320 G + 2 Gel", new Color(0.76f, 0.56f, 0.14f, 1f), 295f, 64f);

        GameObject actRow = CreateHRow(card.transform, "ActionRow", 46f);
        ranchUI.feedAllButton = CreateButton(actRow.transform, "Btn_FeedAll", "Cho Cả Đàn Ăn (+♥)", new Color(0.20f, 0.58f, 0.42f, 1f), 255f, 44f);
        ranchUI.recallAllButton = CreateButton(actRow.transform, "Btn_RecallAll", "Triệu Hồi Về Trạm", new Color(0.28f, 0.36f, 0.48f, 1f), 235f, 44f);
        ranchUI.expandSanctuaryButton = CreateButton(actRow.transform, "Btn_Expand", "Mở Rộng (+3 Slime: 8 Gỗ/6 Đá/4 Gel)", new Color(0.68f, 0.44f, 0.16f, 1f), 385f, 44f);

        ranchUI.slimeListContainer = CreateScrollList(card.transform, "SlimeRosterScroll", 350f);
        backdrop.SetActive(false);
    }

    private static void BuildDialogueWindow(Transform root, DialogueUIController dialogueUI)
    {
        GameObject panel = CreatePanel(root, "VillagerDialoguePanel", new Color(0.08f, 0.11f, 0.16f, 0.96f));
        RectTransform rt = panel.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0f);
        rt.anchorMax = new Vector2(0.5f, 0f);
        rt.pivot = new Vector2(0.5f, 0f);
        rt.anchoredPosition = new Vector2(0f, 118f);
        rt.sizeDelta = new Vector2(920f, 275f);
        AddOutline(panel, new Color(1f, 0.85f, 0.48f, 0.78f), 2f);
        dialogueUI.dialoguePanel = panel;

        VerticalLayoutGroup vlg = panel.AddComponent<VerticalLayoutGroup>();
        vlg.padding = new RectOffset(28, 28, 20, 20);
        vlg.spacing = 10f;
        vlg.childControlWidth = true;
        vlg.childControlHeight = true;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;

        GameObject header = CreateHRow(panel.transform, "Header", 36f);
        dialogueUI.speakerNameText = CreateText(header.transform, "Speaker", "Cư Dân", 25, FontStyles.Bold, TextAlignmentOptions.MidlineLeft, new Color(1f, 0.90f, 0.56f));
        AddLayout(dialogueUI.speakerNameText.gameObject, flexibleWidth: 1f);
        dialogueUI.heartsText = CreateText(header.transform, "Hearts", "♥♥♥♡♡♡♡♡♡♡", 22, FontStyles.Bold, TextAlignmentOptions.MidlineRight, new Color(1f, 0.50f, 0.55f));
        AddLayout(dialogueUI.heartsText.gameObject, preferredWidth: 320f);

        dialogueUI.dialogueBodyText = CreateText(panel.transform, "Body", "Chào buổi sáng!", 21, FontStyles.Normal, TextAlignmentOptions.TopLeft, Color.white);
        SetHeight(dialogueUI.dialogueBodyText.gameObject, 118f);

        GameObject btnRow = CreateHRow(panel.transform, "Buttons", 48f);
        dialogueUI.chatButton = CreateButton(btnRow.transform, "Btn_Chat", "Trò Chuyện (+Tim)", new Color(0.22f, 0.56f, 0.44f, 1f), 240f, 46f);
        dialogueUI.giftButton = CreateButton(btnRow.transform, "Btn_Gift", "Tặng Quà Đang Cầm", new Color(0.76f, 0.42f, 0.54f, 1f), 320f, 46f);
        dialogueUI.giftButtonText = dialogueUI.giftButton.GetComponentInChildren<TMP_Text>();
        dialogueUI.closeButton = CreateButton(btnRow.transform, "Btn_Close", "Tạm Biệt [ESC]", new Color(0.32f, 0.36f, 0.44f, 1f), 200f, 46f);

        panel.SetActive(false);
    }

    #region Helpers
    private static Material CreateMat(Shader shader, Color color, bool emissive = false)
    {
        Material m = new Material(shader);
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
        if (m.HasProperty("_Color")) m.SetColor("_Color", color);
        if (emissive)
        {
            m.EnableKeyword("_EMISSION");
            if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", color * 2.0f);
        }
        return m;
    }

    private static Transform CreateScrollList(Transform parent, string name, float height)
    {
        GameObject scrollGo = CreatePanel(parent, name, new Color(0.07f, 0.09f, 0.13f, 0.85f));
        SetHeight(scrollGo, height);
        ScrollRect sr = scrollGo.AddComponent<ScrollRect>();
        sr.horizontal = false;
        sr.vertical = true;
        sr.scrollSensitivity = 32f;

        GameObject viewport = CreatePanel(scrollGo.transform, "Viewport", new Color(1f, 1f, 1f, 0.01f));
        StretchFull(viewport.GetComponent<RectTransform>(), 8f, 8f);
        viewport.AddComponent<Mask>().showMaskGraphic = false;

        GameObject content = new GameObject("Content", typeof(RectTransform));
        content.transform.SetParent(viewport.transform, false);
        RectTransform crt = content.GetComponent<RectTransform>();
        crt.anchorMin = new Vector2(0f, 1f);
        crt.anchorMax = new Vector2(1f, 1f);
        crt.pivot = new Vector2(0.5f, 1f);
        crt.offsetMin = Vector2.zero;
        crt.offsetMax = Vector2.zero;

        VerticalLayoutGroup vlg = content.AddComponent<VerticalLayoutGroup>();
        vlg.spacing = 8f;
        vlg.padding = new RectOffset(6, 6, 6, 6);
        vlg.childControlWidth = true;
        vlg.childControlHeight = true;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;
        vlg.childForceExpandWidth = true;

        ContentSizeFitter csf = content.AddComponent<ContentSizeFitter>();
        csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        sr.viewport = viewport.GetComponent<RectTransform>();
        sr.content = crt;
        return content.transform;
    }

    private static GameObject CreatePanel(Transform parent, string name, Color color)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.transform.SetParent(parent, false);
        go.GetComponent<Image>().color = color;
        return go;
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

    private static Button CreateButton(Transform parent, string name, string label, Color bg, float width, float height)
    {
        GameObject go = CreatePanel(parent, name, bg);
        AddLayout(go, preferredWidth: width, preferredHeight: height);
        Button btn = go.AddComponent<Button>();
        TMP_Text txt = CreateText(go.transform, "Text", label, 18, FontStyles.Bold, TextAlignmentOptions.Center, Color.white);
        StretchFull(txt.rectTransform, 6f, 2f);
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
