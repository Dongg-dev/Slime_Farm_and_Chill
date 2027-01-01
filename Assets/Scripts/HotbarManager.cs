using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

[System.Serializable]
public class InventorySlot
{
    public ItemData item;
    public int amount = 1;
    public MutationInstance mutationInstance;
    public ForgedEquipmentInstance forgedData;
    public CaughtFishInstance caughtFish;

    public bool IsEmpty => item == null || amount <= 0;
    public bool HasMutation => mutationInstance != null && mutationInstance.IsValid;
    public bool HasForgedData => item != null && !item.isStackable && forgedData != null && forgedData.IsValid;
    public bool HasCaughtFish => item != null && item.IsFish && caughtFish != null && caughtFish.IsValid;

    public string GetDisplayName()
    {
        if (item == null) return string.Empty;
        if (HasMutation) return $"{item.itemName} [{mutationInstance.mutationName}]";
        if (HasForgedData)
            return forgedData.FormatDisplayName(item);
        if (HasCaughtFish)
            return caughtFish.FormatDisplayName(item);
        return item.itemName;
    }

    public string GetMutationSummary()
    {
        if (HasMutation) return mutationInstance.GetMutationSummary();
        if (HasForgedData) return forgedData.GetSummary();
        if (HasCaughtFish) return caughtFish.GetSummary();
        return string.Empty;
    }

    public MutationRarity GetRarity()
    {
        if (HasMutation) return mutationInstance.GetEffectiveRarity();
        if (HasForgedData) return forgedData.EffectiveRarity;
        if (HasCaughtFish) return caughtFish.rarity;
        return MutationRarity.Common;
    }

    public Color GetRarityColor()
    {
        if (HasMutation) return mutationInstance.GetRarityColor();
        if (HasForgedData) return forgedData.GetRarityColor();
        if (HasCaughtFish) return caughtFish.GetRarityColor();
        return MutationRarityUtility.GetColor(MutationRarity.Common);
    }

    public string GetRarityRichTextTag()
    {
        if (HasMutation) return mutationInstance.GetRarityRichTextTag();
        if (HasForgedData) return forgedData.GetRarityRichTextTag();
        if (HasCaughtFish) return caughtFish.GetRarityRichTextTag();
        return string.Empty;
    }

    public int GetUnitSellPrice()
    {
        if (item == null) return 0;
        if (HasForgedData)
            return forgedData.GetActualSellPrice(item);
        if (HasCaughtFish)
            return caughtFish.GetActualSellPrice(item);
        return item.GetActualSellPrice(mutationInstance);
    }

    public int GetTotalSellPrice()
    {
        return GetUnitSellPrice() * Mathf.Max(0, amount);
    }

    public void Clear()
    {
        item = null;
        amount = 0;
        mutationInstance = null;
        forgedData = null;
        caughtFish = null;
    }
}

public class HotbarManager : MonoBehaviour
{
    [Header("Cấu hình Túi đồ & Balo")]
    public int hotbarSize = 9;
    public int initialBackpackSlots = 9; // Số ô túi mặc định ban đầu (sau này đeo Balo sẽ cộng thêm)
    public GameObject inventoryPanel;    // Kéo InventoryPanel vào đây
    public Transform backpackContainer;  // Kéo chính InventoryPanel (hoặc đối tượng chứa GridLayoutGroup) vào đây
    public HotbarSlotUI slotPrefab;      // Kéo Prefab HotbarSlot từ Assets/Prefabs vào đây
    public KeyCode toggleInventoryKey = KeyCode.Tab;
    public KeyCode useItemKey = KeyCode.E;
    public bool manageCursor = true;

    [Header("Vật phẩm khởi đầu (Ô 0-8 là Hotbar)")]
    public List<InventorySlot> slots = new List<InventorySlot>();

    [Header("9 ô UI Hotbar (theo thứ tự 1 -> 9)")]
    public HotbarSlotUI[] slotUIs;

    [Header("Màu sắc ô chọn")]
    public Color normalColor = new Color(1f, 1f, 1f, 0.45f);
    public Color selectedColor = new Color(1f, 0.85f, 0.2f, 1f);
    public Color defaultBorderColor = new Color(1f, 1f, 1f, 0.25f);

