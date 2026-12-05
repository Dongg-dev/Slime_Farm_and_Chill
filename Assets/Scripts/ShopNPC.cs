using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public enum ShopMode
{
    BuyOnly,
    SellOnly,
    Both
}

public class ShopNPC : MonoBehaviour
{
    public static ShopNPC ActiveShop { get; private set; }
    public static event Action<ShopNPC> OnAnyShopOpenRequested;
    public static event Action<ShopNPC> OnAnyShopClosed;

    [Header("Cấu hình Cửa Hàng")]
    public string shopTitle = "Cửa Hàng";
    public ShopMode shopMode = ShopMode.Both;
    public List<ItemData> itemsForSale = new List<ItemData>();

    [Header("Tương tác với người chơi")]
    [Min(0.5f)]
    public float interactRadius = 3f;
    public KeyCode interactKey = KeyCode.F;
    [Tooltip("UI gợi ý (tùy chọn, tự tạo nếu để trống)")]
    public GameObject interactPromptUI;
    [Tooltip("Chữ hướng dẫn hiện lên khi đứng gần NPC (để trống sẽ tự tạo theo shopMode)")]
    public string promptMessage;

    public event Action<ShopNPC> OnShopOpenRequested;

    public bool CanBuy => shopMode == ShopMode.BuyOnly || shopMode == ShopMode.Both;
    public bool CanSell => shopMode == ShopMode.SellOnly || shopMode == ShopMode.Both;
    public bool IsShopOpen => ActiveShop == this;
    public bool IsPlayerInRange { get; private set; }

    private Transform player;

    void Start()
    {
        FindPlayer();
        EnsurePromptUI();
        if (interactPromptUI != null)
            interactPromptUI.SetActive(false);
    }

    void OnDisable()
    {
        if (ActiveShop == this)
            CloseShop();
    }

    void Update()
    {
        if (player == null)
            FindPlayer();

        if (player == null) return;
        if (TimeManager.Instance != null && TimeManager.Instance.IsSleeping) return;

        bool shopOpen = ShopUIController.Instance != null && ShopUIController.Instance.IsOpen;
        bool forgeOpen = ForgeUIController.Instance != null && ForgeUIController.Instance.IsOpen;
        bool bsOpen = BlacksmithUIController.Instance != null && BlacksmithUIController.Instance.IsOpen;
        bool craftOpen = CraftingUIController.Instance != null && CraftingUIController.Instance.IsOpen;
        bool anvilPlaying = BlacksmithAnvil.AnyMinigameActive;
        bool inRange = Vector3.Distance(transform.position, player.position) <= interactRadius;
        IsPlayerInRange = inRange;

        if (interactPromptUI != null)
        {
            bool showPrompt = inRange && !shopOpen && !forgeOpen && !bsOpen && !craftOpen && !anvilPlaying;
            interactPromptUI.SetActive(showPrompt);
            if (showPrompt && Camera.main != null)
                interactPromptUI.transform.forward = Camera.main.transform.forward;
        }

        if (inRange && !shopOpen && !forgeOpen && !bsOpen && !craftOpen && !anvilPlaying && Input.GetKeyDown(interactKey))
        {
            OpenShop();
        }
    }

    public string GetDefaultPromptText()
    {
        if (!string.IsNullOrWhiteSpace(promptMessage))
            return promptMessage;

        string action = shopMode switch
        {
            ShopMode.BuyOnly => $"Mua hàng ({shopTitle})",
            ShopMode.SellOnly => $"Bán nông sản ({shopTitle})",
            _ => $"Mở {shopTitle}"
        };
        return $"Nhấn [{interactKey}] để {action}";
    }

