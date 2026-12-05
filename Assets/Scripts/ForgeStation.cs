using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ForgeStation : MonoBehaviour
{
    public static ForgeStation ActiveStation { get; private set; }
    public static event Action<ForgeStation> OnAnyForgeOpenRequested;
    public static event Action<ForgeStation> OnAnyForgeClosed;

    [Header("Cấu hình Lò Rèn")]
    public string stationTitle = "Lò Rèn Trang Bị";
    public List<ForgingRecipe> recipes = new List<ForgingRecipe>();

    [Header("Tương tác với người chơi")]
    [Min(0.5f)]
    public float interactRadius = 3.5f;
    public KeyCode interactKey = KeyCode.F;
    public GameObject interactPromptUI;
    public string promptMessage = "Nhấn [F] để Rèn Vũ Khí / Công Cụ";

    public bool IsForgeOpen => ActiveStation == this;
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
        if (ActiveStation == this)
            CloseForge();
    }

    void Update()
    {
        FindDependencies();
        if (player == null) return;
        if (TimeManager.Instance != null && TimeManager.Instance.IsSleeping) return;

        bool forgeOpen = ForgeUIController.Instance != null && ForgeUIController.Instance.IsOpen;
        bool craftingOpen = CraftingUIController.Instance != null && CraftingUIController.Instance.IsOpen;
        bool shopOpen = ShopUIController.Instance != null && ShopUIController.Instance.IsOpen;
        bool invOpen = hotbar != null && (hotbar.IsInventoryOpen || (hotbar.inventoryController != null && hotbar.inventoryController.IsOpen));
        bool blockedByAnvil = BlacksmithAnvil.AnyMinigameActive || (BlacksmithUIController.Instance != null && BlacksmithUIController.Instance.IsOpen);

        bool inRange = Vector3.Distance(transform.position, player.position) <= interactRadius;
        IsPlayerInRange = inRange;

        if (interactPromptUI != null)
        {
            bool showPrompt = inRange && !forgeOpen && !craftingOpen && !shopOpen && !invOpen && !blockedByAnvil;
            if (interactPromptUI.activeSelf != showPrompt)
                interactPromptUI.SetActive(showPrompt);
            if (showPrompt && Camera.main != null)
                interactPromptUI.transform.forward = Camera.main.transform.forward;
        }

        if (inRange && !forgeOpen && !craftingOpen && !shopOpen && !invOpen && !blockedByAnvil && Input.GetKeyDown(interactKey))
        {
            OpenForge();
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

        Transform existingChild = transform.Find("ForgePromptCanvas");
        if (existingChild != null)
        {
            interactPromptUI = existingChild.gameObject;
            TMP_Text existingTxt = interactPromptUI.GetComponentInChildren<TMP_Text>(true);
            if (existingTxt != null)
                existingTxt.text = GetDefaultPromptText();
            return;
        }

        GameObject canvasObj = new GameObject("ForgePromptCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        canvasObj.transform.SetParent(transform, false);
        canvasObj.transform.localPosition = new Vector3(0f, 1.55f, 0f);
        canvasObj.transform.localScale = Vector3.one * 0.01f;

        RectTransform canvasRect = canvasObj.GetComponent<RectTransform>();
        canvasRect.sizeDelta = new Vector2(380f, 64f);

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
        bgImg.color = new Color(0.10f, 0.08f, 0.06f, 0.86f);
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
        tmp.color = new Color(1f, 0.78f, 0.35f, 1f);
        tmp.raycastTarget = false;

        interactPromptUI = canvasObj;
    }

    public void OpenForge()
    {
        ActiveStation = this;
        OnAnyForgeOpenRequested?.Invoke(this);
    }

    public void CloseForge()
    {
        if (ActiveStation == this)
            ActiveStation = null;
        OnAnyForgeClosed?.Invoke(this);
    }

    private void FindDependencies()
    {
        if (player == null)
        {
            GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
            if (playerObj != null) player = playerObj.transform;
        }
        if (hotbar == null)
            hotbar = FindAnyObjectByType<HotbarManager>();
    }
}