    public int selectedIndex = -1;
    public bool IsInventoryOpen { get; private set; } = false;
    public int SelectedInventorySlotIndex { get; set; } = -1;

    [Header("Tích hợp Inventory UI 2 cột (tùy chọn)")]
    public InventoryUIController inventoryController;
    public List<HotbarSlotUI> backpackSlotUIs = new List<HotbarSlotUI>();

    [Header("Vứt vật phẩm ra ngoài 3D")]
    [Tooltip("Prefab rơi mặc định nếu vật phẩm không có pickupPrefab riêng")]
    public GameObject pickupPrefab;
    public float dropForwardDistance = 1.2f;
    public float dropHeightOffset = 0.8f;
    public float dropThrowForce = 3.2f;

    public event System.Action OnInventoryChanged;
    public event System.Action<int> OnSlotClicked;
    public event System.Action<ItemData, int, MutationInstance> OnItemAdded;
    public event System.Action<ItemData, int, MutationInstance, ForgedEquipmentInstance, CaughtFishInstance> OnItemAddedDetailed;

    public InventorySlot CurrentSlot
    {
        get
        {
            if (selectedIndex < 0 || selectedIndex >= hotbarSize || selectedIndex >= slots.Count) return null;
            return slots[selectedIndex].IsEmpty ? null : slots[selectedIndex];
        }
    }

    public ItemData CurrentItem => CurrentSlot != null ? CurrentSlot.item : null;

    public MutationInstance CurrentMutationInstance => CurrentSlot != null ? CurrentSlot.mutationInstance : null;

    public ForgedEquipmentInstance CurrentForgedData => CurrentSlot != null && CurrentSlot.HasForgedData ? CurrentSlot.forgedData : null;

    public ToolType CurrentTool => CurrentItem != null ? CurrentItem.toolType : ToolType.Hand;

    void Start()
    {
        if (inventoryController == null)
            inventoryController = FindAnyObjectByType<InventoryUIController>(FindObjectsInactive.Include);

        // 1. Đảm bảo có đủ 9 ô Hotbar (giữ nguyên đồ khởi đầu đã gán trong Inspector)
        while (slots.Count < hotbarSize)
            slots.Add(new InventorySlot());

        for (int i = 0; i < hotbarSize; i++)
        {
            if (slots[i] == null) slots[i] = new InventorySlot();
        }

        // Làm sạch dữ liệu serialized dư thừa trên các ô khởi đầu (tránh forgedData/mutationInstance rỗng chặn stack)
        for (int i = 0; i < slots.Count; i++)
        {
            if (slots[i] == null) slots[i] = new InventorySlot();
            if (slots[i].IsEmpty)
            {
                slots[i].Clear();
            }
            else
            {
                if (!slots[i].HasForgedData) slots[i].forgedData = null;
                if (!slots[i].HasMutation) slots[i].mutationInstance = null;
                if (!slots[i].HasCaughtFish) slots[i].caughtFish = null;
            }
        }

        // 2. Gán chỉ số 0 -> 8 cho Hotbar
        for (int i = 0; i < slotUIs.Length; i++)
        {
            if (slotUIs[i] != null)
            {
                slotUIs[i].slotIndex = i;
                slotUIs[i].manager = this;
            }
        }

        // 3. Nếu đã có sẵn danh sách ô Balo dựng trước trên Canvas thì gán trực tiếp, ngược lại tự sinh
        if (backpackSlotUIs != null && backpackSlotUIs.Count > 0)
        {
            int targetTotal = Mathf.Max(hotbarSize + initialBackpackSlots, hotbarSize + backpackSlotUIs.Count);
            while (slots.Count < targetTotal)
                slots.Add(new InventorySlot());

            for (int i = 0; i < backpackSlotUIs.Count; i++)
            {
                if (slots[hotbarSize + i] == null)
                    slots[hotbarSize + i] = new InventorySlot();

                if (backpackSlotUIs[i] != null)
                {
                    backpackSlotUIs[i].slotIndex = hotbarSize + i;
                    backpackSlotUIs[i].manager = this;
                }
            }
        }
        else
        {
            ExpandBackpack(initialBackpackSlots);
        }

        if (inventoryPanel != null && inventoryController == null)
            inventoryPanel.SetActive(false);

        RefreshAllUI();
    }

