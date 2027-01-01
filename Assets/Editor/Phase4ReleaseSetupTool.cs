using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Editor Tool 1-click hoàn thiện Phase 4:
/// 1. Gắn FarmUpgradeManager + Phase4_UpgradeUI_Canvas ([U] Nâng cấp Cuốc/Tưới 1x3 & 3x3, Balo, Trạm Slime) vào Scene game hiện tại
/// 2. Tạo Scene khởi động chuẩn thương mại Assets/Scenes/MainMenu.unity (Continue / New Game / Load 3 Slots / Settings / Loading Screen)
/// 3. Cập nhật EditorBuildSettings (MainMenu = [0], CropMutationTestMap = [1], SampleScene = [2])
/// </summary>
public static class Phase4ReleaseSetupTool
{
    private const string CoreRootName = "--- CORE_SYSTEMS ---";
    private const string UpgradeCanvasName = "Phase4_UpgradeUI_Canvas";
    private const string MainMenuScenePath = "Assets/Scenes/MainMenu.unity";
    private const string GameScenePath = "Assets/Scenes/CropMutationTestMap.unity";
    private const string SampleScenePath = "Assets/Scenes/SampleScene.unity";

    [MenuItem("Tools/SlimeGame/Setup Phase 4 Upgrades, MainMenu & BuildSettings (Full)")]
    public static void SetupPhase4Full()
    {
        string originalScenePath = EditorSceneManager.GetActiveScene().path;

        // 1. Setup FarmUpgradeManager + Upgrade UI vào Scene game chính
        if (!string.Equals(originalScenePath, GameScenePath, System.StringComparison.OrdinalIgnoreCase) &&
            System.IO.File.Exists(GameScenePath))
        {
            EditorSceneManager.OpenScene(GameScenePath, OpenSceneMode.Single);
        }

        SetupFarmUpgradesInCurrentScene();
        EditorSceneManager.SaveOpenScenes();

        // 2. Tạo/Cập nhật MainMenu.unity
        BuildMainMenuScene();

        // 3. Cập nhật Build Settings
        ConfigureBuildSettings();

        // 4. Mở lại Scene game chính để người dùng test ngay
        if (System.IO.File.Exists(GameScenePath))
            EditorSceneManager.OpenScene(GameScenePath, OpenSceneMode.Single);

        AssetDatabase.SaveAssets();
        Debug.Log("[Phase4Setup] Hoàn tất Phase 4: Nâng cấp Công cụ/Nông trại [U], Scene MainMenu.unity và Build Settings!");
    }

    private static void SetupFarmUpgradesInCurrentScene()
    {
        // Gỡ bỏ hoàn toàn bảng nâng cấp bằng tiền [U] cũ (kỹ năng trồng trọt & công cụ nay thuần Hybrid: Rèn Đúc + Kỹ Năng)
        GameObject oldCanvas = GameObject.Find(UpgradeCanvasName);
        if (oldCanvas != null) Object.DestroyImmediate(oldCanvas);

        GameObject root = GameObject.Find(CoreRootName);
        if (root != null)
        {
            Transform oldMgr = root.transform.Find("FarmUpgradeManager");
            if (oldMgr != null) Object.DestroyImmediate(oldMgr.gameObject);
        }

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
    }

    private static void BuildMainMenuScene()
    {
        Scene menuScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // Camera nền bầu trời hoàng hôn nông trại ấm áp
        GameObject camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        Camera cam = camGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.08f, 0.12f, 0.19f, 1f);
        camGo.AddComponent<AudioListener>();

        // AudioManager nhẹ cho Main Menu
        GameObject audioGo = new GameObject("AudioManager");
        audioGo.AddComponent<AudioManager>();

        // EventSystem
        GameObject es = new GameObject("EventSystem");
        es.AddComponent<EventSystem>();
        es.AddComponent<StandaloneInputModule>();

        // Canvas MainMenu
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

        // Background trang trí
        GameObject bg = CreatePanel(canvasGo.transform, "Background", new Color(0.07f, 0.11f, 0.17f, 1f));
        StretchFull(bg.GetComponent<RectTransform>(), 0f, 0f);

        // Dải ánh sáng trang trí phía trên
        GameObject glowBand = CreatePanel(bg.transform, "HorizonGlow", new Color(0.14f, 0.28f, 0.34f, 0.45f));
        RectTransform grt = glowBand.GetComponent<RectTransform>();
        grt.anchorMin = new Vector2(0f, 0.55f);
        grt.anchorMax = new Vector2(1f, 1f);
        grt.offsetMin = Vector2.zero;
        grt.offsetMax = Vector2.zero;

        // 1. Home Panel
        GameObject home = CreateCenteredCard(canvasGo.transform, "HomePanel", new Vector2(560f, 640f));
        AddOutline(home, new Color(0.45f, 0.85f, 0.78f, 0.80f), 2.5f);
        ctrl.homePanel = home;

