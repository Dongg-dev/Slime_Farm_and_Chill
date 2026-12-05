using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class CraftingUIController : MonoBehaviour
{
    public static CraftingUIController Instance { get; private set; }

    [Header("Panel & Điều khiển Chính")]
    public GameObject craftingPanel;
    public TMP_Text titleText;
    public TMP_Text feedbackText;
    public Button closeButton;

    [Header("Phím mở nhanh Công thức Cơ bản")]
    public KeyCode quickCraftKey = KeyCode.C;

    [Header("3 Nút Tab Lọc")]
    public Button utilityTabButton;
    public Button buildingTabButton;
    public Button decorationTabButton;
    public Color activeTabColor = new Color(0.24f, 0.56f, 0.38f, 1f);
    public Color inactiveTabColor = new Color(0.16f, 0.20f, 0.26f, 1f);

    [Header("Cột Trái: Danh sách Công thức")]
    public Transform recipeListContainer;
    public CraftingRecipeRowUI recipeRowTemplate;
    public TMP_Text emptyListText;
    public Color normalRowColor = new Color(0.14f, 0.17f, 0.22f, 0.92f);
    public Color selectedRowColor = new Color(0.22f, 0.36f, 0.30f, 1f);

    [Header("Cột Phải: Chi tiết & Nguyên liệu")]
    public GameObject detailContentRoot;
    public TMP_Text noSelectionText;
    public Image detailIcon;
    public TMP_Text detailNameText;
    public TMP_Text detailBadgeText;
    public TMP_Text detailDescText;
    public Transform ingredientsContainer;
    public GameObject ingredientRowTemplate;
    public Button craftButton;
    public TMP_Text craftButtonText;

    [Header("Danh sách Công thức Mặc định (dùng cho phím C và fallback)")]
    public List<CraftingRecipe> defaultRecipes = new List<CraftingRecipe>();

    [Header("Tham chiếu Hệ thống")]
    public HotbarManager hotbarManager;
    public ThirdPersonMovement playerMovement;
    public CameraFollow cameraFollow;
    public InventoryUIController inventoryController;

    public bool IsOpen { get; private set; }
    public CraftingBench CurrentBench { get; private set; }

    private CraftingCategory currentCategory = CraftingCategory.Utility;
    private CraftingRecipe selectedRecipe;
    private bool isQuickBasicMode = false;
    private int openedFrame = -1;

    private readonly List<CraftingRecipeRowUI> spawnedRecipeRows = new List<CraftingRecipeRowUI>();
    private readonly List<GameObject> spawnedIngredientRows = new List<GameObject>();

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
        CraftingBench.OnAnyBenchOpenRequested += HandleBenchOpenRequested;
        CraftingBench.OnAnyBenchClosed += HandleBenchClosedExternally;

        ResolveDependencies();
        if (hotbarManager != null)
            hotbarManager.OnInventoryChanged += HandleInventoryChanged;
    }

    void OnDisable()
    {
        CraftingBench.OnAnyBenchOpenRequested -= HandleBenchOpenRequested;
        CraftingBench.OnAnyBenchClosed -= HandleBenchClosedExternally;

        if (hotbarManager != null)
            hotbarManager.OnInventoryChanged -= HandleInventoryChanged;
    }

    void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    void Start()
    {
        WireButtonListeners();

        if (recipeRowTemplate != null)
            recipeRowTemplate.gameObject.SetActive(false);
        if (ingredientRowTemplate != null)
            ingredientRowTemplate.gameObject.SetActive(false);

        SetPanelVisible(false, false);
    }

    void Update()
    {
        if (IsOpen)
        {
            if (Time.frameCount == openedFrame) return;

            if (Input.GetKeyDown(KeyCode.Escape) ||
                Input.GetKeyDown(KeyCode.F) ||
                (isQuickBasicMode && Input.GetKeyDown(quickCraftKey)))
            {
                CloseCrafting();
            }
            return;
        }

        if (Input.GetKeyDown(quickCraftKey) && CanOpenQuickCraft())
        {
            OpenQuickCraft();
        }
    }

    public void OpenAtBench(CraftingBench bench)
    {
        if (bench == null)
        {
            OpenQuickCraft();
            return;
        }

        CloseCompetingUIs();
        CurrentBench = bench;
        isQuickBasicMode = false;
        if (feedbackText != null) feedbackText.text = string.Empty;

        SetPanelVisible(true, true);
        SelectCategory(currentCategory);
    }

    public void OpenQuickCraft()
    {
        CloseCompetingUIs();
        CurrentBench = null;
        isQuickBasicMode = true;
        if (feedbackText != null) feedbackText.text = string.Empty;

        SetPanelVisible(true, true);
        SelectCategory(currentCategory);
    }

    public void CloseCrafting()
    {
        if (!IsOpen && (craftingPanel == null || !craftingPanel.activeSelf))
            return;

        CraftingBench closingBench = CurrentBench;
        CurrentBench = null;
        isQuickBasicMode = false;
        SetPanelVisible(false, true);

        if (closingBench != null && closingBench.IsBenchOpen)
            closingBench.CloseBench();
    }

    public void SelectCategory(CraftingCategory category)
    {
        currentCategory = category;
        UpdateTabButtonVisuals();
        RefreshAll();
    }

    public void RefreshAll()
    {
        ResolveDependencies();

        if (titleText != null)
        {
            if (CurrentBench != null)
                titleText.text = string.IsNullOrWhiteSpace(CurrentBench.stationTitle) ? "BÀN CHẾ TẠO" : CurrentBench.stationTitle.ToUpperInvariant();
            else
                titleText.text = "CHẾ TẠO NHANH [C] (CƠ BẢN)";
        }

        List<CraftingRecipe> filtered = CollectFilteredRecipes();

        if (selectedRecipe == null || !filtered.Contains(selectedRecipe))
            selectedRecipe = filtered.Count > 0 ? filtered[0] : null;

        RebuildRecipeList(filtered);
        RebuildDetailPanel();
    }

    private List<CraftingRecipe> CollectFilteredRecipes()
    {
        var results = new List<CraftingRecipe>();
        List<CraftingRecipe> source = (CurrentBench != null && CurrentBench.recipes != null && CurrentBench.recipes.Count > 0)
            ? CurrentBench.recipes
            : defaultRecipes;

        if (source == null) return results;

        for (int i = 0; i < source.Count; i++)
        {
            CraftingRecipe r = source[i];
            if (r == null || r.resultItem == null) continue;
            if (r.category != currentCategory) continue;
            if (isQuickBasicMode && !r.isBasicRecipe) continue;
            results.Add(r);
        }

        return results;
    }

    private void RebuildRecipeList(List<CraftingRecipe> filtered)
    {
        ClearRecipeRows();
        if (recipeListContainer == null || recipeRowTemplate == null) return;

        if (filtered == null || filtered.Count == 0)
        {
            if (emptyListText != null)
            {
                emptyListText.gameObject.SetActive(true);
                emptyListText.text = isQuickBasicMode
                    ? "Không có công thức cơ bản trong mục này."
                    : "Chưa có công thức nào trong mục này.";
            }
            return;
        }

        if (emptyListText != null)
            emptyListText.gameObject.SetActive(false);

        for (int i = 0; i < filtered.Count; i++)
        {
            CraftingRecipe recipe = filtered[i];
            CraftingRecipeRowUI row = Instantiate(recipeRowTemplate, recipeListContainer);
            row.gameObject.SetActive(true);
            bool isSel = recipe == selectedRecipe;
            bool canCraft = recipe.CanCraft(hotbarManager);
            row.Bind(recipe, isSel, canCraft, normalRowColor, selectedRowColor, HandleRecipeRowClicked);
            spawnedRecipeRows.Add(row);
        }
    }

    private void RebuildDetailPanel()
    {
        ClearIngredientRows();

        bool hasSelection = selectedRecipe != null && selectedRecipe.resultItem != null;
        if (detailContentRoot != null)
            detailContentRoot.SetActive(hasSelection);
        if (noSelectionText != null)
            noSelectionText.gameObject.SetActive(!hasSelection);

        if (!hasSelection)
        {
            if (craftButton != null) craftButton.interactable = false;
            return;
        }

        ItemData outItem = selectedRecipe.resultItem;

        if (detailIcon != null)
        {
            detailIcon.sprite = outItem.icon;
            detailIcon.enabled = outItem.icon != null;
        }

        if (detailNameText != null)
        {
            int amt = Mathf.Max(1, selectedRecipe.resultAmount);
            detailNameText.text = amt > 1 ? $"{selectedRecipe.GetDisplayName()} (x{amt})" : selectedRecipe.GetDisplayName();
        }

        if (detailBadgeText != null)
        {
            string catLabel = GetCategoryDisplayName(selectedRecipe.category);
            if (outItem.IsBuildingPiece)
                detailBadgeText.text = $"{catLabel} · Xây nhà ({(outItem.requiresFoundation ? "Cần nền móng" : "Đặt tự do")}, lưới {outItem.gridSize:0.#}m)";
            else if (outItem.IsPlaceable)
                detailBadgeText.text = $"{catLabel} · Vật phẩm đặt ({(outItem.snapToGrid ? $"lưới {outItem.gridSize:0.#}m" : "tự do")})";
            else
                detailBadgeText.text = catLabel;
        }

        if (detailDescText != null)
            detailDescText.text = selectedRecipe.GetDisplayDescription();

        if (ingredientsContainer != null && ingredientRowTemplate != null && selectedRecipe.ingredients != null)
        {
            for (int i = 0; i < selectedRecipe.ingredients.Count; i++)
            {
                IngredientRequirement req = selectedRecipe.ingredients[i];
                if (req == null || req.item == null) continue;

                GameObject rowGo = Instantiate(ingredientRowTemplate, ingredientsContainer);
                rowGo.SetActive(true);
                BindIngredientRow(rowGo, req.item, Mathf.Max(1, req.amount));
                spawnedIngredientRows.Add(rowGo);
            }
        }

        bool canCraft = selectedRecipe.CanCraft(hotbarManager, out string failReason);
        if (craftButton != null)
            craftButton.interactable = canCraft;

        if (craftButtonText != null)
            craftButtonText.text = canCraft ? "Chế Tạo" : "Thiếu Nguyên Liệu";

        if (feedbackText != null && !string.IsNullOrEmpty(feedbackText.text) && !canCraft && feedbackText.color.r > 0.7f)
        {
            // Giữ nguyên thông báo gần nhất cho đến khi đổi công thức hoặc chế tạo lại
        }
    }

    private void BindIngredientRow(GameObject rowGo, ItemData ingItem, int needed)
    {
        int owned = hotbarManager != null ? hotbarManager.GetItemCount(ingItem) : 0;
        bool enough = owned >= needed;
        Color statusColor = enough ? new Color(0.35f, 0.95f, 0.50f, 1f) : new Color(1f, 0.38f, 0.38f, 1f);

        Image icon = rowGo.transform.Find("Icon")?.GetComponent<Image>();
        if (icon != null)
        {
            icon.sprite = ingItem.icon;
            icon.enabled = ingItem.icon != null;
        }

        TMP_Text nameTxt = rowGo.transform.Find("NameText")?.GetComponent<TMP_Text>();
        if (nameTxt != null)
        {
            nameTxt.text = ingItem.itemName;
            nameTxt.color = enough ? new Color(0.90f, 0.94f, 0.98f, 1f) : new Color(0.95f, 0.72f, 0.72f, 1f);
        }

        TMP_Text countTxt = rowGo.transform.Find("CountText")?.GetComponent<TMP_Text>();
        if (countTxt != null)
        {
            countTxt.text = $"{owned} / {needed}";
            countTxt.color = statusColor;
        }

        Image bg = rowGo.GetComponent<Image>();
        if (bg != null)
        {
            bg.color = enough ? new Color(0.12f, 0.22f, 0.16f, 0.75f) : new Color(0.24f, 0.12f, 0.13f, 0.75f);
        }
    }

    private void TryCraftSelected()
    {
        if (selectedRecipe == null) return;
        ResolveDependencies();

        if (!selectedRecipe.CanCraft(hotbarManager, out string reason))
        {
            SetFeedback(reason, new Color(1f, 0.42f, 0.42f, 1f));
            RefreshAll();
            return;
        }

        if (selectedRecipe.ConsumeAndCraft(hotbarManager))
        {
            int amt = Mathf.Max(1, selectedRecipe.resultAmount);
            SetFeedback($"Đã chế tạo +{amt} {selectedRecipe.resultItem.itemName}!", new Color(0.38f, 0.96f, 0.52f, 1f));
        }

        RefreshAll();
    }

    private void HandleRecipeRowClicked(CraftingRecipe recipe)
    {
        selectedRecipe = recipe;
        if (feedbackText != null)
            feedbackText.text = string.Empty;
        RefreshAll();
    }

    private void SetPanelVisible(bool open, bool updateLocksAndCursor)
    {
        IsOpen = open;
        if (open)
            openedFrame = Time.frameCount;

        if (craftingPanel != null)
        {
            craftingPanel.SetActive(open);
            if (open)
                craftingPanel.transform.SetAsLastSibling();
            else
            {
                ClearRecipeRows();
                ClearIngredientRows();
            }
        }

        if (!updateLocksAndCursor) return;

        ResolveDependencies();
        if (playerMovement != null)
            playerMovement.IsMovementLocked = open;
        if (cameraFollow != null)
            cameraFollow.IsCameraPaused = open;

        Cursor.visible = open;
        Cursor.lockState = open ? CursorLockMode.None : CursorLockMode.Locked;
    }

    private bool CanOpenQuickCraft()
    {
        if (TimeManager.Instance != null && TimeManager.Instance.IsSleeping) return false;
        if (PlayerFishing.IsAnyFishingActive) return false;
        if (ShopUIController.Instance != null && ShopUIController.Instance.IsOpen) return false;
        if (ChestUIController.Instance != null && ChestUIController.Instance.IsOpen) return false;
        if (ForgeUIController.Instance != null && ForgeUIController.Instance.IsOpen) return false;
        if (BlacksmithAnvil.AnyMinigameActive || (BlacksmithUIController.Instance != null && BlacksmithUIController.Instance.IsOpen)) return false;
        if (hotbarManager != null && (hotbarManager.IsInventoryOpen || (hotbarManager.inventoryController != null && hotbarManager.inventoryController.IsOpen))) return false;
        return true;
    }

    private void CloseCompetingUIs()
    {
        ResolveDependencies();
        if (inventoryController != null && inventoryController.IsOpen)
            inventoryController.CloseInventory();
        if (ShopUIController.Instance != null && ShopUIController.Instance.IsOpen)
            ShopUIController.Instance.CloseShop();
        if (ForgeUIController.Instance != null && ForgeUIController.Instance.IsOpen)
            ForgeUIController.Instance.CloseForge();
    }

    private void WireButtonListeners()
    {
        if (closeButton != null)
        {
            closeButton.onClick.RemoveAllListeners();
            closeButton.onClick.AddListener(CloseCrafting);
        }

        if (utilityTabButton != null)
        {
            utilityTabButton.onClick.RemoveAllListeners();
            utilityTabButton.onClick.AddListener(() => SelectCategory(CraftingCategory.Utility));
        }

        if (buildingTabButton != null)
        {
            buildingTabButton.onClick.RemoveAllListeners();
            buildingTabButton.onClick.AddListener(() => SelectCategory(CraftingCategory.Building));
        }

        if (decorationTabButton != null)
        {
            decorationTabButton.onClick.RemoveAllListeners();
            decorationTabButton.onClick.AddListener(() => SelectCategory(CraftingCategory.Decoration));
        }

        if (craftButton != null)
        {
            craftButton.onClick.RemoveAllListeners();
            craftButton.onClick.AddListener(TryCraftSelected);
        }
    }

    private void UpdateTabButtonVisuals()
    {
        SetTabVisual(utilityTabButton, currentCategory == CraftingCategory.Utility);
        SetTabVisual(buildingTabButton, currentCategory == CraftingCategory.Building);
        SetTabVisual(decorationTabButton, currentCategory == CraftingCategory.Decoration);
    }

    private void SetTabVisual(Button btn, bool active)
    {
        if (btn == null) return;
        Image img = btn.GetComponent<Image>();
        if (img != null)
            img.color = active ? activeTabColor : inactiveTabColor;
    }

    private void SetFeedback(string msg, Color color)
    {
        if (feedbackText == null) return;
        feedbackText.text = msg;
        feedbackText.color = color;
    }

    private void ClearRecipeRows()
    {
        for (int i = 0; i < spawnedRecipeRows.Count; i++)
        {
            if (spawnedRecipeRows[i] != null)
                Destroy(spawnedRecipeRows[i].gameObject);
        }
        spawnedRecipeRows.Clear();
    }

    private void ClearIngredientRows()
    {
        for (int i = 0; i < spawnedIngredientRows.Count; i++)
        {
            if (spawnedIngredientRows[i] != null)
                Destroy(spawnedIngredientRows[i]);
        }
        spawnedIngredientRows.Clear();
    }

    private void HandleBenchOpenRequested(CraftingBench bench)
    {
        OpenAtBench(bench);
    }

    private void HandleBenchClosedExternally(CraftingBench bench)
    {
        if (bench != null && bench == CurrentBench && IsOpen)
        {
            CurrentBench = null;
            isQuickBasicMode = false;
            SetPanelVisible(false, true);
        }
    }

    private void HandleInventoryChanged()
    {
        if (IsOpen)
            RefreshAll();
    }

    private void ResolveDependencies()
    {
        if (hotbarManager == null)
            hotbarManager = FindAnyObjectByType<HotbarManager>();
        if (playerMovement == null)
            playerMovement = FindAnyObjectByType<ThirdPersonMovement>();
        if (cameraFollow == null)
            cameraFollow = FindAnyObjectByType<CameraFollow>();
        if (inventoryController == null)
            inventoryController = FindAnyObjectByType<InventoryUIController>(FindObjectsInactive.Include);
    }

    public static string GetCategoryDisplayName(CraftingCategory category)
    {
        switch (category)
        {
            case CraftingCategory.Building: return "Xây nhà";
            case CraftingCategory.Decoration: return "Trang trí";
            default: return "Tiện ích";
        }
    }
}
