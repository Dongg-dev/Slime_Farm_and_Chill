using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ShopUIController : MonoBehaviour
{
    public static ShopUIController Instance { get; private set; }

    public enum ShopTab
    {
        Buy,
        Sell
    }

    [Header("Panel & Điều khiển")]
    public GameObject shopPanel;
    public TMP_Text shopTitleText;
    public TMP_Text goldText;
    public Button closeButton;

    [Header("Tab Mua / Bán (dùng khi ShopMode.Both)")]
    public GameObject tabBar;
    public Button buyTabButton;
    public Button sellTabButton;

    [Header("Danh sách cuộn (ScrollView)")]
    public Transform listContainer;
    public ShopItemRowUI rowTemplate;
    public TMP_Text emptyStateText;

    [Header("Tham chiếu hệ thống")]
    public EconomyManager economyManager;
    public HotbarManager hotbarManager;
    public CameraFollow cameraFollow;
    public InventoryUIController inventoryController;

    public bool IsOpen { get; private set; }
    public ShopNPC CurrentShop { get; private set; }
    public ShopTab CurrentTab { get; private set; } = ShopTab.Buy;

    private readonly List<ShopItemRowUI> spawnedRows = new List<ShopItemRowUI>();

    private static readonly Color ActiveTabColor = new Color(0.22f, 0.52f, 0.78f, 1f);
    private static readonly Color InactiveTabColor = new Color(0.22f, 0.25f, 0.30f, 1f);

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
        ShopNPC.OnAnyShopOpenRequested += HandleShopOpenRequested;
        ShopNPC.OnAnyShopClosed += HandleShopClosedExternally;

        if (hotbarManager == null)
            hotbarManager = FindAnyObjectByType<HotbarManager>();
        if (hotbarManager != null)
            hotbarManager.OnInventoryChanged += HandleDataChanged;

        if (economyManager == null)
            economyManager = EconomyManager.Instance != null ? EconomyManager.Instance : FindAnyObjectByType<EconomyManager>();
        if (economyManager != null)
            economyManager.OnGoldChanged += HandleGoldChanged;
    }

    void OnDisable()
    {
        ShopNPC.OnAnyShopOpenRequested -= HandleShopOpenRequested;
        ShopNPC.OnAnyShopClosed -= HandleShopClosedExternally;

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
            closeButton.onClick.RemoveListener(CloseShop);
            closeButton.onClick.AddListener(CloseShop);
        }

        if (buyTabButton != null)
        {
            buyTabButton.onClick.RemoveListener(SelectBuyTab);
            buyTabButton.onClick.AddListener(SelectBuyTab);
        }

        if (sellTabButton != null)
        {
            sellTabButton.onClick.RemoveListener(SelectSellTab);
            sellTabButton.onClick.AddListener(SelectSellTab);
        }

        if (rowTemplate != null)
            rowTemplate.gameObject.SetActive(false);

        SetPanelVisible(false, false);
    }

    void Update()
    {
        if (!IsOpen) return;

        if (Input.GetKeyDown(KeyCode.Escape))
            CloseShop();
    }

    public void OpenShop(ShopNPC npc)
    {
        if (npc == null) return;

        ResolveDependencies();
        CurrentShop = npc;

        if (inventoryController != null && inventoryController.IsOpen)
            inventoryController.CloseInventory();

        CurrentTab = npc.shopMode switch
        {
            ShopMode.BuyOnly => ShopTab.Buy,
            ShopMode.SellOnly => ShopTab.Sell,
            _ => (npc.itemsForSale != null && npc.itemsForSale.Count > 0) ? ShopTab.Buy : ShopTab.Sell
        };

        SetPanelVisible(true, true);
        RefreshUI();
    }

    public void CloseShop()
    {
        if (!IsOpen && (shopPanel == null || !shopPanel.activeSelf)) return;

        ShopNPC closingShop = CurrentShop;
        CurrentShop = null;
        SetPanelVisible(false, true);

        if (closingShop != null && closingShop.IsShopOpen)
            closingShop.CloseShop();
    }

    public void SelectBuyTab()
    {
        if (CurrentShop == null || !CurrentShop.CanBuy) return;
        CurrentTab = ShopTab.Buy;
        RefreshUI();
    }

    public void SelectSellTab()
    {
        if (CurrentShop == null || !CurrentShop.CanSell) return;
        CurrentTab = ShopTab.Sell;
        RefreshUI();
    }

    public void RefreshUI()
    {
        RefreshGoldText();
        RefreshHeaderAndTabs();
        RebuildRows();
    }

    private void ResolveDependencies()
    {
        if (economyManager == null)
            economyManager = EconomyManager.Instance != null ? EconomyManager.Instance : FindAnyObjectByType<EconomyManager>();
        if (hotbarManager == null)
            hotbarManager = FindAnyObjectByType<HotbarManager>();
        if (cameraFollow == null)
            cameraFollow = FindAnyObjectByType<CameraFollow>();
        if (inventoryController == null)
            inventoryController = FindAnyObjectByType<InventoryUIController>(FindObjectsInactive.Include);
    }

    private void HandleShopOpenRequested(ShopNPC npc)
    {
        OpenShop(npc);
    }

    private void HandleShopClosedExternally(ShopNPC npc)
    {
        if (npc != null && npc == CurrentShop && IsOpen)
        {
            CurrentShop = null;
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

    private void SetPanelVisible(bool open, bool updateCursorAndCamera)
    {
        IsOpen = open;

        if (shopPanel != null)
        {
            shopPanel.SetActive(open);
            if (open)
                shopPanel.transform.SetAsLastSibling();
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

    private void RefreshGoldText()
    {
        if (goldText == null) return;
        if (economyManager == null)
            economyManager = EconomyManager.Instance != null ? EconomyManager.Instance : FindAnyObjectByType<EconomyManager>();

        int currentGold = economyManager != null ? economyManager.currentGold : 0;
        goldText.text = $"Vàng: {currentGold:N0} G";
    }

    private void RefreshHeaderAndTabs()
    {
        if (shopTitleText != null)
        {
            if (CurrentShop == null)
                shopTitleText.text = "CỬA HÀNG";
            else
            {
                string modeSuffix = CurrentTab == ShopTab.Buy ? "Mua" : "Bán";
                shopTitleText.text = $"{CurrentShop.shopTitle} ({modeSuffix})";
            }
        }

        bool showBothTabs = CurrentShop != null && CurrentShop.shopMode == ShopMode.Both;
        if (tabBar != null)
            tabBar.SetActive(showBothTabs);

        UpdateTabButtonVisual(buyTabButton, CurrentTab == ShopTab.Buy);
        UpdateTabButtonVisual(sellTabButton, CurrentTab == ShopTab.Sell);
    }

    private static void UpdateTabButtonVisual(Button btn, bool active)
    {
        if (btn == null) return;
        Image img = btn.GetComponent<Image>();
        if (img != null)
            img.color = active ? ActiveTabColor : InactiveTabColor;
    }

    private void ClearRows()
    {
        for (int i = 0; i < spawnedRows.Count; i++)
        {
            if (spawnedRows[i] != null)
            {
                GameObject rowObj = spawnedRows[i].gameObject;
                rowObj.SetActive(false);
                rowObj.transform.SetParent(null, false);
                CropMutationVisualUtility.SafeDestroy(rowObj);
            }
        }
        spawnedRows.Clear();
    }

    private void RebuildRows()
    {
        ClearRows();

        if (CurrentShop == null || listContainer == null || rowTemplate == null)
        {
            SetEmptyState(true, "Chưa có dữ liệu cửa hàng.");
            return;
        }

        if (CurrentTab == ShopTab.Buy)
            BuildBuyRows();
        else
            BuildSellRows();
    }

    private void BuildBuyRows()
    {
        List<ItemData> items = CurrentShop.itemsForSale;
        if (items == null || items.Count == 0)
        {
            SetEmptyState(true, "Cửa hàng hiện chưa có mặt hàng nào để bán.");
            return;
        }

        int shown = 0;
        for (int i = 0; i < items.Count; i++)
        {
            ItemData item = items[i];
            if (item == null) continue;

            ShopItemRowUI row = Instantiate(rowTemplate, listContainer);
            row.gameObject.SetActive(true);

            bool canAfford = item.buyPrice > 0 && economyManager != null && economyManager.HasEnoughGold(item.buyPrice);
            bool hasSpace = hotbarManager != null && hotbarManager.CanAddItem(item, 1);

            ItemData capturedItem = item;
            row.SetupForBuy(capturedItem, canAfford, hasSpace, () =>
            {
                if (CurrentShop != null && CurrentShop.TryBuyItem(capturedItem, 1))
                    RefreshUI();
            });

            spawnedRows.Add(row);
            shown++;
        }

        SetEmptyState(shown == 0, "Cửa hàng hiện chưa có mặt hàng nào để bán.");
    }

    private void BuildSellRows()
    {
        if (hotbarManager == null || hotbarManager.slots == null)
        {
            SetEmptyState(true, "Không tìm thấy túi đồ.");
            return;
        }

        int shown = 0;
        for (int i = 0; i < hotbarManager.slots.Count; i++)
        {
            InventorySlot slot = hotbarManager.slots[i];
            if (slot == null || slot.IsEmpty || slot.item == null) continue;

            int unitSell = slot.GetUnitSellPrice();
            if (unitSell <= 0) continue;

            ShopItemRowUI row = Instantiate(rowTemplate, listContainer);
            row.gameObject.SetActive(true);

            int capturedSlotIndex = i;
            int capturedStackCount = slot.amount;
            row.SetupForSell(
                slot,
                () =>
                {
                    if (CurrentShop != null && CurrentShop.TrySellSlot(capturedSlotIndex, 1))
                        RefreshUI();
                },
                () =>
                {
                    if (CurrentShop != null && CurrentShop.TrySellSlot(capturedSlotIndex, capturedStackCount))
                        RefreshUI();
                });

            spawnedRows.Add(row);
            shown++;
        }

        SetEmptyState(shown == 0, "Bạn không có nông sản hay vật phẩm nào có thể bán trong túi.");
    }

    private void SetEmptyState(bool show, string message)
    {
        if (emptyStateText == null) return;
        emptyStateText.gameObject.SetActive(show);
        if (show)
            emptyStateText.text = message;
    }
}
