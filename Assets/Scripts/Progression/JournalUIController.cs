using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Giao diện Sổ Tay Nông Trại (Phím J) gồm 3 Tab:
/// 1. Nhiệm Vụ (Chính + Hàng ngày, nút Theo dõi & Nhận thưởng)
/// 2. Kỹ Năng Nghề (5 nghề, thanh EXP, Perk đang kích hoạt)
/// 3. Bách Khoa Sưu Tập (Nông sản, Cá + Kỷ lục kg, Quặng, Biến thể Đột biến)
/// Đồng thời điều khiển khung Quest Tracker nhỏ gọn ở góc trên bên phải màn hình.
/// </summary>
public class JournalUIController : MonoBehaviour
{
    public static JournalUIController Instance { get; private set; }

    public enum JournalTab
    {
        Quests,
        Skills,
        Almanac
    }

    [Header("Phím mở Sổ Tay")]
    public KeyCode toggleKey = KeyCode.J;

    [Header("Khung Sổ Tay chính")]
    public GameObject journalPanel;
    public TMP_Text headerSummaryText;
    public Button tabQuestsButton;
    public Button tabSkillsButton;
    public Button tabAlmanacButton;
    public Button closeButton;
    public Transform contentContainer;

    [Header("Khung Theo Dõi Nhiệm Vụ (Quest Tracker HUD)")]
    public GameObject questTrackerRoot;
    public TMP_Text trackerTitleText;
    public TMP_Text trackerDetailText;

    public bool IsOpen { get; private set; }
    public JournalTab CurrentTab { get; private set; } = JournalTab.Quests;

