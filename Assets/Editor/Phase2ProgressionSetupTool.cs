using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Editor Tool 1-click cài đặt trọn gói Phase 2 vào Scene đang mở:
/// 1. Gắn SkillProgressionManager, CollectionAlmanacManager, QuestManager vào --- CORE_SYSTEMS ---
/// 2. Dựng Phase2_ProgressionUI_Canvas (Quest Tracker HUD, Sổ Tay 3 Tab [J], Bảng Nấu Ăn)
/// 3. Dựng Bếp Lửa Đồng Quê 3D (FarmCookingStation) cạnh FarmHouse / Player
/// </summary>
public static class Phase2ProgressionSetupTool
{
    private const string CoreRootName = "--- CORE_SYSTEMS ---";
    private const string ProgressionCanvasName = "Phase2_ProgressionUI_Canvas";
    private const string CookingStationName = "FarmCookingStation";

    [MenuItem("Tools/SlimeGame/Setup Phase 2 Progression Systems (Full)")]
    public static void SetupPhase2Full()
    {
        SetupProgressionManagers();
        SetupProgressionUI();
        SetupCookingStation3D();

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        AssetDatabase.SaveAssets();
        Debug.Log("[Phase2Setup] Hoàn tất cài đặt Phase 2 (Skills, Almanac, Quests, Journal UI [J], Cooking Station 3D)!");
    }

    private static void SetupProgressionManagers()
    {
        GameObject root = GameObject.Find(CoreRootName);
        if (root == null)
            root = new GameObject(CoreRootName);

        GetOrCreateChild<SkillProgressionManager>(root.transform, "SkillProgressionManager");
        GetOrCreateChild<CollectionAlmanacManager>(root.transform, "CollectionAlmanacManager");
        GetOrCreateChild<QuestManager>(root.transform, "QuestManager");
    }

    private static T GetOrCreateChild<T>(Transform parent, string childName) where T : Component
    {
        T existing = Object.FindAnyObjectByType<T>(FindObjectsInactive.Include);
        if (existing != null) return existing;

        Transform t = parent.Find(childName);
        GameObject go = t != null ? t.gameObject : new GameObject(childName);
        go.transform.SetParent(parent, false);
        T comp = go.GetComponent<T>() ?? go.AddComponent<T>();
        EditorUtility.SetDirty(go);
        return comp;
    }

    private static void SetupProgressionUI()
    {
        GameObject old = GameObject.Find(ProgressionCanvasName);
        if (old != null) Object.DestroyImmediate(old);

        GameObject canvasGo = new GameObject(ProgressionCanvasName);
        Canvas canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 180;

        CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        canvasGo.AddComponent<GraphicRaycaster>();

        JournalUIController journalUI = canvasGo.AddComponent<JournalUIController>();
        CookingUIController cookingUI = canvasGo.AddComponent<CookingUIController>();

        BuildQuestTrackerHUD(canvasGo.transform, journalUI);
        BuildJournalWindow(canvasGo.transform, journalUI);
        BuildCookingWindow(canvasGo.transform, cookingUI);

        EditorUtility.SetDirty(canvasGo);
    }

    private static void BuildQuestTrackerHUD(Transform canvasRoot, JournalUIController journalUI)
    {
        GameObject tracker = CreatePanel(canvasRoot, "QuestTrackerHUD", new Color(0.08f, 0.12f, 0.17f, 0.80f));
        RectTransform rt = tracker.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(1f, 1f);
        rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot = new Vector2(1f, 1f);
        rt.anchoredPosition = new Vector2(-24f, -135f);
        rt.sizeDelta = new Vector2(360f, 118f);
        AddOutline(tracker, new Color(0.95f, 0.82f, 0.45f, 0.55f), 1.5f);

        VerticalLayoutGroup vlg = tracker.AddComponent<VerticalLayoutGroup>();
        vlg.padding = new RectOffset(14, 14, 10, 10);
        vlg.spacing = 4f;
        vlg.childControlWidth = true;
        vlg.childControlHeight = true;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;

        journalUI.questTrackerRoot = tracker;
        journalUI.trackerTitleText = CreateText(tracker.transform, "TrackerTitle", "NHIỆM VỤ [J]", 18, FontStyles.Bold, TextAlignmentOptions.MidlineLeft, new Color(1f, 0.88f, 0.52f));
        SetHeight(journalUI.trackerTitleText.gameObject, 24f);

        journalUI.trackerDetailText = CreateText(tracker.transform, "TrackerDetail", "Đang tải nhiệm vụ...", 16, FontStyles.Normal, TextAlignmentOptions.TopLeft, Color.white);
        SetHeight(journalUI.trackerDetailText.gameObject, 68f);
    }

