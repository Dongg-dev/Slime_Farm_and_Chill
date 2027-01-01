using System;
using System.Collections;
using System.IO;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[Serializable]
public class MainMenuSaveRowRefs
{
    public int slotIndex;
    public TMP_Text infoText;
    public Button loadButton;
    public Button deleteButton;
}

/// <summary>
/// Điều khiển Màn Hình Chính (MainMenu.unity):
/// - Tiếp Tục (Continue bản lưu mới nhất — tự nhận đúng Scene & Seed Đảo!)
/// - Tạo Đảo Mới (Chế độ Petit Planet: đặt Tên Đảo, Seed ngẫu nhiên/tự nhập, chọn 1 trong 4 Quần Xã)
/// - Chơi Map Mẫu Truyền Thống (CropMutationTestMap)
/// - Tải Bản Lưu (Autosave + 3 Slot, có Xóa bản lưu)
/// - Cài Đặt & Loading Screen mượt mà
/// </summary>
public class MainMenuController : MonoBehaviour
{
    private const string PrefMaster = "SlimeGame_Audio_Master";
    private const string PrefBgm = "SlimeGame_Audio_BGM";
    private const string PrefSfx = "SlimeGame_Audio_SFX";
    private const string PrefAmbient = "SlimeGame_Audio_Ambient";
    private const string PrefQuality = "SlimeGame_QualityLevel";

    [Header("Panels")]
    public GameObject homePanel;
    public GameObject createIslandPanel;
    public GameObject loadPanel;
    public GameObject settingsPanel;
    public GameObject loadingPanel;

    [Header("Home Buttons")]
    public Button continueButton;
    public TMP_Text continueSubtitleText;
    public Button openCreateIslandButton;
    public Button newGameButton;
    public Button openLoadButton;
    public Button openSettingsButton;
    public Button quitButton;

    [Header("Create Island Panel (Mỗi Người 1 Đảo)")]
    public TMP_InputField islandNameInput;
    public TMP_InputField islandSeedInput;
    public Button randomizeSeedButton;
    public Button biomeMeadowButton;
    public Button biomeTropicalButton;
    public Button biomeCrystalButton;
    public Button biomeFrostButton;
    public TMP_Text biomeDescriptionText;
    public Button launchIslandButton;
    public Button createIslandBackButton;

    [Header("Load Panel")]
    public MainMenuSaveRowRefs[] slotRows;
    public Button loadBackButton;

    [Header("Settings Panel")]
    public Slider masterSlider;
    public TMP_Text masterValueText;
    public Slider bgmSlider;
    public TMP_Text bgmValueText;
    public Slider sfxSlider;
    public TMP_Text sfxValueText;
    public Slider ambientSlider;
    public TMP_Text ambientValueText;
    public Button qualityButton;
    public TMP_Text qualityValueText;
    public Toggle fullscreenToggle;
    public Button settingsBackButton;

    [Header("Loading Screen")]
    public Image loadingBarFill;
    public TMP_Text loadingStatusText;

    private int latestAvailableSlot = -1;
    private SaveSlotMetadata latestMetadata;
    private IslandBiome selectedBiome = IslandBiome.Meadow;
    private bool suppressSettingsCallbacks;
    private bool isLoadingScene;

    private static readonly Color BiomeActiveCol = new Color(0.282f, 0.780f, 0.557f, 1f);   // Mint #48C78E
    private static readonly Color BiomeInactiveCol = new Color(0.95f, 0.96f, 0.98f, 0.92f); // Soft Pastel Milk
    private static readonly string[] RandomIslandNames =
    {
        "Đảo Slime Xanh", "Đảo Mây Trôi", "Đảo San Hô Nhỏ", "Đảo Pha Lê", "Đảo Hoa Nắng", "Đảo Sương Mai"
    };

    private string SaveDir => Path.Combine(Application.persistentDataPath, "Saves");

    void Awake()
    {
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        WireUI();
    }

    void Start()
    {
        ShowHome();
        RefreshContinueAndLoadSlots();
        SyncSettingsUI();
        RandomizeIslandSeedField();
        SelectBiome(IslandBiome.Meadow);
    }

    public void ShowHome()
    {
        if (homePanel != null) homePanel.SetActive(true);
        if (createIslandPanel != null) createIslandPanel.SetActive(false);
        if (loadPanel != null) loadPanel.SetActive(false);
        if (settingsPanel != null) settingsPanel.SetActive(false);
        if (loadingPanel != null) loadingPanel.SetActive(false);
        RefreshContinueAndLoadSlots();
    }