    public void EnsurePromptUI()
    {
        if (interactPromptUI != null)
        {
            TMP_Text existingTxt = interactPromptUI.GetComponentInChildren<TMP_Text>(true);
            if (existingTxt != null)
                existingTxt.text = GetDefaultPromptText();
            return;
        }

        Transform existingChild = transform.Find("ShopPromptCanvas");
        if (existingChild != null)
        {
            interactPromptUI = existingChild.gameObject;
            TMP_Text existingTxt = interactPromptUI.GetComponentInChildren<TMP_Text>(true);
            if (existingTxt != null)
                existingTxt.text = GetDefaultPromptText();
            return;
        }

        GameObject canvasObj = new GameObject("ShopPromptCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        canvasObj.transform.SetParent(transform, false);
        canvasObj.transform.localPosition = new Vector3(0f, 2.05f, 0f);
        canvasObj.transform.localScale = Vector3.one * 0.01f;

        Canvas worldCanvas = canvasObj.GetComponent<Canvas>();
        worldCanvas.renderMode = RenderMode.WorldSpace;

        RectTransform rt = canvasObj.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(380f, 70f);

        GameObject bgObj = new GameObject("Background", typeof(RectTransform), typeof(Image));
        bgObj.transform.SetParent(canvasObj.transform, false);
        RectTransform bgRt = bgObj.GetComponent<RectTransform>();
        bgRt.anchorMin = Vector2.zero;
        bgRt.anchorMax = Vector2.one;
        bgRt.offsetMin = Vector2.zero;
        bgRt.offsetMax = Vector2.zero;
        Image bgImg = bgObj.GetComponent<Image>();
        bgImg.color = new Color(0.06f, 0.08f, 0.12f, 0.85f);
        bgImg.raycastTarget = false;

        GameObject txtObj = new GameObject("PromptText", typeof(RectTransform), typeof(TextMeshProUGUI));
        txtObj.transform.SetParent(canvasObj.transform, false);
        RectTransform txtRt = txtObj.GetComponent<RectTransform>();
        txtRt.anchorMin = Vector2.zero;
        txtRt.anchorMax = Vector2.one;
        txtRt.offsetMin = new Vector2(12f, 6f);
        txtRt.offsetMax = new Vector2(-12f, -6f);
        TextMeshProUGUI tmp = txtObj.GetComponent<TextMeshProUGUI>();
        tmp.text = GetDefaultPromptText();
        tmp.fontSize = 26f;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = new Color(1f, 0.92f, 0.45f, 1f);
        tmp.textWrappingMode = TextWrappingModes.Normal;
        tmp.raycastTarget = false;

        interactPromptUI = canvasObj;
    }

    public void OpenShop()
    {
        ActiveShop = this;
        OnShopOpenRequested?.Invoke(this);
        OnAnyShopOpenRequested?.Invoke(this);

        if (OnShopOpenRequested == null && OnAnyShopOpenRequested == null)
            Debug.Log($"Mở cửa hàng [{shopTitle}] (Chế độ: {shopMode}, Số mặt hàng bán: {itemsForSale?.Count ?? 0}).");
    }

    public void CloseShop()
    {
        if (ActiveShop == this)
            ActiveShop = null;

        OnAnyShopClosed?.Invoke(this);
    }

    public bool TryBuyItem(ItemData item, int quantity = 1)
    {
        if (!CanBuy || item == null || quantity <= 0) return false;
        if (itemsForSale == null || !itemsForSale.Contains(item)) return false;
        if (item.buyPrice <= 0)
        {
            Debug.LogWarning($"{item.itemName} chưa thiết lập buyPrice > 0 nên không thể mua!");
            return false;
        }

        int totalCost = item.buyPrice * quantity;
        EconomyManager eco = EconomyManager.Instance != null ? EconomyManager.Instance : FindAnyObjectByType<EconomyManager>();
        if (eco == null || !eco.HasEnoughGold(totalCost))
        {
            Debug.Log("Không đủ vàng để mua vật phẩm!");
            return false;
        }

        HotbarManager hotbar = FindAnyObjectByType<HotbarManager>();
        if (hotbar == null || !hotbar.CanAddItem(item, quantity))
        {
            Debug.Log("Túi đồ đã đầy, không thể mua thêm!");
            return false;
        }

        if (!eco.SpendGold(totalCost))
            return false;

        if (!hotbar.AddItem(item, quantity))
        {
            eco.AddGold(totalCost);
            return false;
        }

        Debug.Log($"Đã mua x{quantity} {item.itemName} với giá {totalCost} Gold!");
        return true;
    }

    public bool TrySellSlot(int slotIndex, int quantity = 1)
    {
        if (!CanSell || quantity <= 0) return false;

        HotbarManager hotbar = FindAnyObjectByType<HotbarManager>();
        if (hotbar == null || slotIndex < 0 || slotIndex >= hotbar.slots.Count) return false;

        InventorySlot slot = hotbar.slots[slotIndex];
        if (slot == null || slot.IsEmpty || slot.item == null) return false;

        int unitPrice = slot.GetUnitSellPrice();
        if (unitPrice <= 0)
        {
            Debug.Log($"{slot.item.itemName} không có giá bán (sellPrice = 0)!");
            return false;
        }

        int sellCount = Mathf.Clamp(quantity, 1, slot.amount);
        int totalEarned = unitPrice * sellCount;
        string soldDisplayName = slot.GetDisplayName();

        if (!hotbar.ConsumeSlotAt(slotIndex, sellCount))
            return false;

        EconomyManager eco = EconomyManager.Instance != null ? EconomyManager.Instance : FindAnyObjectByType<EconomyManager>();
        if (eco != null)
            eco.AddGold(totalEarned);

        Debug.Log($"Đã bán x{sellCount} {soldDisplayName} thu về {totalEarned} Gold!");
        return true;
    }

    private void FindPlayer()
    {
        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null)
        {
            player = playerObj.transform;
            return;
        }

        PlayerFarming pf = FindAnyObjectByType<PlayerFarming>();
        if (pf != null)
            player = pf.transform;
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.85f, 0.2f, 0.75f);
        Gizmos.DrawWireSphere(transform.position, interactRadius);
    }
}
