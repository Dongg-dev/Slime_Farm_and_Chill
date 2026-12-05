using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class InventoryUIController : MonoBehaviour
{
    [Header("Panel & Điều khiển")]
    public GameObject inventoryPanel;
    public KeyCode primaryToggleKey = KeyCode.B;
    public KeyCode secondaryToggleKey = KeyCode.Tab;
    public Button closeButton;

    [Header("Tham chiếu hệ thống")]
    public HotbarManager hotbarManager;
    public CameraFollow cameraFollow;

    [Header("Hiển thị nhân vật 3D (LeftPanel)")]
    public RawImage characterPreviewImage;
    public Camera characterPreviewCamera;
    public RenderTexture characterPreviewRT;

    [Header("4 Ô Trang Bị (LeftPanel)")]
    public EquipmentSlotUI slotHat;
    public EquipmentSlotUI slotShirt;
    public EquipmentSlotUI slotPants;
    public EquipmentSlotUI slotAccessory;

    [Header("Thanh chỉ số nhân vật (LeftPanel)")]
    public TMP_Text hpText;
    public TMP_Text staminaText;
    public TMP_Text goldText;
    public float maxHP = 100f;
    public float currentHP = 100f;
    public float maxStamina = 100f;
    public float currentStamina = 100f;
    public int gold = 500;

    [Header("Khung Chi Tiết Vật Phẩm (RightPanel)")]
    public GameObject itemDetailPanel;
    public Image detailIcon;
    public TMP_Text detailNameText;
    public TMP_Text detailDescriptionText;
    public Button useEquipButton;
    public TMP_Text useEquipButtonText;
    public Button dropButton;
    public TMP_Text dropButtonText;

    [Header("Màu sắc ô chọn")]
    public Color slotNormalColor = new Color(1f, 1f, 1f, 0.35f);
    public Color slotSelectedColor = new Color(1f, 0.85f, 0.2f, 0.95f);

    public bool IsOpen { get; private set; } = false;

    private int selectedSlotIndex = -1;
    private EquipmentSlotUI selectedEquipmentSlot;

    void Awake()
    {
        if (hotbarManager == null)
            hotbarManager = FindAnyObjectByType<HotbarManager>();
        if (cameraFollow == null)
            cameraFollow = FindAnyObjectByType<CameraFollow>();

        RegisterEquipmentSlot(slotHat);
        RegisterEquipmentSlot(slotShirt);
        RegisterEquipmentSlot(slotPants);
        RegisterEquipmentSlot(slotAccessory);
    }

    private EconomyManager economyManager;
    private PlayerStats playerStats;

    void OnEnable()
    {
        if (hotbarManager != null)
        {
            hotbarManager.OnInventoryChanged += HandleInventoryChanged;
            hotbarManager.OnSlotClicked += SelectInventorySlot;
        }

        economyManager = EconomyManager.Instance != null ? EconomyManager.Instance : FindAnyObjectByType<EconomyManager>();
        if (economyManager != null)
            economyManager.OnGoldChanged += HandleGoldChanged;

        playerStats = PlayerStats.Instance != null ? PlayerStats.Instance : FindAnyObjectByType<PlayerStats>();
        if (playerStats != null)
        {
            playerStats.OnHPChanged += HandlePlayerHPChanged;
            playerStats.OnStaminaChanged += HandlePlayerStaminaChanged;
        }
    }

    void OnDisable()
    {
        if (hotbarManager != null)
        {
            hotbarManager.OnInventoryChanged -= HandleInventoryChanged;
            hotbarManager.OnSlotClicked -= SelectInventorySlot;
        }

        if (economyManager != null)
            economyManager.OnGoldChanged -= HandleGoldChanged;

        if (playerStats != null)
        {
            playerStats.OnHPChanged -= HandlePlayerHPChanged;
            playerStats.OnStaminaChanged -= HandlePlayerStaminaChanged;
        }
    }

    void Start()
    {
        if (closeButton != null)
        {
            closeButton.onClick.RemoveListener(CloseInventory);
            closeButton.onClick.AddListener(CloseInventory);
        }

        if (useEquipButton != null)
        {
            useEquipButton.onClick.RemoveListener(OnUseOrEquipClicked);
            useEquipButton.onClick.AddListener(OnUseOrEquipClicked);
        }

        if (dropButton != null)
        {
            dropButton.onClick.RemoveListener(OnDropClicked);
            dropButton.onClick.AddListener(OnDropClicked);
        }

        if (characterPreviewImage != null && characterPreviewRT != null)
        {
            if (!characterPreviewRT.IsCreated())
                characterPreviewRT.Create();
            characterPreviewImage.texture = characterPreviewRT;
        }

        SetInventoryOpen(false, false);
        RefreshAll();
    }

    void Update()
    {
        if (ShopUIController.Instance != null && ShopUIController.Instance.IsOpen)
            return;
        if (CraftingUIController.Instance != null && CraftingUIController.Instance.IsOpen)
            return;
        if (ChestUIController.Instance != null && ChestUIController.Instance.IsOpen)
            return;

        if (Input.GetKeyDown(primaryToggleKey) || Input.GetKeyDown(secondaryToggleKey))
        {
            ToggleInventory();
        }
        else if (IsOpen)
        {
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                CloseInventory();
            }
            else if (Input.GetKeyDown(KeyCode.Q))
            {
                TriggerQuickDrop();
            }
            else if (Input.GetKeyDown(KeyCode.E))
            {
                TriggerQuickUse();
            }
        }
    }

    public void TriggerQuickDrop()
    {
        if (hotbarManager == null) return;
        int targetIndex = selectedSlotIndex >= 0 ? selectedSlotIndex : HotbarSlotUI.HoveredSlotIndex;
        if (targetIndex < 0) return;

        bool dropAll = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
        if (hotbarManager.DropSlotItem(targetIndex, dropAll))
            RefreshAll();
    }

    public void TriggerQuickUse()
    {
        if (selectedSlotIndex < 0 && selectedEquipmentSlot == null && HotbarSlotUI.HoveredSlotIndex >= 0)
            SelectInventorySlot(HotbarSlotUI.HoveredSlotIndex);

        OnUseOrEquipClicked();
    }

    public void ToggleInventory()
    {
        SetInventoryOpen(!IsOpen, true);
    }

    public void OpenInventory()
    {
        SetInventoryOpen(true, true);
    }

    public void CloseInventory()
    {
        SetInventoryOpen(false, true);
    }

    private void SetInventoryOpen(bool open, bool updateCursor)
    {
        IsOpen = open;

        if (inventoryPanel != null)
            inventoryPanel.SetActive(open);

        if (characterPreviewCamera != null)
        {
            if (characterPreviewRT != null)
            {
                if (!characterPreviewRT.IsCreated())
                    characterPreviewRT.Create();
                characterPreviewCamera.targetTexture = characterPreviewRT;
            }
            characterPreviewCamera.enabled = open;
            if (open)
                characterPreviewCamera.Render();
        }

        if (characterPreviewImage != null && characterPreviewRT != null)
            characterPreviewImage.texture = characterPreviewRT;

        if (cameraFollow != null)
            cameraFollow.IsCameraPaused = open;

        if (hotbarManager != null)
        {
            hotbarManager.SetInventoryOpenState(open);
            if (open && inventoryPanel != null && hotbarManager.transform.parent == inventoryPanel.transform.parent)
                hotbarManager.transform.SetAsLastSibling();
        }

        if (updateCursor)
        {
            Cursor.visible = open;
            Cursor.lockState = open ? CursorLockMode.None : CursorLockMode.Locked;
        }

        if (!open)
        {
            selectedSlotIndex = -1;
            selectedEquipmentSlot = null;
        }

        RefreshAll();
    }

    public void SelectInventorySlot(int slotIndex)
    {
        selectedSlotIndex = slotIndex;
        selectedEquipmentSlot = null;

        if (hotbarManager != null)
        {
            hotbarManager.SelectedInventorySlotIndex = slotIndex;
            hotbarManager.RefreshAllUI();
        }

        RefreshEquipmentUI();
        RefreshDetailPanel();
    }

    public void SelectEquipmentSlot(EquipmentSlotUI equipSlot)
    {
        selectedEquipmentSlot = equipSlot;
        selectedSlotIndex = -1;

        if (hotbarManager != null)
        {
            hotbarManager.SelectedInventorySlotIndex = -1;
            hotbarManager.RefreshAllUI();
        }

        RefreshEquipmentUI();
        RefreshDetailPanel();
    }

    private void HandleInventoryChanged()
    {
        RefreshStatsUI();
        RefreshEquipmentUI();
        RefreshDetailPanel();
    }

    private void RefreshAll()
    {
        RefreshStatsUI();
        RefreshEquipmentUI();
        RefreshDetailPanel();
    }

    private void HandleGoldChanged(int newGold)
    {
        gold = newGold;
        RefreshStatsUI();
    }

    private void HandlePlayerHPChanged(float hp, float max)
    {
        currentHP = hp;
        maxHP = max;
        RefreshStatsUI();
    }

    private void HandlePlayerStaminaChanged(float stam, float max)
    {
        currentStamina = stam;
        maxStamina = max;
        RefreshStatsUI();
    }

    private void RefreshStatsUI()
    {
        if (economyManager == null)
        {
            economyManager = EconomyManager.Instance != null ? EconomyManager.Instance : FindAnyObjectByType<EconomyManager>();
            if (economyManager != null)
            {
                economyManager.OnGoldChanged -= HandleGoldChanged;
                economyManager.OnGoldChanged += HandleGoldChanged;
            }
        }

        if (playerStats == null)
        {
            playerStats = PlayerStats.Instance != null ? PlayerStats.Instance : FindAnyObjectByType<PlayerStats>();
            if (playerStats != null)
            {
                playerStats.OnHPChanged -= HandlePlayerHPChanged;
                playerStats.OnHPChanged += HandlePlayerHPChanged;
                playerStats.OnStaminaChanged -= HandlePlayerStaminaChanged;
                playerStats.OnStaminaChanged += HandlePlayerStaminaChanged;
            }
        }

        float dispHP = playerStats != null ? playerStats.currentHP : currentHP;
        float dispMaxHP = playerStats != null ? playerStats.maxHP : maxHP;
        float dispStam = playerStats != null ? playerStats.currentStamina : currentStamina;
        float dispMaxStam = playerStats != null ? playerStats.maxStamina : maxStamina;
        int displayGold = economyManager != null ? economyManager.currentGold : gold;

        if (hpText != null)
            hpText.text = $"HP: {dispHP:0}/{dispMaxHP:0}";
        if (staminaText != null)
            staminaText.text = $"Stamina: {dispStam:0}/{dispMaxStam:0}";
        if (goldText != null)
            goldText.text = $"Gold: {displayGold:N0} G";
    }

    private void RefreshEquipmentUI()
    {
        UpdateEquipSlot(slotHat);
        UpdateEquipSlot(slotShirt);
        UpdateEquipSlot(slotPants);
        UpdateEquipSlot(slotAccessory);
    }

    private void UpdateEquipSlot(EquipmentSlotUI slot)
    {
        if (slot == null) return;
        slot.UpdateUI(selectedEquipmentSlot == slot, slotNormalColor, slotSelectedColor);
    }

    private void RefreshDetailPanel()
    {
        if (detailNameText == null || detailDescriptionText == null) return;

        if (selectedEquipmentSlot != null && !selectedEquipmentSlot.IsEmpty)
        {
            ItemData eqItem = selectedEquipmentSlot.equippedItem;
            SetDetailIcon(eqItem.icon);
            UpdateDetailRarityBorder(false, Color.clear);
            detailNameText.text = eqItem.itemName;
            detailDescriptionText.text = eqItem.GetDisplayDescription();
            SetActionButton("Unequip", true);
            SetDropButton("Drop", false);
            return;
        }

        if (hotbarManager != null && selectedSlotIndex >= 0 && selectedSlotIndex < hotbarManager.slots.Count)
        {
            InventorySlot slot = hotbarManager.slots[selectedSlotIndex];
            if (slot != null && !slot.IsEmpty)
            {
                SetDetailIcon(slot.item.icon);
                detailNameText.text = slot.GetDisplayName();
                string qtyLine = slot.item.isStackable ? $"Số lượng: x{slot.amount} | Loại: {slot.item.toolType}" : $"Loại: {slot.item.toolType}";

                if (slot.HasMutation)
                {
                    MutationInstance mut = slot.mutationInstance;
                    mut.EnsureQualityEvaluated();
                    UpdateDetailRarityBorder(true, mut.GetRarityColor());

                    string rarityHeader = $"{mut.GetRarityRichTextTag()} ({Mathf.RoundToInt(mut.qualityScore * 100f)}%) | {qtyLine}";
                    string desc = slot.item.GetDisplayDescription(mut, false);
                    detailDescriptionText.text = string.IsNullOrEmpty(desc) ? rarityHeader : $"{rarityHeader}\n{desc}";
                }
                else if (slot.HasForgedData)
                {
                    ForgedEquipmentInstance forged = slot.forgedData;
                    UpdateDetailRarityBorder(true, forged.GetRarityColor());
                    string forgedSummary = forged.GetSummary(true);
                    string baseDesc = string.IsNullOrWhiteSpace(slot.item.description) ? string.Empty : $"\n{slot.item.description.Trim()}";
                    detailDescriptionText.text = $"{forgedSummary}{baseDesc}";
                }
                else if (slot.HasCaughtFish)
                {
                    CaughtFishInstance fish = slot.caughtFish;
                    UpdateDetailRarityBorder(true, fish.GetRarityColor());
                    string fishSummary = fish.GetSummary(true);
                    int sell = slot.GetUnitSellPrice();
                    string desc = string.IsNullOrWhiteSpace(slot.item.description) ? string.Empty : $"\n{slot.item.description.Trim()}";
                    detailDescriptionText.text = $"{fishSummary} | Giá: {sell} Gold{desc}";
                }
                else
                {
                    UpdateDetailRarityBorder(false, Color.clear);
                    string desc = slot.item.GetDisplayDescription();
                    detailDescriptionText.text = string.IsNullOrEmpty(desc) ? qtyLine : $"{qtyLine}\n{desc}";
                }

                if (slot.item.IsEquippable)
                    SetActionButton("Equip [E]", true);
                else if (slot.item.CanUseInInventory)
                    SetActionButton("Use [E]", true);
                else
                    SetActionButton("Use / Equip", false);

                SetDropButton("Drop", true);
                return;
            }
        }

        SetDetailIcon(null);
        UpdateDetailRarityBorder(false, Color.clear);
        detailNameText.text = "Chưa chọn vật phẩm";
        detailDescriptionText.text = "Nhấp vào một ô trong Balo để xem chi tiết, sử dụng hoặc trang bị.";
        SetActionButton("Use / Equip", false);
        SetDropButton("Drop", false);
    }

    private void UpdateDetailRarityBorder(bool hasMutation, Color rarityColor)
    {
        if (detailIcon == null || detailIcon.transform.parent == null) return;
        Image boxImage = detailIcon.transform.parent.GetComponent<Image>();
        if (boxImage == null) return;

        Outline outline = boxImage.GetComponent<Outline>();
        if (hasMutation)
        {
            if (outline == null)
            {
                outline = boxImage.gameObject.AddComponent<Outline>();
                outline.effectDistance = new Vector2(3f, -3f);
                outline.useGraphicAlpha = false;
            }
            outline.effectColor = rarityColor;
            outline.enabled = true;
        }
        else if (outline != null)
        {
            outline.enabled = false;
        }
    }

    private void SetDetailIcon(Sprite sprite)
    {
        if (detailIcon == null) return;
        detailIcon.sprite = sprite;
        detailIcon.enabled = (sprite != null);
    }

    private void SetActionButton(string label, bool interactable)
    {
        if (useEquipButtonText != null)
            useEquipButtonText.text = label;
        if (useEquipButton != null)
            useEquipButton.interactable = interactable;
    }

    private void SetDropButton(string label, bool interactable)
    {
        if (dropButtonText != null)
            dropButtonText.text = label;
        if (dropButton != null)
            dropButton.interactable = interactable;
    }

    private void OnDropClicked()
    {
        if (hotbarManager == null || selectedSlotIndex < 0 || selectedSlotIndex >= hotbarManager.slots.Count)
            return;

        bool dropAll = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
        if (hotbarManager.DropSlotItem(selectedSlotIndex, dropAll))
            RefreshAll();
    }

    private void OnUseOrEquipClicked()
    {
        // Trường hợp đang chọn ô trang bị -> Gỡ trang bị về túi đồ
        if (selectedEquipmentSlot != null && !selectedEquipmentSlot.IsEmpty)
        {
            if (hotbarManager != null && hotbarManager.AddItem(selectedEquipmentSlot.equippedItem, 1))
            {
                selectedEquipmentSlot.Unequip();
                selectedEquipmentSlot = null;
                RefreshAll();
            }
            return;
        }

        if (hotbarManager == null || selectedSlotIndex < 0 || selectedSlotIndex >= hotbarManager.slots.Count)
            return;

        InventorySlot slot = hotbarManager.slots[selectedSlotIndex];
        if (slot == null || slot.IsEmpty) return;

        ItemData item = slot.item;

        if (item.IsEquippable)
        {
            EquipmentSlotUI targetSlot = GetEquipmentSlotForType(item.equipmentSlot);
            if (targetSlot == null) return;

            ItemData previousEquipped = targetSlot.Unequip();
            targetSlot.Equip(item);

            if (slot.amount <= 1)
            {
                if (previousEquipped != null)
                    hotbarManager.SetSlot(selectedSlotIndex, previousEquipped, 1);
                else
                    hotbarManager.ConsumeSlotAt(selectedSlotIndex, 1);
            }
            else
            {
                hotbarManager.ConsumeSlotAt(selectedSlotIndex, 1);
                if (previousEquipped != null)
                    hotbarManager.AddItem(previousEquipped, 1);
            }

            selectedEquipmentSlot = targetSlot;
            selectedSlotIndex = -1;
            hotbarManager.SelectedInventorySlotIndex = -1;
            hotbarManager.RefreshAllUI();
            RefreshAll();
            return;
        }

        if (item.CanUseInInventory)
        {
            if (hotbarManager.ConsumeItem(selectedSlotIndex))
                RefreshAll();
        }
    }

    private EquipmentSlotUI GetEquipmentSlotForType(EquipmentSlotType type)
    {
        return type switch
        {
            EquipmentSlotType.Hat => slotHat,
            EquipmentSlotType.Shirt => slotShirt,
            EquipmentSlotType.Pants => slotPants,
            EquipmentSlotType.Accessory => slotAccessory,
            _ => null
        };
    }

    private void RegisterEquipmentSlot(EquipmentSlotUI slot)
    {
        if (slot != null)
            slot.controller = this;
    }
}