    private CameraFollow cachedCamera;
    private static readonly Color TabActiveColor = new Color(0.22f, 0.56f, 0.44f, 1f);
    private static readonly Color TabInactiveColor = new Color(0.20f, 0.24f, 0.32f, 1f);

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }
        Instance = this;

        WireButtons();
        if (journalPanel != null) journalPanel.SetActive(false);
    }

    void OnEnable()
    {
        BindDataEvents();
    }

    void Start()
    {
        cachedCamera = FindAnyObjectByType<CameraFollow>();
        BindDataEvents();
        RefreshQuestTracker();
    }

    void OnDisable()
    {
        UnbindDataEvents();
    }

    void OnDestroy()
    {
        UnbindDataEvents();
        if (Instance == this)
            Instance = null;
    }

    void Update()
    {
        UpdateTrackerVisibility();

        if (GameStateManager.Instance != null)
        {
            if (GameStateManager.Instance.IsPaused || GameStateManager.Instance.IsDaySummaryOpen || GameStateManager.Instance.IsFainted)
                return;
        }
        if (TimeManager.Instance != null && TimeManager.Instance.IsSleeping)
            return;

        if (IsOpen && Input.GetKeyDown(KeyCode.Escape))
        {
            CloseJournal();
            return;
        }

        if (Input.GetKeyDown(toggleKey))
        {
            if (IsOpen)
            {
                CloseJournal();
            }
            else if (GameStateManager.Instance == null || !GameStateManager.Instance.IsAnyMinigameActive())
            {
                OpenJournal(CurrentTab);
            }
        }
    }

    public void OpenJournal(JournalTab tab = JournalTab.Quests)
    {
        if (GameStateManager.Instance != null)
            GameStateManager.Instance.CloseAllGameplayWindows();

        CurrentTab = tab;
        IsOpen = true;
        if (journalPanel != null) journalPanel.SetActive(true);

        if (cachedCamera == null) cachedCamera = FindAnyObjectByType<CameraFollow>();
        if (cachedCamera != null) cachedCamera.IsCameraPaused = true;
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;

        AudioManager.Play(SoundId.UIOpen, 0.7f, 0.02f);
        RefreshContent();
    }

    public void CloseJournal()
    {
        if (!IsOpen) return;
        IsOpen = false;
        if (journalPanel != null) journalPanel.SetActive(false);

        if (cachedCamera == null) cachedCamera = FindAnyObjectByType<CameraFollow>();
        if (cachedCamera != null) cachedCamera.IsCameraPaused = false;
        Cursor.visible = false;
        Cursor.lockState = CursorLockMode.Locked;

        AudioManager.Play(SoundId.UIClose, 0.65f, 0.02f);
    }

    public void SwitchTab(JournalTab tab)
    {
        AudioManager.Play(SoundId.UIClick, 0.65f, 0.02f);
        CurrentTab = tab;
        RefreshContent();
    }

    public void RefreshContent()
    {
        UpdateTabButtonColors();
        RefreshQuestTracker();

        if (!IsOpen || contentContainer == null) return;

        for (int i = contentContainer.childCount - 1; i >= 0; i--)
            Destroy(contentContainer.GetChild(i).gameObject);

        switch (CurrentTab)
        {
            case JournalTab.Quests:
                BuildQuestsTab();
                break;
            case JournalTab.Skills:
                BuildSkillsTab();
                break;
            case JournalTab.Almanac:
                BuildAlmanacTab();
                break;
        }
    }

    public void RefreshQuestTracker()
    {
        if (questTrackerRoot == null) return;

        QuestManager qm = QuestManager.Instance;
        if (qm == null)
        {
            questTrackerRoot.SetActive(false);
            return;
        }

        QuestEntry tracked = qm.GetTrackedQuest();
        int claimable = qm.GetClaimableCount();

        if (tracked == null && claimable <= 0)
        {
            if (trackerTitleText != null) trackerTitleText.text = "NHIỆM VỤ [J]";
            if (trackerDetailText != null) trackerDetailText.text = "<color=#2E9E6E>Đã hoàn thành mục tiêu!</color>\n<color=#7D6B5E>Nhấn [J] xem Kỹ năng & Bách khoa.</color>";
            return;
        }

        if (trackerTitleText != null)
        {
            string badge = claimable > 0 ? $" <color=#D98A00>({claimable} thưởng!)</color>" : "";
            trackerTitleText.text = $"NHIỆM VỤ [J]{badge}";
        }

        if (trackerDetailText != null && tracked != null)
        {
            if (tracked.CanClaim)
            {
                trackerDetailText.text = $"<b>{tracked.title}</b>\n<color=#2E9E6E>✓ Xong! Nhấn [J] nhận +{tracked.rewardGold:N0} G</color>";
            }
            else
            {
                trackerDetailText.text = $"<b>{tracked.title}</b>  <color=#2E9E6E>({tracked.currentCount}/{tracked.targetCount})</color>\n<size=86%><color=#7D6B5E>{tracked.description}</color></size>";
            }
        }
    }

    private void UpdateTrackerVisibility()
    {
        if (questTrackerRoot == null) return;
        bool hide = IsOpen
            || (GameStateManager.Instance != null && (GameStateManager.Instance.IsPaused || GameStateManager.Instance.IsDaySummaryOpen || GameStateManager.Instance.IsFainted))
            || (TimeManager.Instance != null && TimeManager.Instance.IsSleeping);
        if (questTrackerRoot.activeSelf == hide)
            questTrackerRoot.SetActive(!hide);
    }

    private void BuildQuestsTab()
    {
        QuestManager qm = QuestManager.Instance;
        if (qm == null)
        {
            AddInfoCard("Chưa có QuestManager trong Scene.");
            return;
        }

        int claimable = qm.GetClaimableCount();
        if (headerSummaryText != null)
            headerSummaryText.text = $"Nhiệm vụ đang mở  |  Chờ nhận thưởng: <color=#55EFC4><b>{claimable}</b></color>";

        // Ưu tiên hiển thị: Chờ nhận thưởng -> Đang làm (Chính) -> Đang làm (Ngày) -> Đã xong
        List<QuestEntry> sorted = new List<QuestEntry>(qm.quests);
        sorted.Sort((a, b) => GetQuestSortPriority(a).CompareTo(GetQuestSortPriority(b)));

        for (int i = 0; i < sorted.Count; i++)
        {
            QuestEntry q = sorted[i];
            if (q == null) continue;
            CreateQuestRowCard(q, qm.trackedQuestId == q.questId);
        }
    }

    private static int GetQuestSortPriority(QuestEntry q)
    {
        if (q == null) return 99;
        if (q.CanClaim) return 0;
        if (!q.isRewardClaimed && q.category == QuestCategory.MainStory) return 1;
        if (!q.isRewardClaimed && q.category == QuestCategory.DailyBoard) return 2;
        return 3;
    }

    private void CreateQuestRowCard(QuestEntry q, bool isTracked)
    {
        Color bg = q.CanClaim
            ? new Color(0.14f, 0.28f, 0.22f, 0.96f)
            : (q.isRewardClaimed ? new Color(0.12f, 0.14f, 0.18f, 0.65f) : new Color(0.15f, 0.19f, 0.26f, 0.95f));

        GameObject card = CreateRowPanel(contentContainer, $"Quest_{q.questId}", bg, 96f);
        HorizontalLayoutGroup hlg = card.AddComponent<HorizontalLayoutGroup>();
        hlg.padding = new RectOffset(18, 18, 12, 12);
        hlg.spacing = 14f;
        hlg.childAlignment = TextAnchor.MiddleLeft;
        hlg.childControlWidth = true;
        hlg.childControlHeight = true;
        hlg.childForceExpandWidth = false;

        string catTag = q.category == QuestCategory.DailyBoard
            ? "<color=#74B9FF>[Hàng Ngày]</color>"
            : "<color=#FFEAA7>[Chính]</color>";
        string statusTag = q.isRewardClaimed
            ? " <color=#81ECEC>(Đã nhận thưởng)</color>"
            : (q.CanClaim ? " <color=#55EFC4>(Hoàn thành!)</color>" : $" <color=#FFEAA7>({q.currentCount}/{q.targetCount})</color>");

        string rewardText = $"Thưởng: <color=#FFEAA7>{q.rewardGold:N0} G</color>, +{q.rewardSkillExp:0} XP {SkillProgressionManager.GetSkillDisplayName(q.rewardSkillType)}";
        if (!string.IsNullOrEmpty(q.rewardItemId) && q.rewardItemAmount > 0)
            rewardText += $" + vật phẩm x{q.rewardItemAmount}";

        TMP_Text info = CreateRowText(card.transform,
            $"{catTag} <b>{q.title}</b>{statusTag}\n<size=86%><color=#DFE6E9>{q.description}</color></size>\n<size=82%>{rewardText}</size>",
            19, TextAlignmentOptions.MidlineLeft, Color.white);
        AddLayout(info.gameObject, flexibleWidth: 1f);

        if (q.CanClaim)
        {
            string capturedId = q.questId;
            Button claimBtn = CreateRowButton(card.transform, "Nhận Thưởng", new Color(0.18f, 0.65f, 0.42f, 1f), 155f, 48f);
            claimBtn.onClick.AddListener(() =>
            {
                if (QuestManager.Instance != null && QuestManager.Instance.ClaimReward(capturedId))
                    RefreshContent();
            });
        }
        else if (!q.isRewardClaimed)
        {
            string capturedId = q.questId;
            Button trackBtn = CreateRowButton(
                card.transform,
                isTracked ? "Đang Theo Dõi" : "Theo Dõi",
                isTracked ? new Color(0.28f, 0.48f, 0.68f, 1f) : new Color(0.26f, 0.30f, 0.38f, 1f),
                155f, 44f);
            trackBtn.interactable = !isTracked;
            trackBtn.onClick.AddListener(() =>
            {
                AudioManager.Play(SoundId.UIClick, 0.7f, 0.02f);
                if (QuestManager.Instance != null)
                {
                    QuestManager.Instance.SetTrackedQuest(capturedId);
                    RefreshContent();
                }
            });
        }
    }

    private void BuildSkillsTab()
    {
        SkillProgressionManager sm = SkillProgressionManager.Instance;
        if (sm == null)
        {
            AddInfoCard("Chưa có SkillProgressionManager trong Scene.");
            return;
        }

        sm.EnsureAllSkillsInitialized();
        int totalLv = 0;
        for (int i = 0; i < sm.skills.Count; i++) totalLv += sm.skills[i].level;

        if (headerSummaryText != null)
            headerSummaryText.text = $"Tổng Cấp Độ Nghề: <color=#FFEAA7><b>{totalLv} / {sm.skills.Count * SkillProgressionManager.MaxSkillLevel}</b></color>";

        for (int i = 0; i < sm.skills.Count; i++)
        {
            SkillProgress sp = sm.skills[i];
            float req = SkillProgressionManager.GetExpRequiredForNextLevel(sp.level);
            bool isMax = sp.level >= SkillProgressionManager.MaxSkillLevel;
            string expLine = isMax ? "Cấp Tối Đa (MAX)" : $"EXP: {sp.currentExp:0} / {req:0}";
            string perkLine = SkillProgressionManager.GetPerkSummary(sp.skillType, sp.level);

            GameObject card = CreateRowPanel(contentContainer, $"Skill_{sp.skillType}", new Color(0.15f, 0.19f, 0.26f, 0.95f), 96f);
            VerticalLayoutGroup vlg = card.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(18, 18, 10, 10);
            vlg.spacing = 6f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            TMP_Text top = CreateRowText(card.transform,
                $"<b>{SkillProgressionManager.GetSkillDisplayName(sp.skillType)}</b>   <color=#FFEAA7>Lv.{sp.level}</color>   <size=85%><color=#B2BEC3>({expLine})</color></size>",
                21, TextAlignmentOptions.MidlineLeft, Color.white);
            AddLayout(top.gameObject, preferredHeight: 28f);

            // Progress Bar
            GameObject barBg = CreateRowPanel(card.transform, "ExpBarBg", new Color(0.08f, 0.10f, 0.14f, 1f), 14f);
            GameObject barFill = new GameObject("Fill", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            barFill.transform.SetParent(barBg.transform, false);
            Image fillImg = barFill.GetComponent<Image>();
            fillImg.color = new Color(0.28f, 0.78f, 0.58f, 1f);
            RectTransform frt = barFill.GetComponent<RectTransform>();
            frt.anchorMin = Vector2.zero;
            frt.anchorMax = new Vector2(isMax ? 1f : Mathf.Clamp01(sp.currentExp / Mathf.Max(1f, req)), 1f);
            frt.offsetMin = Vector2.zero;
            frt.offsetMax = Vector2.zero;

            TMP_Text perk = CreateRowText(card.transform, $"<color=#81ECEC>Perk hiện tại:</color> {perkLine}", 17, TextAlignmentOptions.MidlineLeft, new Color(0.88f, 0.93f, 0.96f));
            AddLayout(perk.gameObject, preferredHeight: 24f);
        }
    }

    private void BuildAlmanacTab()
    {
        CollectionAlmanacManager am = CollectionAlmanacManager.Instance;
        GameAssetRegistry reg = GameAssetRegistry.GetOrLoad();

        if (am == null || reg == null)
        {
            AddInfoCard("Chưa có CollectionAlmanacManager hoặc GameAssetRegistry.");
            return;
        }

        int found = am.GetDiscoveredTrackableCount();
        int total = am.GetTotalTrackableEntries();
        float pct = am.GetCompletionPercent();

        if (headerSummaryText != null)
            headerSummaryText.text = $"Hoàn thành Bách Khoa: <color=#55EFC4><b>{found}/{total} ({pct:0.#}%)</b></color>  |  Mốc thưởng: 25% / 50% / 75% / 100%";

        // 1. Biến thể Đột biến hiếm
        AddSectionHeader("BIẾN THỂ ĐỘT BIẾN HIẾM");
        for (int i = 0; i < reg.mutations.Count; i++)
        {
            CropMutationData m = reg.mutations[i];
            if (m == null) continue;
            string id = GameAssetRegistry.GetAssetId(m);
            if (am.TryGetMutationRecord(id, out AlmanacMutationRecord rec))
            {
                string tag = MutationRarityUtility.GetRichTextTag(rec.highestRarity);
                AddInfoCard($"{tag} <b>{rec.mutationName}</b>  —  Đã tìm thấy: {rec.timesFound} lần | Kích thước lớn nhất: x{rec.bestScale:0.##}", new Color(0.20f, 0.16f, 0.28f, 0.95f));
            }
            else
            {
                AddInfoCard("<color=#636E72>??? (Chưa khám phá — hãy trồng cây với Phân Đột Biến hoặc trong Mưa Bão/Tuyết)</color>", new Color(0.12f, 0.14f, 0.18f, 0.72f));
            }
        }

        // 2. Cá & Kỷ lục cân nặng
        AddSectionHeader("CÁ & KỶ LỤC CÂN NẶNG");
        for (int i = 0; i < reg.items.Count; i++)
        {
            ItemData it = reg.items[i];
            if (it == null || it.toolType != ToolType.Fish) continue;
            AddAlmanacItemCard(it, am);
        }

        // 3. Nông sản, Trái cây & Quặng
        AddSectionHeader("NÔNG SẢN, QUẶNG & VẬT PHẨM THU LƯỢM");
        for (int i = 0; i < reg.items.Count; i++)
        {
            ItemData it = reg.items[i];
            if (!CollectionAlmanacManager.IsTrackableCollectible(it) || it.toolType == ToolType.Fish) continue;
            AddAlmanacItemCard(it, am);
        }
    }

    private void AddAlmanacItemCard(ItemData it, CollectionAlmanacManager am)
    {
        string id = GameAssetRegistry.GetAssetId(it);
        if (am.TryGetItemRecord(id, out AlmanacItemRecord rec))
        {
            StringBuilder sb = new StringBuilder();
            sb.Append($"<b>{it.itemName}</b>");
            if (rec.highestRarity != MutationRarity.Common)
                sb.Append($" {MutationRarityUtility.GetRichTextTag(rec.highestRarity)}");
            sb.Append($"  —  Đã thu: <b>{rec.timesCollected}</b>");
            if (it.toolType == ToolType.Fish && rec.bestFishWeightKg > 0.01f)
                sb.Append($"  |  Kỷ lục: <color=#74B9FF><b>{rec.bestFishWeightKg:0.##} kg</b></color>");
            if (it.sellPrice > 0)
                sb.Append($"  |  Giá gốc: <color=#FFEAA7>{it.sellPrice} G</color>");

            AddInfoCard(sb.ToString(), new Color(0.15f, 0.21f, 0.27f, 0.95f));
        }
        else
        {
            string hint = it.toolType == ToolType.Fish ? "Câu cá ở sông/biển" : (it.toolType == ToolType.Ore ? "Đào trong hang động" : "Trồng trọt hoặc nhặt ngoài tự nhiên");
            AddInfoCard($"<color=#636E72>???  ({hint})</color>", new Color(0.12f, 0.14f, 0.18f, 0.72f));
        }
    }

    private void AddSectionHeader(string title)
    {
        TMP_Text hdr = CreateRowText(contentContainer, $"<b>{title}</b>", 20, TextAlignmentOptions.MidlineLeft, new Color(1f, 0.88f, 0.55f));
        AddLayout(hdr.gameObject, preferredHeight: 34f);
    }

    private void AddInfoCard(string richText, Color? customBg = null)
    {
        GameObject card = CreateRowPanel(contentContainer, "InfoCard", customBg ?? new Color(0.15f, 0.19f, 0.25f, 0.92f), 50f);
        HorizontalLayoutGroup hlg = card.AddComponent<HorizontalLayoutGroup>();
        hlg.padding = new RectOffset(16, 16, 8, 8);
        hlg.childAlignment = TextAnchor.MiddleLeft;
        hlg.childControlWidth = true;
        hlg.childControlHeight = true;

        TMP_Text txt = CreateRowText(card.transform, richText, 18, TextAlignmentOptions.MidlineLeft, Color.white);
        AddLayout(txt.gameObject, flexibleWidth: 1f);
    }

    private void WireButtons()
    {
        if (closeButton != null)
        {
            closeButton.onClick.RemoveAllListeners();
            closeButton.onClick.AddListener(CloseJournal);
        }
        if (tabQuestsButton != null)
        {
            tabQuestsButton.onClick.RemoveAllListeners();
            tabQuestsButton.onClick.AddListener(() => SwitchTab(JournalTab.Quests));
        }
        if (tabSkillsButton != null)
        {
            tabSkillsButton.onClick.RemoveAllListeners();
            tabSkillsButton.onClick.AddListener(() => SwitchTab(JournalTab.Skills));
        }
        if (tabAlmanacButton != null)
        {
            tabAlmanacButton.onClick.RemoveAllListeners();
            tabAlmanacButton.onClick.AddListener(() => SwitchTab(JournalTab.Almanac));
        }
    }

    private void UpdateTabButtonColors()
    {
        SetTabPillStyle(tabQuestsButton, CurrentTab == JournalTab.Quests);
        SetTabPillStyle(tabSkillsButton, CurrentTab == JournalTab.Skills);
        SetTabPillStyle(tabAlmanacButton, CurrentTab == JournalTab.Almanac);
    }

    private static void SetTabPillStyle(Button btn, bool active)
    {
        if (btn == null) return;
        Image img = btn.GetComponent<Image>();
        if (img != null)
            PastelSprites.ApplySliced(img, PastelSprites.Pill, active ? PastelPalette.Mint : PastelPalette.GlassMilkSoft);
        TMP_Text txt = btn.GetComponentInChildren<TMP_Text>();
        if (txt != null)
            txt.color = active ? Color.white : PastelPalette.InkSoft;
    }

    private void BindDataEvents()
    {
        if (QuestManager.Instance != null)
        {
            QuestManager.Instance.OnQuestsChanged -= HandleDataChanged;
            QuestManager.Instance.OnQuestsChanged += HandleDataChanged;
        }
        if (SkillProgressionManager.Instance != null)
        {
            SkillProgressionManager.Instance.OnSkillsChanged -= HandleDataChanged;
            SkillProgressionManager.Instance.OnSkillsChanged += HandleDataChanged;
        }
        if (CollectionAlmanacManager.Instance != null)
        {
            CollectionAlmanacManager.Instance.OnAlmanacUpdated -= HandleDataChanged;
            CollectionAlmanacManager.Instance.OnAlmanacUpdated += HandleDataChanged;
        }
    }

    private void UnbindDataEvents()
    {
        if (QuestManager.Instance != null)
            QuestManager.Instance.OnQuestsChanged -= HandleDataChanged;
        if (SkillProgressionManager.Instance != null)
            SkillProgressionManager.Instance.OnSkillsChanged -= HandleDataChanged;
        if (CollectionAlmanacManager.Instance != null)
            CollectionAlmanacManager.Instance.OnAlmanacUpdated -= HandleDataChanged;
    }

    private void HandleDataChanged()
    {
        RefreshQuestTracker();
        if (IsOpen)
            RefreshContent();
    }

    #region Dynamic Row UI Helpers
    private static GameObject CreateRowPanel(Transform parent, string name, Color bg, float height)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.transform.SetParent(parent, false);
        // Dùng thẻ Frosted Milk pastel sáng (tự chuyển các màu nền tối cũ sang thẻ sữa mềm dễ đọc!)
        Color pastelBg = (bg.r + bg.g + bg.b) < 1.2f ? PastelPalette.GlassMilkSoft : bg;
        PastelSprites.ApplySliced(go.GetComponent<Image>(), PastelSprites.Card20, pastelBg);
        AddLayout(go, preferredHeight: height);
        return go;
    }

    private static TMP_Text CreateRowText(Transform parent, string content, float fontSize, TextAlignmentOptions align, Color color)
    {
        GameObject go = new GameObject("Text", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        TextMeshProUGUI tmp = go.GetComponent<TextMeshProUGUI>();
        tmp.text = content;
        tmp.fontSize = fontSize;
        tmp.alignment = align;
        // Chuyển chữ trắng thuần cũ trên thẻ danh sách sang Ink #4A3B32 dễ đọc trên nền Milk Glass
        tmp.color = (color.r > 0.85f && color.g > 0.85f && color.b > 0.85f) ? PastelPalette.Ink : color;
        tmp.richText = true;
        tmp.textWrappingMode = TextWrappingModes.Normal;
        return tmp;
    }

    private static Button CreateRowButton(Transform parent, string label, Color bg, float width, float height)
    {
        GameObject go = new GameObject("Button", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        PastelSprites.ApplySliced(go.GetComponent<Image>(), PastelSprites.Pill, bg);
        go.AddComponent<PastelBouncyButton>();
        AddLayout(go, preferredWidth: width, preferredHeight: height);

        GameObject txtGo = new GameObject("Text", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        txtGo.transform.SetParent(go.transform, false);
        TextMeshProUGUI txt = txtGo.GetComponent<TextMeshProUGUI>();
        txt.text = $"<b>{label}</b>";
        txt.fontSize = 18f;
        txt.alignment = TextAlignmentOptions.Center;
        txt.color = Color.white;
        RectTransform rt = txt.rectTransform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        return go.GetComponent<Button>();
    }

    private static void AddLayout(GameObject go, float preferredWidth = -1f, float preferredHeight = -1f, float flexibleWidth = -1f)
    {
        LayoutElement le = go.GetComponent<LayoutElement>() ?? go.AddComponent<LayoutElement>();
        if (preferredWidth >= 0f) { le.preferredWidth = preferredWidth; le.minWidth = preferredWidth; }
        if (preferredHeight >= 0f) { le.preferredHeight = preferredHeight; le.minHeight = preferredHeight; }
        if (flexibleWidth >= 0f) le.flexibleWidth = flexibleWidth;
    }
    #endregion
}
