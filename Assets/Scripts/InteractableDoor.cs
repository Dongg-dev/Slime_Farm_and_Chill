using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class InteractableDoor : MonoBehaviour
{
    [Header("Cấu hình Cửa")]
    public Transform doorHingePivot;
    public float openAngleY = 90f;
    [Min(1f)]
    public float rotateSpeed = 7f;
    public bool isOpen = false;

    [Header("Tương tác với người chơi")]
    [Min(0.5f)]
    public float interactRadius = 2.8f;
    public KeyCode interactKey = KeyCode.F;
    public GameObject interactPromptUI;

    private Transform player;
    private HotbarManager hotbar;
    private Quaternion closedLocalRotation = Quaternion.identity;
    private bool hasCapturedRotation = false;
    private TMP_Text promptText;

    void Awake()
    {
        ResolvePivot();
    }

    void Start()
    {
        ResolvePivot();
        ResolvePlayer();
        EnsurePromptUI();
        if (interactPromptUI != null)
            interactPromptUI.SetActive(false);
    }

    void Update()
    {
        if (doorHingePivot != null && hasCapturedRotation)
        {
            Quaternion targetRot = isOpen
                ? closedLocalRotation * Quaternion.Euler(0f, openAngleY, 0f)
                : closedLocalRotation;
            doorHingePivot.localRotation = Quaternion.Slerp(doorHingePivot.localRotation, targetRot, Time.deltaTime * rotateSpeed);
        }

        ResolvePlayer();
        if (player == null) return;

        bool blocked = IsBlockedByOtherSystems();
        bool inRange = Vector3.Distance(transform.position, player.position) <= interactRadius;

        if (interactPromptUI != null)
        {
            bool show = inRange && !blocked;
            if (interactPromptUI.activeSelf != show)
                interactPromptUI.SetActive(show);

            if (show)
            {
                if (promptText != null)
                    promptText.text = isOpen ? $"Nhấn [{interactKey}] để Đóng Cửa" : $"Nhấn [{interactKey}] để Mở Cửa";
                if (Camera.main != null)
                    interactPromptUI.transform.forward = Camera.main.transform.forward;
            }
        }

        if (inRange && !blocked && Input.GetKeyDown(interactKey))
        {
            ToggleDoor();
        }
    }

    public void ToggleDoor()
    {
        isOpen = !isOpen;
    }

    private void ResolvePivot()
    {
        if (doorHingePivot == null)
            doorHingePivot = transform.Find("DoorHingePivot");

        if (doorHingePivot != null && !hasCapturedRotation)
        {
            closedLocalRotation = doorHingePivot.localRotation;
            hasCapturedRotation = true;
        }
    }

    private void EnsurePromptUI()
    {
        if (interactPromptUI != null)
        {
            promptText = interactPromptUI.GetComponentInChildren<TMP_Text>(true);
            return;
        }

        Transform existing = transform.Find("DoorPromptCanvas");
        if (existing != null)
        {
            interactPromptUI = existing.gameObject;
            promptText = interactPromptUI.GetComponentInChildren<TMP_Text>(true);
            return;
        }

        GameObject canvasObj = new GameObject("DoorPromptCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        canvasObj.transform.SetParent(transform, false);
        canvasObj.transform.localPosition = new Vector3(0f, 1.55f, 0f);
        canvasObj.transform.localScale = Vector3.one * 0.01f;

        RectTransform canvasRect = canvasObj.GetComponent<RectTransform>();
        canvasRect.sizeDelta = new Vector2(300f, 54f);
        canvasObj.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;

        GameObject bgObj = new GameObject("Bg", typeof(RectTransform), typeof(Image));
        bgObj.transform.SetParent(canvasObj.transform, false);
        RectTransform bgRect = bgObj.GetComponent<RectTransform>();
        bgRect.anchorMin = Vector2.zero;
        bgRect.anchorMax = Vector2.one;
        bgRect.offsetMin = Vector2.zero;
        bgRect.offsetMax = Vector2.zero;
        Image bgImg = bgObj.GetComponent<Image>();
        bgImg.color = new Color(0.08f, 0.10f, 0.14f, 0.86f);
        bgImg.raycastTarget = false;

        GameObject txtObj = new GameObject("PromptText", typeof(RectTransform), typeof(TextMeshProUGUI));
        txtObj.transform.SetParent(bgObj.transform, false);
        RectTransform txtRect = txtObj.GetComponent<RectTransform>();
        txtRect.anchorMin = Vector2.zero;
        txtRect.anchorMax = Vector2.one;
        txtRect.offsetMin = new Vector2(8f, 4f);
        txtRect.offsetMax = new Vector2(-8f, -4f);

        TextMeshProUGUI tmp = txtObj.GetComponent<TextMeshProUGUI>();
        tmp.text = $"Nhấn [{interactKey}] để Mở Cửa";
        tmp.fontSize = 19f;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = Color.white;
        tmp.raycastTarget = false;

        promptText = tmp;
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

    private void ResolvePlayer()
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
