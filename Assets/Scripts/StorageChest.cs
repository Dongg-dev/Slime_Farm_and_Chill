using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class StorageChest : MonoBehaviour
{
    public const int DefaultSlotCount = 20;

    public static StorageChest ActiveChest { get; private set; }
    public static event Action<StorageChest> OnAnyChestOpenRequested;
    public static event Action<StorageChest> OnAnyChestClosed;

    [Header("Cấu hình Rương Chứa Đồ")]
    public string chestTitle = "Rương Chứa Đồ";
    [Min(1)]
    public int slotCapacity = DefaultSlotCount;
    public List<InventorySlot> storedSlots = new List<InventorySlot>();

    [Header("Nắp Rương (LidPivot xoay trục X 70°)")]
    public Transform lidPivot;
    public float openLidAngleX = 70f;
    [Min(1f)]
    public float lidRotateSpeed = 8f;

    [Header("Tương tác với người chơi")]
    [Min(0.5f)]
    public float interactRadius = 2.8f;
    public KeyCode interactKey = KeyCode.F;
    public GameObject interactPromptUI;
    public string promptMessage = "Nhấn [F] để Mở Rương";

    public bool IsChestOpen => ActiveChest == this;
    public event Action OnChestContentsChanged;

    private Transform player;
    private HotbarManager hotbar;
    private Quaternion closedLidLocalRotation = Quaternion.identity;
    private bool hasCapturedLidRotation = false;

    void Awake()
    {
        EnsureSlotCount();
        ResolveLidPivot();
    }

    void Start()
    {
        EnsureSlotCount();
        ResolveLidPivot();
        FindDependencies();
        EnsurePromptUI();
        if (interactPromptUI != null)
            interactPromptUI.SetActive(false);
    }

    void OnDisable()
    {
        if (ActiveChest == this)
            CloseChest();
    }

    void Update()
    {
        if (lidPivot != null && hasCapturedLidRotation)
        {
            Quaternion targetRot = IsChestOpen
                ? closedLidLocalRotation * Quaternion.Euler(openLidAngleX, 0f, 0f)
                : closedLidLocalRotation;
            lidPivot.localRotation = Quaternion.Slerp(lidPivot.localRotation, targetRot, Time.deltaTime * lidRotateSpeed);
        }

        FindDependencies();
        if (player == null) return;

        bool blocked = IsBlockedByOtherSystems();
        bool inRange = Vector3.Distance(transform.position, player.position) <= interactRadius;

        if (interactPromptUI != null)
        {
            bool showPrompt = inRange && !blocked && !IsChestOpen;
            if (interactPromptUI.activeSelf != showPrompt)
                interactPromptUI.SetActive(showPrompt);
            if (showPrompt && Camera.main != null)
                interactPromptUI.transform.forward = Camera.main.transform.forward;
        }

        if (inRange && !blocked && !IsChestOpen && Input.GetKeyDown(interactKey))
        {
            OpenChest();
        }
    }

    public void EnsureSlotCount()
    {
        int target = Mathf.Max(1, slotCapacity);
        if (storedSlots == null)
            storedSlots = new List<InventorySlot>();

        while (storedSlots.Count < target)
            storedSlots.Add(new InventorySlot());

        for (int i = 0; i < storedSlots.Count; i++)
        {
            if (storedSlots[i] == null)
                storedSlots[i] = new InventorySlot();
            if (storedSlots[i].IsEmpty)
            {
                storedSlots[i].Clear();
            }
            else
            {
                if (!storedSlots[i].HasMutation) storedSlots[i].mutationInstance = null;
                if (!storedSlots[i].HasForgedData) storedSlots[i].forgedData = null;
                if (!storedSlots[i].HasCaughtFish) storedSlots[i].caughtFish = null;
            }
        }
    }

    public bool HasStoredItems()
    {
        if (storedSlots == null) return false;
        for (int i = 0; i < storedSlots.Count; i++)
        {
            InventorySlot s = storedSlots[i];
            if (s != null && !s.IsEmpty)
                return true;
        }
        return false;
    }

    public void OpenChest()
    {
        EnsureSlotCount();
        ActiveChest = this;
        OnAnyChestOpenRequested?.Invoke(this);
    }

    public void CloseChest()
    {
        if (ActiveChest == this)
            ActiveChest = null;
        OnAnyChestClosed?.Invoke(this);
    }

    public bool DepositFromInventorySlot(HotbarManager inventory, int inventorySlotIndex)
    {
        EnsureSlotCount();
        if (inventory == null || inventory.slots == null) return false;
        if (inventorySlotIndex < 0 || inventorySlotIndex >= inventory.slots.Count) return false;

        InventorySlot src = inventory.slots[inventorySlotIndex];
        if (src == null || src.IsEmpty || src.item == null) return false;

        MutationInstance mutCopy = src.HasMutation ? src.mutationInstance.Clone() : null;
        ForgedEquipmentInstance forgedCopy = src.HasForgedData ? src.forgedData.Clone() : null;
        CaughtFishInstance fishCopy = src.HasCaughtFish ? src.caughtFish.Clone() : null;

        bool canStack = src.item.isStackable && forgedCopy == null;
        if (canStack)
        {
            for (int i = 0; i < storedSlots.Count; i++)
            {
                InventorySlot dst = storedSlots[i];
                if (!dst.IsEmpty && !dst.HasForgedData && dst.item == src.item &&
                    MutationInstance.AreCompatible(dst.mutationInstance, mutCopy) &&
                    CaughtFishInstance.AreCompatible(dst.caughtFish, fishCopy))
                {
                    dst.amount += src.amount;
                    src.Clear();
                    inventory.RefreshAllUI();
                    OnChestContentsChanged?.Invoke();
                    return true;
                }
            }
        }

        for (int i = 0; i < storedSlots.Count; i++)
        {
            InventorySlot dst = storedSlots[i];
            if (dst.IsEmpty)
            {
                dst.item = src.item;
                dst.amount = forgedCopy != null ? 1 : src.amount;
                dst.mutationInstance = mutCopy;
                dst.forgedData = forgedCopy;
                dst.caughtFish = fishCopy;

                src.Clear();
                inventory.RefreshAllUI();
                OnChestContentsChanged?.Invoke();
                return true;
            }
        }

        return false;
    }

    public bool WithdrawToInventory(HotbarManager inventory, int chestSlotIndex)
    {
        EnsureSlotCount();
        if (inventory == null) return false;
        if (chestSlotIndex < 0 || chestSlotIndex >= storedSlots.Count) return false;

        InventorySlot src = storedSlots[chestSlotIndex];
        if (src == null || src.IsEmpty || src.item == null) return false;

        MutationInstance mut = src.HasMutation ? src.mutationInstance : null;
        ForgedEquipmentInstance forged = src.HasForgedData ? src.forgedData : null;
        CaughtFishInstance fish = src.HasCaughtFish ? src.caughtFish : null;

        if (!inventory.AddItem(src.item, src.amount, mut, forged, fish))
            return false;

        src.Clear();
        OnChestContentsChanged?.Invoke();
        return true;
    }

    private void ResolveLidPivot()
    {
        if (lidPivot == null)
            lidPivot = transform.Find("LidPivot");

        if (lidPivot != null && !hasCapturedLidRotation)
        {
            closedLidLocalRotation = lidPivot.localRotation;
            hasCapturedLidRotation = true;
        }
    }

    private void EnsurePromptUI()
    {
        if (interactPromptUI != null)
        {
            TMP_Text existingTxt = interactPromptUI.GetComponentInChildren<TMP_Text>(true);
            if (existingTxt != null)
                existingTxt.text = promptMessage;
            return;
        }

        Transform existingChild = transform.Find("ChestPromptCanvas");
        if (existingChild != null)
        {
            interactPromptUI = existingChild.gameObject;
            TMP_Text existingTxt = interactPromptUI.GetComponentInChildren<TMP_Text>(true);
            if (existingTxt != null)
                existingTxt.text = promptMessage;
            return;
        }

        GameObject canvasObj = new GameObject("ChestPromptCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        canvasObj.transform.SetParent(transform, false);
        canvasObj.transform.localPosition = new Vector3(0f, 1.25f, 0f);
        canvasObj.transform.localScale = Vector3.one * 0.01f;

        RectTransform canvasRect = canvasObj.GetComponent<RectTransform>();
        canvasRect.sizeDelta = new Vector2(320f, 58f);

        Canvas c = canvasObj.GetComponent<Canvas>();
        c.renderMode = RenderMode.WorldSpace;

        GameObject bgObj = new GameObject("Bg", typeof(RectTransform), typeof(Image));
        bgObj.transform.SetParent(canvasObj.transform, false);
        RectTransform bgRect = bgObj.GetComponent<RectTransform>();
        bgRect.anchorMin = Vector2.zero;
        bgRect.anchorMax = Vector2.one;
        bgRect.offsetMin = Vector2.zero;
        bgRect.offsetMax = Vector2.zero;
        Image bgImg = bgObj.GetComponent<Image>();
        bgImg.color = new Color(0.10f, 0.08f, 0.06f, 0.88f);
        bgImg.raycastTarget = false;

        GameObject txtObj = new GameObject("PromptText", typeof(RectTransform), typeof(TextMeshProUGUI));
        txtObj.transform.SetParent(bgObj.transform, false);
        RectTransform txtRect = txtObj.GetComponent<RectTransform>();
        txtRect.anchorMin = Vector2.zero;
        txtRect.anchorMax = Vector2.one;
        txtRect.offsetMin = new Vector2(8f, 4f);
        txtRect.offsetMax = new Vector2(-8f, -4f);

        TextMeshProUGUI tmp = txtObj.GetComponent<TextMeshProUGUI>();
        tmp.text = promptMessage;
        tmp.fontSize = 20f;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = new Color(1f, 0.86f, 0.45f, 1f);
        tmp.raycastTarget = false;

        interactPromptUI = canvasObj;
    }

    private bool IsBlockedByOtherSystems()
    {
        if (TimeManager.Instance != null && TimeManager.Instance.IsSleeping) return true;
        if (PlayerFishing.IsAnyFishingActive) return true;
        if (ChestUIController.Instance != null && ChestUIController.Instance.IsOpen) return true;
        if (CraftingUIController.Instance != null && CraftingUIController.Instance.IsOpen) return true;
        if (ForgeUIController.Instance != null && ForgeUIController.Instance.IsOpen) return true;
        if (ShopUIController.Instance != null && ShopUIController.Instance.IsOpen) return true;
        if (BlacksmithAnvil.AnyMinigameActive || (BlacksmithUIController.Instance != null && BlacksmithUIController.Instance.IsOpen)) return true;
        if (hotbar != null && (hotbar.IsInventoryOpen || (hotbar.inventoryController != null && hotbar.inventoryController.IsOpen))) return true;
        return false;
    }

    private void FindDependencies()
    {
        if (player == null)
        {
            GameObject p = GameObject.FindGameObjectWithTag("Player");
            if (p != null) player = p.transform;
            else
            {
                ThirdPersonMovement mv = FindAnyObjectByType<ThirdPersonMovement>();
                if (mv != null) player = mv.transform;
            }
        }
        if (hotbar == null)
            hotbar = FindAnyObjectByType<HotbarManager>();
    }
}
