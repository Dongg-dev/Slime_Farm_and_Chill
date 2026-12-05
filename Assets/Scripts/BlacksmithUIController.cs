using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class BlacksmithUIController : MonoBehaviour
{
    public static BlacksmithUIController Instance { get; private set; }

    public enum WorkshopStep
    {
        Smelt,
        Cast,
        Anvil,
        Result
    }

    [Header("Trạm vật lý liên kết")]
    public SmeltingFurnace furnace;
    public CastingTable castingTable;
    public BlacksmithAnvil anvil;

    [Header("Panel chính & Header")]
    public GameObject blacksmithPanel;
    public TMP_Text titleText;
    public Button closeButton;
    public Button tabSmeltButton;
    public Button tabCastButton;
    public Button tabAnvilButton;

    [Header("1. Bảng Lò Nung (Smelt)")]
    public GameObject smeltPanel;
    public Transform oreInventoryContainer;
    public Button oreChoiceButtonTemplate;
    public Button[] smeltSlotButtons = new Button[4];
    public Image[] smeltSlotIcons = new Image[4];
    public TMP_Text[] smeltSlotTexts = new TMP_Text[4];
    public TMP_Text alloyPreviewTitleText;
    public Image hardnessPreviewFill;
    public TMP_Text hardnessValueText;
    public Image lightnessPreviewFill;
    public TMP_Text lightnessValueText;
    public Image magicPreviewFill;
    public TMP_Text magicValueText;
    public TMP_Text smeltStatusText;
    public Image smeltProgressFill;
    public Button startSmeltButton;
    public TMP_Text startSmeltButtonText;

    [Header("2. Bảng Khuôn Đúc (Cast)")]
    public GameObject castPanel;
    public TMP_Text castAlloySummaryText;
    public Button swordMoldButton;
    public Button axeMoldButton;
    public Button pickaxeMoldButton;
    public Button hoeMoldButton;
    public TMP_Text castStatusText;
    public Image castProgressFill;
    public Button startCastButton;
    public TMP_Text startCastButtonText;

    [Header("3. Bảng Đập Búa & Kết quả (Anvil & Result)")]
    public GameObject anvilPanel;
    public GameObject anvilIdleHintGroup;
    public GameObject anvilMinigameGroup;
    public TMP_Text anvilStatusText;
    public Button startHammeringButton;

    [Header("3b. Giao diện Cường hóa Risk vs Reward & Frenzy")]
    public TMP_Text anvilBlankHeaderText;
    public TMP_Text enhanceLevelBadgeText;
    public TMP_Text anvilStatsComparisonText;
    public TMP_Text anvilRatesText;
    public Image frenzyBarFill;
    public TMP_Text frenzyStatusText;
    public Outline frenzyBarOutline;
    public TMP_Text anvilFeedbackText;
    public Button strikeEnhanceButton;
    public Button quenchFinalizeButton;
    public Button exitAnvilButton;

    public GameObject resultPanel;
    public TMP_Text resultRarityText;
    public TMP_Text resultTitleText;
    public TMP_Text resultStatsText;
    public Button resultConfirmButton;

    [Header("Tham chiếu hệ thống")]
    public HotbarManager hotbarManager;
    public CameraFollow cameraFollow;
    public InventoryUIController inventoryController;

    public bool IsOpen { get; private set; }
    public WorkshopStep CurrentStep { get; private set; } = WorkshopStep.Smelt;

    private readonly List<ItemData> draftOres = new List<ItemData>();
    private readonly List<Button> spawnedOreButtons = new List<Button>();
    private CastingMoldType draftMold = CastingMoldType.Sword;
    private bool subscribedToStations = false;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }
        Instance = this;
        ResolveDependencies();
    }

    void OnEnable()
    {
        ResolveDependencies();
        SubscribeEvents();
    }

    void OnDisable()
    {
        UnsubscribeEvents();
    }

    void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    void Start()
    {
        WireStaticButtons();
        if (oreChoiceButtonTemplate != null)
            oreChoiceButtonTemplate.gameObject.SetActive(false);

        SetPanelVisible(false, false);
    }

    private Coroutine shatterDelayCoroutine;
    private Coroutine popLevelCoroutine;
    private Coroutine fadeFeedbackCoroutine;
    private int anvilStepOpenedFrame = -1;
    private static readonly Color DefaultDimOverlayColor = new Color(0f, 0f, 0f, 0.56f);
    private static readonly Color DefaultWindowBgColor = new Color(0.11f, 0.11f, 0.14f, 0.97f);

    void Update()
    {
        if (!IsOpen) return;

        if (Input.GetKeyDown(KeyCode.Escape))
        {
            CloseWorkshop();
            return;
        }

        if (CurrentStep == WorkshopStep.Smelt && furnace != null && furnace.CurrentState != FurnaceState.Idle)
            RefreshSmeltProgressOnly();
        else if (CurrentStep == WorkshopStep.Cast && castingTable != null && castingTable.CurrentState != CastingState.Empty)
            RefreshCastProgressOnly();
        else if (CurrentStep == WorkshopStep.Anvil && anvil != null && anvil.CurrentState != AnvilState.Idle)
        {
            if (Time.frameCount > anvilStepOpenedFrame)
            {
                if (Input.GetKeyDown(KeyCode.Space))
                {
                    HandleStrikeEnhanceClicked();
                    return;
                }
                if (Input.GetKeyDown(KeyCode.F) || (anvil.startMinigameKey != KeyCode.None && Input.GetKeyDown(anvil.startMinigameKey)))
                {
                    HandleQuenchFinalizeClicked();
                    return;
                }
            }
            RefreshFrenzyVisualsOnly();
        }
    }

    public void OpenFurnacePanel(SmeltingFurnace targetFurnace = null)
    {
        if (targetFurnace != null) furnace = targetFurnace;
        OpenWorkshopAt(WorkshopStep.Smelt);
    }

    public void OpenCastingPanel(CastingTable targetTable = null)
    {
        if (targetTable != null) castingTable = targetTable;
        if (furnace != null && furnace.CurrentState == FurnaceState.Ready && castingTable != null && castingTable.CanAcceptMoltenAlloy)
            furnace.TryTransferToCastingTable();
        OpenWorkshopAt(WorkshopStep.Cast);
    }

    public void OpenAnvilPanel(BlacksmithAnvil targetAnvil = null)
    {
        if (targetAnvil != null) anvil = targetAnvil;
        if (castingTable != null && castingTable.CurrentState == CastingState.ReadyHotBlank && anvil != null && anvil.CanAcceptBlank)
            castingTable.TryTransferToAnvil();
        OpenWorkshopAt(WorkshopStep.Anvil);
    }

    public void OpenWorkshopAt(WorkshopStep step)
    {
        ResolveDependencies();
        SubscribeEvents();

        if (inventoryController != null && inventoryController.IsOpen)
            inventoryController.CloseInventory();
        if (ShopUIController.Instance != null && ShopUIController.Instance.IsOpen)
            ShopUIController.Instance.CloseShop();
        if (ForgeUIController.Instance != null && ForgeUIController.Instance.IsOpen)
            ForgeUIController.Instance.CloseForge();

        SetPanelVisible(true, true);
        SwitchStep(step);
    }

    public void CloseWorkshop()
    {
        if (shatterDelayCoroutine != null)
        {
            StopCoroutine(shatterDelayCoroutine);
            shatterDelayCoroutine = null;
        }
        SetCloseUpHudMode(false);
        if (anvil != null && anvil.IsAnvilCameraActive)
            anvil.ExitAnvilCameraMode();
        draftOres.Clear();
        SetPanelVisible(false, true);
    }

    public void SwitchStep(WorkshopStep step)
    {
        if (shatterDelayCoroutine != null && step != WorkshopStep.Result)
        {
            StopCoroutine(shatterDelayCoroutine);
            shatterDelayCoroutine = null;
        }

        CurrentStep = step;
        if (step == WorkshopStep.Anvil)
            anvilStepOpenedFrame = Time.frameCount;

        if (smeltPanel != null) smeltPanel.SetActive(step == WorkshopStep.Smelt);
        if (castPanel != null) castPanel.SetActive(step == WorkshopStep.Cast);
        if (anvilPanel != null) anvilPanel.SetActive(step == WorkshopStep.Anvil);
        if (resultPanel != null) resultPanel.SetActive(step == WorkshopStep.Result);

        UpdateTabButtonColors();
        RefreshCurrentStepUI();
    }

    private void RefreshCurrentStepUI()
    {
        if (titleText != null)
        {
            titleText.text = CurrentStep switch
            {
                WorkshopStep.Smelt => "LÒ NUNG HỢP KIM",
                WorkshopStep.Cast => "BÀN KHUÔN ĐÚC",
                WorkshopStep.Anvil => "ĐE RÈN CƯỜNG HÓA",
                WorkshopStep.Result => "KẾT QUẢ RÈN TRANG BỊ",
                _ => "XƯỞNG THỢ RÈN"
            };
        }

        bool enterAnvilCloseUp = CurrentStep == WorkshopStep.Anvil && anvil != null && anvil.CurrentState != AnvilState.Idle && anvil.CurrentBlank != null;
        SetCloseUpHudMode(enterAnvilCloseUp);
        if (enterAnvilCloseUp)
            anvil.EnterAnvilCameraMode();
        else if (anvil != null && anvil.IsAnvilCameraActive)
            anvil.ExitAnvilCameraMode();

        if (CurrentStep == WorkshopStep.Smelt) RefreshSmeltUI();
        else if (CurrentStep == WorkshopStep.Cast) RefreshCastUI();
        else if (CurrentStep == WorkshopStep.Anvil) RefreshAnvilUI();
    }

    #region 1. Smelt Panel
    private void RefreshSmeltUI()
    {
        RebuildOreChoiceButtons();

        for (int i = 0; i < 4; i++)
        {
            ItemData slotOre = null;
            if (furnace != null && furnace.CurrentState != FurnaceState.Idle && i < furnace.LoadedOres.Count)
                slotOre = furnace.LoadedOres[i];
            else if (i < draftOres.Count)
                slotOre = draftOres[i];

            if (smeltSlotIcons != null && i < smeltSlotIcons.Length && smeltSlotIcons[i] != null)
            {
                if (slotOre != null)
                {
                    smeltSlotIcons[i].enabled = true;
                    smeltSlotIcons[i].sprite = slotOre.icon;
                    smeltSlotIcons[i].color = slotOre.icon != null ? Color.white : slotOre.oreColor;
                }
                else
                {
                    smeltSlotIcons[i].enabled = false;
                }
            }

            if (smeltSlotTexts != null && i < smeltSlotTexts.Length && smeltSlotTexts[i] != null)
                smeltSlotTexts[i].text = slotOre != null ? slotOre.itemName : $"Ô {i + 1}";

            if (smeltSlotButtons != null && i < smeltSlotButtons.Length && smeltSlotButtons[i] != null)
                smeltSlotButtons[i].interactable = furnace == null || furnace.CurrentState == FurnaceState.Idle;
        }

        UpdateAlloyPreviewBars();
        RefreshSmeltProgressOnly();
    }

    private void UpdateAlloyPreviewBars()
    {
        List<ItemData> previewSource = draftOres.Count > 0
            ? draftOres
            : (furnace != null && furnace.LoadedOres.Count > 0 ? new List<ItemData>(furnace.LoadedOres) : null);

        if (previewSource == null || previewSource.Count == 0)
        {
            if (alloyPreviewTitleText != null) alloyPreviewTitleText.text = "Chọn 2–4 cục quặng để xem hợp kim";
            SetBar(hardnessPreviewFill, hardnessValueText, 0f, "Độ cứng: 0");
            SetBar(lightnessPreviewFill, lightnessValueText, 0f, "Tốc độ: 0");
            SetBar(magicPreviewFill, magicValueText, 0f, "Ma thuật: 0");
            return;
        }

        MoltenAlloyData preview = SmeltingFurnace.ComputeMoltenAlloy(previewSource);
        if (alloyPreviewTitleText != null)
        {
            string rarityHex = MutationRarityUtility.GetHexColor(preview.blankRarity);
            string rarityLabel = MutationRarityUtility.GetDisplayName(preview.blankRarity);
            string tag = preview.isSpecialAlloy ? " <color=#FFD64C>[Đặc Biệt]</color>" : string.Empty;
            alloyPreviewTitleText.text = $"{preview.alloyName}{tag} | Phôi: <color=#{rarityHex}><b>{rarityLabel}</b></color> (+{preview.safeEnhanceLimit})";
        }

        SetBar(hardnessPreviewFill, hardnessValueText, preview.averageHardness / 100f, $"Độ cứng: {preview.averageHardness:0.#}");
        SetBar(lightnessPreviewFill, lightnessValueText, preview.averageLightness / 100f, $"Tốc độ: {preview.averageLightness:0.#}");
        SetBar(magicPreviewFill, magicValueText, preview.averageMagicPurity / 100f, $"Ma thuật: {preview.averageMagicPurity:0.#}");
    }

    private void RefreshSmeltProgressOnly()
    {
        if (furnace == null) return;

        if (furnace.CurrentState == FurnaceState.Idle)
        {
            if (smeltProgressFill != null) smeltProgressFill.fillAmount = 0f;
            if (smeltStatusText != null)
                smeltStatusText.text = $"Đã chọn {draftOres.Count}/4 quặng (tối thiểu {furnace.minOres})";
            if (startSmeltButton != null)
                startSmeltButton.interactable = draftOres.Count >= furnace.minOres;
            if (startSmeltButtonText != null)
                startSmeltButtonText.text = "Nung Hợp Kim";
        }
        else if (furnace.CurrentState == FurnaceState.Smelting)
        {
            float ratio = 1f - Mathf.Clamp01(furnace.RemainingSmeltTime / Mathf.Max(0.1f, furnace.smeltDuration));
            if (smeltProgressFill != null) smeltProgressFill.fillAmount = ratio;
            if (smeltStatusText != null)
                smeltStatusText.text = $"Đang nung... còn {furnace.RemainingSmeltTime:0.0}s";
            if (startSmeltButton != null) startSmeltButton.interactable = false;
            if (startSmeltButtonText != null) startSmeltButtonText.text = "Đang Nung...";
        }
        else
        {
            if (smeltProgressFill != null) smeltProgressFill.fillAmount = 1f;
            string alloyName = furnace.CompletedAlloy != null ? furnace.CompletedAlloy.alloyName : "Hợp kim";
            if (smeltStatusText != null)
                smeltStatusText.text = $"Đã nung xong: {alloyName}!";
            if (startSmeltButton != null) startSmeltButton.interactable = true;
            if (startSmeltButtonText != null) startSmeltButtonText.text = "Đổ Sang Khuôn →";
        }
    }

    private void RebuildOreChoiceButtons()
    {
        for (int i = 0; i < spawnedOreButtons.Count; i++)
        {
            if (spawnedOreButtons[i] != null)
                Destroy(spawnedOreButtons[i].gameObject);
        }
        spawnedOreButtons.Clear();

        if (oreInventoryContainer == null || oreChoiceButtonTemplate == null || hotbarManager == null)
            return;

        Dictionary<ItemData, int> oreTotals = new Dictionary<ItemData, int>();
        for (int i = 0; i < hotbarManager.slots.Count; i++)
        {
            InventorySlot s = hotbarManager.slots[i];
            if (s == null || s.IsEmpty || s.item == null || !s.item.IsOre) continue;
            if (!oreTotals.ContainsKey(s.item)) oreTotals[s.item] = 0;
            oreTotals[s.item] += s.amount;
        }

        // Trừ tạm số quặng đang nằm trong draftOres chưa bấm Nung
        for (int i = 0; i < draftOres.Count; i++)
        {
            if (draftOres[i] != null && oreTotals.ContainsKey(draftOres[i]))
                oreTotals[draftOres[i]] = Mathf.Max(0, oreTotals[draftOres[i]] - 1);
        }

        foreach (var kv in oreTotals)
        {
            if (kv.Value <= 0) continue;
            ItemData ore = kv.Key;
            int available = kv.Value;

            Button btn = Instantiate(oreChoiceButtonTemplate, oreInventoryContainer);
            btn.gameObject.SetActive(true);

            Image img = btn.transform.Find("ColorDot")?.GetComponent<Image>();
            if (img != null) img.color = ore.oreColor;

            TMP_Text lbl = btn.GetComponentInChildren<TMP_Text>();
            if (lbl != null)
                lbl.text = $"{ore.itemName} (x{available})\n<size=80%>Cứng {ore.hardness:0} | Nhẹ {ore.lightness:0} | Ma {ore.magicPurity:0}</size>";

            btn.interactable = (furnace == null || furnace.CurrentState == FurnaceState.Idle) && draftOres.Count < 4;
            btn.onClick.RemoveAllListeners();
            btn.onClick.AddListener(() => AddDraftOre(ore));
            spawnedOreButtons.Add(btn);
        }
    }

    private void AddDraftOre(ItemData ore)
    {
        if (ore == null || draftOres.Count >= 4) return;
        if (furnace != null && furnace.CurrentState != FurnaceState.Idle) return;

        draftOres.Add(ore);
        RefreshSmeltUI();
    }

    private void RemoveDraftOreAt(int index)
    {
        if (furnace != null && furnace.CurrentState != FurnaceState.Idle) return;
        if (index < 0 || index >= draftOres.Count) return;

        draftOres.RemoveAt(index);
        RefreshSmeltUI();
    }

    private void HandleStartSmeltClicked()
    {
        if (furnace == null) return;

        if (furnace.CurrentState == FurnaceState.Ready)
        {
            if (furnace.TryTransferToCastingTable())
                SwitchStep(WorkshopStep.Cast);
            return;
        }

        if (furnace.CurrentState != FurnaceState.Idle) return;
        if (draftOres.Count < furnace.minOres || hotbarManager == null) return;

        // Xác nhận đủ từng quặng trước khi trừ khỏi túi
        Dictionary<ItemData, int> needed = new Dictionary<ItemData, int>();
        for (int i = 0; i < draftOres.Count; i++)
        {
            if (!needed.ContainsKey(draftOres[i])) needed[draftOres[i]] = 0;
            needed[draftOres[i]]++;
        }
        foreach (var kv in needed)
        {
            if (hotbarManager.GetItemCount(kv.Key) < kv.Value)
                return;
        }

        foreach (var kv in needed)
            hotbarManager.ConsumeItemByData(kv.Key, kv.Value);

        for (int i = 0; i < draftOres.Count; i++)
            furnace.AddOre(draftOres[i]);

        draftOres.Clear();
        if (furnace.CurrentState == FurnaceState.Idle)
            furnace.TryStartSmelt();

        RefreshSmeltUI();
    }
    #endregion

    #region 2. Casting Panel
    private void RefreshCastUI()
    {
        if (castingTable != null)
            draftMold = castingTable.SelectedMold;

        UpdateMoldButtonHighlights();

        if (castAlloySummaryText != null)
        {
            MoltenAlloyData alloy = castingTable != null ? castingTable.CurrentMoltenAlloy : null;
            if (alloy != null)
                castAlloySummaryText.text = $"Hợp kim đang chờ: <color=#{ColorUtility.ToHtmlStringRGB(alloy.alloyColor)}>{alloy.alloyName}</color>  (Cứng {alloy.averageHardness:0.#} | Tốc {alloy.averageLightness:0.#} | Ma {alloy.averageMagicPurity:0.#})";
            else if (castingTable != null && castingTable.CurrentState == CastingState.ReadyHotBlank)
                castAlloySummaryText.text = $"Phôi {CastingTable.GetMoldDisplayName(castingTable.ReadyHotBlank.moldType)} đã làm nguội xong!";
            else
                castAlloySummaryText.text = "Chưa có hợp kim nóng chảy. Hãy nung quặng ở Lò Nung trước!";
        }

        RefreshCastProgressOnly();
    }

    private void RefreshCastProgressOnly()
    {
        if (castingTable == null) return;

        if (castingTable.CurrentState == CastingState.Empty)
        {
            if (castProgressFill != null) castProgressFill.fillAmount = 0f;
            if (castStatusText != null) castStatusText.text = "Bàn Khuôn Đúc đang trống";
            if (startCastButton != null) startCastButton.interactable = false;
            if (startCastButtonText != null) startCastButtonText.text = "Chờ Hợp Kim";
        }
        else if (castingTable.CurrentState == CastingState.HasMoltenAlloy)
        {
            if (castProgressFill != null) castProgressFill.fillAmount = 0f;
            if (castStatusText != null) castStatusText.text = $"Khuôn đã chọn: {CastingTable.GetMoldDisplayName(draftMold)} (làm nguội {castingTable.coolDuration:0.#}s)";
            if (startCastButton != null) startCastButton.interactable = true;
            if (startCastButtonText != null) startCastButtonText.text = "Đổ Khuôn & Làm Nguội";
        }
        else if (castingTable.CurrentState == CastingState.Cooling)
        {
            float ratio = 1f - Mathf.Clamp01(castingTable.RemainingCoolTime / Mathf.Max(0.1f, castingTable.coolDuration));
            if (castProgressFill != null) castProgressFill.fillAmount = ratio;
            if (castStatusText != null) castStatusText.text = $"Đang nhúng nước làm nguội phôi... {castingTable.RemainingCoolTime:0.0}s";
            if (startCastButton != null) startCastButton.interactable = false;
            if (startCastButtonText != null) startCastButtonText.text = "Đang Làm Nguội...";
        }
        else
        {
            if (castProgressFill != null) castProgressFill.fillAmount = 1f;
            if (castStatusText != null) castStatusText.text = "Phôi Rèn Nóng đã sẵn sàng chuyển sang Đe Rèn!";
            if (startCastButton != null) startCastButton.interactable = true;
            if (startCastButtonText != null) startCastButtonText.text = "Chuyển Lên Đe Rèn →";
        }
    }

    private void SelectCastMold(CastingMoldType mold)
    {
        draftMold = mold;
        if (castingTable != null)
            castingTable.SelectMold(mold);
        UpdateMoldButtonHighlights();
        RefreshCastProgressOnly();
    }

    private void UpdateMoldButtonHighlights()
    {
        Color activeCol = new Color(0.84f, 0.48f, 0.14f, 1f);
        Color normalCol = new Color(0.20f, 0.22f, 0.27f, 1f);
        if (swordMoldButton != null) swordMoldButton.GetComponent<Image>().color = draftMold == CastingMoldType.Sword ? activeCol : normalCol;
        if (axeMoldButton != null) axeMoldButton.GetComponent<Image>().color = draftMold == CastingMoldType.Axe ? activeCol : normalCol;
        if (pickaxeMoldButton != null) pickaxeMoldButton.GetComponent<Image>().color = draftMold == CastingMoldType.Pickaxe ? activeCol : normalCol;
        if (hoeMoldButton != null) hoeMoldButton.GetComponent<Image>().color = draftMold == CastingMoldType.Hoe ? activeCol : normalCol;
    }

    private void HandleStartCastClicked()
    {
        if (castingTable == null) return;

        if (castingTable.CurrentState == CastingState.ReadyHotBlank)
        {
            if (castingTable.TryTransferToAnvil())
                SwitchStep(WorkshopStep.Anvil);
            return;
        }

        if (castingTable.CurrentState == CastingState.HasMoltenAlloy)
        {
            castingTable.TryStartCasting(draftMold);
            RefreshCastUI();
        }
    }
    #endregion

    #region 3. Anvil Enhance (Risk vs Reward) & Result Panel
    private void RefreshAnvilUI()
    {
        bool hasBlank = anvil != null && anvil.CurrentState != AnvilState.Idle && anvil.CurrentBlank != null;

        if (anvilMinigameGroup != null) anvilMinigameGroup.SetActive(hasBlank);
        if (anvilIdleHintGroup != null) anvilIdleHintGroup.SetActive(!hasBlank);

        if (!hasBlank)
        {
            if (anvilStatusText != null)
            {
                anvilStatusText.text = (anvil != null && !string.IsNullOrWhiteSpace(anvil.LastStrikeMessage))
                    ? $"{anvil.LastStrikeMessage}\n\nHãy đúc phôi mới ở Bàn Khuôn Đúc để tiếp tục!"
                    : "Đe Rèn đang trống. Hãy đúc phôi ở Bàn Khuôn Đúc trước!";
            }
            if (startHammeringButton != null)
                startHammeringButton.interactable = false;
            return;
        }

        ForgedBlankData blank = anvil.CurrentBlank;
        int curLvl = anvil.CurrentEnhanceLevel;
        string rarityHex = MutationRarityUtility.GetHexColor(blank.blankRarity);
        string rarityName = MutationRarityUtility.GetDisplayName(blank.blankRarity);
        string itemName = blank.targetBaseItem != null ? blank.targetBaseItem.itemName : CastingTable.GetMoldDisplayName(blank.moldType);
        string alloyName = !string.IsNullOrWhiteSpace(blank.alloyName) ? blank.alloyName : "Hợp kim";

        if (anvilBlankHeaderText != null)
        {
            anvilBlankHeaderText.text = $"<color=#{rarityHex}><b>[{rarityName.ToUpperInvariant()}] {itemName} ({alloyName})</b></color>\n" +
                                        $"<size=82%>An toàn tối đa: <b>+{blank.safeEnhanceLimit}</b> (+{Mathf.RoundToInt(blank.successRateBonus * 100f)}% tỉ lệ)</size>";
        }

        if (enhanceLevelBadgeText != null)
        {
            enhanceLevelBadgeText.text = $"+{curLvl}";
            enhanceLevelBadgeText.color = anvil.IsFrenzyActive
                ? new Color(1f, 0.88f, 0.22f, 1f)
                : (curLvl > blank.safeEnhanceLimit ? new Color(1f, 0.58f, 0.25f, 1f) : new Color(0.95f, 0.96f, 1f, 1f));
        }

        ForgedEquipmentInstance curStats = anvil.BuildPreviewInstance(curLvl);
        ForgedEquipmentInstance nextStats = anvil.BuildPreviewInstance(curLvl + 1);
        if (anvilStatsComparisonText != null && curStats != null && nextStats != null)
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine($"<b>CHỈ SỐ (+{curLvl} → +{curLvl + 1})</b>");
            sb.AppendLine($"• Sát thương:\n  <b>{curStats.GetEffectiveDamage():0.#}</b> → <color=#5CFF8D><b>{nextStats.GetEffectiveDamage():0.#}</b></color>");
            sb.AppendLine($"• Lực đào/chặt:\n  <b>{curStats.GetEffectiveToolPower()}</b> → <color=#5CFF8D><b>{nextStats.GetEffectiveToolPower()}</b></color>");
            sb.AppendLine($"• Tốc độ:\n  <b>{curStats.GetEffectiveAttackSpeed():0.##}x</b> → <color=#5CFF8D><b>{nextStats.GetEffectiveAttackSpeed():0.##}x</b></color>");
            sb.Append($"• Giá bán:\n  <b>{curStats.GetActualSellPrice(blank.targetBaseItem)}G</b> → <color=#FFD64C><b>{nextStats.GetActualSellPrice(blank.targetBaseItem)}G</b></color>");
            anvilStatsComparisonText.text = sb.ToString();
        }

        if (anvilRatesText != null)
        {
            anvil.GetNextEnhanceRates(out float successChance, out float breakChance);
            int succPct = Mathf.RoundToInt(successChance * 100f);
            int brkPct = Mathf.RoundToInt(breakChance * 100f);

            if (anvil.IsFrenzyActive)
                anvilRatesText.text = $"THÀNH CÔNG: <color=#6CFF8D><b>{succPct}%</b></color>\n<color=#FFD64C><size=125%><b>VỠ: 0% (FRENZY!)</b></size></color>";
            else if (brkPct <= 0)
                anvilRatesText.text = $"THÀNH CÔNG: <color=#6CFF8D><b>100%</b></color>\n<color=#6CFF8D><b>VỠ: 0% (An toàn)</b></color>";
            else
                anvilRatesText.text = $"THÀNH CÔNG: <color=#FFD64C><b>{succPct}%</b></color>\n<color=#FF4545><size=135%><b>VỠ: {brkPct}%</b></size></color>";
        }

        if (strikeEnhanceButton != null) strikeEnhanceButton.interactable = true;
        if (quenchFinalizeButton != null) quenchFinalizeButton.interactable = true;
        if (exitAnvilButton != null) exitAnvilButton.interactable = true;

        RefreshFrenzyVisualsOnly();
    }

    private void RefreshFrenzyVisualsOnly()
    {
        if (anvil == null) return;

        bool frenzy = anvil.IsFrenzyActive;
        float ratio = frenzy
            ? Mathf.Clamp01(anvil.FrenzyRemainingTime / Mathf.Max(0.1f, anvil.frenzyDuration))
            : Mathf.Clamp01(anvil.FrenzyGauge / 100f);

        if (frenzyBarFill != null)
        {
            frenzyBarFill.fillAmount = ratio;
            if (frenzy)
            {
                float pulse = 0.7f + 0.3f * Mathf.Sin(Time.unscaledTime * 14f);
                frenzyBarFill.color = Color.Lerp(new Color(1f, 0.45f, 0.08f, 1f), new Color(1f, 0.94f, 0.32f, 1f), pulse);
            }
            else
            {
                frenzyBarFill.color = Color.Lerp(new Color(0.92f, 0.44f, 0.12f, 1f), new Color(1f, 0.80f, 0.20f, 1f), ratio);
            }
        }

        if (frenzyStatusText != null)
        {
            if (frenzy)
                frenzyStatusText.text = $"FRENZY\n{anvil.FrenzyRemainingTime:0.0}s";
            else
                frenzyStatusText.text = $"FRENZY\n{Mathf.RoundToInt(anvil.FrenzyGauge)}%";
        }

        if (frenzyBarOutline != null)
        {
            frenzyBarOutline.effectColor = frenzy
                ? Color.Lerp(new Color(1f, 0.55f, 0.1f, 1f), new Color(1f, 0.95f, 0.35f, 1f), 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 12f))
                : new Color(0.35f, 0.28f, 0.20f, 0.6f);
        }
    }

    private void HandleStartHammeringClicked()
    {
        if (anvil == null || anvil.CurrentState == AnvilState.Idle) return;
        SwitchStep(WorkshopStep.Anvil);
    }

    private void HandleStrikeEnhanceClicked()
    {
        if (anvil == null || anvil.CurrentState == AnvilState.Idle) return;
        anvil.TryStrikeEnhance();
        if (IsOpen && CurrentStep == WorkshopStep.Anvil && anvil != null && anvil.CurrentState != AnvilState.Idle)
            RefreshAnvilUI();
    }

    private void HandleQuenchFinalizeClicked()
    {
        if (anvil == null || anvil.CurrentState == AnvilState.Idle) return;
        anvil.FinalizeAndQuench();
    }

    private void SetCloseUpHudMode(bool closeUpActive)
    {
        if (blacksmithPanel != null)
        {
            Image dimImg = blacksmithPanel.GetComponent<Image>();
            if (dimImg != null)
            {
                dimImg.color = closeUpActive ? new Color(0f, 0f, 0f, 0f) : DefaultDimOverlayColor;
                dimImg.raycastTarget = !closeUpActive;
            }

            Transform windowTf = blacksmithPanel.transform.Find("Window");
            if (windowTf != null)
            {
                RectTransform winRt = windowTf.GetComponent<RectTransform>();
                if (winRt != null)
                {
                    if (closeUpActive)
                    {
                        winRt.anchorMin = Vector2.zero;
                        winRt.anchorMax = Vector2.one;
                        winRt.pivot = new Vector2(0.5f, 0.5f);
                        winRt.offsetMin = Vector2.zero;
                        winRt.offsetMax = Vector2.zero;
                    }
                    else
                    {
                        winRt.anchorMin = new Vector2(0.5f, 0.5f);
                        winRt.anchorMax = new Vector2(0.5f, 0.5f);
                        winRt.pivot = new Vector2(0.5f, 0.5f);
                        winRt.sizeDelta = new Vector2(880f, 580f);
                        winRt.anchoredPosition = Vector2.zero;
                    }
                }

                Image winImg = windowTf.GetComponent<Image>();
                if (winImg != null)
                {
                    winImg.color = closeUpActive ? new Color(0f, 0f, 0f, 0f) : DefaultWindowBgColor;
                    winImg.raycastTarget = !closeUpActive;
                }
                Outline winOutline = windowTf.GetComponent<Outline>();
                if (winOutline != null)
                    winOutline.enabled = !closeUpActive;

                Transform headerTf = windowTf.Find("Header");
                if (headerTf != null)
                    headerTf.gameObject.SetActive(!closeUpActive);

                Transform bodyTf = windowTf.Find("Body");
                if (bodyTf != null)
                {
                    RectTransform bodyRt = bodyTf.GetComponent<RectTransform>();
                    if (bodyRt != null)
                    {
                        bodyRt.anchorMin = Vector2.zero;
                        bodyRt.anchorMax = Vector2.one;
                        bodyRt.offsetMin = closeUpActive ? Vector2.zero : new Vector2(16f, 16f);
                        bodyRt.offsetMax = closeUpActive ? Vector2.zero : new Vector2(-16f, -72f);
                    }
                }
            }
        }

        if (anvilPanel != null)
        {
            Image anvilBg = anvilPanel.GetComponent<Image>();
            if (anvilBg != null)
            {
                anvilBg.color = closeUpActive ? new Color(0f, 0f, 0f, 0f) : new Color(0.14f, 0.14f, 0.18f, 0.7f);
                anvilBg.raycastTarget = !closeUpActive;
            }
        }

        if (anvilMinigameGroup != null)
        {
            Image mgBg = anvilMinigameGroup.GetComponent<Image>();
            if (mgBg != null)
            {
                mgBg.color = closeUpActive ? new Color(0f, 0f, 0f, 0f) : new Color(0.08f, 0.09f, 0.12f, 0.96f);
                mgBg.raycastTarget = false;
            }
        }

        if (!closeUpActive && anvilFeedbackText != null)
            anvilFeedbackText.alpha = 0f;
    }

    private void HandleStrikeResultFeedback(string message, Color color, bool leveledUp)
    {
        if (leveledUp && enhanceLevelBadgeText != null)
        {
            if (popLevelCoroutine != null)
                StopCoroutine(popLevelCoroutine);
            popLevelCoroutine = StartCoroutine(PopLevelBadgeRoutine());
        }

        if (anvilFeedbackText != null && !string.IsNullOrWhiteSpace(message))
        {
            if (fadeFeedbackCoroutine != null)
                StopCoroutine(fadeFeedbackCoroutine);
            fadeFeedbackCoroutine = StartCoroutine(FadeFloatingFeedbackRoutine(message, color));
        }
    }

    private IEnumerator PopLevelBadgeRoutine()
    {
        if (enhanceLevelBadgeText == null) yield break;
        RectTransform rt = enhanceLevelBadgeText.rectTransform;
        float upDur = 0.09f;
        float downDur = 0.15f;
        float t = 0f;
        while (t < upDur)
        {
            t += Time.unscaledDeltaTime;
            float s = Mathf.Lerp(1f, 1.48f, Mathf.Clamp01(t / upDur));
            rt.localScale = new Vector3(s, s, 1f);
            yield return null;
        }
        t = 0f;
        while (t < downDur)
        {
            t += Time.unscaledDeltaTime;
            float s = Mathf.SmoothStep(1.48f, 1f, Mathf.Clamp01(t / downDur));
            rt.localScale = new Vector3(s, s, 1f);
            yield return null;
        }
        rt.localScale = Vector3.one;
        popLevelCoroutine = null;
    }

    private IEnumerator FadeFloatingFeedbackRoutine(string message, Color col)
    {
        if (anvilFeedbackText == null) yield break;
        anvilFeedbackText.text = message;
        anvilFeedbackText.color = col;
        anvilFeedbackText.alpha = 1f;

        RectTransform rt = anvilFeedbackText.rectTransform;
        rt.localScale = new Vector3(1.22f, 1.22f, 1f);
        float popElapsed = 0f;
        while (popElapsed < 0.14f)
        {
            popElapsed += Time.unscaledDeltaTime;
            float s = Mathf.Lerp(1.22f, 1f, Mathf.Clamp01(popElapsed / 0.14f));
            rt.localScale = new Vector3(s, s, 1f);
            yield return null;
        }
        rt.localScale = Vector3.one;

        yield return new WaitForSecondsRealtime(0.45f);

        float fadeElapsed = 0f;
        float fadeDur = 0.55f;
        while (fadeElapsed < fadeDur && anvilFeedbackText != null)
        {
            fadeElapsed += Time.unscaledDeltaTime;
            anvilFeedbackText.alpha = Mathf.Lerp(1f, 0f, Mathf.Clamp01(fadeElapsed / fadeDur));
            yield return null;
        }
        if (anvilFeedbackText != null)
            anvilFeedbackText.alpha = 0f;
        fadeFeedbackCoroutine = null;
    }

    private void HandleBlankShattered(ItemData scrapItem)
    {
        if (shatterDelayCoroutine != null)
            StopCoroutine(shatterDelayCoroutine);
        shatterDelayCoroutine = StartCoroutine(DelayedShatterResultRoutine(scrapItem));
    }

    private IEnumerator DelayedShatterResultRoutine(ItemData scrapItem)
    {
        // Giữ camera cận cảnh 0.55s để người chơi thấy rõ BreakShatterVFX & phôi biến mất
        yield return new WaitForSecondsRealtime(0.55f);
        shatterDelayCoroutine = null;

        if (anvil != null && anvil.IsAnvilCameraActive)
            anvil.ExitAnvilCameraMode();

        if (!IsOpen)
            OpenWorkshopAt(WorkshopStep.Result);
        else
            SwitchStep(WorkshopStep.Result);

        if (resultRarityText != null)
        {
            resultRarityText.text = "PHÔI ĐÃ VỠ NÁT!";
            resultRarityText.color = new Color(1f, 0.34f, 0.32f, 1f);
        }

        if (resultTitleText != null)
            resultTitleText.text = "Rèn Cường Hóa Thất Bại";

        if (resultStatsText != null)
        {
            string scrapName = scrapItem != null ? scrapItem.itemName : "Đá vụn";
            resultStatsText.text = $"Nhát búa vượt giới hạn an toàn đã làm nứt vỡ phôi kim loại.\n\nĐã thu hồi vào túi: <color=#FFD64C><b>x1 {scrapName}</b></color>";
        }
    }

    private void HandleEquipmentForged(ItemData resultItem, ForgedEquipmentInstance forged)
    {
        if (!IsOpen)
            OpenWorkshopAt(WorkshopStep.Result);
        else
            SwitchStep(WorkshopStep.Result);

        if (resultRarityText != null && forged != null)
        {
            MutationRarity effRarity = forged.EffectiveRarity;
            string rarityName = MutationRarityUtility.GetDisplayName(effRarity).ToUpperInvariant();
            string plusStr = forged.enhanceLevel > 0 ? $" (+{forged.enhanceLevel})" : string.Empty;
            resultRarityText.text = $"PHẨM CHẤT: {rarityName}{plusStr}";
            resultRarityText.color = forged.GetRarityColor();
        }

        if (resultTitleText != null)
        {
            resultTitleText.text = forged != null ? forged.FormatDisplayName(resultItem) : (resultItem != null ? resultItem.itemName : "Trang Bị Mới");
        }

        if (resultStatsText != null && forged != null)
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine($"Phôi: <b>{MutationRarityUtility.GetDisplayName(forged.blankRarity)}</b> | Cường hóa: <b>+{forged.enhanceLevel}</b> (An toàn +{forged.safeEnhanceLimit})");
            sb.AppendLine($"Sát thương thực tế: <b>{forged.GetEffectiveDamage():0.#}</b> | Lực công cụ: <b>{forged.GetEffectiveToolPower()}</b>");
            sb.AppendLine($"Tốc độ đánh: <b>{forged.GetEffectiveAttackSpeed():0.##}x</b> | Giá bán: <b>{forged.GetActualSellPrice(resultItem)} G</b>");
            string traitHex = forged.specialTrait != WeaponTrait.None ? "#FFD64C" : "#B0B5BD";
            sb.Append($"Nội tại đặc biệt: <color={traitHex}><b>{ForgedEquipmentInstance.GetTraitDisplayName(forged.specialTrait)}</b></color>");
            resultStatsText.text = sb.ToString();
        }
    }
    #endregion

    private void WireStaticButtons()
    {
        if (closeButton != null) { closeButton.onClick.RemoveAllListeners(); closeButton.onClick.AddListener(CloseWorkshop); }
        if (tabSmeltButton != null) { tabSmeltButton.onClick.RemoveAllListeners(); tabSmeltButton.onClick.AddListener(() => SwitchStep(WorkshopStep.Smelt)); }
        if (tabCastButton != null) { tabCastButton.onClick.RemoveAllListeners(); tabCastButton.onClick.AddListener(() => SwitchStep(WorkshopStep.Cast)); }
        if (tabAnvilButton != null) { tabAnvilButton.onClick.RemoveAllListeners(); tabAnvilButton.onClick.AddListener(() => SwitchStep(WorkshopStep.Anvil)); }

        if (startSmeltButton != null) { startSmeltButton.onClick.RemoveAllListeners(); startSmeltButton.onClick.AddListener(HandleStartSmeltClicked); }
        for (int i = 0; i < smeltSlotButtons.Length; i++)
        {
            int idx = i;
            if (smeltSlotButtons[i] != null)
            {
                smeltSlotButtons[i].onClick.RemoveAllListeners();
                smeltSlotButtons[i].onClick.AddListener(() => RemoveDraftOreAt(idx));
            }
        }

        if (swordMoldButton != null) { swordMoldButton.onClick.RemoveAllListeners(); swordMoldButton.onClick.AddListener(() => SelectCastMold(CastingMoldType.Sword)); }
        if (axeMoldButton != null) { axeMoldButton.onClick.RemoveAllListeners(); axeMoldButton.onClick.AddListener(() => SelectCastMold(CastingMoldType.Axe)); }
        if (pickaxeMoldButton != null) { pickaxeMoldButton.onClick.RemoveAllListeners(); pickaxeMoldButton.onClick.AddListener(() => SelectCastMold(CastingMoldType.Pickaxe)); }
        if (hoeMoldButton != null) { hoeMoldButton.onClick.RemoveAllListeners(); hoeMoldButton.onClick.AddListener(() => SelectCastMold(CastingMoldType.Hoe)); }
        if (startCastButton != null) { startCastButton.onClick.RemoveAllListeners(); startCastButton.onClick.AddListener(HandleStartCastClicked); }

        if (startHammeringButton != null) { startHammeringButton.onClick.RemoveAllListeners(); startHammeringButton.onClick.AddListener(HandleStartHammeringClicked); }
        if (strikeEnhanceButton != null) { strikeEnhanceButton.onClick.RemoveAllListeners(); strikeEnhanceButton.onClick.AddListener(HandleStrikeEnhanceClicked); }
        if (quenchFinalizeButton != null) { quenchFinalizeButton.onClick.RemoveAllListeners(); quenchFinalizeButton.onClick.AddListener(HandleQuenchFinalizeClicked); }
        if (exitAnvilButton != null) { exitAnvilButton.onClick.RemoveAllListeners(); exitAnvilButton.onClick.AddListener(CloseWorkshop); }
        if (resultConfirmButton != null) { resultConfirmButton.onClick.RemoveAllListeners(); resultConfirmButton.onClick.AddListener(CloseWorkshop); }
    }

    private void UpdateTabButtonColors()
    {
        Color activeCol = new Color(0.84f, 0.48f, 0.14f, 1f);
        Color normalCol = new Color(0.20f, 0.22f, 0.27f, 1f);
        if (tabSmeltButton != null) tabSmeltButton.GetComponent<Image>().color = CurrentStep == WorkshopStep.Smelt ? activeCol : normalCol;
        if (tabCastButton != null) tabCastButton.GetComponent<Image>().color = CurrentStep == WorkshopStep.Cast ? activeCol : normalCol;
        if (tabAnvilButton != null) tabAnvilButton.GetComponent<Image>().color = (CurrentStep == WorkshopStep.Anvil || CurrentStep == WorkshopStep.Result) ? activeCol : normalCol;
    }

    private void SetPanelVisible(bool open, bool updateCursorAndCamera)
    {
        IsOpen = open;
        if (blacksmithPanel != null)
        {
            blacksmithPanel.SetActive(open);
            if (open)
                blacksmithPanel.transform.SetAsLastSibling();
        }

        if (!updateCursorAndCamera) return;

        if (cameraFollow != null)
            cameraFollow.IsCameraPaused = open;
        if (hotbarManager != null)
            hotbarManager.SetInventoryOpenState(open);

        Cursor.visible = open;
        Cursor.lockState = open ? CursorLockMode.None : CursorLockMode.Locked;
    }

    private static void SetBar(Image fill, TMP_Text label, float normalized, string text)
    {
        if (fill != null) fill.fillAmount = Mathf.Clamp01(normalized);
        if (label != null) label.text = text;
    }

    private void SubscribeEvents()
    {
        if (subscribedToStations) return;
        subscribedToStations = true;

        if (furnace != null) furnace.OnAlloySmelted += HandleAlloySmelted;
        if (castingTable != null) castingTable.OnHotBlankCreated += HandleHotBlankCreated;
        if (anvil != null)
        {
            anvil.OnAnvilStateChanged += HandleAnvilStateChanged;
            anvil.OnStrikeResult += HandleStrikeResultFeedback;
            anvil.OnEquipmentForged += HandleEquipmentForged;
            anvil.OnBlankShattered += HandleBlankShattered;
        }
        if (hotbarManager != null) hotbarManager.OnInventoryChanged += HandleInventoryChanged;
    }

    private void UnsubscribeEvents()
    {
        if (!subscribedToStations) return;
        subscribedToStations = false;

        if (furnace != null) furnace.OnAlloySmelted -= HandleAlloySmelted;
        if (castingTable != null) castingTable.OnHotBlankCreated -= HandleHotBlankCreated;
        if (anvil != null)
        {
            anvil.OnAnvilStateChanged -= HandleAnvilStateChanged;
            anvil.OnStrikeResult -= HandleStrikeResultFeedback;
            anvil.OnEquipmentForged -= HandleEquipmentForged;
            anvil.OnBlankShattered -= HandleBlankShattered;
        }
        if (hotbarManager != null) hotbarManager.OnInventoryChanged -= HandleInventoryChanged;
    }

    private void HandleAnvilStateChanged()
    {
        if (IsOpen && CurrentStep == WorkshopStep.Anvil)
            RefreshAnvilUI();
    }

    private void HandleAlloySmelted(MoltenAlloyData _)
    {
        if (IsOpen && CurrentStep == WorkshopStep.Smelt)
            RefreshSmeltUI();
    }

    private void HandleHotBlankCreated(ForgedBlankData _)
    {
        if (IsOpen && CurrentStep == WorkshopStep.Cast)
            RefreshCastUI();
    }

    private void HandleInventoryChanged()
    {
        if (IsOpen && CurrentStep == WorkshopStep.Smelt)
            RefreshSmeltUI();
    }

    private void ResolveDependencies()
    {
        if (furnace == null) furnace = FindAnyObjectByType<SmeltingFurnace>();
        if (castingTable == null) castingTable = FindAnyObjectByType<CastingTable>();
        if (anvil == null) anvil = FindAnyObjectByType<BlacksmithAnvil>();
        if (hotbarManager == null) hotbarManager = FindAnyObjectByType<HotbarManager>();
        if (cameraFollow == null) cameraFollow = FindAnyObjectByType<CameraFollow>();
        if (inventoryController == null) inventoryController = FindAnyObjectByType<InventoryUIController>(FindObjectsInactive.Include);
    }
}