        VerticalLayoutGroup hvlg = home.AddComponent<VerticalLayoutGroup>();
        hvlg.padding = new RectOffset(38, 38, 34, 34);
        hvlg.spacing = 14f;
        hvlg.childAlignment = TextAnchor.UpperCenter;
        hvlg.childControlWidth = true;
        hvlg.childControlHeight = true;
        hvlg.childForceExpandWidth = true;
        hvlg.childForceExpandHeight = false;

        TMP_Text gameTitle = CreateText(home.transform, "GameTitle", "THUNG LŨNG SLIME", 46, FontStyles.Bold, TextAlignmentOptions.Center, new Color(1f, 0.90f, 0.52f));
        SetHeight(gameTitle.gameObject, 64f);

        TMP_Text gameSub = CreateText(home.transform, "GameSubtitle", "Nông Trại Đột Biến • Rèn Đúc • Thuần Hóa Slime", 20, FontStyles.Italic, TextAlignmentOptions.Center, new Color(0.68f, 0.90f, 0.88f));
        SetHeight(gameSub.gameObject, 32f);

        ctrl.continueButton = CreateButton(home.transform, "Btn_Continue", "TIẾP TỤC CHƠI", new Color(0.18f, 0.60f, 0.44f, 1f), -1f, 62f);
        ctrl.continueSubtitleText = CreateText(home.transform, "ContinueSub", "Chưa có bản lưu", 16, FontStyles.Normal, TextAlignmentOptions.Center, new Color(0.80f, 0.86f, 0.90f));
        SetHeight(ctrl.continueSubtitleText.gameObject, 24f);

        ctrl.newGameButton = CreateButton(home.transform, "Btn_NewGame", "CHƠI MỚI", new Color(0.22f, 0.48f, 0.74f, 1f), -1f, 58f);
        ctrl.openLoadButton = CreateButton(home.transform, "Btn_Load", "TẢI BẢN LƯU (3 SLOT)", new Color(0.28f, 0.36f, 0.52f, 1f), -1f, 56f);
        ctrl.openSettingsButton = CreateButton(home.transform, "Btn_Settings", "CÀI ĐẶT", new Color(0.30f, 0.34f, 0.42f, 1f), -1f, 54f);
        ctrl.quitButton = CreateButton(home.transform, "Btn_Quit", "THOÁT GAME", new Color(0.64f, 0.24f, 0.24f, 1f), -1f, 54f);

        // 2. Load Panel
        GameObject loadPanel = CreateCenteredCard(canvasGo.transform, "LoadPanel", new Vector2(820f, 580f));
        ctrl.loadPanel = loadPanel;
        VerticalLayoutGroup lvlg = loadPanel.AddComponent<VerticalLayoutGroup>();
        lvlg.padding = new RectOffset(30, 30, 26, 26);
        lvlg.spacing = 14f;
        lvlg.childControlWidth = true;
        lvlg.childControlHeight = true;
        lvlg.childForceExpandWidth = true;
        lvlg.childForceExpandHeight = false;

        TMP_Text lTitle = CreateText(loadPanel.transform, "Title", "CHỌN BẢN LƯU ĐỂ TIẾP TỤC", 32, FontStyles.Bold, TextAlignmentOptions.Center, new Color(0.55f, 0.90f, 1f));
        SetHeight(lTitle.gameObject, 46f);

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

            TMP_Text info = CreateText(rGo.transform, "Info", s == 0 ? "Autosave" : $"Ô Lưu {s}", 19, FontStyles.Normal, TextAlignmentOptions.MidlineLeft, Color.white);
            AddLayout(info.gameObject, flexibleWidth: 1f);

            Button bLoad = CreateButton(rGo.transform, "Btn_Load", "Vào Chơi", new Color(0.20f, 0.58f, 0.42f, 1f), 125f, 46f);
            Button bDel = CreateButton(rGo.transform, "Btn_Del", "Xóa", new Color(0.62f, 0.24f, 0.24f, 1f), 85f, 46f);

