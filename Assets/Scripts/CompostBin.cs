using TMPro;
using UnityEngine;
using UnityEngine.UI;

public enum CompostState
{
    Collecting,
    Composting,
    Ready
}

public class CompostBin : MonoBehaviour
{
    [Header("Tham chiếu hệ thống & Vật phẩm")]
    public HotbarManager hotbar;
    public ItemData slimeGelItem;
    public ItemData basicFertilizerItem;
    public ItemData mutationFertilizerItem;

    [Header("Cấu hình Ủ Phân")]
    [Min(1)]
    public int pointsRequired = 100;
    [Min(1)]
    public int produceBasePoints = 25;
    [Min(1)]
    public int slimeGelPoints = 25;
    [Min(1f)]
    public float compostDuration = 60f;
    [Min(1)]
    public int minOutputAmount = 2;
    [Min(1)]
    public int maxOutputAmount = 3;

    [Header("Tương tác & Trạng thái")]
    [Min(0.5f)]
    public float interactRadius = 3f;
    [Min(1f)]
    public float statusVisibleRadius = 8f;
    public KeyCode interactKey = KeyCode.F;

    [SerializeField] private int organicPoints = 0;
    [SerializeField] private bool hasMutagen = false;

    [Header("Hiển thị 3D & UI (tự tạo nếu trống)")]
    public GameObject statusCanvasRoot;
    public TMP_Text statusText;
    public Image progressFillImage;
    public Renderer compostFillRenderer;
    public Transform compostFillTransform;

    public CompostState CurrentState { get; private set; } = CompostState.Collecting;
    public int OrganicPoints => organicPoints;
    public bool HasMutagen => hasMutagen;
    public float RemainingCompostTime => remainingCompostTime;

    private float remainingCompostTime = 0f;
    private Transform player;
    private Material runtimeFillMat;
    private static Sprite cachedWhiteSprite;

    void Awake()
    {
        ResolveDependencies();
        EnsureStatusUI();
        UpdateVisualFill();
        RefreshStatusUI(true);
    }

    void OnDestroy()
    {
        if (runtimeFillMat != null)
            Destroy(runtimeFillMat);
    }

    void Update()
    {
        ResolveDependencies();

        if (CurrentState == CompostState.Composting)
        {
            remainingCompostTime -= Time.deltaTime;
            if (remainingCompostTime <= 0f)
            {
                remainingCompostTime = 0f;
                CurrentState = CompostState.Ready;
                Debug.Log($"Thùng Ủ Phân đã ủ xong! ({(hasMutagen ? "Phân Đột Biến" : "Phân Hữu Cơ")})");
            }
        }

        float dist = player != null ? Vector3.Distance(transform.position, player.position) : float.MaxValue;
        bool inInteractRange = dist <= interactRadius;
        bool showUI = (player != null && dist <= statusVisibleRadius) || CurrentState != CompostState.Collecting;

        if (statusCanvasRoot != null)
        {
            if (statusCanvasRoot.activeSelf != showUI)
                statusCanvasRoot.SetActive(showUI);
            if (showUI)
                RefreshStatusUI(false);
        }

        if (inInteractRange && !IsInputBlocked() && Input.GetKeyDown(interactKey))
        {
            HandleInteract();
        }
    }

    void LateUpdate()
    {
        if (statusCanvasRoot != null && statusCanvasRoot.activeSelf && Camera.main != null)
            statusCanvasRoot.transform.forward = Camera.main.transform.forward;
    }