    void Update()
    {
        if (inventoryController == null)
        {
            if (Input.GetKeyDown(toggleInventoryKey) || Input.GetKeyDown(KeyCode.I))
            {
                ToggleInventory();
            }

            if (Input.GetKeyDown(KeyCode.B))
            {
                ExpandBackpack(9);
            }
        }

        if (GameStateManager.GameplayBlocked) return;
        if (IsInventoryOpen) return;
        if (inventoryController != null && inventoryController.IsOpen) return;
        if (ShopUIController.Instance != null && ShopUIController.Instance.IsOpen) return;
        if (ForgeUIController.Instance != null && ForgeUIController.Instance.IsOpen) return;
        if (BlacksmithUIController.Instance != null && BlacksmithUIController.Instance.IsOpen) return;
        if (CraftingUIController.Instance != null && CraftingUIController.Instance.IsOpen) return;
        if (ChestUIController.Instance != null && ChestUIController.Instance.IsOpen) return;
        if (BlacksmithAnvil.AnyMinigameActive) return;
        if (PlayerFishing.IsAnyFishingActive) return;

        if (Input.GetKeyDown(KeyCode.Q))
        {
            bool dropAll = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
            DropSelectedItem(dropAll);
        }

        // Bấm phím E để sử dụng đồ ăn/vật phẩm tiêu hao đang cầm trên Hotbar
        if (Input.GetKeyDown(useItemKey) && CurrentSlot != null && CurrentItem != null)
        {
            if (CurrentItem.isConsumable)
            {
                ConsumeItem(selectedIndex);
            }
            else if (CurrentItem.IsEquippable && inventoryController != null)
            {
                inventoryController.SelectInventorySlot(selectedIndex);
                inventoryController.TriggerQuickUse();
            }
        }

        for (int i = 0; i < hotbarSize; i++)
        {
            if (Input.GetKeyDown(KeyCode.Alpha1 + i))
                SelectOrToggleSlot(i);
        }

        float scroll = Input.GetAxis("Mouse ScrollWheel");
        if (scroll > 0f)
        {
            selectedIndex = (selectedIndex <= 0) ? hotbarSize - 1 : selectedIndex - 1;
            RefreshAllUI();
        }
        else if (scroll < 0f)
        {
            selectedIndex = (selectedIndex < 0 || selectedIndex >= hotbarSize - 1) ? 0 : selectedIndex + 1;
            RefreshAllUI();
        }
    }

    public void SetInventoryOpenState(bool open)
    {
        IsInventoryOpen = open;
        if (!open)
            SelectedInventorySlotIndex = -1;
        RefreshAllUI();
    }

    public void NotifySlotClicked(int slotIndex)
    {
        OnSlotClicked?.Invoke(slotIndex);
    }

    // HÀM MỞ RỘNG BALO: Sau này mua/đeo Balo chỉ cần gọi hàm này!
    public void ExpandBackpack(int extraSlots)
    {
        if (extraSlots <= 0 || slotPrefab == null || backpackContainer == null) return;

        for (int i = 0; i < extraSlots; i++)
        {
            slots.Add(new InventorySlot());
            int newIndex = slots.Count - 1;

            HotbarSlotUI newSlotUI = Instantiate(slotPrefab, backpackContainer);
            newSlotUI.slotIndex = newIndex;
            newSlotUI.manager = this;
            backpackSlotUIs.Add(newSlotUI);
        }

        RefreshAllUI();
        Debug.Log($"Đã mở rộng thêm {extraSlots} ô túi! Tổng cộng: {slots.Count} ô.");
    }

