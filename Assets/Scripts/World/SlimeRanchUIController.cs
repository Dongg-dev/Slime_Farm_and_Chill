using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Giao diện Trạm Thuần Hóa & Quản Lý Đàn Slime Nông Trại (mở khi nhấn F tại SlimeSanctuaryStation).
/// </summary>
public class SlimeRanchUIController : MonoBehaviour
{
    public static SlimeRanchUIController Instance { get; private set; }

    [Header("Panel & Điều khiển")]
    public GameObject ranchPanel;
    public TMP_Text titleText;
    public TMP_Text resourceSummaryText;
    public Button adoptWatererButton;
    public Button adoptFertilizerButton;
    public Button adoptHarvesterButton;
    public Button feedAllButton;
    public Button recallAllButton;
    public Button expandSanctuaryButton;
    public Button closeButton;
    public Transform slimeListContainer;

    public bool IsOpen { get; private set; }
    public SlimeSanctuaryStation CurrentStation { get; private set; }

    private CameraFollow cachedCamera;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }
        Instance = this;
        WireButtons();
        if (ranchPanel != null) ranchPanel.SetActive(false);
    }

    void OnEnable()
    {
        SlimeSanctuaryStation.OnAnySanctuaryOpenRequested += HandleOpenRequested;
        SlimeSanctuaryStation.OnAnySanctuaryClosed += HandleClosedExternally;
    }

    void OnDisable()
    {
        SlimeSanctuaryStation.OnAnySanctuaryOpenRequested -= HandleOpenRequested;
        SlimeSanctuaryStation.OnAnySanctuaryClosed -= HandleClosedExternally;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    void Update()
    {
        if (!IsOpen) return;
        if (Input.GetKeyDown(KeyCode.Escape))
            CloseRanch();
    }

    public void OpenRanch(SlimeSanctuaryStation station)
    {
        if (station == null) return;
        if (GameStateManager.Instance != null)
            GameStateManager.Instance.CloseAllGameplayWindows();

        CurrentStation = station;
        IsOpen = true;
        if (ranchPanel != null) ranchPanel.SetActive(true);
        if (titleText != null) titleText.text = station.stationTitle;

        if (cachedCamera == null) cachedCamera = FindAnyObjectByType<CameraFollow>();
        if (cachedCamera != null) cachedCamera.IsCameraPaused = true;
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;

        AudioManager.Play(SoundId.UIOpen, 0.7f, 0.02f);
        RefreshUI();
    }

    public void CloseRanch()
    {
        if (!IsOpen) return;
        IsOpen = false;
        if (ranchPanel != null) ranchPanel.SetActive(false);

        SlimeSanctuaryStation closing = CurrentStation;
        CurrentStation = null;
        if (closing != null && closing.IsOpen)
            closing.CloseStation();

        if (cachedCamera == null) cachedCamera = FindAnyObjectByType<CameraFollow>();
        if (cachedCamera != null) cachedCamera.IsCameraPaused = false;
        Cursor.visible = false;
        Cursor.lockState = CursorLockMode.Locked;

        AudioManager.Play(SoundId.UIClose, 0.65f, 0.02f);
    }

    public void RefreshUI()
    {
        if (!IsOpen || CurrentStation == null) return;

        int gold = EconomyManager.Instance != null ? EconomyManager.Instance.currentGold : 0;
        int gel = 0;
        HotbarManager hb = FindAnyObjectByType<HotbarManager>();
        GameAssetRegistry reg = GameAssetRegistry.GetOrLoad();
        ItemData gelItem = reg != null ? reg.FindItem("Item_SlimeGel") : null;
        if (hb != null && gelItem != null)
            gel = hb.GetItemCount(gelItem);

        if (resourceSummaryText != null)
        {
            resourceSummaryText.text =
                $"Đàn Slime: <b>{FarmSlimeCompanion.ActiveCompanions.Count}/{CurrentStation.maxSlimes}</b>  |  " +
                $"Vàng: <color=#FFEAA7><b>{gold:N0} G</b></color>  |  " +
                $"Nhựa Slime: <color=#74B9FF><b>{gel}</b></color> (Cần {CurrentStation.slimeGelCost}/con)";
        }

        if (slimeListContainer == null) return;
        for (int i = slimeListContainer.childCount - 1; i >= 0; i--)
            Destroy(slimeListContainer.GetChild(i).gameObject);

        if (FarmSlimeCompanion.ActiveCompanions.Count == 0)
        {
            AddRow("Chưa có Slime nào được thuần hóa. Hãy dùng Vàng + Nhựa Slime ở trên để nuôi trợ thủ đầu tiên!", new Color(0.14f, 0.16f, 0.22f, 0.85f));
            return;
        }

        for (int i = 0; i < FarmSlimeCompanion.ActiveCompanions.Count; i++)
        {
            FarmSlimeCompanion s = FarmSlimeCompanion.ActiveCompanions[i];
            if (s == null) continue;
            string hex = ColorUtility.ToHtmlStringRGB(FarmSlimeCompanion.GetRoleColor(s.role));
            string line = $"<color=#{hex}><b>{s.slimeName}</b></color>  —  {FarmSlimeCompanion.GetRoleDisplayName(s.role)}  |  Thân thiết: <color=#FF7675>♥ {s.friendship}/100</color>  |  Năng lượng: <color=#55EFC4>{s.energy:0}%</color>";
            AddRow(line, new Color(0.14f, 0.19f, 0.25f, 0.94f));
        }
    }

    private void AddRow(string text, Color bg)
    {
        GameObject row = new GameObject("SlimeRow", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        row.transform.SetParent(slimeListContainer, false);
        row.GetComponent<Image>().color = bg;
        LayoutElement le = row.AddComponent<LayoutElement>();
        le.preferredHeight = 52f;
        le.minHeight = 52f;

        GameObject txtGo = new GameObject("Text", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        txtGo.transform.SetParent(row.transform, false);
        TextMeshProUGUI tmp = txtGo.GetComponent<TextMeshProUGUI>();
        tmp.text = text;
        tmp.fontSize = 18f;
        tmp.color = Color.white;
        tmp.richText = true;
        tmp.alignment = TextAlignmentOptions.MidlineLeft;
        tmp.rectTransform.anchorMin = Vector2.zero;
        tmp.rectTransform.anchorMax = Vector2.one;
        tmp.rectTransform.offsetMin = new Vector2(16f, 4f);
        tmp.rectTransform.offsetMax = new Vector2(-16f, -4f);
    }

    private void WireButtons()
    {
        Bind(adoptWatererButton, () => TryAdopt(FarmSlimeRole.Waterer));
        Bind(adoptFertilizerButton, () => TryAdopt(FarmSlimeRole.Fertilizer));
        Bind(adoptHarvesterButton, () => TryAdopt(FarmSlimeRole.Harvester));
        Bind(feedAllButton, () =>
        {
            if (CurrentStation != null)
            {
                CurrentStation.FeedAllSlimes();
                ShowToast("Đã cho toàn bộ đàn Slime ăn và hồi 100% năng lượng!");
                RefreshUI();
            }
        });
        Bind(recallAllButton, () =>
        {
            if (CurrentStation != null)
            {
                CurrentStation.RecallAllSlimes();
                AudioManager.Play(SoundId.UIClick, 0.7f, 0.02f);
                ShowToast("Đã triệu hồi cả đàn Slime về gần trạm!");
            }
        });
        Bind(expandSanctuaryButton, () =>
        {
            if (CurrentStation == null) return;
            if (CurrentStation.TryExpandCapacityWithMaterials(out string msg))
                RefreshUI();
            else
                AudioManager.Play(SoundId.ErrorWarning, 0.7f, 0.02f);
            ShowToast(msg);
        });
        Bind(closeButton, CloseRanch);
    }

    private void TryAdopt(FarmSlimeRole role)
    {
        if (CurrentStation == null) return;
        if (CurrentStation.TryAdoptSlime(role, out string failReason))
        {
            ShowToast($"Đã thuần hóa thành công {FarmSlimeCompanion.GetRoleDisplayName(role)}!");
            RefreshUI();
        }
        else
        {
            AudioManager.Play(SoundId.ErrorWarning, 0.7f, 0.02f);
            ShowToast(failReason);
        }
    }

    private static void Bind(Button btn, UnityEngine.Events.UnityAction action)
    {
        if (btn == null) return;
        btn.onClick.RemoveAllListeners();
        btn.onClick.AddListener(action);
    }

    private void HandleOpenRequested(SlimeSanctuaryStation st) => OpenRanch(st);
    private void HandleClosedExternally(SlimeSanctuaryStation st)
    {
        if (CurrentStation == st && IsOpen) CloseRanch();
    }

    private static void ShowToast(string msg)
    {
        if (PauseSettingsUI.Instance != null) PauseSettingsUI.Instance.ShowToast(msg);
        else if (PlayerHUDController.Instance != null) PlayerHUDController.Instance.ShowWarning(msg);
    }
}