    private static void BuildJournalWindow(Transform canvasRoot, JournalUIController journalUI)
    {
        GameObject backdrop = CreatePanel(canvasRoot, "JournalPanel", new Color(0.04f, 0.06f, 0.09f, 0.72f));
        StretchFull(backdrop.GetComponent<RectTransform>(), 0f, 0f);
        journalUI.journalPanel = backdrop;

        GameObject card = CreatePanel(backdrop.transform, "JournalCard", new Color(0.10f, 0.13f, 0.19f, 0.98f));
        RectTransform crt = card.GetComponent<RectTransform>();
        crt.anchorMin = new Vector2(0.5f, 0.5f);
        crt.anchorMax = new Vector2(0.5f, 0.5f);
        crt.pivot = new Vector2(0.5f, 0.5f);
        crt.sizeDelta = new Vector2(1020f, 700f);
        AddOutline(card, new Color(0.45f, 0.78f, 0.68f, 0.70f), 2f);

        VerticalLayoutGroup vlg = card.AddComponent<VerticalLayoutGroup>();
        vlg.padding = new RectOffset(28, 28, 24, 24);
        vlg.spacing = 14f;
        vlg.childControlWidth = true;
        vlg.childControlHeight = true;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;

        // Top Bar
        GameObject topBar = CreateHRow(card.transform, "TopBar", 50f);
        TMP_Text title = CreateText(topBar.transform, "Title", "SỔ TAY NÔNG TRẠI", 32, FontStyles.Bold, TextAlignmentOptions.MidlineLeft, new Color(1f, 0.90f, 0.58f));
        AddLayout(title.gameObject, flexibleWidth: 1f);
        journalUI.closeButton = CreateButton(topBar.transform, "Btn_Close", "Đóng [ESC]", new Color(0.62f, 0.24f, 0.24f, 1f), 145f, 44f);

        // Tabs Bar
        GameObject tabBar = CreateHRow(card.transform, "TabBar", 48f);
        journalUI.tabQuestsButton = CreateButton(tabBar.transform, "Tab_Quests", "Nhiệm Vụ", new Color(0.22f, 0.56f, 0.44f, 1f), 220f, 46f);
        journalUI.tabSkillsButton = CreateButton(tabBar.transform, "Tab_Skills", "Kỹ Năng Nghề", new Color(0.20f, 0.24f, 0.32f, 1f), 220f, 46f);
        journalUI.tabAlmanacButton = CreateButton(tabBar.transform, "Tab_Almanac", "Bách Khoa Sưu Tập", new Color(0.20f, 0.24f, 0.32f, 1f), 250f, 46f);

        // Header summary
        journalUI.headerSummaryText = CreateText(card.transform, "HeaderSummary", "Tiến độ tổng quan", 19, FontStyles.Normal, TextAlignmentOptions.MidlineLeft, new Color(0.84f, 0.92f, 0.96f));
        SetHeight(journalUI.headerSummaryText.gameObject, 30f);

        // Scrollable List
        journalUI.contentContainer = CreateScrollList(card.transform, "JournalScroll", 485f);

        backdrop.SetActive(false);
    }

