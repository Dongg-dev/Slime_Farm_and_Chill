using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Editor Tool 1-click cài đặt trọn gói Phase 1 vào Scene đang mở:
/// 1. Quét toàn bộ ItemData, CropData, CropMutationData, FruitTreeData tạo Assets/Resources/GameAssetRegistry.asset
/// 2. Dựng cụm --- CORE_SYSTEMS --- (GameStateManager, AudioManager, SaveSystem, PlayerLifecycleManager)
/// 3. Dựng sẵn Canvas UI: Pause Menu + Save/Load 3 slot + Settings + Day Summary + Toast Banner
/// </summary>
public static class Phase1CoreSetupTool
{
    private const string RegistryDir = "Assets/Resources";
    private const string RegistryPath = "Assets/Resources/GameAssetRegistry.asset";
    private const string CoreRootName = "--- CORE_SYSTEMS ---";
    private const string SystemCanvasName = "Phase1_SystemUI_Canvas";

    [MenuItem("Tools/SlimeGame/Setup Phase 1 Core Systems (Full)")]
    public static void SetupPhase1Full()
    {
        GameAssetRegistry registry = RebuildAssetRegistryInternal();
        SetupCoreManagersInScene(registry, out PlayerLifecycleManager lifecycle);
        SetupSystemUIInScene(lifecycle);

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        AssetDatabase.SaveAssets();
        Debug.Log("[Phase1Setup] Hoàn tất cài đặt Phase 1 (GameStateManager, AudioManager, SaveSystem, PlayerLifecycleManager, Pause/Settings/DaySummary UI)!");
    }

    [MenuItem("Tools/SlimeGame/Rebuild GameAssetRegistry Only")]
    public static void RebuildAssetRegistryMenu()
    {
        RebuildAssetRegistryInternal();
        AssetDatabase.SaveAssets();
    }

    private static GameAssetRegistry RebuildAssetRegistryInternal()
    {
        if (!AssetDatabase.IsValidFolder(RegistryDir))
            AssetDatabase.CreateFolder("Assets", "Resources");

        GameAssetRegistry registry = AssetDatabase.LoadAssetAtPath<GameAssetRegistry>(RegistryPath);
        if (registry == null)
        {
            registry = ScriptableObject.CreateInstance<GameAssetRegistry>();
            AssetDatabase.CreateAsset(registry, RegistryPath);
        }

        registry.items = LoadAllAssetsOfType<ItemData>();
        registry.crops = LoadAllAssetsOfType<CropData>();
        registry.mutations = LoadAllAssetsOfType<CropMutationData>();
        registry.fruitTrees = LoadAllAssetsOfType<FruitTreeData>();

        // Tự dò prefab SoilPlot & Trellis từ PlayerFarming trong Scene hoặc trong Assets/Prefabs
        PlayerFarming farming = Object.FindAnyObjectByType<PlayerFarming>();
        if (farming != null && farming.soilPlotPrefab != null)
            registry.defaultSoilPlotPrefab = farming.soilPlotPrefab;
        if (farming != null && farming.defaultTrellisPrefab != null)
            registry.defaultTrellisPrefab = farming.defaultTrellisPrefab;

        if (registry.defaultSoilPlotPrefab == null)
        {
            string[] prefabGuids = AssetDatabase.FindAssets("t:Prefab");
            foreach (string guid in prefabGuids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                GameObject pf = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (pf != null && pf.GetComponent<SoilPlot>() != null)
                {
                    registry.defaultSoilPlotPrefab = pf;
                    break;
                }
            }
        }

        registry.RebuildLookups();
        EditorUtility.SetDirty(registry);
        Debug.Log($"[Phase1Setup] Đã cập nhật GameAssetRegistry: {registry.items.Count} Items, {registry.crops.Count} Crops, {registry.mutations.Count} Mutations, {registry.fruitTrees.Count} FruitTrees.");
        return registry;
    }

