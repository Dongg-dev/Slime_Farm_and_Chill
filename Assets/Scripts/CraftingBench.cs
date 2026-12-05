using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class CraftingBench : MonoBehaviour
{
    public static CraftingBench ActiveBench { get; private set; }
    public static event Action<CraftingBench> OnAnyBenchOpenRequested;
    public static event Action<CraftingBench> OnAnyBenchClosed;

    [Header("Cấu hình Bàn Chế Tạo")]
    public string stationTitle = "Bàn Chế Tạo";
    public List<CraftingRecipe> recipes = new List<CraftingRecipe>();

    [Header("Tương tác với người chơi")]
    [Min(0.5f)]
    public float interactRadius = 3.2f;
    public KeyCode interactKey = KeyCode.F;
    public GameObject interactPromptUI;
    public string promptMessage = "Nhấn [F] để Chế Tạo";

    public bool IsBenchOpen => ActiveBench == this;
    public bool IsPlayerInRange { get; private set; }

    private Transform player;
    private HotbarManager hotbar;

    void Start()
    {
        FindDependencies();
        EnsurePromptUI();
        if (interactPromptUI != null)
            interactPromptUI.SetActive(false);
    }

    void OnDisable()
    {
        if (ActiveBench == this)
            CloseBench();
    }

    void Update()
    {
        FindDependencies();
        if (player == null) return;

        bool blocked = IsBlockedByOtherSystems();
        bool inRange = Vector3.Distance(transform.position, player.position) <= interactRadius;
        IsPlayerInRange = inRange;

        if (interactPromptUI != null)
        {
            bool showPrompt = inRange && !blocked;
            if (interactPromptUI.activeSelf != showPrompt)
                interactPromptUI.SetActive(showPrompt);
            if (showPrompt && Camera.main != null)
                interactPromptUI.transform.forward = Camera.main.transform.forward;
        }

        if (inRange && !blocked && Input.GetKeyDown(interactKey))
        {
            OpenBench();
        }
    }

    public string GetDefaultPromptText()
    {
        return !string.IsNullOrWhiteSpace(promptMessage)
            ? promptMessage
            : $"Nhấn [{interactKey}] để Mở {stationTitle}";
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

        Transform existingChild = transform.Find("CraftingPromptCanvas");
        if (existingChild != null)
        {
            interactPromptUI = existingChild.gameObject;
            TMP_Text existingTxt = interactPromptUI.GetComponentInChildren<TMP_Text>(true);
            if (existingTxt != null)
                existingTxt.text = GetDefaultPromptText();
            return;
        }

        GameObject canvasObj = new GameObject("CraftingPromptCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        canvasObj.transform.SetParent(transform, false);
        canvasObj.transform.localPosition = new Vector3(0f, 1.55f, 0f);
        canvasObj.transform.localScale = Vector3.one * 0.01f;

        RectTransform canvasRect = canvasObj.GetComponent<RectTransform>();
        canvasRect.sizeDelta = new Vector2(360f, 62f);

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
        bgImg.color = new Color(0.09f, 0.11f, 0.15f, 0.88f);
        bgImg.raycastTarget = false;

        GameObject txtObj = new GameObject("PromptText", typeof(RectTransform), typeof(TextMeshProUGUI));
        txtObj.transform.SetParent(bgObj.transform, false);
        RectTransform txtRect = txtObj.GetComponent<RectTransform>();
        txtRect.anchorMin = Vector2.zero;
        txtRect.anchorMax = Vector2.one;
        txtRect.offsetMin = new Vector2(10f, 4f);
        txtRect.offsetMax = new Vector2(-10f, -4f);

        TextMeshProUGUI tmp = txtObj.GetComponent<TextMeshProUGUI>();
        tmp.text = GetDefaultPromptText();
        tmp.fontSize = 21f;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = new Color(0.55f, 0.94f, 0.65f, 1f);
        tmp.raycastTarget = false;

        interactPromptUI = canvasObj;
    }

    public void OpenBench()
    {
        ActiveBench = this;
        OnAnyBenchOpenRequested?.Invoke(this);
    }

    public void CloseBench()
    {
        if (ActiveBench == this)
            ActiveBench = null;
        OnAnyBenchClosed?.Invoke(this);
    }

    private bool IsBlockedByOtherSystems()
    {
        if (TimeManager.Instance != null && TimeManager.Instance.IsSleeping) return true;
        if (PlayerFishing.IsAnyFishingActive) return true;
        if (CraftingUIController.Instance != null && CraftingUIController.Instance.IsOpen) return true;
        if (ChestUIController.Instance != null && ChestUIController.Instance.IsOpen) return true;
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
            GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
            if (playerObj != null) player = playerObj.transform;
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