    private static void BuildCookingWindow(Transform canvasRoot, CookingUIController cookingUI)
    {
        GameObject backdrop = CreatePanel(canvasRoot, "CookingPanel", new Color(0.05f, 0.04f, 0.03f, 0.72f));
        StretchFull(backdrop.GetComponent<RectTransform>(), 0f, 0f);
        cookingUI.cookingPanel = backdrop;

        GameObject card = CreatePanel(backdrop.transform, "CookingCard", new Color(0.14f, 0.11f, 0.10f, 0.98f));
        RectTransform crt = card.GetComponent<RectTransform>();
        crt.anchorMin = new Vector2(0.5f, 0.5f);
        crt.anchorMax = new Vector2(0.5f, 0.5f);
        crt.pivot = new Vector2(0.5f, 0.5f);
        crt.sizeDelta = new Vector2(920f, 650f);
        AddOutline(card, new Color(0.95f, 0.62f, 0.24f, 0.80f), 2f);

        VerticalLayoutGroup vlg = card.AddComponent<VerticalLayoutGroup>();
        vlg.padding = new RectOffset(28, 28, 24, 24);
        vlg.spacing = 14f;
        vlg.childControlWidth = true;
        vlg.childControlHeight = true;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;

        GameObject topBar = CreateHRow(card.transform, "TopBar", 50f);
        cookingUI.titleText = CreateText(topBar.transform, "Title", "BẾP LỬA ĐỒNG QUÊ", 32, FontStyles.Bold, TextAlignmentOptions.MidlineLeft, new Color(1f, 0.82f, 0.45f));
        AddLayout(cookingUI.titleText.gameObject, flexibleWidth: 1f);
        cookingUI.closeButton = CreateButton(topBar.transform, "Btn_Close", "Đóng [ESC]", new Color(0.62f, 0.24f, 0.24f, 1f), 145f, 44f);

        TMP_Text sub = CreateText(card.transform, "Sub", "Nấu nông sản & cá tươi thành bữa ăn nóng hồi HP/Stamina và nhận Buff mạnh!", 18, FontStyles.Italic, TextAlignmentOptions.MidlineLeft, new Color(0.92f, 0.85f, 0.78f));
        SetHeight(sub.gameObject, 28f);

        cookingUI.recipeListContainer = CreateScrollList(card.transform, "CookingScroll", 495f);

        backdrop.SetActive(false);
    }

