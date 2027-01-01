using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[Serializable]
public class SaveSlotRowRefs
{
    public int slotIndex = 1;
    public TMP_Text infoText;
    public Button saveButton;
    public Button loadButton;
}

/// <summary>
/// Quản lý Pause Menu (phím ESC), màn hình Lưu/Tải 3 slot + Autosave,
/// màn hình Cài đặt (Âm lượng, Độ nhạy chuột, Chất lượng đồ họa, Toàn màn hình) và Toast thông báo.
/// </summary>
public class PauseSettingsUI : MonoBehaviour
{
    public static PauseSettingsUI Instance { get; private set; }

    private const string PrefSensitivity = "SlimeGame_MouseSensitivity";
    private const string PrefQuality = "SlimeGame_QualityLevel";

    [Header("Panel chính")]
    public GameObject backdropPanel;
    public GameObject pausePanel;
    public GameObject saveLoadPanel;
    public GameObject settingsPanel;

    [Header("Nút Pause Menu")]
    public Button resumeButton;
    public Button openSaveLoadButton;
    public Button openSettingsButton;
    public Button saveAndQuitButton;

    [Header("Save / Load Panel")]
    public SaveSlotRowRefs[] manualSlotRows;
    public TMP_Text autosaveInfoText;
    public Button loadAutosaveButton;
    public Button saveLoadBackButton;

    [Header("Settings Panel")]
    public Slider masterSlider;
    public TMP_Text masterValueText;
    public Slider bgmSlider;
    public TMP_Text bgmValueText;
    public Slider sfxSlider;
    public TMP_Text sfxValueText;
    public Slider ambientSlider;
    public TMP_Text ambientValueText;
    public Slider sensitivitySlider;
    public TMP_Text sensitivityValueText;
    public Toggle fullscreenToggle;
    public Button qualityCycleButton;
    public TMP_Text qualityValueText;
    public Button settingsBackButton;

    [Header("Toast thông báo (Góc trên màn hình)")]
    public GameObject toastPanel;
    public TMP_Text toastText;
    [Min(0.5f)] public float toastDuration = 2.4f;

    public bool IsPauseMenuOpen => backdropPanel != null && backdropPanel.activeSelf;