    public void ToggleInventory()
    {
        IsInventoryOpen = !IsInventoryOpen;
        if (inventoryPanel != null)
            inventoryPanel.SetActive(IsInventoryOpen);

        if (manageCursor)
        {
            Cursor.visible = IsInventoryOpen;
            Cursor.lockState = IsInventoryOpen ? CursorLockMode.None : CursorLockMode.Locked;
        }
    }

    public void SelectOrToggleSlot(int index)
    {
        if (index < 0 || index >= hotbarSize) return;

        selectedIndex = (selectedIndex == index) ? -1 : index;
        RefreshAllUI();
    }

    public void SwapSlots(int indexA, int indexB)
    {
        if (indexA == indexB) return;
        if (indexA < 0 || indexA >= slots.Count || indexB < 0 || indexB >= slots.Count) return;

        InventorySlot slotA = slots[indexA];
        InventorySlot slotB = slots[indexB];

        if (slotA != null && slotB != null &&
            !slotA.IsEmpty && !slotB.IsEmpty &&
            slotA.item == slotB.item &&
            slotA.item.isStackable &&
            !slotA.HasForgedData && !slotB.HasForgedData &&
            MutationInstance.AreCompatible(slotA.mutationInstance, slotB.mutationInstance) &&
            CaughtFishInstance.AreCompatible(slotA.caughtFish, slotB.caughtFish))
        {
            slotB.amount += slotA.amount;
            slotA.Clear();
            RefreshAllUI();
            return;
        }

        slots[indexA] = slotB;
        slots[indexB] = slotA;
        RefreshAllUI();
    }

    public void ConsumeSelectedItem(int count = 1)
    {
        if (selectedIndex < 0 || selectedIndex >= slots.Count) return;
        InventorySlot slot = slots[selectedIndex];
        if (slot.IsEmpty || !slot.item.isStackable) return;

        slot.amount -= count;
        if (slot.amount <= 0)
            slot.Clear();

        RefreshAllUI();
    }

    public bool ConsumeSlotAt(int index, int count = 1)
    {
        if (index < 0 || index >= slots.Count || count <= 0) return false;
        InventorySlot slot = slots[index];
        if (slot == null || slot.IsEmpty) return false;

        slot.amount -= count;
        if (slot.amount <= 0)
            slot.Clear();

        RefreshAllUI();
        return true;
    }

    public bool ConsumeItem(int slotIndex)
    {
        if (slotIndex < 0 || slotIndex >= slots.Count) return false;
        InventorySlot slot = slots[slotIndex];
        if (slot == null || slot.IsEmpty || slot.item == null || !slot.item.isConsumable)
            return false;

        ItemData item = slot.item;
        float baseHeal = item.GetBaseHealAmount();
        float baseStam = item.GetBaseStaminaRestoreAmount();

        float healToApply = baseHeal;
        float stamToApply = baseStam;

        MutationInstance mut = slot.HasMutation ? slot.mutationInstance : null;
        if (mut != null)
        {
            float scaleMult = mut.rolledScale > 1f ? mut.rolledScale : 1f;
            healToApply = Mathf.Max(baseHeal * scaleMult, mut.finalHealAmount);
            stamToApply = Mathf.Max(baseStam * scaleMult, mut.finalNutrition);
        }

        PlayerStats stats = PlayerStats.Instance != null ? PlayerStats.Instance : FindAnyObjectByType<PlayerStats>();
        if (stats != null)
        {
            stats.Heal(Mathf.Max(0f, healToApply));
            stats.RestoreStamina(Mathf.Max(0f, stamToApply));
        }

        if (mut != null && mut.effects != null && mut.effects.Count > 0)
        {
            PlayerBuffManager buffMgr = PlayerBuffManager.Instance != null ? PlayerBuffManager.Instance : FindAnyObjectByType<PlayerBuffManager>();
            if (buffMgr != null)
            {
                for (int i = 0; i < mut.effects.Count; i++)
                    buffMgr.ApplyEffect(mut.effects[i], item.icon);
            }
        }

        string displayName = slot.GetDisplayName();
        string extra = slot.HasMutation ? $"\n{slot.GetMutationSummary()}" : string.Empty;
        ConsumeSlotAt(slotIndex, 1);

        Debug.Log($"Đã ăn {displayName} (+{healToApply:0.#} HP, +{stamToApply:0.#} Stamina){extra}");
        return true;
    }

