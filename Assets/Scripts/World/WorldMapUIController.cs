using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Minimap Radar gọn nhẹ (góc dưới bên phải) + Bản Đồ Thế Giới Toàn Cảnh (phím M).
/// Tự động quét và đánh dấu vị trí Người chơi, Nhà, Chợ/NPC, Cửa Hang, Bếp Lửa, Trạm Slime, Lò Rèn, Bãi Biển
/// kèm nút Dịch Chuyển Nhanh về Nhà Nông Trại.
/// </summary>
public class WorldMapUIController : MonoBehaviour
{
    public static WorldMapUIController Instance { get; private set; }

    public enum MarkerKind
    {
        Home,
        MarketNPC,
        Cave,
        Blacksmith,
        Cooking,
        SlimeSanctuary,
        Beach
    }

    private class MapMarkerData
    {
        public string label;
        public MarkerKind kind;
        public Transform target;
        public Vector3 fallbackPos;
        public RectTransform miniDot;
        public RectTransform fullDot;

        public Vector3 WorldPos => target != null ? target.position : fallbackPos;
    }

    [Header("Phím mở Bản đồ lớn")]
    public KeyCode toggleMapKey = KeyCode.M;

    [Header("Minimap (Góc dưới phải)")]
    public GameObject minimapRoot;
    public RectTransform minimapArea;
    public RectTransform minimapPlayerArrow;
    public TMP_Text minimapCoordsText;
    [Min(20f)] public float minimapWorldRadius = 65f;

    [Header("Bản đồ Thế giới Toàn cảnh (Phím M)")]
    public GameObject fullMapPanel;
    public RectTransform fullMapArea;
    public RectTransform fullMapPlayerArrow;
    public TMP_Text fullMapHeaderText;
    public Button fastTravelHomeButton;
    public Button closeMapButton;
    [Min(40f)] public float fullMapWorldRadius = 150f;

    public bool IsFullMapOpen { get; private set; }