    public void EnsureStatusUI()
    {
        if (statusCanvasRoot != null && statusText != null && progressFillImage != null)
            return;

        Transform existing = transform.Find("CompostStatusCanvas");
        if (existing != null)
            statusCanvasRoot = existing.gameObject;

        if (statusCanvasRoot == null)
        {
            statusCanvasRoot = new GameObject("CompostStatusCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            statusCanvasRoot.transform.SetParent(transform, false);
            statusCanvasRoot.transform.localPosition = new Vector3(0f, 1.95f, 0f);
            statusCanvasRoot.transform.localScale = Vector3.one * 0.01f;
        }

        RectTransform rootRect = statusCanvasRoot.GetComponent<RectTransform>();
        rootRect.sizeDelta = new Vector2(360f, 88f);

        Canvas canvas = statusCanvasRoot.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        if (canvas.worldCamera == null && Camera.main != null)
            canvas.worldCamera = Camera.main;

        Transform panelTr = statusCanvasRoot.transform.Find("Panel");
        GameObject panelObj = panelTr != null ? panelTr.gameObject : null;
        if (panelObj == null)
        {
            panelObj = new GameObject("Panel", typeof(RectTransform), typeof(Image));
            panelObj.transform.SetParent(statusCanvasRoot.transform, false);
            RectTransform pr = panelObj.GetComponent<RectTransform>();
            pr.anchorMin = Vector2.zero;
            pr.anchorMax = Vector2.one;
            pr.offsetMin = Vector2.zero;
            pr.offsetMax = Vector2.zero;

            Image bg = panelObj.GetComponent<Image>();
            bg.sprite = GetWhiteSprite();
            bg.color = new Color(0.08f, 0.10f, 0.12f, 0.86f);
            bg.raycastTarget = false;
        }

        Transform textTr = panelObj.transform.Find("StatusText");
        if (textTr == null)
        {
            GameObject textObj = new GameObject("StatusText", typeof(RectTransform), typeof(TextMeshProUGUI));
            textObj.transform.SetParent(panelObj.transform, false);
            RectTransform tr = textObj.GetComponent<RectTransform>();
            tr.anchorMin = new Vector2(0f, 0.34f);
            tr.anchorMax = Vector2.one;
            tr.offsetMin = new Vector2(12f, 2f);
            tr.offsetMax = new Vector2(-12f, -6f);

            TextMeshProUGUI tmp = textObj.GetComponent<TextMeshProUGUI>();
            tmp.fontSize = 20f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = Color.white;
            tmp.raycastTarget = false;
            statusText = tmp;
        }
        else
        {
            statusText = textTr.GetComponent<TMP_Text>();
        }

        Transform barBgTr = panelObj.transform.Find("ProgressBg");
        GameObject barBgObj = barBgTr != null ? barBgTr.gameObject : null;
        if (barBgObj == null)
        {
            barBgObj = new GameObject("ProgressBg", typeof(RectTransform), typeof(Image));
            barBgObj.transform.SetParent(panelObj.transform, false);
            RectTransform bbr = barBgObj.GetComponent<RectTransform>();
            bbr.anchorMin = new Vector2(0.06f, 0.10f);
            bbr.anchorMax = new Vector2(0.94f, 0.28f);
            bbr.offsetMin = Vector2.zero;
            bbr.offsetMax = Vector2.zero;

            Image bbg = barBgObj.GetComponent<Image>();
            bbg.sprite = GetWhiteSprite();
            bbg.color = new Color(0.18f, 0.20f, 0.22f, 1f);
            bbg.raycastTarget = false;
        }

        Transform fillTr = barBgObj.transform.Find("Fill");
        if (fillTr == null)
        {
            GameObject fillObj = new GameObject("Fill", typeof(RectTransform), typeof(Image));
            fillObj.transform.SetParent(barBgObj.transform, false);
            RectTransform fr = fillObj.GetComponent<RectTransform>();
            fr.anchorMin = Vector2.zero;
            fr.anchorMax = Vector2.one;
            fr.offsetMin = new Vector2(2f, 2f);
            fr.offsetMax = new Vector2(-2f, -2f);

            Image fi = fillObj.GetComponent<Image>();
            fi.sprite = GetWhiteSprite();
            fi.type = Image.Type.Filled;
            fi.fillMethod = Image.FillMethod.Horizontal;
            fi.fillOrigin = (int)Image.OriginHorizontal.Left;
            fi.fillAmount = 0f;
            fi.color = new Color(0.32f, 0.85f, 0.35f, 1f);
            fi.raycastTarget = false;
            progressFillImage = fi;
        }
        else
        {
            progressFillImage = fillTr.GetComponent<Image>();
            if (progressFillImage != null && progressFillImage.sprite == null)
                progressFillImage.sprite = GetWhiteSprite();
        }
    }

    private void HandleInteract()
    {
        if (CurrentState == CompostState.Composting)
        {
            NotifyPlayer($"Thùng đang ủ phân, còn {Mathf.CeilToInt(remainingCompostTime)} giây nữa!");
            return;
        }

        if (CurrentState == CompostState.Ready)
        {
            TryHarvestFertilizer();
            return;
        }

        TryInsertHeldItem();
    }

    private void TryInsertHeldItem()
    {
        if (hotbar == null) return;
        InventorySlot heldSlot = hotbar.CurrentSlot;
        ItemData heldItem = hotbar.CurrentItem;

        if (heldSlot == null || heldItem == null)
        {
            NotifyPlayer("Hãy cầm Nông sản hoặc Nhựa Slime trên tay để bỏ vào Thùng Ủ Phân!");
            return;
        }

        bool isSlimeGel = IsSlimeGelItem(heldItem);
        bool isProduce = !isSlimeGel && IsCompostableProduce(heldItem);

        if (!isSlimeGel && !isProduce)
        {
            NotifyPlayer($"{heldItem.itemName} không thể ủ phân (hãy dùng Nông sản hoặc Nhựa Slime)!");
            return;
        }

        int pointsGain = isSlimeGel
            ? slimeGelPoints
            : (heldSlot.HasMutation ? produceBasePoints + 15 : produceBasePoints);

        if (!hotbar.ConsumeSlotAt(hotbar.selectedIndex, 1))
            return;

        if (isSlimeGel)
            hasMutagen = true;

        organicPoints = Mathf.Min(pointsRequired, organicPoints + pointsGain);
        UpdateVisualFill();

        Debug.Log($"Đã bỏ {heldItem.itemName} vào Thùng Ủ Phân (+{pointsGain} điểm -> {organicPoints}/{pointsRequired}, Mutagen={hasMutagen}).");

        if (organicPoints >= pointsRequired)
        {
            CurrentState = CompostState.Composting;
            remainingCompostTime = Mathf.Max(1f, compostDuration);
            Debug.Log($"Thùng Ủ Phân đủ {pointsRequired} điểm, bắt đầu ủ trong {compostDuration:0.#} giây!");
        }

        RefreshStatusUI(true);
    }

    private void TryHarvestFertilizer()
    {
        if (hotbar == null) return;

        ItemData rewardItem = (hasMutagen && mutationFertilizerItem != null)
            ? mutationFertilizerItem
            : basicFertilizerItem;

        if (rewardItem == null)
        {
            Debug.LogWarning("CompostBin chưa được gán basicFertilizerItem hoặc mutationFertilizerItem!");
            return;
        }

        int minAmt = Mathf.Min(Mathf.Max(1, minOutputAmount), Mathf.Max(1, maxOutputAmount));
        int maxAmt = Mathf.Max(Mathf.Max(1, minOutputAmount), Mathf.Max(1, maxOutputAmount));
        int outputAmount = Random.Range(minAmt, maxAmt + 1);

        if (!hotbar.AddItem(rewardItem, outputAmount))
        {
            NotifyPlayer("Túi đồ đã đầy, không thể thu hoạch phân bón!");
            return;
        }

        Debug.Log($"Đã thu hoạch +{outputAmount} {rewardItem.itemName} từ Thùng Ủ Phân!");
        organicPoints = 0;
        hasMutagen = false;
        remainingCompostTime = 0f;
        CurrentState = CompostState.Collecting;

        UpdateVisualFill();
        RefreshStatusUI(true);
    }

    public bool IsSlimeGelItem(ItemData item)
    {
        if (item == null) return false;
        if (slimeGelItem != null && item == slimeGelItem) return true;

        string n = (item.itemName ?? string.Empty).ToLowerInvariant();
        string assetName = (item.name ?? string.Empty).ToLowerInvariant();
        return n.Contains("slime") || assetName.Contains("slimegel");
    }

    public bool IsCompostableProduce(ItemData item)
    {
        if (item == null) return false;
        if (item.toolType != ToolType.Hand) return false;
        return item.isConsumable || item.GetBaseHealAmount() > 0f || item.GetBaseStaminaRestoreAmount() > 0f;
    }

    private void RefreshStatusUI(bool force)
    {
        if (statusText == null && progressFillImage == null) return;

        Color mutagenColor = new Color(0.76f, 0.34f, 0.96f, 1f);
        Color organicColor = new Color(0.32f, 0.85f, 0.35f, 1f);
        Color readyColor = hasMutagen ? mutagenColor : new Color(0.25f, 0.95f, 0.55f, 1f);

        if (CurrentState == CompostState.Collecting)
        {
            float pct = Mathf.Clamp01((float)organicPoints / Mathf.Max(1, pointsRequired));
            if (progressFillImage != null)
            {
                progressFillImage.fillAmount = pct;
                progressFillImage.color = hasMutagen ? mutagenColor : organicColor;
            }

            if (statusText != null)
            {
                string tag = hasMutagen ? " <color=#D67BFF>[Xúc tác Slime]</color>" : string.Empty;
                ItemData held = hotbar != null ? hotbar.CurrentItem : null;
                string hint = (held != null && (IsSlimeGelItem(held) || IsCompostableProduce(held)))
                    ? $"\n[{interactKey}] Bỏ {held.itemName}"
                    : $"\nCầm Nông sản/Nhựa Slime [{interactKey}]";
                statusText.text = $"Ủ Phân: {organicPoints}/{pointsRequired}{tag}{hint}";
            }
        }
        else if (CurrentState == CompostState.Composting)
        {
            float elapsedRatio = 1f - Mathf.Clamp01(remainingCompostTime / Mathf.Max(1f, compostDuration));
            if (progressFillImage != null)
            {
                progressFillImage.fillAmount = elapsedRatio;
                progressFillImage.color = hasMutagen ? mutagenColor : new Color(0.95f, 0.72f, 0.22f, 1f);
            }

            if (statusText != null)
            {
                string productName = hasMutagen ? "Phân Đột Biến" : "Phân Hữu Cơ";
                statusText.text = $"Đang ủ {productName}...\nCòn {Mathf.CeilToInt(remainingCompostTime)}s ({Mathf.RoundToInt(elapsedRatio * 100f)}%)";
            }
        }
        else
        {
            if (progressFillImage != null)
            {
                progressFillImage.fillAmount = 1f;
                progressFillImage.color = readyColor;
            }

            if (statusText != null)
            {
                string productName = hasMutagen ? "Phân Đột Biến" : "Phân Hữu Cơ";
                statusText.text = $"Đã ủ xong {productName}!\nNhấn [{interactKey}] để thu hoạch ({minOutputAmount}-{maxOutputAmount} túi)";
            }
        }
    }

    private void UpdateVisualFill()
    {
        float ratio = CurrentState == CompostState.Collecting
            ? Mathf.Clamp01((float)organicPoints / Mathf.Max(1, pointsRequired))
            : 1f;

        if (compostFillTransform != null)
        {
            Vector3 lp = compostFillTransform.localPosition;
            Vector3 ls = compostFillTransform.localScale;
            float height = Mathf.Lerp(0.05f, 0.65f, ratio);
            ls.y = height;
            lp.y = 0.12f + height * 0.5f;
            compostFillTransform.localScale = ls;
            compostFillTransform.localPosition = lp;
        }

        if (compostFillRenderer != null)
        {
            if (runtimeFillMat == null)
            {
                Shader s = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                if (s != null)
                {
                    runtimeFillMat = new Material(s);
                    compostFillRenderer.sharedMaterial = runtimeFillMat;
                }
            }

            if (runtimeFillMat != null)
            {
                Color c = CurrentState == CompostState.Ready
                    ? (hasMutagen ? new Color(0.55f, 0.22f, 0.75f, 1f) : new Color(0.24f, 0.45f, 0.18f, 1f))
                    : (hasMutagen ? new Color(0.36f, 0.24f, 0.48f, 1f) : new Color(0.28f, 0.19f, 0.10f, 1f));
                if (runtimeFillMat.HasProperty("_BaseColor")) runtimeFillMat.SetColor("_BaseColor", c);
                if (runtimeFillMat.HasProperty("_Color")) runtimeFillMat.SetColor("_Color", c);
            }
        }
    }

    private bool IsInputBlocked()
    {
        if (TimeManager.Instance != null && TimeManager.Instance.IsSleeping)
            return true;

        if (hotbar != null)
        {
            if (hotbar.IsInventoryOpen) return true;
            if (hotbar.inventoryController != null && hotbar.inventoryController.IsOpen) return true;
        }

        if (ShopUIController.Instance != null && ShopUIController.Instance.IsOpen)
            return true;

        if (ForgeUIController.Instance != null && ForgeUIController.Instance.IsOpen)
            return true;
        if (CraftingUIController.Instance != null && CraftingUIController.Instance.IsOpen)
            return true;
        if (ChestUIController.Instance != null && ChestUIController.Instance.IsOpen)
            return true;

        if (BlacksmithAnvil.AnyMinigameActive || (BlacksmithUIController.Instance != null && BlacksmithUIController.Instance.IsOpen))
            return true;

        return false;
    }

    private void ResolveDependencies()
    {
        if (player == null)
        {
            GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
            if (playerObj != null) player = playerObj.transform;
        }
        if (hotbar == null)
            hotbar = FindAnyObjectByType<HotbarManager>();
    }

    private void NotifyPlayer(string msg)
    {
        Debug.Log(msg);
        PlayerStats stats = PlayerStats.Instance != null ? PlayerStats.Instance : FindAnyObjectByType<PlayerStats>();
        if (stats != null)
            stats.NotifyWarning(msg);
    }

    private static Sprite GetWhiteSprite()
    {
        if (cachedWhiteSprite == null)
        {
            Texture2D tex = Texture2D.whiteTexture;
            cachedWhiteSprite = Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height), new Vector2(0.5f, 0.5f));
        }
        return cachedWhiteSprite;
    }
}
