using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ForgeUIController : MonoBehaviour
{
    public static ForgeUIController Instance { get; private set; }

    [Header("Panel & Điều khiển")]
    public GameObject forgePanel;
    public TMP_Text titleText;
    public TMP_Text goldText;
    public TMP_Text feedbackText;
    public Button closeButton;

    [Header("Danh sách Công thức (ScrollView)")]
    public Transform listContainer;
    public ForgeRecipeRowUI rowTemplate;
    public TMP_Text emptyStateText;

    [Header("Tham chiếu hệ thống")]
    public HotbarManager hotbarManager;
    public EconomyManager economyManager;
    public CameraFollow cameraFollow;
    public InventoryUIController inventoryController;

    public bool IsOpen { get; private set; }
    public ForgeStation CurrentStation { get; private set; }

    private readonly List<ForgeRecipeRowUI> spawnedRows = new List<ForgeRecipeRowUI>();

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
        ForgeStation.OnAnyForgeOpenRequested += HandleForgeOpenRequested;
        ForgeStation.OnAnyForgeClosed += HandleForgeClosedExternally;

        ResolveDependencies();
        if (hotbarManager != null)
            hotbarManager.OnInventoryChanged += HandleDataChanged;
        if (economyManager != null)
            economyManager.OnGoldChanged += HandleGoldChanged;
    }

    void OnDisable()
    {
        ForgeStation.OnAnyForgeOpenRequested -= HandleForgeOpenRequested;
        ForgeStation.OnAnyForgeClosed -= HandleForgeClosedExternally;

        if (hotbarManager != null)
            hotbarManager.OnInventoryChanged -= HandleDataChanged;
        if (economyManager != null)
            economyManager.OnGoldChanged -= HandleGoldChanged;
    }

    void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    void Start()
    {
        if (closeButton != null)
        {
            closeButton.onClick.RemoveListener(CloseForge);
            closeButton.onClick.AddListener(CloseForge);
        }

        if (rowTemplate != null)
            rowTemplate.gameObject.SetActive(false);

        SetPanelVisible(false, false);
    }

    void Update()
    {
        if (!IsOpen) return;
        if (Input.GetKeyDown(KeyCode.Escape))
            CloseForge();
    }

    public void OpenForge(ForgeStation station)
    {
        if (station == null) return;
        ResolveDependencies();

        if (inventoryController != null && inventoryController.IsOpen)
            inventoryController.CloseInventory();
        if (ShopUIController.Instance != null && ShopUIController.Instance.IsOpen)
            ShopUIController.Instance.CloseShop();

        CurrentStation = station;
        if (feedbackText != null)
            feedbackText.text = string.Empty;

        SetPanelVisible(true, true);
        RefreshUI();
    }

    public void CloseForge()
    {
        if (!IsOpen && (forgePanel == null || !forgePanel.activeSelf)) return;

        ForgeStation closingStation = CurrentStation;
        CurrentStation = null;
        SetPanelVisible(false, true);

        if (closingStation != null && closingStation.IsForgeOpen)
            closingStation.CloseForge();
    }

    public void RefreshUI()
    {
        if (titleText != null)
            titleText.text = CurrentStation != null && !string.IsNullOrWhiteSpace(CurrentStation.stationTitle)
                ? CurrentStation.stationTitle.ToUpperInvariant()
                : "LÒ RÈN TRANG BỊ";

        RefreshGoldText();
        RebuildRows();
    }

    private void RebuildRows()
    {
        ClearRows();
        if (listContainer == null || rowTemplate == null) return;

        List<ForgingRecipe> recipes = CurrentStation != null ? CurrentStation.recipes : null;
        if (recipes == null || recipes.Count == 0)
        {
            if (emptyStateText != null)
            {
                emptyStateText.gameObject.SetActive(true);
                emptyStateText.text = "Chưa có công thức rèn nào.";
            }
            return;
        }

        if (emptyStateText != null)
            emptyStateText.gameObject.SetActive(false);

        for (int i = 0; i < recipes.Count; i++)
        {
            ForgingRecipe recipe = recipes[i];
            if (recipe == null || recipe.resultItem == null) continue;

            ForgeRecipeRowUI row = Instantiate(rowTemplate, listContainer);
            row.gameObject.SetActive(true);
            row.Bind(recipe, hotbarManager, economyManager, TryForgeRecipe);
            spawnedRows.Add(row);
        }
    }

    private void TryForgeRecipe(ForgingRecipe recipe)
    {
        if (recipe == null) return;
        ResolveDependencies();

        if (!recipe.CanCraft(hotbarManager, economyManager, out string reason))
        {
            SetFeedback(reason, new Color(1f, 0.42f, 0.42f, 1f));
            return;
        }

        if (recipe.goldCost > 0 && !economyManager.SpendGold(recipe.goldCost))
        {
            SetFeedback($"Không đủ {recipe.goldCost:N0} G!", new Color(1f, 0.42f, 0.42f, 1f));
            return;
        }

        if (recipe.ingredients != null)
        {
            for (int i = 0; i < recipe.ingredients.Count; i++)
            {
                ForgingIngredient ing = recipe.ingredients[i];
                if (ing == null || ing.item == null) continue;
                hotbarManager.ConsumeItemByData(ing.item, Mathf.Max(1, ing.amount));
            }
        }

        int outAmount = Mathf.Max(1, recipe.resultAmount);
        if (hotbarManager.AddItem(recipe.resultItem, outAmount))
        {
            string msg = $"Đã rèn thành công +{outAmount} {recipe.resultItem.itemName}!";
            SetFeedback(msg, new Color(0.42f, 0.96f, 0.52f, 1f));
            Debug.Log(msg);
        }

        RefreshUI();
    }

    private void SetFeedback(string message, Color color)
    {
        if (feedbackText == null) return;
        feedbackText.text = message;
        feedbackText.color = color;
    }

    private void ClearRows()
    {
        for (int i = 0; i < spawnedRows.Count; i++)
        {
            if (spawnedRows[i] != null)
                Destroy(spawnedRows[i].gameObject);
        }
        spawnedRows.Clear();
    }

    private void RefreshGoldText()
    {
        if (goldText == null) return;
        if (economyManager == null)
            economyManager = EconomyManager.Instance != null ? EconomyManager.Instance : FindAnyObjectByType<EconomyManager>();

        int currentGold = economyManager != null ? economyManager.currentGold : 0;
        goldText.text = $"Vàng: {currentGold:N0} G";
    }

    private void SetPanelVisible(bool open, bool updateCursorAndCamera)
    {
        IsOpen = open;
        if (forgePanel != null)
        {
            forgePanel.SetActive(open);
            if (open)
                forgePanel.transform.SetAsLastSibling();
            else
                ClearRows();
        }

        if (!updateCursorAndCamera) return;

        if (cameraFollow != null)
            cameraFollow.IsCameraPaused = open;
        if (hotbarManager != null)
            hotbarManager.SetInventoryOpenState(open);

        Cursor.visible = open;
        Cursor.lockState = open ? CursorLockMode.None : CursorLockMode.Locked;
    }

    private void HandleForgeOpenRequested(ForgeStation station)
    {
        OpenForge(station);
    }

    private void HandleForgeClosedExternally(ForgeStation station)
    {
        if (station != null && station == CurrentStation && IsOpen)
        {
            CurrentStation = null;
            SetPanelVisible(false, true);
        }
    }

    private void HandleGoldChanged(int _)
    {
        if (IsOpen)
            RefreshUI();
        else
            RefreshGoldText();
    }

    private void HandleDataChanged()
    {
        if (IsOpen)
            RefreshUI();
    }

    private void ResolveDependencies()
    {
        if (hotbarManager == null)
            hotbarManager = FindAnyObjectByType<HotbarManager>();
        if (economyManager == null)
            economyManager = EconomyManager.Instance != null ? EconomyManager.Instance : FindAnyObjectByType<EconomyManager>();
        if (cameraFollow == null)
            cameraFollow = FindAnyObjectByType<CameraFollow>();
        if (inventoryController == null)
            inventoryController = FindAnyObjectByType<InventoryUIController>(FindObjectsInactive.Include);
    }
}