            ctrl.slotRows[s] = new MainMenuSaveRowRefs
            {
                slotIndex = s,
                infoText = info,
                loadButton = bLoad,
                deleteButton = bDel
            };
        }

        ctrl.loadBackButton = CreateButton(loadPanel.transform, "Btn_Back", "Quay Lại", new Color(0.32f, 0.36f, 0.44f, 1f), -1f, 50f);
        loadPanel.SetActive(false);

        // 3. Settings Panel
        GameObject setPanel = CreateCenteredCard(canvasGo.transform, "SettingsPanel", new Vector2(680f, 560f));
        ctrl.settingsPanel = setPanel;
        VerticalLayoutGroup svlg = setPanel.AddComponent<VerticalLayoutGroup>();
        svlg.padding = new RectOffset(32, 32, 26, 26);
        svlg.spacing = 14f;
        svlg.childControlWidth = true;
        svlg.childControlHeight = true;
        svlg.childForceExpandWidth = true;
        svlg.childForceExpandHeight = false;

        TMP_Text sTitle = CreateText(setPanel.transform, "Title", "CÀI ĐẶT HỆ THỐNG", 32, FontStyles.Bold, TextAlignmentOptions.Center, new Color(1f, 0.90f, 0.58f));
        SetHeight(sTitle.gameObject, 46f);

        CreateSliderRow(setPanel.transform, "Âm lượng Tổng", 0.85f, out ctrl.masterSlider, out ctrl.masterValueText);
        CreateSliderRow(setPanel.transform, "Nhạc nền (BGM)", 0.55f, out ctrl.bgmSlider, out ctrl.bgmValueText);
        CreateSliderRow(setPanel.transform, "Hiệu ứng (SFX)", 0.85f, out ctrl.sfxSlider, out ctrl.sfxValueText);
        CreateSliderRow(setPanel.transform, "Môi trường (Mưa/Gió)", 0.50f, out ctrl.ambientSlider, out ctrl.ambientValueText);

        GameObject qRow = CreateHRow(setPanel.transform, "QualityRow", 48f);
        TMP_Text qLbl = CreateText(qRow.transform, "Label", "Chất lượng Đồ họa", 22, FontStyles.Normal, TextAlignmentOptions.MidlineLeft, Color.white);
        AddLayout(qLbl.gameObject, flexibleWidth: 1f);
        ctrl.qualityButton = CreateButton(qRow.transform, "Btn_Quality", "High", new Color(0.24f, 0.44f, 0.66f, 1f), 200f, 44f);
        ctrl.qualityValueText = ctrl.qualityButton.GetComponentInChildren<TMP_Text>();

        GameObject fsRow = CreateHRow(setPanel.transform, "FullscreenRow", 44f);
        TMP_Text fsLbl = CreateText(fsRow.transform, "Label", "Toàn màn hình (Fullscreen)", 22, FontStyles.Normal, TextAlignmentOptions.MidlineLeft, Color.white);
        AddLayout(fsLbl.gameObject, flexibleWidth: 1f);
        ctrl.fullscreenToggle = CreateStyledToggle(fsRow.transform, "Toggle_FS");

        ctrl.settingsBackButton = CreateButton(setPanel.transform, "Btn_Back", "Lưu & Quay Lại", new Color(0.20f, 0.58f, 0.42f, 1f), -1f, 52f);
        setPanel.SetActive(false);

        // 4. Loading Screen Panel
        GameObject loadOverlay = CreatePanel(canvasGo.transform, "LoadingPanel", new Color(0.05f, 0.08f, 0.12f, 0.98f));
        StretchFull(loadOverlay.GetComponent<RectTransform>(), 0f, 0f);
        ctrl.loadingPanel = loadOverlay;

        GameObject loadCard = CreateCenteredCard(loadOverlay.transform, "LoadBox", new Vector2(640f, 180f));
        VerticalLayoutGroup ldVlg = loadCard.AddComponent<VerticalLayoutGroup>();
        ldVlg.padding = new RectOffset(32, 32, 30, 30);
        ldVlg.spacing = 20f;
        ldVlg.childControlWidth = true;
        ldVlg.childControlHeight = true;
        ldVlg.childForceExpandWidth = true;
        ldVlg.childForceExpandHeight = false;

        ctrl.loadingStatusText = CreateText(loadCard.transform, "Status", "Đang tải thế giới nông trại...", 24, FontStyles.Bold, TextAlignmentOptions.Center, Color.white);
        SetHeight(ctrl.loadingStatusText.gameObject, 36f);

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
        if (System.IO.File.Exists(MainMenuScenePath))
            scenes.Add(new EditorBuildSettingsScene(MainMenuScenePath, true));
        if (System.IO.File.Exists(GameScenePath))
            scenes.Add(new EditorBuildSettingsScene(GameScenePath, true));
        if (System.IO.File.Exists(SampleScenePath))
            scenes.Add(new EditorBuildSettingsScene(SampleScenePath, true));

        EditorBuildSettings.scenes = scenes.ToArray();
    }

    #region UI Helpers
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
        TMP_Text lbl = CreateText(row.transform, "Label", label, 21, FontStyles.Normal, TextAlignmentOptions.MidlineLeft, Color.white);
        AddLayout(lbl.gameObject, preferredWidth: 240f, preferredHeight: 40f);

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
        TMP_Text txt = CreateText(go.transform, "Text", label, 21, FontStyles.Bold, TextAlignmentOptions.Center, Color.white);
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