    private readonly List<MapMarkerData> markers = new List<MapMarkerData>();
    private Transform player;
    private Vector3 mapCenterWorld = Vector3.zero;
    private Vector3 homeTeleportPos = Vector3.zero;
    private bool hasHomeTeleport;
    private CameraFollow cachedCamera;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }
        Instance = this;

        if (closeMapButton != null)
        {
            closeMapButton.onClick.RemoveAllListeners();
            closeMapButton.onClick.AddListener(CloseFullMap);
        }
        if (fastTravelHomeButton != null)
        {
            fastTravelHomeButton.onClick.RemoveAllListeners();
            fastTravelHomeButton.onClick.AddListener(FastTravelHome);
        }
        if (fullMapPanel != null) fullMapPanel.SetActive(false);
    }

    void Start()
    {
        cachedCamera = FindAnyObjectByType<CameraFollow>();
        FindPlayer();
        DiscoverWorldLandmarks();
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    void Update()
    {
        if (player == null) FindPlayer();

        UpdateMinimapVisibility();
        UpdateMarkersRealtime();

        if (GameStateManager.Instance != null)
        {
            if (GameStateManager.Instance.IsPaused || GameStateManager.Instance.IsDaySummaryOpen || GameStateManager.Instance.IsFainted)
                return;
        }
        if (TimeManager.Instance != null && TimeManager.Instance.IsSleeping)
            return;

        if (IsFullMapOpen && Input.GetKeyDown(KeyCode.Escape))
        {
            CloseFullMap();
            return;
        }

        if (Input.GetKeyDown(toggleMapKey))
        {
            if (IsFullMapOpen) CloseFullMap();
            else if (GameStateManager.Instance == null || !GameStateManager.Instance.IsAnyMinigameActive())
                OpenFullMap();
        }
    }

    public void OpenFullMap()
    {
        if (GameStateManager.Instance != null)
            GameStateManager.Instance.CloseAllGameplayWindows();

        IsFullMapOpen = true;
        if (fullMapPanel != null) fullMapPanel.SetActive(true);

        if (cachedCamera == null) cachedCamera = FindAnyObjectByType<CameraFollow>();
        if (cachedCamera != null) cachedCamera.IsCameraPaused = true;
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;

        UpdateFullMapHeader();
        AudioManager.Play(SoundId.UIOpen, 0.65f, 0.02f);
    }

    public void CloseFullMap()
    {
        if (!IsFullMapOpen) return;
        IsFullMapOpen = false;
        if (fullMapPanel != null) fullMapPanel.SetActive(false);

        if (cachedCamera == null) cachedCamera = FindAnyObjectByType<CameraFollow>();
        if (cachedCamera != null) cachedCamera.IsCameraPaused = false;
        Cursor.visible = false;
        Cursor.lockState = CursorLockMode.Locked;

        AudioManager.Play(SoundId.UIClose, 0.65f, 0.02f);
    }

    public void FastTravelHome()
    {
        if (player == null || !hasHomeTeleport) return;

        PlayerStats stats = PlayerStats.Instance != null ? PlayerStats.Instance : FindAnyObjectByType<PlayerStats>();
        if (stats != null && !stats.UseStamina(5f))
        {
            AudioManager.Play(SoundId.ErrorWarning, 0.7f, 0.02f);
            ShowToast("Cần ít nhất 5 Stamina để Dịch chuyển nhanh về Nhà!");
            return;
        }

        CharacterController cc = player.GetComponent<CharacterController>();
        if (cc != null) cc.enabled = false;
        player.position = homeTeleportPos;
        if (cc != null) cc.enabled = true;

        AudioManager.Play(SoundId.MutationSparkle, 0.75f, 0.03f);
        CloseFullMap();
        ShowToast("Đã dịch chuyển nhanh về Nhà Nông Trại (-5 Stamina)!");
    }

    public void DiscoverWorldLandmarks()
    {
        ClearMarkers();

        if (ProceduralIslandGenerator.Instance != null)
        {
            fullMapWorldRadius = Mathf.Max(150f, ProceduralIslandGenerator.Instance.islandSize * 0.52f);
            minimapWorldRadius = 85f;
        }

        // 1. Nhà Nông Trại / Giường
        GameObject house = GameObject.Find("--- STRUCTURES ---/FarmHouse") ?? GameObject.Find("FarmHouse");
        if (house != null)
        {
            AddMarker("Nhà Nông Trại", MarkerKind.Home, house.transform);
            mapCenterWorld = house.transform.position;
            homeTeleportPos = house.transform.position + new Vector3(0f, 0.5f, 5.5f);
            hasHomeTeleport = true;
        }
        else
        {
            BedInteract bed = FindAnyObjectByType<BedInteract>();
            if (bed != null)
            {
                AddMarker("Nhà Nông Trại", MarkerKind.Home, bed.transform);
                mapCenterWorld = bed.transform.position;
                homeTeleportPos = bed.transform.position + Vector3.forward * 1.6f;
                hasHomeTeleport = true;
            }
            else if (player != null)
            {
                mapCenterWorld = player.position;
                homeTeleportPos = player.position;
                hasHomeTeleport = true;
            }
        }

        // 2. Cư dân / Chợ
        ShopNPC[] shops = FindObjectsByType<ShopNPC>();
        for (int i = 0; i < shops.Length; i++)
        {
            if (shops[i] == null) continue;
            string lbl = string.IsNullOrWhiteSpace(shops[i].shopTitle) ? "Chợ" : shops[i].shopTitle;
            AddMarker(lbl, MarkerKind.MarketNPC, shops[i].transform);
        }

        // 3. Cửa Hang Động
        CavePortal[] portals = FindObjectsByType<CavePortal>();
        for (int i = 0; i < portals.Length; i++)
        {
            if (portals[i] != null)
                AddMarker("Hang Đào Mỏ", MarkerKind.Cave, portals[i].transform);
        }

        // 4. Lò Rèn / Đe Rèn
        BlacksmithAnvil anvil = FindAnyObjectByType<BlacksmithAnvil>();
        if (anvil != null)
            AddMarker("Lò Rèn", MarkerKind.Blacksmith, anvil.transform);

        // 5. Bếp Nấu Ăn
        CookingStation cook = FindAnyObjectByType<CookingStation>();
        if (cook != null)
            AddMarker("Bếp Nấu Ăn", MarkerKind.Cooking, cook.transform);

        // 6. Trạm Nuôi Slime
        SlimeSanctuaryStation slime = FindAnyObjectByType<SlimeSanctuaryStation>();
        if (slime != null)
            AddMarker("Trạm Slime", MarkerKind.SlimeSanctuary, slime.transform);

        // 7. Bãi Biển / Cầu Cảng Biển Sao & Trại Cư Dân Đảo Hoang
        BeachForageSpawner beach = FindAnyObjectByType<BeachForageSpawner>();
        if (beach != null)
            AddMarker("Bãi Biển", MarkerKind.Beach, beach.transform);

        StarseaDockInteract dockBoat = FindAnyObjectByType<StarseaDockInteract>();
        if (dockBoat != null)
            AddMarker("Cầu Cảng Biển Sao", MarkerKind.Beach, dockBoat.transform);

        RecruitableSettlerNPC wildSettler = FindAnyObjectByType<RecruitableSettlerNPC>();
        if (wildSettler != null && wildSettler.definition != null)
            AddMarker($"Trại {wildSettler.definition.displayName}", MarkerKind.MarketNPC, wildSettler.transform);
    }

    private void AddMarker(string label, MarkerKind kind, Transform target)
    {
        Color c = GetMarkerColor(kind);
        MapMarkerData data = new MapMarkerData
        {
            label = label,
            kind = kind,
            target = target,
            fallbackPos = target != null ? target.position : Vector3.zero
        };

        if (minimapArea != null)
            data.miniDot = CreateDot(minimapArea, c, 9f, null);

        if (fullMapArea != null)
            data.fullDot = CreateDot(fullMapArea, c, 15f, label);

        markers.Add(data);
    }

    private void ClearMarkers()
    {
        for (int i = 0; i < markers.Count; i++)
        {
            if (markers[i].miniDot != null) Destroy(markers[i].miniDot.gameObject);
            if (markers[i].fullDot != null) Destroy(markers[i].fullDot.gameObject);
        }
        markers.Clear();
    }

    private void UpdateMarkersRealtime()
    {
        if (player == null) return;

        Vector3 pPos = player.position;
        float yaw = player.eulerAngles.y;

        // Minimap xoay quanh Player
        if (minimapArea != null && minimapRoot != null && minimapRoot.activeSelf)
        {
            if (minimapPlayerArrow != null)
                minimapPlayerArrow.localRotation = Quaternion.Euler(0f, 0f, -yaw);

            Vector2 halfSize = minimapArea.rect.size * 0.44f;
            for (int i = 0; i < markers.Count; i++)
            {
                MapMarkerData m = markers[i];
                if (m.miniDot == null) continue;
                Vector3 delta = m.WorldPos - pPos;
                float nx = Mathf.Clamp(delta.x / minimapWorldRadius, -1f, 1f);
                float ny = Mathf.Clamp(delta.z / minimapWorldRadius, -1f, 1f);
                m.miniDot.anchoredPosition = new Vector2(nx * halfSize.x, ny * halfSize.y);
            }

            if (minimapCoordsText != null)
                minimapCoordsText.text = $"[M] Bản đồ  ({pPos.x:0}, {pPos.z:0})";
        }

        // Full Map cố định quanh tâm thế giới
        if (IsFullMapOpen && fullMapArea != null)
        {
            Vector2 halfFull = fullMapArea.rect.size * 0.44f;
            if (fullMapPlayerArrow != null)
            {
                Vector3 pDelta = pPos - mapCenterWorld;
                float px = Mathf.Clamp(pDelta.x / fullMapWorldRadius, -1f, 1f);
                float py = Mathf.Clamp(pDelta.z / fullMapWorldRadius, -1f, 1f);
                fullMapPlayerArrow.anchoredPosition = new Vector2(px * halfFull.x, py * halfFull.y);
                fullMapPlayerArrow.localRotation = Quaternion.Euler(0f, 0f, -yaw);
            }

            for (int i = 0; i < markers.Count; i++)
            {
                MapMarkerData m = markers[i];
                if (m.fullDot == null) continue;
                Vector3 delta = m.WorldPos - mapCenterWorld;
                float nx = Mathf.Clamp(delta.x / fullMapWorldRadius, -1f, 1f);
                float ny = Mathf.Clamp(delta.z / fullMapWorldRadius, -1f, 1f);
                m.fullDot.anchoredPosition = new Vector2(nx * halfFull.x, ny * halfFull.y);
            }
        }
    }

    private void UpdateFullMapHeader()
    {
        if (fullMapHeaderText == null) return;
        string festivalInfo = (FestivalManager.Instance != null && FestivalManager.Instance.IsFestivalActiveToday)
            ? $"  |  <color=#FFEAA7>★ {FestivalManager.Instance.ActiveFestivalName}</color>"
            : string.Empty;
        fullMapHeaderText.text = $"BẢN ĐỒ THUNG LŨNG SLIME{festivalInfo}";
    }

    private void UpdateMinimapVisibility()
    {
        if (minimapRoot == null) return;
        bool hide = IsFullMapOpen
            || (GameStateManager.Instance != null && (GameStateManager.Instance.IsPaused || GameStateManager.Instance.IsDaySummaryOpen || GameStateManager.Instance.IsFainted))
            || (TimeManager.Instance != null && TimeManager.Instance.IsSleeping);
        if (minimapRoot.activeSelf == hide)
            minimapRoot.SetActive(!hide);
    }

    private static RectTransform CreateDot(RectTransform parent, Color color, float size, string label)
    {
        GameObject go = new GameObject($"Marker_{label ?? "Dot"}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.transform.SetParent(parent, false);
        Image img = go.GetComponent<Image>();
        img.color = color;
        img.raycastTarget = false;

        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(size, size);

        if (!string.IsNullOrEmpty(label))
        {
            GameObject lblGo = new GameObject("Label", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            lblGo.transform.SetParent(go.transform, false);
            TextMeshProUGUI tmp = lblGo.GetComponent<TextMeshProUGUI>();
            tmp.text = label;
            tmp.fontSize = 15f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = Color.white;
            tmp.raycastTarget = false;
            RectTransform lrt = tmp.rectTransform;
            lrt.anchorMin = new Vector2(0.5f, 1f);
            lrt.anchorMax = new Vector2(0.5f, 1f);
            lrt.anchoredPosition = new Vector2(0f, 14f);
            lrt.sizeDelta = new Vector2(150f, 24f);
        }

        return rt;
    }

    private static Color GetMarkerColor(MarkerKind kind) => kind switch
    {
        MarkerKind.Home => new Color(0.35f, 0.92f, 0.55f, 1f),
        MarkerKind.MarketNPC => new Color(1.00f, 0.84f, 0.28f, 1f),
        MarkerKind.Cave => new Color(0.68f, 0.56f, 0.95f, 1f),
        MarkerKind.Blacksmith => new Color(1.00f, 0.45f, 0.28f, 1f),
        MarkerKind.Cooking => new Color(1.00f, 0.65f, 0.25f, 1f),
        MarkerKind.SlimeSanctuary => new Color(0.32f, 0.86f, 1.00f, 1f),
        MarkerKind.Beach => new Color(0.24f, 0.68f, 1.00f, 1f),
        _ => Color.white
    };

    private void FindPlayer()
    {
        GameObject p = GameObject.FindGameObjectWithTag("Player");
        if (p != null) player = p.transform;
        else
        {
            ThirdPersonMovement mv = FindAnyObjectByType<ThirdPersonMovement>();
            if (mv != null) player = mv.transform;
        }
    }

    private static void ShowToast(string msg)
    {
        if (PauseSettingsUI.Instance != null) PauseSettingsUI.Instance.ShowToast(msg);
        else if (PlayerHUDController.Instance != null) PlayerHUDController.Instance.ShowWarning(msg);
    }
}
