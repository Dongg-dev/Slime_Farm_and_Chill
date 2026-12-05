using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ChestUIController : MonoBehaviour
{
    public static ChestUIController Instance { get; private set; }

    [Header("Panel & Điều khiển Chính")]
    public GameObject chestPanel;
    public TMP_Text titleText;
    public TMP_Text feedbackText;
    public Button closeButton;

    [Header("2 Bảng Song Song: Túi Đồ (Trái) & Rương (Phải)")]
    public Transform inventoryGridContainer;
    public Transform chestGridContainer;
    public ChestSlotUI slotTemplate;

    [Header("Màu sắc Ô")]
    public Color emptySlotColor = new Color(0.12f, 0.14f, 0.18f, 0.88f);
    public Color occupiedSlotColor = new Color(0.18f, 0.22f, 0.28f, 0.96f);

    [Header("Tham chiếu Hệ thống")]
    public HotbarManager hotbarManager;
    public ThirdPersonMovement playerMovement;
    public CameraFollow cameraFollow;
    public InventoryUIController inventoryController;

    public bool IsOpen { get; private set; }
    public StorageChest CurrentChest { get; private set; }

    private int openedFrame = -1;
    private readonly List<ChestSlotUI> spawnedInventorySlots = new List<ChestSlotUI>();
    private readonly List<ChestSlotUI> spawnedChestSlots = new List<ChestSlotUI>();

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
        StorageChest.OnAnyChestOpenRequested += HandleChestOpenRequested;
        StorageChest.OnAnyChestClosed += HandleChestClosedExternally;

        ResolveDependencies();
        if (hotbarManager != null)
            hotbarManager.OnInventoryChanged += HandleDataChanged;
    }

    void OnDisable()
    {
        StorageChest.OnAnyChestOpenRequested -= HandleChestOpenRequested;
        StorageChest.OnAnyChestClosed -= HandleChestClosedExternally;

        if (hotbarManager != null)
            hotbarManager.OnInventoryChanged -= HandleDataChanged;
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
            closeButton.onClick.RemoveAllListeners();
            closeButton.onClick.AddListener(CloseChest);
        }

        if (slotTemplate != null)
            slotTemplate.gameObject.SetActive(false);

        SetPanelVisible(false, false);
    }

    void Update()
    {
        if (!IsOpen) return;
        if (Time.frameCount == openedFrame) return;

        if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.F))
        {
            CloseChest();
        }
    }

    public void OpenChest(StorageChest chest)
    {
        if (chest == null) return;
        ResolveDependencies();

        if (inventoryController != null && inventoryController.IsOpen)
            inventoryController.CloseInventory();
        if (ShopUIController.Instance != null && ShopUIController.Instance.IsOpen)
            ShopUIController.Instance.CloseShop();
        if (ForgeUIController.Instance != null && ForgeUIController.Instance.IsOpen)
            ForgeUIController.Instance.CloseForge();
        if (CraftingUIController.Instance != null && CraftingUIController.Instance.IsOpen)
            CraftingUIController.Instance.CloseCrafting();

        if (CurrentChest != null)
            CurrentChest.OnChestContentsChanged -= HandleDataChanged;

        CurrentChest = chest;
        CurrentChest.EnsureSlotCount();
        CurrentChest.OnChestContentsChanged += HandleDataChanged;

        if (feedbackText != null)
            feedbackText.text = "Bấm vào ô để chuyển nhanh đồ giữa Túi và Rương.";

        SetPanelVisible(true, true);
        RefreshAll();
    }

    public void CloseChest()
    {
        if (!IsOpen && (chestPanel == null || !chestPanel.activeSelf))
            return;

        StorageChest closing = CurrentChest;
        if (closing != null)
            closing.OnChestContentsChanged -= HandleDataChanged;

        CurrentChest = null;
        SetPanelVisible(false, true);

        if (closing != null && closing.IsChestOpen)
            closing.CloseChest();
    }

    public void RefreshAll()
    {
        ResolveDependencies();

        if (titleText != null)
        {
            titleText.text = CurrentChest != null && !string.IsNullOrWhiteSpace(CurrentChest.chestTitle)
                ? CurrentChest.chestTitle.ToUpperInvariant()
                : "RƯƠNG CHỨA ĐỒ";
        }

        RebuildInventoryGrid();
        RebuildChestGrid();
    }

    private void RebuildInventoryGrid()
    {
        if (inventoryGridContainer == null || slotTemplate == null || hotbarManager == null) return;

        int needed = hotbarManager.slots != null ? hotbarManager.slots.Count : 0;
        EnsurePoolSize(spawnedInventorySlots, inventoryGridContainer, needed);

        for (int i = 0; i < spawnedInventorySlots.Count; i++)
        {
            bool active = i < needed;
            spawnedInventorySlots[i].gameObject.SetActive(active);
            if (active)
                spawnedInventorySlots[i].Bind(i, hotbarManager.slots[i], emptySlotColor, occupiedSlotColor, HandleInventorySlotClicked);
        }
    }

    private void RebuildChestGrid()
    {
        if (chestGridContainer == null || slotTemplate == null || CurrentChest == null) return;

        int needed = CurrentChest.storedSlots != null ? CurrentChest.storedSlots.Count : 0;
        EnsurePoolSize(spawnedChestSlots, chestGridContainer, needed);

        for (int i = 0; i < spawnedChestSlots.Count; i++)
        {
            bool active = i < needed;
            spawnedChestSlots[i].gameObject.SetActive(active);
            if (active)
                spawnedChestSlots[i].Bind(i, CurrentChest.storedSlots[i], emptySlotColor, occupiedSlotColor, HandleChestSlotClicked);
        }
    }

    private void EnsurePoolSize(List<ChestSlotUI> pool, Transform parent, int needed)
    {
        while (pool.Count < needed)
        {
            ChestSlotUI inst = Instantiate(slotTemplate, parent);
            pool.Add(inst);
        }
    }

    private void HandleInventorySlotClicked(int invIndex)
    {
        if (CurrentChest == null || hotbarManager == null) return;
        if (invIndex < 0 || invIndex >= hotbarManager.slots.Count) return;

        InventorySlot src = hotbarManager.slots[invIndex];
        if (src == null || src.IsEmpty) return;

        string itemLabel = src.GetDisplayName();
        if (CurrentChest.DepositFromInventorySlot(hotbarManager, invIndex))
            SetFeedback($"Đã cất {itemLabel} vào Rương.", new Color(0.45f, 0.96f, 0.56f, 1f));
        else
            SetFeedback("Rương đã đầy, không thể cất thêm!", new Color(1f, 0.42f, 0.42f, 1f));

        RefreshAll();
    }

    private void HandleChestSlotClicked(int chestIndex)
    {
        if (CurrentChest == null || hotbarManager == null) return;
        if (chestIndex < 0 || chestIndex >= CurrentChest.storedSlots.Count) return;

        InventorySlot src = CurrentChest.storedSlots[chestIndex];
        if (src == null || src.IsEmpty) return;

        string itemLabel = src.GetDisplayName();
        if (CurrentChest.WithdrawToInventory(hotbarManager, chestIndex))
            SetFeedback($"Đã lấy {itemLabel} vào Túi đồ.", new Color(0.45f, 0.96f, 0.56f, 1f));
        else
            SetFeedback("Túi đồ đã đầy, không thể lấy thêm!", new Color(1f, 0.42f, 0.42f, 1f));

        RefreshAll();
    }

    private void SetPanelVisible(bool open, bool updateLocksAndCursor)
    {
        IsOpen = open;
        if (open)
            openedFrame = Time.frameCount;

        if (chestPanel != null)
        {
            chestPanel.SetActive(open);
            if (open)
                chestPanel.transform.SetAsLastSibling();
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

    private void SetFeedback(string msg, Color color)
    {
        if (feedbackText == null) return;
        feedbackText.text = msg;
        feedbackText.color = color;
    }

    private void HandleChestOpenRequested(StorageChest chest)
    {
        OpenChest(chest);
    }

    private void HandleChestClosedExternally(StorageChest chest)
    {
        if (chest != null && chest == CurrentChest && IsOpen)
        {
            chest.OnChestContentsChanged -= HandleDataChanged;
            CurrentChest = null;
            SetPanelVisible(false, true);
        }
    }

    private void HandleDataChanged()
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
}