    private CameraFollow cachedCamera;
    private Coroutine toastCoroutine;
    private bool gameplayWindowOpenLastFrame;
    private bool suppressCallbacks;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }
        Instance = this;
        WireButtonsAndSliders();
        HideAllMenusImmediate();
        if (toastPanel != null) toastPanel.SetActive(false);
    }

    void Start()
    {
        cachedCamera = FindAnyObjectByType<CameraFollow>();
        LoadAndApplySettings();
    }

    void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    void Update()
    {
        bool windowOpenNow = GameStateManager.Instance != null &&
            (GameStateManager.Instance.IsAnyGameplayWindowOpen() || GameStateManager.Instance.IsAnyMinigameActive());

        if (Input.GetKeyDown(KeyCode.Escape))
        {
            HandleEscapePressed(windowOpenNow || gameplayWindowOpenLastFrame);
        }

        gameplayWindowOpenLastFrame = windowOpenNow;
    }

    private void HandleEscapePressed(bool hadGameplayWindowOrMinigame)
    {
        if (GameStateManager.Instance != null)
        {
            if (GameStateManager.Instance.IsDaySummaryOpen || GameStateManager.Instance.IsFainted)
                return;
        }
        if (TimeManager.Instance != null && TimeManager.Instance.IsSleeping)
            return;

        if (IsPauseMenuOpen)
        {
            if (settingsPanel != null && settingsPanel.activeSelf)
            {
                ShowPauseHome();
                return;
            }
            if (saveLoadPanel != null && saveLoadPanel.activeSelf)
            {
                ShowPauseHome();
                return;
            }
            ResumeGame();
            return;
        }

        // Nếu đang mở Shop/Inventory/Chest/Crafting/Minigame thì nhường phím ESC cho cửa sổ đó tự đóng
        if (hadGameplayWindowOrMinigame)
            return;

        OpenPauseMenu();
    }

    public void OpenPauseMenu()
    {
        if (backdropPanel != null) backdropPanel.SetActive(true);
        ShowPauseHome();
        if (GameStateManager.Instance != null)
            GameStateManager.Instance.SetPaused(true);
        AudioManager.Play(SoundId.UIOpen, 0.65f, 0.02f);
    }

    public void ResumeGame()
    {
        AudioManager.Play(SoundId.UIClose, 0.65f, 0.02f);
        HideAllMenusImmediate();
        if (AudioManager.Instance != null)
            AudioManager.Instance.SaveVolumePrefs();
        PlayerPrefs.Save();
        if (GameStateManager.Instance != null)
            GameStateManager.Instance.SetPaused(false);
    }

    public void ShowPauseHome()
    {
        if (pausePanel != null) pausePanel.SetActive(true);
        if (saveLoadPanel != null) saveLoadPanel.SetActive(false);
        if (settingsPanel != null) settingsPanel.SetActive(false);
    }

    public void OpenSaveLoadPanel()
    {
        AudioManager.Play(SoundId.UIClick, 0.7f, 0.02f);
        if (pausePanel != null) pausePanel.SetActive(false);
        if (saveLoadPanel != null) saveLoadPanel.SetActive(true);
        if (settingsPanel != null) settingsPanel.SetActive(false);
        RefreshSaveSlotList();
    }

    public void OpenSettingsPanel()
    {
        AudioManager.Play(SoundId.UIClick, 0.7f, 0.02f);
        if (pausePanel != null) pausePanel.SetActive(false);
        if (saveLoadPanel != null) saveLoadPanel.SetActive(false);
        if (settingsPanel != null) settingsPanel.SetActive(true);
        SyncSettingsUIFromCurrent();
    }

    public void SaveAndQuitGame()
    {
        AudioManager.Play(SoundId.UIClick, 0.75f, 0.02f);
        if (SaveSystem.Instance != null)
            SaveSystem.Instance.SaveGame(SaveSystem.AutosaveSlot);

        if (AudioManager.Instance != null)
            AudioManager.Instance.SaveVolumePrefs();
        PlayerPrefs.Save();

        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        if (UnityEngine.Application.CanStreamedLevelBeLoaded(SceneBootContext.MainMenuSceneName))
        {
            UnityEngine.SceneManagement.SceneManager.LoadScene(SceneBootContext.MainMenuSceneName);
            return;
        }

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    public void ShowToast(string message)
    {
        if (toastPanel == null || toastText == null || string.IsNullOrEmpty(message))
            return;

        toastText.text = message;
        toastPanel.SetActive(true);

        if (toastCoroutine != null)
            StopCoroutine(toastCoroutine);
        toastCoroutine = StartCoroutine(HideToastAfterDelay());
    }

    private IEnumerator HideToastAfterDelay()
    {
        yield return new WaitForSecondsRealtime(Mathf.Max(0.5f, toastDuration));
        if (toastPanel != null)
            toastPanel.SetActive(false);
        toastCoroutine = null;
    }

    private void HideAllMenusImmediate()
    {
        if (backdropPanel != null) backdropPanel.SetActive(false);
        if (pausePanel != null) pausePanel.SetActive(false);
        if (saveLoadPanel != null) saveLoadPanel.SetActive(false);
        if (settingsPanel != null) settingsPanel.SetActive(false);
    }

    private void WireButtonsAndSliders()
    {
        BindButton(resumeButton, ResumeGame);
        BindButton(openSaveLoadButton, OpenSaveLoadPanel);
        BindButton(openSettingsButton, OpenSettingsPanel);
        BindButton(saveAndQuitButton, SaveAndQuitGame);
        BindButton(saveLoadBackButton, () => { AudioManager.Play(SoundId.UIClick, 0.7f, 0.02f); ShowPauseHome(); });
        BindButton(settingsBackButton, () =>
        {
            AudioManager.Play(SoundId.UIClick, 0.7f, 0.02f);
            if (AudioManager.Instance != null) AudioManager.Instance.SaveVolumePrefs();
            PlayerPrefs.Save();
            ShowPauseHome();
        });

        BindButton(loadAutosaveButton, () => HandleLoadSlot(SaveSystem.AutosaveSlot));

        if (manualSlotRows != null)
        {
            for (int i = 0; i < manualSlotRows.Length; i++)
            {
                SaveSlotRowRefs row = manualSlotRows[i];
                if (row == null) continue;
                int capturedSlot = row.slotIndex;
                BindButton(row.saveButton, () => HandleSaveSlot(capturedSlot));
                BindButton(row.loadButton, () => HandleLoadSlot(capturedSlot));
            }
        }

        if (masterSlider != null)
        {
            masterSlider.onValueChanged.RemoveAllListeners();
            masterSlider.onValueChanged.AddListener(v =>
            {
                if (suppressCallbacks) return;
                if (AudioManager.Instance != null) AudioManager.Instance.SetMasterVolume(v);
                UpdatePercentLabel(masterValueText, v);
            });
        }

        if (bgmSlider != null)
        {
            bgmSlider.onValueChanged.RemoveAllListeners();
            bgmSlider.onValueChanged.AddListener(v =>
            {
                if (suppressCallbacks) return;
                if (AudioManager.Instance != null) AudioManager.Instance.SetBgmVolume(v);
                UpdatePercentLabel(bgmValueText, v);
            });
        }

        if (sfxSlider != null)
        {
            sfxSlider.onValueChanged.RemoveAllListeners();
            sfxSlider.onValueChanged.AddListener(v =>
            {
                if (suppressCallbacks) return;
                if (AudioManager.Instance != null) AudioManager.Instance.SetSfxVolume(v);
                UpdatePercentLabel(sfxValueText, v);
            });
        }

        if (ambientSlider != null)
        {
            ambientSlider.onValueChanged.RemoveAllListeners();
            ambientSlider.onValueChanged.AddListener(v =>
            {
                if (suppressCallbacks) return;
                if (AudioManager.Instance != null) AudioManager.Instance.SetAmbientVolume(v);
                UpdatePercentLabel(ambientValueText, v);
            });
        }

        if (sensitivitySlider != null)
        {
            sensitivitySlider.onValueChanged.RemoveAllListeners();
            sensitivitySlider.onValueChanged.AddListener(v =>
            {
                if (suppressCallbacks) return;
                ApplyMouseSensitivity(v);
            });
        }

        if (fullscreenToggle != null)
        {
            fullscreenToggle.onValueChanged.RemoveAllListeners();
            fullscreenToggle.onValueChanged.AddListener(isFs =>
            {
                if (suppressCallbacks) return;
                AudioManager.Play(SoundId.UIClick, 0.65f, 0.02f);
                Screen.fullScreen = isFs;
            });
        }

        BindButton(qualityCycleButton, CycleQualityLevel);
    }

    private static void BindButton(Button btn, UnityEngine.Events.UnityAction action)
    {
        if (btn == null) return;
        btn.onClick.RemoveAllListeners();
        btn.onClick.AddListener(action);
    }

    private void HandleSaveSlot(int slotIndex)
    {
        if (SaveSystem.Instance == null)
        {
            ShowToast("Chưa có SaveSystem trong Scene!");
            return;
        }

        if (SaveSystem.Instance.SaveGame(slotIndex))
        {
            RefreshSaveSlotList();
            ShowToast($"Đã lưu game vào Slot {slotIndex}!");
        }
        else
        {
            ShowToast($"Lưu Slot {slotIndex} thất bại!");
        }
    }

    private void HandleLoadSlot(int slotIndex)
    {
        if (SaveSystem.Instance == null) return;

        if (SaveSystem.Instance.LoadGame(slotIndex))
        {
            ResumeGame();
            string label = slotIndex == SaveSystem.AutosaveSlot ? "Autosave" : $"Slot {slotIndex}";
            ShowToast($"Đã tải bản lưu ({label})!");
        }
        else
        {
            ShowToast("Không tìm thấy dữ liệu lưu trong ô này!");
        }
    }

    public void RefreshSaveSlotList()
    {
        SaveSystem ss = SaveSystem.Instance;

        if (autosaveInfoText != null)
        {
            if (ss != null && ss.TryReadSlotMetadata(SaveSystem.AutosaveSlot, out SaveSlotMetadata autoMeta))
            {
                autosaveInfoText.text = FormatSlotLabel("Tự động lưu (Autosave)", autoMeta);
                if (loadAutosaveButton != null) loadAutosaveButton.interactable = true;
            }
            else
            {
                autosaveInfoText.text = "<b>Tự động lưu (Autosave)</b>  —  <color=#B2BEC3>Chưa có dữ liệu</color>";
                if (loadAutosaveButton != null) loadAutosaveButton.interactable = false;
            }
        }

        if (manualSlotRows == null) return;
        for (int i = 0; i < manualSlotRows.Length; i++)
        {
            SaveSlotRowRefs row = manualSlotRows[i];
            if (row == null) continue;

            SaveSlotMetadata meta = null;
            bool exists = ss != null && ss.TryReadSlotMetadata(row.slotIndex, out meta);
            if (row.infoText != null)
            {
                row.infoText.text = exists
                    ? FormatSlotLabel($"Ô Lưu {row.slotIndex}", meta)
                    : $"<b>Ô Lưu {row.slotIndex}</b>  —  <color=#B2BEC3>Trống</color>";
            }
            if (row.loadButton != null)
                row.loadButton.interactable = exists;
        }
    }

    private static string FormatSlotLabel(string title, SaveSlotMetadata meta)
    {
        string seasonVn = meta.season switch
        {
            Season.Spring => "Xuân",
            Season.Summer => "Hè",
            Season.Autumn => "Thu",
            Season.Winter => "Đông",
            _ => meta.season.ToString()
        };
        int hr = Mathf.FloorToInt(meta.hour);
        int min = Mathf.FloorToInt((meta.hour - hr) * 60f);
        return $"<b>{title}</b>  |  Ngày {meta.day} ({seasonVn}) {hr:00}:{min:00}  |  <color=#FFEAA7>{meta.gold:N0} G</color>\n<size=80%><color=#B2BEC3>Lưu lúc: {meta.savedAtIso}</color></size>";
    }

    private void LoadAndApplySettings()
    {
        if (cachedCamera == null)
            cachedCamera = FindAnyObjectByType<CameraFollow>();

        float defaultSens = cachedCamera != null ? cachedCamera.sensitivity : 3f;
        float savedSens = PlayerPrefs.GetFloat(PrefSensitivity, defaultSens);
        ApplyMouseSensitivity(savedSens, savePref: false);

        int maxQ = Mathf.Max(0, QualitySettings.names.Length - 1);
        int savedQ = Mathf.Clamp(PlayerPrefs.GetInt(PrefQuality, QualitySettings.GetQualityLevel()), 0, maxQ);
        if (savedQ != QualitySettings.GetQualityLevel())
            QualitySettings.SetQualityLevel(savedQ, applyExpensiveChanges: true);

        SyncSettingsUIFromCurrent();
    }

    private void SyncSettingsUIFromCurrent()
    {
        suppressCallbacks = true;

        float master = AudioManager.Instance != null ? AudioManager.Instance.masterVolume : 0.85f;
        float bgm = AudioManager.Instance != null ? AudioManager.Instance.bgmVolume : 0.55f;
        float sfx = AudioManager.Instance != null ? AudioManager.Instance.sfxVolume : 0.85f;
        float amb = AudioManager.Instance != null ? AudioManager.Instance.ambientVolume : 0.50f;

        if (masterSlider != null) masterSlider.value = master;
        if (bgmSlider != null) bgmSlider.value = bgm;
        if (sfxSlider != null) sfxSlider.value = sfx;
        if (ambientSlider != null) ambientSlider.value = amb;

        UpdatePercentLabel(masterValueText, master);
        UpdatePercentLabel(bgmValueText, bgm);
        UpdatePercentLabel(sfxValueText, sfx);
        UpdatePercentLabel(ambientValueText, amb);

        if (cachedCamera == null)
            cachedCamera = FindAnyObjectByType<CameraFollow>();
        float sens = cachedCamera != null ? cachedCamera.sensitivity : PlayerPrefs.GetFloat(PrefSensitivity, 3f);
        if (sensitivitySlider != null) sensitivitySlider.value = sens;
        if (sensitivityValueText != null) sensitivityValueText.text = $"{sens:0.0}";

        if (fullscreenToggle != null) fullscreenToggle.isOn = Screen.fullScreen;
        UpdateQualityLabel();

        suppressCallbacks = false;
    }

    private void ApplyMouseSensitivity(float value, bool savePref = true)
    {
        float clamped = Mathf.Clamp(value, 0.5f, 8f);
        if (cachedCamera == null)
            cachedCamera = FindAnyObjectByType<CameraFollow>();
        if (cachedCamera != null)
            cachedCamera.sensitivity = clamped;

        if (sensitivityValueText != null)
            sensitivityValueText.text = $"{clamped:0.0}";

        if (savePref)
            PlayerPrefs.SetFloat(PrefSensitivity, clamped);
    }

    private void CycleQualityLevel()
    {
        AudioManager.Play(SoundId.UIClick, 0.7f, 0.02f);
        int count = QualitySettings.names.Length;
        if (count <= 0) return;
        int next = (QualitySettings.GetQualityLevel() + 1) % count;
        QualitySettings.SetQualityLevel(next, applyExpensiveChanges: true);
        PlayerPrefs.SetInt(PrefQuality, next);
        UpdateQualityLabel();
    }

    private void UpdateQualityLabel()
    {
        if (qualityValueText == null) return;
        int idx = QualitySettings.GetQualityLevel();
        string qName = (idx >= 0 && idx < QualitySettings.names.Length) ? QualitySettings.names[idx] : $"Level {idx}";
        qualityValueText.text = qName;
    }

    private static void UpdatePercentLabel(TMP_Text label, float value01)
    {
        if (label != null)
            label.text = $"{Mathf.RoundToInt(Mathf.Clamp01(value01) * 100f)}%";
    }
}