    public void ShowCreateIslandPanel()
    {
        AudioManager.Play(SoundId.UIClick, 0.7f, 0.02f);
        if (homePanel != null) homePanel.SetActive(false);
        if (createIslandPanel != null) createIslandPanel.SetActive(true);
        if (loadPanel != null) loadPanel.SetActive(false);
        if (settingsPanel != null) settingsPanel.SetActive(false);

        if (islandNameInput != null && string.IsNullOrWhiteSpace(islandNameInput.text))
            islandNameInput.text = RandomIslandNames[UnityEngine.Random.Range(0, RandomIslandNames.Length)];
        RandomizeIslandSeedField();
        SelectBiome(selectedBiome);
    }

    public void ShowLoadPanel()
    {
        AudioManager.Play(SoundId.UIClick, 0.7f, 0.02f);
        if (homePanel != null) homePanel.SetActive(false);
        if (createIslandPanel != null) createIslandPanel.SetActive(false);
        if (loadPanel != null) loadPanel.SetActive(true);
        if (settingsPanel != null) settingsPanel.SetActive(false);
        RefreshContinueAndLoadSlots();
    }

    public void ShowSettingsPanel()
    {
        AudioManager.Play(SoundId.UIClick, 0.7f, 0.02f);
        if (homePanel != null) homePanel.SetActive(false);
        if (createIslandPanel != null) createIslandPanel.SetActive(false);
        if (loadPanel != null) loadPanel.SetActive(false);
        if (settingsPanel != null) settingsPanel.SetActive(true);
        SyncSettingsUI();
    }

    public void SelectBiome(IslandBiome biome)
    {
        selectedBiome = biome;
        SetBiomeCardVisual(biomeMeadowButton, IslandBiome.Meadow, biome == IslandBiome.Meadow);
        SetBiomeCardVisual(biomeTropicalButton, IslandBiome.Tropical, biome == IslandBiome.Tropical);
        SetBiomeCardVisual(biomeCrystalButton, IslandBiome.Crystal, biome == IslandBiome.Crystal);
        SetBiomeCardVisual(biomeFrostButton, IslandBiome.Frost, biome == IslandBiome.Frost);

        if (biomeDescriptionText != null)
        {
            biomeDescriptionText.text =
                $"<b>{IslandProfile.GetBiomeDisplayName(biome)}</b>: {IslandProfile.GetBiomeDescription(biome)}";
        }
    }

    private static void SetBiomeCardVisual(Button btn, IslandBiome biome, bool active)
    {
        if (btn == null) return;
        Image img = btn.GetComponent<Image>();
        if (img != null)
            img.color = active ? PastelPalette.GetBiomeAccent(biome) : PastelPalette.GetBiomeCardBg(biome);

        TMP_Text txt = btn.GetComponentInChildren<TMP_Text>();
        if (txt != null)
            txt.color = active ? Color.white : PastelPalette.Ink;
    }

    public void RandomizeIslandSeedField()
    {
        if (islandSeedInput != null)
            islandSeedInput.text = IslandProfile.GenerateRandomSeed().ToString();
    }

    public void OnLaunchProceduralIslandClicked()
    {
        if (isLoadingScene) return;
        AudioManager.Play(SoundId.SaveSuccess, 0.8f, 0.02f);

        string nameVal = islandNameInput != null && !string.IsNullOrWhiteSpace(islandNameInput.text)
            ? islandNameInput.text.Trim()
            : "Đảo Slime Mới";

        int seedVal = IslandProfile.GenerateRandomSeed();
        if (islandSeedInput != null && !string.IsNullOrWhiteSpace(islandSeedInput.text))
        {
            if (!int.TryParse(islandSeedInput.text.Trim(), out seedVal) || seedVal == 0)
                seedVal = Mathf.Abs(islandSeedInput.text.Trim().GetHashCode()) % 900000 + 100000;
        }

        IslandProfile profile = new IslandProfile
        {
            islandName = nameVal,
            islandSeed = seedVal,
            biome = selectedBiome
        };

        SceneBootContext.RequestNewIsland(profile);
        StartCoroutine(LoadSceneAsyncRoutine(
            SceneBootContext.ProceduralIslandSceneName,
            $"Đang kiến tạo '{profile.islandName}' (Seed #{profile.islandSeed})..."));
    }

    public void OnContinueClicked()
    {
        if (latestAvailableSlot < 0 || latestMetadata == null || isLoadingScene) return;
        LaunchFromMetadata(latestAvailableSlot, latestMetadata);
    }