    private static List<T> LoadAllAssetsOfType<T>() where T : ScriptableObject
    {
        List<T> list = new List<T>();
        string[] guids = AssetDatabase.FindAssets($"t:{typeof(T).Name}");
        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null && !list.Contains(asset))
                list.Add(asset);
        }
        list.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
        return list;
    }

    private static void SetupCoreManagersInScene(GameAssetRegistry registry, out PlayerLifecycleManager lifecycle)
    {
        GameObject root = GameObject.Find(CoreRootName);
        if (root == null)
            root = new GameObject(CoreRootName);

        GetOrCreateChildComponent<GameStateManager>(root.transform, "GameStateManager");
        GetOrCreateChildComponent<AudioManager>(root.transform, "AudioManager");

        SaveSystem saveSys = GetOrCreateChildComponent<SaveSystem>(root.transform, "SaveSystem");
        saveSys.assetRegistry = registry;
        EditorUtility.SetDirty(saveSys);

        lifecycle = GetOrCreateChildComponent<PlayerLifecycleManager>(root.transform, "PlayerLifecycleManager");
        BedInteract bed = Object.FindAnyObjectByType<BedInteract>();
        if (bed != null)
            lifecycle.respawnPoint = bed.transform;
        EditorUtility.SetDirty(lifecycle);

        // Đảm bảo có EventSystem
        if (Object.FindAnyObjectByType<EventSystem>() == null)
        {
            GameObject es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<StandaloneInputModule>();
        }
    }

    private static T GetOrCreateChildComponent<T>(Transform parent, string name) where T : Component
    {
        T existing = Object.FindAnyObjectByType<T>(FindObjectsInactive.Include);
        if (existing != null) return existing;

        Transform child = parent.Find(name);
        GameObject go = child != null ? child.gameObject : new GameObject(name);
        go.transform.SetParent(parent, false);
        T comp = go.GetComponent<T>();
        if (comp == null) comp = go.AddComponent<T>();
        return comp;
    }

    private static void SetupSystemUIInScene(PlayerLifecycleManager lifecycle)
    {
        GameObject existing = GameObject.Find(SystemCanvasName);
        if (existing != null)
            Object.DestroyImmediate(existing);

        GameObject canvasGo = new GameObject(SystemCanvasName);
        Canvas canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 200;

        CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        canvasGo.AddComponent<GraphicRaycaster>();

        PauseSettingsUI pauseUI = canvasGo.AddComponent<PauseSettingsUI>();
        DaySummaryUI summaryUI = canvasGo.AddComponent<DaySummaryUI>();
        if (lifecycle != null)
            lifecycle.daySummaryUI = summaryUI;

        // 1. Toast Banner (Top Center)
        BuildToastBanner(canvasGo.transform, pauseUI);

        // 2. Backdrop + Pause / SaveLoad / Settings Panels
        BuildPauseAndSettingsPanels(canvasGo.transform, pauseUI);

        // 3. End-of-Day Summary Panel
        BuildDaySummaryPanel(canvasGo.transform, summaryUI);

        EditorUtility.SetDirty(canvasGo);
    }

    private static void BuildToastBanner(Transform canvasRoot, PauseSettingsUI pauseUI)
    {
        GameObject toast = CreatePanel(canvasRoot, "SystemToastBanner", new Color(0.11f, 0.16f, 0.22f, 0.92f));
        RectTransform rt = toast.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 1f);
        rt.anchorMax = new Vector2(0.5f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.anchoredPosition = new Vector2(0f, -32f);
        rt.sizeDelta = new Vector2(560f, 54f);
        AddOutline(toast, new Color(0.45f, 0.85f, 0.78f, 0.85f), 2f);

        TMP_Text txt = CreateText(toast.transform, "ToastText", "Đã lưu game!", 24, FontStyles.Bold, TextAlignmentOptions.Center, Color.white);
        StretchFull(txt.rectTransform, 14f, 6f);

        toast.SetActive(false);
        pauseUI.toastPanel = toast;
        pauseUI.toastText = txt;
    }

    private static void BuildPauseAndSettingsPanels(Transform canvasRoot, PauseSettingsUI pauseUI)
    {
        // Fullscreen dim backdrop
        GameObject backdrop = CreatePanel(canvasRoot, "PauseBackdrop", new Color(0.04f, 0.06f, 0.09f, 0.76f));
        StretchFull(backdrop.GetComponent<RectTransform>(), 0f, 0f);
        pauseUI.backdropPanel = backdrop;

        // --- A. PAUSE HOME PANEL ---
        GameObject pausePanel = CreateCenteredCard(backdrop.transform, "PauseMenuPanel", new Vector2(460f, 470f));
        pauseUI.pausePanel = pausePanel;

        VerticalLayoutGroup vlg = pausePanel.AddComponent<VerticalLayoutGroup>();
        vlg.padding = new RectOffset(32, 32, 30, 30);
        vlg.spacing = 16f;
        vlg.childAlignment = TextAnchor.UpperCenter;
        vlg.childControlWidth = true;
        vlg.childControlHeight = true;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;

        TMP_Text title = CreateText(pausePanel.transform, "Title", "TẠM DỪNG", 36, FontStyles.Bold, TextAlignmentOptions.Center, new Color(1f, 0.92f, 0.65f));
        SetPreferredHeight(title.gameObject, 52f);

        TMP_Text hint = CreateText(pausePanel.transform, "Hint", "F5: Lưu nhanh  |  F9: Tải nhanh  |  ESC: Quay lại", 16, FontStyles.Normal, TextAlignmentOptions.Center, new Color(0.75f, 0.80f, 0.85f));
        SetPreferredHeight(hint.gameObject, 26f);

        pauseUI.resumeButton = CreateStyledButton(pausePanel.transform, "Btn_Resume", "Tiếp Tục Chơi", new Color(0.20f, 0.58f, 0.42f, 1f), 58f);
        pauseUI.openSaveLoadButton = CreateStyledButton(pausePanel.transform, "Btn_SaveLoad", "Lưu / Tải Game", new Color(0.22f, 0.45f, 0.68f, 1f), 58f);
        pauseUI.openSettingsButton = CreateStyledButton(pausePanel.transform, "Btn_Settings", "Cài Đặt", new Color(0.32f, 0.36f, 0.46f, 1f), 58f);
        pauseUI.saveAndQuitButton = CreateStyledButton(pausePanel.transform, "Btn_Quit", "Lưu & Thoát", new Color(0.66f, 0.25f, 0.25f, 1f), 58f);

        // --- B. SAVE / LOAD PANEL ---
        GameObject savePanel = CreateCenteredCard(backdrop.transform, "SaveLoadPanel", new Vector2(780f, 590f));
        pauseUI.saveLoadPanel = savePanel;

        VerticalLayoutGroup slVlg = savePanel.AddComponent<VerticalLayoutGroup>();
        slVlg.padding = new RectOffset(30, 30, 26, 26);
        slVlg.spacing = 14f;
        slVlg.childAlignment = TextAnchor.UpperCenter;
        slVlg.childControlWidth = true;
        slVlg.childControlHeight = true;
        slVlg.childForceExpandWidth = true;
        slVlg.childForceExpandHeight = false;

        TMP_Text slTitle = CreateText(savePanel.transform, "Title", "LƯU & TẢI TIẾN TRÌNH", 32, FontStyles.Bold, TextAlignmentOptions.Center, new Color(0.55f, 0.88f, 1f));
        SetPreferredHeight(slTitle.gameObject, 46f);

        // Autosave Row
        GameObject autoRow = CreatePanel(savePanel.transform, "Row_Autosave", new Color(0.14f, 0.20f, 0.26f, 0.95f));
        SetPreferredHeight(autoRow, 78f);
        HorizontalLayoutGroup autoHlg = autoRow.AddComponent<HorizontalLayoutGroup>();
        autoHlg.padding = new RectOffset(16, 16, 10, 10);
        autoHlg.spacing = 12f;
        autoHlg.childAlignment = TextAnchor.MiddleLeft;
        autoHlg.childControlWidth = true;
        autoHlg.childControlHeight = true;
        autoHlg.childForceExpandWidth = false;

        pauseUI.autosaveInfoText = CreateText(autoRow.transform, "AutosaveInfo", "Tự động lưu (Autosave)", 20, FontStyles.Normal, TextAlignmentOptions.MidlineLeft, Color.white);
        AddLayoutElement(pauseUI.autosaveInfoText.gameObject, flexibleWidth: 1f);
        pauseUI.loadAutosaveButton = CreateStyledButton(autoRow.transform, "Btn_LoadAutosave", "Tải", new Color(0.24f, 0.56f, 0.44f, 1f), 46f);
        AddLayoutElement(pauseUI.loadAutosaveButton.gameObject, preferredWidth: 120f, preferredHeight: 46f);

        // 3 Manual Save Slots
        pauseUI.manualSlotRows = new SaveSlotRowRefs[SaveSystem.MaxManualSlots];
        for (int s = 1; s <= SaveSystem.MaxManualSlots; s++)
        {
            GameObject rowGo = CreatePanel(savePanel.transform, $"Row_Slot{s}", new Color(0.15f, 0.18f, 0.24f, 0.95f));
            SetPreferredHeight(rowGo, 82f);

            HorizontalLayoutGroup hlg = rowGo.AddComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(16, 16, 10, 10);
            hlg.spacing = 10f;
            hlg.childAlignment = TextAnchor.MiddleLeft;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;

            TMP_Text info = CreateText(rowGo.transform, "SlotInfo", $"Ô Lưu {s} — Trống", 20, FontStyles.Normal, TextAlignmentOptions.MidlineLeft, Color.white);
            AddLayoutElement(info.gameObject, flexibleWidth: 1f);

            Button btnSave = CreateStyledButton(rowGo.transform, "Btn_Save", "Lưu", new Color(0.22f, 0.46f, 0.72f, 1f), 46f);
            AddLayoutElement(btnSave.gameObject, preferredWidth: 100f, preferredHeight: 46f);

            Button btnLoad = CreateStyledButton(rowGo.transform, "Btn_Load", "Tải", new Color(0.22f, 0.58f, 0.42f, 1f), 46f);
            AddLayoutElement(btnLoad.gameObject, preferredWidth: 100f, preferredHeight: 46f);

            pauseUI.manualSlotRows[s - 1] = new SaveSlotRowRefs
            {
                slotIndex = s,
                infoText = info,
                saveButton = btnSave,
                loadButton = btnLoad
            };
        }

        pauseUI.saveLoadBackButton = CreateStyledButton(savePanel.transform, "Btn_Back", "Quay Lại", new Color(0.35f, 0.38f, 0.46f, 1f), 50f);

        // --- C. SETTINGS PANEL ---
        GameObject settingsPanel = CreateCenteredCard(backdrop.transform, "SettingsPanel", new Vector2(680f, 610f));
        pauseUI.settingsPanel = settingsPanel;

        VerticalLayoutGroup stVlg = settingsPanel.AddComponent<VerticalLayoutGroup>();
        stVlg.padding = new RectOffset(32, 32, 26, 26);
        stVlg.spacing = 14f;
        stVlg.childAlignment = TextAnchor.UpperCenter;
        stVlg.childControlWidth = true;
        stVlg.childControlHeight = true;
        stVlg.childForceExpandWidth = true;
        stVlg.childForceExpandHeight = false;

        TMP_Text stTitle = CreateText(settingsPanel.transform, "Title", "CÀI ĐẶT HỆ THỐNG", 32, FontStyles.Bold, TextAlignmentOptions.Center, new Color(1f, 0.90f, 0.62f));
        SetPreferredHeight(stTitle.gameObject, 46f);

        CreateSliderRow(settingsPanel.transform, "Âm lượng Tổng", 0f, 1f, 0.85f, out pauseUI.masterSlider, out pauseUI.masterValueText);
        CreateSliderRow(settingsPanel.transform, "Nhạc nền (BGM)", 0f, 1f, 0.55f, out pauseUI.bgmSlider, out pauseUI.bgmValueText);
        CreateSliderRow(settingsPanel.transform, "Hiệu ứng (SFX)", 0f, 1f, 0.85f, out pauseUI.sfxSlider, out pauseUI.sfxValueText);
        CreateSliderRow(settingsPanel.transform, "Môi trường (Mưa/Gió)", 0f, 1f, 0.50f, out pauseUI.ambientSlider, out pauseUI.ambientValueText);
        CreateSliderRow(settingsPanel.transform, "Độ nhạy Chuột", 0.5f, 8f, 3f, out pauseUI.sensitivitySlider, out pauseUI.sensitivityValueText);

        // Quality Row
        GameObject qRow = CreateHorizontalRow(settingsPanel.transform, "Row_Quality", 48f);
        TMP_Text qLabel = CreateText(qRow.transform, "Label", "Chất lượng Đồ họa", 22, FontStyles.Normal, TextAlignmentOptions.MidlineLeft, Color.white);
        AddLayoutElement(qLabel.gameObject, flexibleWidth: 1f);
        pauseUI.qualityCycleButton = CreateStyledButton(qRow.transform, "Btn_Quality", "High", new Color(0.26f, 0.42f, 0.62f, 1f), 42f);
        AddLayoutElement(pauseUI.qualityCycleButton.gameObject, preferredWidth: 200f, preferredHeight: 42f);
        pauseUI.qualityValueText = pauseUI.qualityCycleButton.GetComponentInChildren<TMP_Text>();

        // Fullscreen Row
        GameObject fsRow = CreateHorizontalRow(settingsPanel.transform, "Row_Fullscreen", 44f);
        TMP_Text fsLabel = CreateText(fsRow.transform, "Label", "Toàn màn hình (Fullscreen)", 22, FontStyles.Normal, TextAlignmentOptions.MidlineLeft, Color.white);
        AddLayoutElement(fsLabel.gameObject, flexibleWidth: 1f);
        pauseUI.fullscreenToggle = CreateStyledToggle(fsRow.transform, "Toggle_Fullscreen");

        pauseUI.settingsBackButton = CreateStyledButton(settingsPanel.transform, "Btn_SettingsBack", "Lưu & Quay Lại", new Color(0.20f, 0.58f, 0.42f, 1f), 52f);

        backdrop.SetActive(false);
        pausePanel.SetActive(false);
        savePanel.SetActive(false);
        settingsPanel.SetActive(false);
    }

    private static void BuildDaySummaryPanel(Transform canvasRoot, DaySummaryUI summaryUI)
    {
        GameObject root = CreatePanel(canvasRoot, "DaySummaryPanel", new Color(0.03f, 0.05f, 0.09f, 0.90f));
        StretchFull(root.GetComponent<RectTransform>(), 0f, 0f);
        summaryUI.rootPanel = root;

        GameObject card = CreateCenteredCard(root.transform, "SummaryCard", new Vector2(720f, 560f));
        AddOutline(card, new Color(1f, 0.85f, 0.45f, 0.75f), 2.5f);

        VerticalLayoutGroup vlg = card.AddComponent<VerticalLayoutGroup>();
        vlg.padding = new RectOffset(40, 40, 32, 32);
        vlg.spacing = 14f;
        vlg.childAlignment = TextAnchor.UpperCenter;
        vlg.childControlWidth = true;
        vlg.childControlHeight = true;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;

        summaryUI.titleText = CreateText(card.transform, "Title", "TỔNG KẾT NGÀY 1", 38, FontStyles.Bold, TextAlignmentOptions.Center, new Color(1f, 0.90f, 0.55f));
        SetPreferredHeight(summaryUI.titleText.gameObject, 52f);

        summaryUI.subtitleText = CreateText(card.transform, "Subtitle", "Một ngày làm việc hiệu quả!", 21, FontStyles.Italic, TextAlignmentOptions.Center, new Color(0.70f, 0.92f, 0.86f));
        SetPreferredHeight(summaryUI.subtitleText.gameObject, 34f);

        GameObject bodyBox = CreatePanel(card.transform, "BodyBox", new Color(0.09f, 0.12f, 0.17f, 0.92f));
        SetPreferredHeight(bodyBox, 255f);
        summaryUI.summaryBodyText = CreateText(bodyBox.transform, "BodyText", "", 22, FontStyles.Normal, TextAlignmentOptions.TopLeft, Color.white);
        StretchFull(summaryUI.summaryBodyText.rectTransform, 24f, 18f);

        summaryUI.forecastText = CreateText(card.transform, "ForecastText", "Ngày mai: Ngày 2 (Mùa Xuân) | Nắng đẹp", 21, FontStyles.Normal, TextAlignmentOptions.Center, new Color(0.85f, 0.93f, 1f));
        SetPreferredHeight(summaryUI.forecastText.gameObject, 34f);

        summaryUI.autosaveBadgeText = CreateText(card.transform, "AutosaveBadge", "✓ Đã tự động lưu tiến trình", 18, FontStyles.Normal, TextAlignmentOptions.Center, new Color(0.55f, 0.92f, 0.92f));
        SetPreferredHeight(summaryUI.autosaveBadgeText.gameObject, 28f);

        summaryUI.continueButton = CreateStyledButton(card.transform, "Btn_NextDay", "Bắt Đầu Ngày Mới  [Space]", new Color(0.20f, 0.60f, 0.42f, 1f), 58f);

        root.SetActive(false);
    }

    #region UI Factory Helpers
    private static GameObject CreatePanel(Transform parent, string name, Color color)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.transform.SetParent(parent, false);
        go.GetComponent<Image>().color = color;
        return go;
    }

    private static GameObject CreateCenteredCard(Transform parent, string name, Vector2 size)
    {
        GameObject card = CreatePanel(parent, name, new Color(0.11f, 0.14f, 0.20f, 0.97f));
        RectTransform rt = card.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = Vector2.zero;
        rt.sizeDelta = size;
        AddOutline(card, new Color(0.45f, 0.62f, 0.78f, 0.65f), 2f);
        return card;
    }

    private static GameObject CreateHorizontalRow(Transform parent, string name, float height)
    {
        GameObject row = new GameObject(name, typeof(RectTransform));
        row.transform.SetParent(parent, false);
        SetPreferredHeight(row, height);
        HorizontalLayoutGroup hlg = row.AddComponent<HorizontalLayoutGroup>();
        hlg.spacing = 14f;
        hlg.childAlignment = TextAnchor.MiddleLeft;
        hlg.childControlWidth = true;
        hlg.childControlHeight = true;
        hlg.childForceExpandWidth = false;
        hlg.childForceExpandHeight = false;
        return row;
    }

    private static void CreateSliderRow(Transform parent, string label, float min, float max, float defaultVal, out Slider slider, out TMP_Text valText)
    {
        GameObject row = CreateHorizontalRow(parent, "Row_" + label, 44f);
        TMP_Text lbl = CreateText(row.transform, "Label", label, 21, FontStyles.Normal, TextAlignmentOptions.MidlineLeft, Color.white);
        AddLayoutElement(lbl.gameObject, preferredWidth: 240f, preferredHeight: 40f);

        GameObject sliderGo = new GameObject("Slider", typeof(RectTransform));
        sliderGo.transform.SetParent(row.transform, false);
        AddLayoutElement(sliderGo, flexibleWidth: 1f, preferredHeight: 28f);

        slider = sliderGo.AddComponent<Slider>();
        slider.minValue = min;
        slider.maxValue = max;
        slider.value = defaultVal;

        GameObject bg = CreatePanel(sliderGo.transform, "Background", new Color(0.22f, 0.26f, 0.34f, 1f));
        RectTransform bgRt = bg.GetComponent<RectTransform>();
        bgRt.anchorMin = new Vector2(0f, 0.25f);
        bgRt.anchorMax = new Vector2(1f, 0.75f);
        bgRt.offsetMin = Vector2.zero;
        bgRt.offsetMax = Vector2.zero;

        GameObject fillArea = new GameObject("Fill Area", typeof(RectTransform));
        fillArea.transform.SetParent(sliderGo.transform, false);
        RectTransform faRt = fillArea.GetComponent<RectTransform>();
        faRt.anchorMin = new Vector2(0f, 0.25f);
        faRt.anchorMax = new Vector2(1f, 0.75f);
        faRt.offsetMin = new Vector2(5f, 0f);
        faRt.offsetMax = new Vector2(-5f, 0f);

        GameObject fill = CreatePanel(fillArea.transform, "Fill", new Color(0.32f, 0.74f, 0.62f, 1f));
        StretchFull(fill.GetComponent<RectTransform>(), 0f, 0f);

        GameObject handleArea = new GameObject("Handle Slide Area", typeof(RectTransform));
        handleArea.transform.SetParent(sliderGo.transform, false);
        StretchFull(handleArea.GetComponent<RectTransform>(), 10f, 0f);

        GameObject handle = CreatePanel(handleArea.transform, "Handle", new Color(0.95f, 0.96f, 0.98f, 1f));
        RectTransform hRt = handle.GetComponent<RectTransform>();
        hRt.sizeDelta = new Vector2(22f, 26f);

        slider.fillRect = fill.GetComponent<RectTransform>();
        slider.handleRect = hRt;
        slider.targetGraphic = handle.GetComponent<Image>();

        valText = CreateText(row.transform, "Value", "", 20, FontStyles.Bold, TextAlignmentOptions.MidlineRight, new Color(0.85f, 0.94f, 0.98f));
        AddLayoutElement(valText.gameObject, preferredWidth: 74f, preferredHeight: 40f);
    }

    private static Toggle CreateStyledToggle(Transform parent, string name)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Toggle));
        go.transform.SetParent(parent, false);
        AddLayoutElement(go, preferredWidth: 36f, preferredHeight: 36f);

        GameObject bg = CreatePanel(go.transform, "Background", new Color(0.22f, 0.26f, 0.34f, 1f));
        StretchFull(bg.GetComponent<RectTransform>(), 0f, 0f);
        AddOutline(bg, new Color(0.6f, 0.75f, 0.85f, 0.8f), 1.5f);

        GameObject check = CreatePanel(bg.transform, "Checkmark", new Color(0.30f, 0.82f, 0.60f, 1f));
        StretchFull(check.GetComponent<RectTransform>(), 6f, 6f);

        Toggle tgl = go.GetComponent<Toggle>();
        tgl.targetGraphic = bg.GetComponent<Image>();
        tgl.graphic = check.GetComponent<Image>();
        tgl.isOn = Screen.fullScreen;
        return tgl;
    }

    private static Button CreateStyledButton(Transform parent, string name, string label, Color bgColor, float height)
    {
        GameObject go = CreatePanel(parent, name, bgColor);
        SetPreferredHeight(go, height);
        AddOutline(go, new Color(1f, 1f, 1f, 0.20f), 1.5f);

        Button btn = go.AddComponent<Button>();
        ColorBlock cb = btn.colors;
        cb.normalColor = Color.white;
        cb.highlightedColor = new Color(1.12f, 1.12f, 1.12f, 1f);
        cb.pressedColor = new Color(0.84f, 0.84f, 0.84f, 1f);
        cb.disabledColor = new Color(0.45f, 0.45f, 0.45f, 0.65f);
        btn.colors = cb;

        TMP_Text txt = CreateText(go.transform, "Text", label, 23, FontStyles.Bold, TextAlignmentOptions.Center, Color.white);
        StretchFull(txt.rectTransform, 10f, 4f);
        return btn;
    }

    private static TMP_Text CreateText(Transform parent, string name, string content, float fontSize, FontStyles style, TextAlignmentOptions align, Color color)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        TextMeshProUGUI tmp = go.GetComponent<TextMeshProUGUI>();
        tmp.text = content;
        tmp.fontSize = fontSize;
        tmp.fontStyle = style;
        tmp.alignment = align;
        tmp.color = color;
        tmp.richText = true;
        tmp.textWrappingMode = TextWrappingModes.Normal;
        return tmp;
    }

    private static void StretchFull(RectTransform rt, float padX, float padY)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(padX, padY);
        rt.offsetMax = new Vector2(-padX, -padY);
    }

    private static void SetPreferredHeight(GameObject go, float height)
    {
        LayoutElement le = go.GetComponent<LayoutElement>() ?? go.AddComponent<LayoutElement>();
        le.preferredHeight = height;
        le.minHeight = height;
    }

    private static void AddLayoutElement(GameObject go, float preferredWidth = -1f, float preferredHeight = -1f, float flexibleWidth = -1f)
    {
        LayoutElement le = go.GetComponent<LayoutElement>() ?? go.AddComponent<LayoutElement>();
        if (preferredWidth >= 0f) { le.preferredWidth = preferredWidth; le.minWidth = preferredWidth; }
        if (preferredHeight >= 0f) { le.preferredHeight = preferredHeight; le.minHeight = preferredHeight; }
        if (flexibleWidth >= 0f) le.flexibleWidth = flexibleWidth;
    }

    private static void AddOutline(GameObject go, Color color, float thickness)
    {
        Outline outline = go.AddComponent<Outline>();
        outline.effectColor = color;
        outline.effectDistance = new Vector2(thickness, -thickness);
    }
    #endregion
}