    private static void SetupCookingStation3D()
    {
        if (Object.FindAnyObjectByType<CookingStation>() != null)
            return;

        // Xác định vị trí đặt bếp hợp lý gần FarmHouse hoặc Player
        Vector3 spawnPos = new Vector3(4f, 0f, 4f);
        GameObject house = GameObject.Find("--- STRUCTURES ---/FarmHouse") ?? GameObject.Find("FarmHouse");
        if (house != null)
        {
            spawnPos = house.transform.position + new Vector3(6.8f, 0f, 2.5f);
        }
        else
        {
            ThirdPersonMovement player = Object.FindAnyObjectByType<ThirdPersonMovement>();
            if (player != null)
                spawnPos = player.transform.position + player.transform.forward * 4f + player.transform.right * 3f;
        }

        // Dò mặt đất (Terrain hoặc Raycast)
        if (Terrain.activeTerrain != null)
            spawnPos.y = Terrain.activeTerrain.SampleHeight(spawnPos) + Terrain.activeTerrain.transform.position.y;
        else if (Physics.Raycast(spawnPos + Vector3.up * 20f, Vector3.down, out RaycastHit hit, 50f))
            spawnPos.y = hit.point.y;

        GameObject stationGo = new GameObject(CookingStationName);
        stationGo.transform.position = spawnPos;

        Shader lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        Material stoneMat = CreateMat(lit, new Color(0.42f, 0.41f, 0.40f));
        Material potMat = CreateMat(lit, new Color(0.16f, 0.17f, 0.20f));
        Material woodMat = CreateMat(lit, new Color(0.42f, 0.25f, 0.12f));
        Material fireMat = CreateMat(lit, new Color(1f, 0.45f, 0.10f), emissive: true);

        // Vòng đá bếp lửa
        for (int i = 0; i < 8; i++)
        {
            float ang = i * Mathf.PI * 2f / 8f;
            GameObject stone = GameObject.CreatePrimitive(PrimitiveType.Cube);
            stone.name = $"HearthStone_{i}";
            stone.transform.SetParent(stationGo.transform, false);
            stone.transform.localPosition = new Vector3(Mathf.Cos(ang) * 0.62f, 0.14f, Mathf.Sin(ang) * 0.62f);
            stone.transform.localRotation = Quaternion.Euler(0f, -ang * Mathf.Rad2Deg, 0f);
            stone.transform.localScale = new Vector3(0.32f, 0.28f, 0.44f);
            stone.GetComponent<Renderer>().sharedMaterial = stoneMat;
            Object.DestroyImmediate(stone.GetComponent<Collider>());
        }

        // Củi & Lõi lửa phát sáng
        GameObject fire = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        fire.name = "EmberGlow";
        fire.transform.SetParent(stationGo.transform, false);
        fire.transform.localPosition = new Vector3(0f, 0.18f, 0f);
        fire.transform.localScale = new Vector3(0.55f, 0.26f, 0.55f);
        fire.GetComponent<Renderer>().sharedMaterial = fireMat;
        Object.DestroyImmediate(fire.GetComponent<Collider>());

        // 2 trụ gỗ treo nồi + thanh ngang
        CreateBeam(stationGo.transform, "StandLeft", new Vector3(-0.72f, 0.72f, 0f), new Vector3(0.10f, 1.44f, 0.10f), woodMat);
        CreateBeam(stationGo.transform, "StandRight", new Vector3(0.72f, 0.72f, 0f), new Vector3(0.10f, 1.44f, 0.10f), woodMat);
        CreateBeam(stationGo.transform, "CrossBar", new Vector3(0f, 1.38f, 0f), new Vector3(1.60f, 0.09f, 0.09f), woodMat);

        // Nồi gang treo trên lửa
        GameObject pot = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        pot.name = "IronCookingPot";
        pot.transform.SetParent(stationGo.transform, false);
        pot.transform.localPosition = new Vector3(0f, 0.66f, 0f);
        pot.transform.localScale = new Vector3(0.72f, 0.30f, 0.72f);
        pot.GetComponent<Renderer>().sharedMaterial = potMat;
        Object.DestroyImmediate(pot.GetComponent<Collider>());

        // Đèn lửa ấm
        GameObject lightGo = new GameObject("CampfireLight");
        lightGo.transform.SetParent(stationGo.transform, false);
        lightGo.transform.localPosition = new Vector3(0f, 0.55f, 0f);
        Light pt = lightGo.AddComponent<Light>();
        pt.type = LightType.Point;
        pt.color = new Color(1f, 0.62f, 0.24f);
        pt.intensity = 2.4f;
        pt.range = 6.5f;

        BoxCollider col = stationGo.AddComponent<BoxCollider>();
        col.center = new Vector3(0f, 0.65f, 0f);
        col.size = new Vector3(1.5f, 1.3f, 1.3f);

        CookingStation cs = stationGo.AddComponent<CookingStation>();
        cs.EnsureDefaultRecipes();
        EditorUtility.SetDirty(stationGo);
    }

    private static void CreateBeam(Transform parent, string name, Vector3 pos, Vector3 scale, Material mat)
    {
        GameObject g = GameObject.CreatePrimitive(PrimitiveType.Cube);
        g.name = name;
        g.transform.SetParent(parent, false);
        g.transform.localPosition = pos;
        g.transform.localScale = scale;
        g.GetComponent<Renderer>().sharedMaterial = mat;
        Object.DestroyImmediate(g.GetComponent<Collider>());
    }

    private static Material CreateMat(Shader shader, Color color, bool emissive = false)
    {
        Material m = new Material(shader);
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
        if (m.HasProperty("_Color")) m.SetColor("_Color", color);
        if (emissive)
        {
            m.EnableKeyword("_EMISSION");
            if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", color * 2.2f);
        }
        return m;
    }

    #region UI Factory Helpers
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
        vlg.spacing = 10f;
        vlg.padding = new RectOffset(6, 6, 6, 6);
        vlg.childControlWidth = true;
        vlg.childControlHeight = true;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;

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
        TMP_Text txt = CreateText(go.transform, "Text", label, 20, FontStyles.Bold, TextAlignmentOptions.Center, Color.white);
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