    public void OnNewGameClicked()
    {
        if (isLoadingScene) return;
        AudioManager.Play(SoundId.SaveSuccess, 0.75f, 0.02f);
        SceneBootContext.RequestNewGame();
        StartCoroutine(LoadSceneAsyncRoutine(SceneBootContext.MainGameSceneName, "Đang tải Thung Lũng Slime (Map gốc)..."));
    }

    public void OnLoadSlotClicked(int slot)
    {
        if (isLoadingScene || !TryReadMetadata(slot, out SaveSlotMetadata meta)) return;
        LaunchFromMetadata(slot, meta);
    }

    private void LaunchFromMetadata(int slot, SaveSlotMetadata meta)
    {
        AudioManager.Play(SoundId.SaveSuccess, 0.75f, 0.02f);
        IslandProfile savedIsland = meta.islandSeed != 0
            ? new IslandProfile { islandName = meta.islandName, islandSeed = meta.islandSeed, biome = meta.islandBiome }
            : null;
        SceneBootContext.RequestLoadSlot(slot, savedIsland);

        string targetScene = !string.IsNullOrEmpty(meta.sceneName) && Application.CanStreamedLevelBeLoaded(meta.sceneName)
            ? meta.sceneName
            : (savedIsland != null ? SceneBootContext.ProceduralIslandSceneName : SceneBootContext.MainGameSceneName);

        string display = savedIsland != null
            ? $"Đang quay lại '{savedIsland.islandName}' (Seed #{savedIsland.islandSeed})..."
            : $"Đang tải bản lưu {(slot == 0 ? "Autosave" : $"Slot {slot}")}...";
        StartCoroutine(LoadSceneAsyncRoutine(targetScene, display));
    }

    public void OnDeleteSlotClicked(int slot)
    {
        string path = GetSlotPath(slot);
        if (File.Exists(path))
        {
            File.Delete(path);
            AudioManager.Play(SoundId.UIClick, 0.65f, 0.02f);
            RefreshContinueAndLoadSlots();
        }
    }

