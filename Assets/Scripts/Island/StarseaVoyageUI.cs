using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Giao diện Du Hành Biển Sao (mở bằng phím F khi đứng cạnh Con Thuyền Sao ở Cầu Cảng):
/// - Khi ở Đảo Nhà: Chọn 1 trong 3 Tiểu Đảo Hoang ngẫu nhiên để ra khơi hoặc bấm Dò Tìm Đảo Mới
/// - Khi ở Tiểu Đảo Hoang: Hiển thị nút Quay Về Đảo Nhà + Banner HUD góc trên.
/// </summary>
public class StarseaVoyageUI : MonoBehaviour
{
    public static StarseaVoyageUI Instance { get; private set; }

    [Header("Panel chính")]
    public GameObject voyagePanel;
    public TMP_Text headerText;
    public TMP_Text subtitleText;
    public Transform destinationListContainer;
    public Button rerollButton;
    public Button returnHomeButton;
    public Button closeButton;

    [Header("Banner nhỏ khi đang ở Tiểu Đảo Hoang")]
    public GameObject wildIsletBanner;
    public TMP_Text wildIsletBannerText;

    public bool IsOpen { get; private set; }

    private CameraFollow cachedCamera;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }
        Instance = this;

        if (rerollButton != null)
        {
            rerollButton.onClick.RemoveAllListeners();
            rerollButton.onClick.AddListener(() =>
            {
                AudioManager.Play(SoundId.UIClick, 0.7f, 0.03f);
                if (StarseaVoyageManager.Instance != null)
                {
                    StarseaVoyageManager.Instance.RollChartedDestinations();
                    RefreshUI();
                }
            });
        }

        if (returnHomeButton != null)
        {
            returnHomeButton.onClick.RemoveAllListeners();
            returnHomeButton.onClick.AddListener(() =>
            {
                CloseVoyage();
                if (StarseaVoyageManager.Instance != null)
                    StarseaVoyageManager.Instance.ReturnToHomeIsland();
            });
        }

        if (closeButton != null)
        {
            closeButton.onClick.RemoveAllListeners();
            closeButton.onClick.AddListener(CloseVoyage);
        }

        if (voyagePanel != null) voyagePanel.SetActive(false);
        if (wildIsletBanner != null) wildIsletBanner.SetActive(false);
    }

    void OnEnable()
    {
        StarseaDockInteract.OnAnyBoatInteractRequested += OpenVoyage;
        if (StarseaVoyageManager.Instance != null)
            StarseaVoyageManager.Instance.OnVoyageStateChanged += RefreshBanner;
    }

    void Start()
    {
        if (StarseaVoyageManager.Instance != null)
        {
            StarseaVoyageManager.Instance.OnVoyageStateChanged -= RefreshBanner;
            StarseaVoyageManager.Instance.OnVoyageStateChanged += RefreshBanner;
        }
        RefreshBanner();
    }

    void OnDisable()
    {
        StarseaDockInteract.OnAnyBoatInteractRequested -= OpenVoyage;
        if (StarseaVoyageManager.Instance != null)
            StarseaVoyageManager.Instance.OnVoyageStateChanged -= RefreshBanner;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    void Update()
    {
        if (!IsOpen) return;
        if (Input.GetKeyDown(KeyCode.Escape))
            CloseVoyage();
    }

    public void OpenVoyage()
    {
        if (GameStateManager.Instance != null)
            GameStateManager.Instance.CloseAllGameplayWindows();

        IsOpen = true;
        if (voyagePanel != null) voyagePanel.SetActive(true);

        if (cachedCamera == null) cachedCamera = FindAnyObjectByType<CameraFollow>();
        if (cachedCamera != null) cachedCamera.IsCameraPaused = true;
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;

        AudioManager.Play(SoundId.UIOpen, 0.7f, 0.02f);
        RefreshUI();
    }

    public void CloseVoyage()
    {
        if (!IsOpen) return;
        IsOpen = false;
        if (voyagePanel != null) voyagePanel.SetActive(false);

        if (cachedCamera == null) cachedCamera = FindAnyObjectByType<CameraFollow>();
        if (cachedCamera != null) cachedCamera.IsCameraPaused = false;
        Cursor.visible = false;
        Cursor.lockState = CursorLockMode.Locked;

        AudioManager.Play(SoundId.UIClose, 0.65f, 0.02f);
    }

    private void RefreshBanner()
    {
        if (wildIsletBanner == null) return;
        bool onWild = StarseaVoyageManager.Instance != null && StarseaVoyageManager.Instance.IsOnWildIslet;
        wildIsletBanner.SetActive(onWild);

        if (onWild && wildIsletBannerText != null && StarseaVoyageManager.Instance.ActiveIsletProfile != null)
        {
            IslandProfile p = StarseaVoyageManager.Instance.ActiveIsletProfile;
            wildIsletBannerText.text = $"★ ĐANG THÁM HIỂM: {p.islandName} (Seed #{p.islandSeed})  |  Đến Thuyền nhấn [F] về Đảo Nhà";
        }
    }

    private void RefreshUI()
    {
        RefreshBanner();
        if (!IsOpen || StarseaVoyageManager.Instance == null || destinationListContainer == null) return;

        StarseaVoyageManager mgr = StarseaVoyageManager.Instance;
        bool onWild = mgr.IsOnWildIslet;

        if (headerText != null)
            headerText.text = onWild ? "CẬP BẾN TIỂU ĐẢO HOANG" : "DU HÀNH BIỂN SAO (STARSEA VOYAGE)";

        if (subtitleText != null)
        {
            subtitleText.text = onWild
                ? "Bạn có thể quay về Đảo Nhà bất cứ lúc nào (giữ nguyên 100% chiến lợi phẩm & ruộng vườn ở nhà) hoặc đi tiếp sang đảo khác!"
                : "Chọn 1 Tiểu Đảo Hoang ngẫu nhiên để ra khơi săn Rương Kho Báu, Quặng hiếm & Sinh vật Ánh Sao!";
        }

        if (returnHomeButton != null)
            returnHomeButton.gameObject.SetActive(onWild);

        for (int i = destinationListContainer.childCount - 1; i >= 0; i--)
            Destroy(destinationListContainer.GetChild(i).gameObject);

        for (int i = 0; i < mgr.chartedDestinations.Count; i++)
        {
            StarseaDestination d = mgr.chartedDestinations[i];
            if (d == null) continue;
            CreateDestinationRow(d);
        }
    }

    private void CreateDestinationRow(StarseaDestination dest)
    {
        GameObject row = new GameObject($"Islet_{dest.seed}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        row.transform.SetParent(destinationListContainer, false);
        PastelSprites.ApplySliced(row.GetComponent<Image>(), PastelSprites.Card20, PastelPalette.GlassStarseaRow);

        LayoutElement le = row.AddComponent<LayoutElement>();
        le.preferredHeight = 96f;
        le.minHeight = 96f;

        HorizontalLayoutGroup hlg = row.AddComponent<HorizontalLayoutGroup>();
        hlg.padding = new RectOffset(18, 18, 12, 12);
        hlg.spacing = 16f;
        hlg.childAlignment = TextAnchor.MiddleLeft;
        hlg.childControlWidth = true;
        hlg.childControlHeight = true;
        hlg.childForceExpandWidth = false;

        // Quả cầu hành tinh mini phát sáng theo Quần xã (giống bản mẫu HTML!)
        GameObject orb = new GameObject("PlanetOrb", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        orb.transform.SetParent(row.transform, false);
        Image orbImg = orb.GetComponent<Image>();
        if (PastelSprites.Circle != null) orbImg.sprite = PastelSprites.Circle;
        orbImg.color = PastelPalette.GetBiomeAccent(dest.biome);
        LayoutElement ole = orb.AddComponent<LayoutElement>();
        ole.preferredWidth = 54f;
        ole.minWidth = 54f;
        ole.preferredHeight = 54f;

        GameObject txtGo = new GameObject("Info", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        txtGo.transform.SetParent(row.transform, false);
        TextMeshProUGUI tmp = txtGo.GetComponent<TextMeshProUGUI>();
        tmp.text =
            $"<b>{dest.isletName}</b>   <color=#FFC857>[{IslandProfile.GetBiomeDisplayName(dest.biome)} • #{dest.seed}]</color>\n" +
            $"<size=85%><color=#E8EEFF>{dest.highlightNote}</color></size>";
        tmp.fontSize = 19f;
        tmp.color = Color.white;
        tmp.richText = true;
        tmp.alignment = TextAlignmentOptions.MidlineLeft;
        tmp.textWrappingMode = TextWrappingModes.Normal;
        txtGo.AddComponent<LayoutElement>().flexibleWidth = 1f;

        GameObject btnGo = new GameObject("Btn_Sail", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        btnGo.transform.SetParent(row.transform, false);
        PastelSprites.ApplySliced(btnGo.GetComponent<Image>(), PastelSprites.Pill, PastelPalette.Honey);
        btnGo.AddComponent<PastelBouncyButton>();
        LayoutElement ble = btnGo.AddComponent<LayoutElement>();
        ble.preferredWidth = 148f;
        ble.minWidth = 148f;
        ble.preferredHeight = 46f;

        GameObject btxtGo = new GameObject("Text", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        btxtGo.transform.SetParent(btnGo.transform, false);
        TextMeshProUGUI btmp = btxtGo.GetComponent<TextMeshProUGUI>();
        btmp.text = "<b>Ra Khơi ★</b>";
        btmp.fontSize = 18f;
        btmp.color = PastelPalette.Ink;
        btmp.alignment = TextAlignmentOptions.Center;
        btmp.rectTransform.anchorMin = Vector2.zero;
        btmp.rectTransform.anchorMax = Vector2.one;
        btmp.rectTransform.offsetMin = Vector2.zero;
        btmp.rectTransform.offsetMax = Vector2.zero;

        StarseaDestination captured = dest;
        btnGo.GetComponent<Button>().onClick.AddListener(() =>
        {
            CloseVoyage();
            if (StarseaVoyageManager.Instance != null)
                StarseaVoyageManager.Instance.SailToWildIslet(captured);
        });
    }
}