    public bool DropSelectedItem(bool dropAll = false)
    {
        int targetIndex = selectedIndex;
        if (targetIndex < 0 && IsInventoryOpen && SelectedInventorySlotIndex >= 0)
            targetIndex = SelectedInventorySlotIndex;

        return DropSlotItem(targetIndex, dropAll);
    }

    public bool DropSlotItem(int slotIndex, bool dropAll = false)
    {
        if (slotIndex < 0 || slotIndex >= slots.Count) return false;
        InventorySlot slot = slots[slotIndex];
        if (slot == null || slot.IsEmpty || slot.item == null) return false;

        int dropCount = dropAll ? slot.amount : 1;
        if (dropCount <= 0) return false;

        ItemData dropItem = slot.item;
        MutationInstance dropMutation = slot.HasMutation ? slot.mutationInstance.Clone() : null;
        ForgedEquipmentInstance dropForged = slot.HasForgedData ? slot.forgedData.Clone() : null;
        CaughtFishInstance dropFish = slot.HasCaughtFish ? slot.caughtFish.Clone() : null;
        string displayName = slot.GetDisplayName();

        Transform playerTr = FindDropOriginTransform();
        Vector3 forward = playerTr != null ? playerTr.forward : Vector3.forward;
        forward.y = 0f;
        if (forward.sqrMagnitude < 0.001f) forward = Vector3.forward;
        forward.Normalize();

        Vector3 originPos = playerTr != null ? playerTr.position : Vector3.zero;
        Vector3 spawnPos = originPos + forward * dropForwardDistance + Vector3.up * dropHeightOffset;

        GameObject prefabToSpawn = dropItem.pickupPrefab != null ? dropItem.pickupPrefab : pickupPrefab;
        GameObject droppedObj = prefabToSpawn != null
            ? Instantiate(prefabToSpawn, spawnPos, Quaternion.identity)
            : CreateDefaultDroppedObject(spawnPos);

        if (droppedObj.GetComponent<Rigidbody>() == null)
            droppedObj.AddComponent<Rigidbody>();

        PickupItem pickup = droppedObj.GetComponent<PickupItem>() ?? droppedObj.AddComponent<PickupItem>();
        Vector3 throwImpulse = forward * Mathf.Max(0.5f, dropThrowForce) + Vector3.up * 1.4f;
        pickup.InitializeDropped(dropItem, dropCount, dropMutation, throwImpulse, 0.8f, dropForged, dropFish);

        ConsumeSlotAt(slotIndex, dropCount);
        Debug.Log($"Đã vứt x{dropCount} {displayName}");
        return true;
    }

    private static Transform FindDropOriginTransform()
    {
        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null) return playerObj.transform;

        PlayerFarming pf = FindAnyObjectByType<PlayerFarming>();
        if (pf != null) return pf.transform;