    public void OnQuitClicked()
    {
        AudioManager.Play(SoundId.UIClick, 0.7f, 0.02f);
        PlayerPrefs.Save();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private IEnumerator LoadSceneAsyncRoutine(string sceneName, string message)
    {
        isLoadingScene = true;
        if (homePanel != null) homePanel.SetActive(false);
        if (createIslandPanel != null) createIslandPanel.SetActive(false);
        if (loadPanel != null) loadPanel.SetActive(false);
        if (settingsPanel != null) settingsPanel.SetActive(false);
        if (loadingPanel != null) loadingPanel.SetActive(true);
        if (loadingStatusText != null) loadingStatusText.text = message;
        if (loadingBarFill != null) loadingBarFill.fillAmount = 0.08f;

        yield return new WaitForSecondsRealtime(0.25f);

        AsyncOperation op = SceneManager.LoadSceneAsync(sceneName);
        if (op == null)
        {
            if (loadingStatusText != null) loadingStatusText.text = $"Lỗi: Scene '{sceneName}' chưa có trong Build Settings!";
            isLoadingScene = false;
            yield break;
        }

        while (!op.isDone)
        {
            float progress = Mathf.Clamp01(op.progress / 0.9f);
            if (loadingBarFill != null) loadingBarFill.fillAmount = Mathf.Lerp(0.08f, 1f, progress);
            yield return null;
        }
    }

    private void RefreshContinueAndLoadSlots()
    {
        latestAvailableSlot = -1;
        latestMetadata = null;
        DateTime latestTime = DateTime.MinValue;

        int[] candidateSlots = { 0, 1, 2, 3 };
        for (int i = 0; i < candidateSlots.Length; i++)
        {
            int s = candidateSlots[i];
            string path = GetSlotPath(s);
            if (TryReadMetadata(s, out SaveSlotMetadata meta))
            {
                DateTime mod = File.GetLastWriteTime(path);
                if (mod >= latestTime)
                {
                    latestTime = mod;
                    latestAvailableSlot = s;
                    latestMetadata = meta;
                }
            }
        }

        if (continueButton != null)
            continueButton.interactable = latestAvailableSlot >= 0;

        if (continueSubtitleText != null)
        {
            if (latestMetadata != null)
            {
                string prefix = !string.IsNullOrEmpty(latestMetadata.islandName)
                    ? latestMetadata.islandName
                    : (latestAvailableSlot == 0 ? "Autosave" : $"Slot {latestAvailableSlot}");
                continueSubtitleText.text = $"{prefix}: Ngày {latestMetadata.day} ({GetSeasonVN(latestMetadata.season)}) — {latestMetadata.gold:N0} G";
            }
            else
            {
                continueSubtitleText.text = "Chưa có bản lưu — Hãy tạo Đảo mới!";
            }
        }

        if (slotRows == null) return;
        for (int i = 0; i < slotRows.Length; i++)
        {
            MainMenuSaveRowRefs row = slotRows[i];
            if (row == null) continue;
            SaveSlotMetadata meta = null;
            bool exists = TryReadMetadata(row.slotIndex, out meta);
            string title = row.slotIndex == 0 ? "Tự Động Lưu (Autosave)" : $"Ô Lưu {row.slotIndex}";

            if (row.infoText != null)
            {
                if (exists && meta != null)
                {
                    int hr = Mathf.FloorToInt(meta.hour);
                    int min = Mathf.FloorToInt((meta.hour - hr) * 60f);
                    string islandTag = meta.islandSeed != 0
                        ? $"<color=#74B9FF>[{meta.islandName} #{meta.islandSeed}]</color> "
                        : string.Empty;
                    row.infoText.text = $"<b>{title}</b> {islandTag}| Ngày {meta.day} ({GetSeasonVN(meta.season)}) {hr:00}:{min:00} | <color=#FFEAA7>{meta.gold:N0} G</color>\n<size=80%><color=#B2BEC3>Lưu lúc: {meta.savedAtIso}</color></size>";
                }
                else
                {
                    row.infoText.text = $"<b>{title}</b>  —  <color=#B2BEC3>Trống</color>";
                }
            }

            if (row.loadButton != null) row.loadButton.interactable = exists;
            if (row.deleteButton != null) row.deleteButton.interactable = exists;
        }
    }

    private string GetSlotPath(int slotIndex)
    {
        string file = slotIndex == 0 ? "autosave.json" : $"save_slot_{slotIndex}.json";
        return Path.Combine(SaveDir, file);
    }

    private bool TryReadMetadata(int slotIndex, out SaveSlotMetadata meta)
    {
        meta = null;
        string path = GetSlotPath(slotIndex);
        if (!File.Exists(path)) return false;

        try
        {
            GameSaveData data = JsonUtility.FromJson<GameSaveData>(File.ReadAllText(path));
            if (data == null || data.meta == null) return false;
            meta = data.meta;
            return true;
        }
        catch
        {
            return false;
        }
    }

    private void WireUI()
    {
        BindBtn(continueButton, OnContinueClicked);
        BindBtn(openCreateIslandButton, ShowCreateIslandPanel);
        BindBtn(newGameButton, OnNewGameClicked);
        BindBtn(openLoadButton, ShowLoadPanel);
        BindBtn(openSettingsButton, ShowSettingsPanel);
        BindBtn(quitButton, OnQuitClicked);

        BindBtn(randomizeSeedButton, () => { AudioManager.Play(SoundId.UIClick, 0.7f, 0.03f); RandomizeIslandSeedField(); });
        BindBtn(biomeMeadowButton, () => { AudioManager.Play(SoundId.UIClick, 0.7f, 0.02f); SelectBiome(IslandBiome.Meadow); });
        BindBtn(biomeTropicalButton, () => { AudioManager.Play(SoundId.UIClick, 0.7f, 0.02f); SelectBiome(IslandBiome.Tropical); });
        BindBtn(biomeCrystalButton, () => { AudioManager.Play(SoundId.UIClick, 0.7f, 0.02f); SelectBiome(IslandBiome.Crystal); });
        BindBtn(biomeFrostButton, () => { AudioManager.Play(SoundId.UIClick, 0.7f, 0.02f); SelectBiome(IslandBiome.Frost); });
        BindBtn(launchIslandButton, OnLaunchProceduralIslandClicked);
        BindBtn(createIslandBackButton, () => { AudioManager.Play(SoundId.UIClick, 0.7f, 0.02f); ShowHome(); });

        BindBtn(loadBackButton, () => { AudioManager.Play(SoundId.UIClick, 0.7f, 0.02f); ShowHome(); });
        BindBtn(settingsBackButton, () => { AudioManager.Play(SoundId.UIClick, 0.7f, 0.02f); PlayerPrefs.Save(); ShowHome(); });
        BindBtn(qualityButton, CycleQuality);

        if (slotRows != null)
        {
            for (int i = 0; i < slotRows.Length; i++)
            {
                MainMenuSaveRowRefs r = slotRows[i];
                if (r == null) continue;
                int s = r.slotIndex;
                BindBtn(r.loadButton, () => OnLoadSlotClicked(s));
                BindBtn(r.deleteButton, () => OnDeleteSlotClicked(s));
            }
        }

        BindSlider(masterSlider, v => { PlayerPrefs.SetFloat(PrefMaster, v); if (AudioManager.Instance != null) AudioManager.Instance.SetMasterVolume(v); SetPct(masterValueText, v); });
        BindSlider(bgmSlider, v => { PlayerPrefs.SetFloat(PrefBgm, v); if (AudioManager.Instance != null) AudioManager.Instance.SetBgmVolume(v); SetPct(bgmValueText, v); });
        BindSlider(sfxSlider, v => { PlayerPrefs.SetFloat(PrefSfx, v); if (AudioManager.Instance != null) AudioManager.Instance.SetSfxVolume(v); SetPct(sfxValueText, v); });
        BindSlider(ambientSlider, v => { PlayerPrefs.SetFloat(PrefAmbient, v); if (AudioManager.Instance != null) AudioManager.Instance.SetAmbientVolume(v); SetPct(ambientValueText, v); });

        if (fullscreenToggle != null)
        {
            fullscreenToggle.onValueChanged.RemoveAllListeners();
            fullscreenToggle.onValueChanged.AddListener(v =>
            {
                if (suppressSettingsCallbacks) return;
                AudioManager.Play(SoundId.UIClick, 0.65f, 0.02f);
                Screen.fullScreen = v;
            });
        }
    }

    private void SyncSettingsUI()
    {
        suppressSettingsCallbacks = true;
        float m = PlayerPrefs.GetFloat(PrefMaster, 0.85f);
        float b = PlayerPrefs.GetFloat(PrefBgm, 0.55f);
        float s = PlayerPrefs.GetFloat(PrefSfx, 0.85f);
        float a = PlayerPrefs.GetFloat(PrefAmbient, 0.50f);

        if (masterSlider != null) masterSlider.value = m;
        if (bgmSlider != null) bgmSlider.value = b;
        if (sfxSlider != null) sfxSlider.value = s;
        if (ambientSlider != null) ambientSlider.value = a;
        SetPct(masterValueText, m);
        SetPct(bgmValueText, b);
        SetPct(sfxValueText, s);
        SetPct(ambientValueText, a);

        if (fullscreenToggle != null) fullscreenToggle.isOn = Screen.fullScreen;
        UpdateQualityLabel();
        suppressSettingsCallbacks = false;
    }

    private void CycleQuality()
    {
        AudioManager.Play(SoundId.UIClick, 0.7f, 0.02f);
        int count = QualitySettings.names.Length;
        if (count <= 0) return;
        int next = (QualitySettings.GetQualityLevel() + 1) % count;
        QualitySettings.SetQualityLevel(next, true);
        PlayerPrefs.SetInt(PrefQuality, next);
        UpdateQualityLabel();
    }

    private void UpdateQualityLabel()
    {
        if (qualityValueText == null) return;
        int idx = QualitySettings.GetQualityLevel();
        qualityValueText.text = (idx >= 0 && idx < QualitySettings.names.Length) ? QualitySettings.names[idx] : $"Lv.{idx}";
    }

    private void BindSlider(Slider slider, Action<float> onChanged)
    {
        if (slider == null) return;
        slider.onValueChanged.RemoveAllListeners();
        slider.onValueChanged.AddListener(v => { if (!suppressSettingsCallbacks) onChanged?.Invoke(v); });
    }

    private static void BindBtn(Button btn, UnityEngine.Events.UnityAction action)
    {
        if (btn == null) return;
        btn.onClick.RemoveAllListeners();
        btn.onClick.AddListener(action);
    }

    private static void SetBtnColor(Button btn, Color c)
    {
        if (btn == null) return;
        Image img = btn.GetComponent<Image>();
        if (img != null) img.color = c;
    }

    private static void SetPct(TMP_Text t, float v)
    {
        if (t != null) t.text = $"{Mathf.RoundToInt(Mathf.Clamp01(v) * 100f)}%";
    }

    private static string GetSeasonVN(Season s) => s switch
    {
        Season.Spring => "Xuân",
        Season.Summer => "Hè",
        Season.Autumn => "Thu",
        Season.Winter => "Đông",
        _ => s.ToString()
    };
}