        return Camera.main != null ? Camera.main.transform : null;
    }

    private static GameObject CreateDefaultDroppedObject(Vector3 pos)
    {
        GameObject obj = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        obj.name = "DroppedPickupItem";
        obj.transform.position = pos;
        obj.transform.localScale = Vector3.one * 0.35f;
        obj.AddComponent<Rigidbody>();
        obj.AddComponent<PickupItem>();
        return obj;
    }

    public void SetSlot(int index, ItemData item, int amount, MutationInstance mutation = null, ForgedEquipmentInstance forged = null, CaughtFishInstance fish = null)
    {
        if (index < 0 || index >= slots.Count) return;
        if (slots[index] == null) slots[index] = new InventorySlot();

        if (item == null || amount <= 0)
        {
            slots[index].Clear();
        }
        else
        {
            MutationInstance validMut = (mutation != null && mutation.IsValid) ? mutation.Clone() : null;
            if (validMut != null)
                validMut.EnsureQualityEvaluated();

            ForgedEquipmentInstance validForged = (forged != null && forged.IsValid) ? forged.Clone() : null;
            CaughtFishInstance validFish = (fish != null && fish.IsValid) ? fish.Clone() : null;

            slots[index].item = item;
            slots[index].amount = validForged != null ? 1 : amount;
            slots[index].mutationInstance = validMut;
            slots[index].forgedData = validForged;
            slots[index].caughtFish = validFish;
        }

        RefreshAllUI();
    }

    public string GetMutationSummary(int index)
    {
        if (index < 0 || index >= slots.Count || slots[index] == null || slots[index].IsEmpty)
            return string.Empty;
        return slots[index].GetMutationSummary();
    }

    public int GetSlotSellPrice(int index, bool wholeStack = false)
    {
        if (index < 0 || index >= slots.Count)
            return 0;
        return ItemData.CalculateSlotSellPrice(slots[index], wholeStack);
    }

    public bool CanAddItem(ItemData itemToAdd, int amount = 1, MutationInstance mutation = null, ForgedEquipmentInstance forged = null, CaughtFishInstance fish = null)
    {
        if (itemToAdd == null || amount <= 0) return false;

        MutationInstance incomingMutation = (mutation != null && mutation.IsValid) ? mutation.Clone() : null;
        if (incomingMutation != null)
            incomingMutation.EnsureQualityEvaluated();

        bool hasForged = forged != null && forged.IsValid;
        CaughtFishInstance incomingFish = (fish != null && fish.IsValid) ? fish : null;

        // Trang bị đã rèn luôn chiếm ô riêng; cá khác cân nặng/đột biến không stack gộp
        if (itemToAdd.isStackable && !hasForged)
        {
            for (int i = 0; i < slots.Count; i++)
            {
                if (!slots[i].IsEmpty && !slots[i].HasForgedData && slots[i].item == itemToAdd &&
                    MutationInstance.AreCompatible(slots[i].mutationInstance, incomingMutation) &&
                    CaughtFishInstance.AreCompatible(slots[i].caughtFish, incomingFish))
                {
                    return true;
                }
            }

            for (int i = 0; i < slots.Count; i++)
            {
                if (slots[i].IsEmpty)
                    return true;
            }
            return false;
        }

        int emptyCount = 0;
        for (int i = 0; i < slots.Count; i++)
        {
            if (slots[i].IsEmpty)
            {
                emptyCount++;
                if (emptyCount >= amount)
                    return true;
            }
        }
        return false;
    }

    public bool AddItem(ItemData itemToAdd, int amount = 1)
    {
        return AddItem(itemToAdd, amount, null, null, null);
    }

    public bool AddItem(ItemData itemToAdd, int amount, MutationInstance mutation)
    {
        return AddItem(itemToAdd, amount, mutation, null, null);
    }

    public bool AddItem(ItemData itemToAdd, int amount, CaughtFishInstance fish)
    {
        return AddItem(itemToAdd, amount, null, null, fish);
    }

    public bool AddItem(ItemData itemToAdd, int amount, MutationInstance mutation, ForgedEquipmentInstance forged)
    {
        return AddItem(itemToAdd, amount, mutation, forged, null);
    }

    public bool AddItem(ItemData itemToAdd, int amount, MutationInstance mutation, ForgedEquipmentInstance forged, CaughtFishInstance fish)
    {
        if (itemToAdd == null || amount <= 0) return false;

        MutationInstance incomingMutation = (mutation != null && mutation.IsValid) ? mutation.Clone() : null;
        if (incomingMutation != null)
            incomingMutation.EnsureQualityEvaluated();

        ForgedEquipmentInstance incomingForged = (forged != null && forged.IsValid) ? forged.Clone() : null;
        CaughtFishInstance incomingFish = (fish != null && fish.IsValid) ? fish.Clone() : null;

        if (itemToAdd.isStackable && incomingForged == null)
        {
            for (int i = 0; i < slots.Count; i++)
            {
                if (!slots[i].IsEmpty && !slots[i].HasForgedData && slots[i].item == itemToAdd &&
                    MutationInstance.AreCompatible(slots[i].mutationInstance, incomingMutation) &&
                    CaughtFishInstance.AreCompatible(slots[i].caughtFish, incomingFish))
                {
                    slots[i].amount += amount;
                    RefreshAllUI();
                    OnItemAdded?.Invoke(itemToAdd, amount, incomingMutation);
                    OnItemAddedDetailed?.Invoke(itemToAdd, amount, incomingMutation, incomingForged, incomingFish);
                    return true;
                }
            }

            for (int i = 0; i < slots.Count; i++)
            {
                if (slots[i].IsEmpty)
                {
                    slots[i].item = itemToAdd;
                    slots[i].amount = amount;
                    slots[i].mutationInstance = incomingMutation;
                    slots[i].forgedData = null;
                    slots[i].caughtFish = incomingFish;
                    RefreshAllUI();
                    OnItemAdded?.Invoke(itemToAdd, amount, incomingMutation);
                    OnItemAddedDetailed?.Invoke(itemToAdd, amount, incomingMutation, incomingForged, incomingFish);
                    return true;
                }
            }

            Debug.Log("Túi đồ đã đầy, không thể nhặt thêm!");
            return false;
        }

        if (!CanAddItem(itemToAdd, amount, incomingMutation, incomingForged, incomingFish))
        {
            Debug.Log("Túi đồ đã đầy, không thể nhặt thêm!");
            return false;
        }

        int remaining = amount;
        for (int i = 0; i < slots.Count && remaining > 0; i++)
        {
            if (slots[i].IsEmpty)
            {
                slots[i].item = itemToAdd;
                slots[i].amount = 1;
                slots[i].mutationInstance = incomingMutation != null ? incomingMutation.Clone() : null;
                slots[i].forgedData = incomingForged != null ? incomingForged.Clone() : null;
                slots[i].caughtFish = incomingFish != null ? incomingFish.Clone() : null;
                remaining--;
            }
        }

        RefreshAllUI();
        OnItemAdded?.Invoke(itemToAdd, amount, incomingMutation);
        OnItemAddedDetailed?.Invoke(itemToAdd, amount, incomingMutation, incomingForged, incomingFish);
        return true;
    }

    public int GetItemCount(ItemData item)
    {
        if (item == null) return 0;
        int total = 0;
        for (int i = 0; i < slots.Count; i++)
        {
            InventorySlot s = slots[i];
            if (s != null && !s.IsEmpty && s.item == item)
                total += s.amount;
        }
        return total;
    }

    public bool ConsumeItemByData(ItemData item, int amount)
    {
        if (item == null || amount <= 0) return false;
        if (GetItemCount(item) < amount) return false;

        int remaining = amount;

        // Ưu tiên trừ các ô thường (không đột biến) trước
        for (int pass = 0; pass < 2 && remaining > 0; pass++)
        {
            bool requireNonMutated = (pass == 0);
            for (int i = 0; i < slots.Count && remaining > 0; i++)
            {
                InventorySlot s = slots[i];
                if (s == null || s.IsEmpty || s.item != item) continue;
                if (requireNonMutated && s.HasMutation) continue;

                int take = Mathf.Min(remaining, s.amount);
                s.amount -= take;
                remaining -= take;
                if (s.amount <= 0)
                    s.Clear();
            }
        }

        RefreshAllUI();
        return remaining == 0;
    }

    public void RefreshAllUI()
    {
        for (int i = 0; i < slotUIs.Length; i++)
        {
            if (slotUIs[i] != null && i < slots.Count)
            {
                bool isSel = (i == selectedIndex) || (IsInventoryOpen && i == SelectedInventorySlotIndex);
                slotUIs[i].UpdateUI(slots[i], isSel, normalColor, selectedColor, defaultBorderColor);
            }
        }

        for (int i = 0; i < backpackSlotUIs.Count; i++)
        {
            int dataIndex = hotbarSize + i;
            if (backpackSlotUIs[i] != null && dataIndex < slots.Count)
            {
                bool isSel = IsInventoryOpen && dataIndex == SelectedInventorySlotIndex;
                backpackSlotUIs[i].UpdateUI(slots[dataIndex], isSel, normalColor, selectedColor, defaultBorderColor);
            }
        }

        OnInventoryChanged?.Invoke();
    }
}