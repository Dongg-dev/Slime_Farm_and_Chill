using System;
using System.Collections;
using UnityEngine;

public enum DayEndReason
{
    NormalSleep,
    FaintedHP,
    PassedOutLate
}

[Serializable]
public class DaySummaryReport
{
    public int completedDay;
    public int nextDay;
    public Season nextSeason;
    public WeatherType nextWeather;
    public DayEndReason reason;
    public int goldEarned;
    public int goldSpent;
    public int rescuePenalty;
    public int totalGoldNow;
    public int itemsGathered;
    public int rareMutationsFound;
    public bool autosaved;
}

/// <summary>
/// Quản lý vòng đời mỗi ngày của người chơi:
/// - Theo dõi thu/chi/thu hoạch/đột biến trong ngày
/// - Xử lý ngất xỉu khi HP = 0 (phạt phí cứu hộ, đưa về giường, sang ngày mới)
/// - Cảnh báo khuya (22:00 / 23:00) và ngất do thức quá khuya (23:50)
/// - Tự động lưu (Autosave) & hiển thị Bảng Tổng Kết Cuối Ngày khi đi ngủ
/// </summary>
public class PlayerLifecycleManager : MonoBehaviour
{
    public static PlayerLifecycleManager Instance { get; private set; }

    [Header("Điểm hồi sinh khi ngất (tự tìm BedInteract nếu để trống)")]
    public Transform respawnPoint;
    public Vector3 bedRespawnOffset = new Vector3(0f, 0.35f, 1.4f);

    [Header("Phạt khi ngất / thức quá khuya")]
    [Range(0f, 0.5f)] public float hpFaintGoldPenaltyPercent = 0.10f;
    [Min(0)] public int hpFaintMaxPenalty = 250;
    [Range(0.2f, 1f)] public float hpFaintWakeHpRatio = 0.65f;
    [Range(0.2f, 1f)] public float hpFaintWakeStaminaRatio = 0.70f;

    [Range(0f, 0.5f)] public float latePassOutGoldPenaltyPercent = 0.05f;
    [Min(0)] public int latePassOutMaxPenalty = 120;
    [Range(0.2f, 1f)] public float lateWakeStaminaRatio = 0.75f;

    [Header("Cảnh báo thức khuya")]
    public bool enableLateNightPassOut = true;
    [Range(18f, 23.5f)] public float firstLateWarningHour = 22.0f;
    [Range(19f, 23.7f)] public float urgentLateWarningHour = 23.0f;
    [Range(22f, 23.95f)] public float passOutHour = 23.85f;

    [Header("Tổng kết cuối ngày & Tự động lưu")]
    public bool showDaySummaryOnSleep = true;
    public bool autosaveOnNewDay = true;
    public DaySummaryUI daySummaryUI;

    private PlayerStats boundStats;
    private EconomyManager boundEconomy;
    private HotbarManager boundHotbar;
    private TimeManager boundTime;
    private SeasonWeatherManager boundWeather;
    private SaveSystem boundSave;

    private int lastKnownGold = -1;
    private bool ignoreNextGoldDelta = false;
    private int dailyGoldEarned;
    private int dailyGoldSpent;
    private int dailyRescuePenalty;
    private int dailyItemsGathered;
    private int dailyRareMutations;

    private bool warnedFirstLate;
    private bool warnedUrgentLate;
    private bool isHandlingFaint;
    private DayEndReason pendingEndReason = DayEndReason.NormalSleep;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    void OnEnable()
    {
        BindSystems();
    }

    void Start()
    {
        BindSystems();
        ResolveRespawnPoint();
    }

    void OnDisable()
    {
        UnbindSystems();
    }

    void OnDestroy()
    {
        UnbindSystems();
        if (Instance == this)
            Instance = null;
    }

    void Update()
    {
        if (boundStats == null || boundEconomy == null || boundTime == null || boundWeather == null)
            BindSystems();

        if (!enableLateNightPassOut || isHandlingFaint) return;
        if (GameStateManager.Instance != null && (GameStateManager.Instance.IsPaused || GameStateManager.Instance.IsDaySummaryOpen))
            return;
        if (boundTime != null && boundTime.IsSleeping)
            return;

        float currentHour = GetCurrentHour();
        if (!warnedFirstLate && currentHour >= firstLateWarningHour && currentHour < passOutHour)
        {
            warnedFirstLate = true;
            NotifyPlayer($"Đã {Mathf.FloorToInt(firstLateWarningHour)}:00 — Hãy về giường đi ngủ sớm nhé!");
        }
        else if (!warnedUrgentLate && currentHour >= urgentLateWarningHour && currentHour < passOutHour)
        {
            warnedUrgentLate = true;
            NotifyPlayer("Bạn đang rất buồn ngủ! Hãy về giường ngay trước 23:50.");
        }
        else if (currentHour >= passOutHour)
        {
            TriggerPassOut(DayEndReason.PassedOutLate);
        }
    }

    public void TriggerPassOut(DayEndReason reason)
    {
        if (isHandlingFaint) return;
        StartCoroutine(PassOutRoutine(reason));
    }

    private IEnumerator PassOutRoutine(DayEndReason reason)
    {
        isHandlingFaint = true;
        pendingEndReason = reason;

        if (GameStateManager.Instance != null)
            GameStateManager.Instance.SetFainted(true);

        AudioManager.Play(SoundId.FaintThud, 0.9f, 0.02f);

        string msg = reason == DayEndReason.FaintedHP
            ? "Bạn đã kiệt sức vì hết máu và được người dân đưa về nhà..."
            : "Bạn đã ngủ gục vì thức quá khuya và được đưa về giường...";
        NotifyPlayer(msg);

        // Tính phí cứu hộ
        int penalty = 0;
        if (boundEconomy != null && boundEconomy.currentGold > 0)
        {
            float pct = reason == DayEndReason.FaintedHP ? hpFaintGoldPenaltyPercent : latePassOutGoldPenaltyPercent;
            int cap = reason == DayEndReason.FaintedHP ? hpFaintMaxPenalty : latePassOutMaxPenalty;
            penalty = Mathf.Min(cap, Mathf.RoundToInt(boundEconomy.currentGold * pct));
            if (penalty > 0)
            {
                ignoreNextGoldDelta = true;
                boundEconomy.SpendGold(penalty);
                dailyRescuePenalty += penalty;
            }
        }

        yield return new WaitForSeconds(0.9f);

        TeleportPlayerToBed();

        if (boundTime != null)
        {
            boundTime.SleepToNextDay();
            while (boundTime.IsSleeping)
                yield return null;
        }
        else if (boundWeather != null)
        {
            boundWeather.AdvanceToNextDay();
        }

        // Hồi phục tỷ lệ HP / Stamina theo lý do ngất (thay vì 100%)
        if (boundStats != null)
        {
            if (reason == DayEndReason.FaintedHP)
                boundStats.RestoreStatsRatio(hpFaintWakeHpRatio, hpFaintWakeStaminaRatio);
            else
                boundStats.RestoreStatsRatio(1f, lateWakeStaminaRatio);
        }

        if (GameStateManager.Instance != null)
            GameStateManager.Instance.SetFainted(false);

        pendingEndReason = DayEndReason.NormalSleep;
        isHandlingFaint = false;
    }

    private bool HandleBeforeWakeUpFadeIn(Action continueWakeUp)
    {
        if (pendingEndReason == DayEndReason.NormalSleep)
            AudioManager.Play(SoundId.SleepChime, 0.7f, 0.02f);

        int currentDay = boundWeather != null
            ? boundWeather.currentDay
            : (boundTime != null ? boundTime.currentDay : 1);
        Season season = boundWeather != null ? boundWeather.currentSeason : Season.Spring;
        WeatherType weather = boundWeather != null ? boundWeather.currentWeather : WeatherType.Sunny;

        // Khôi phục HP/Stamina tỷ lệ phù hợp trước khi lưu Autosave
        if (boundStats != null)
        {
            if (pendingEndReason == DayEndReason.FaintedHP)
                boundStats.RestoreStatsRatio(hpFaintWakeHpRatio, hpFaintWakeStaminaRatio);
            else if (pendingEndReason == DayEndReason.PassedOutLate)
                boundStats.RestoreStatsRatio(1f, lateWakeStaminaRatio);
            else
                boundStats.RestoreAllStats();
        }

        bool savedOk = false;
        if (autosaveOnNewDay && SaveSystem.Instance != null)
            savedOk = SaveSystem.Instance.SaveGame(SaveSystem.AutosaveSlot);

        DaySummaryReport report = new DaySummaryReport
        {
            completedDay = Mathf.Max(1, currentDay - 1),
            nextDay = currentDay,
            nextSeason = season,
            nextWeather = weather,
            reason = pendingEndReason,
            goldEarned = dailyGoldEarned,
            goldSpent = dailyGoldSpent,
            rescuePenalty = dailyRescuePenalty,
            totalGoldNow = boundEconomy != null ? boundEconomy.currentGold : 0,
            itemsGathered = dailyItemsGathered,
            rareMutationsFound = dailyRareMutations,
            autosaved = savedOk
        };

        ResetDailyCounters();

        if (!showDaySummaryOnSleep)
            return false;

        if (daySummaryUI == null)
            daySummaryUI = DaySummaryUI.Instance != null
                ? DaySummaryUI.Instance
                : FindAnyObjectByType<DaySummaryUI>(FindObjectsInactive.Include);

        if (daySummaryUI == null)
            return false;

        daySummaryUI.ShowReport(report, () =>
        {
            continueWakeUp?.Invoke();
        });
        return true;
    }

    private void TeleportPlayerToBed()
    {
        ResolveRespawnPoint();
        ThirdPersonMovement movement = FindAnyObjectByType<ThirdPersonMovement>();
        if (movement == null || respawnPoint == null) return;

        Vector3 targetPos = respawnPoint.position + respawnPoint.TransformDirection(bedRespawnOffset);
        CharacterController cc = movement.GetComponent<CharacterController>();
        if (cc != null) cc.enabled = false;
        movement.transform.position = targetPos;
        if (cc != null) cc.enabled = true;
    }

    private void ResolveRespawnPoint()
    {
        if (respawnPoint != null) return;
        BedInteract bed = FindAnyObjectByType<BedInteract>();
        if (bed != null)
            respawnPoint = bed.transform;
    }

    private float GetCurrentHour()
    {
        if (boundWeather != null) return boundWeather.currentHour;
        if (boundTime != null) return boundTime.currentTimeOfDay;
        return 6f;
    }

    private void ResetDailyCounters()
    {
        dailyGoldEarned = 0;
        dailyGoldSpent = 0;
        dailyRescuePenalty = 0;
        dailyItemsGathered = 0;
        dailyRareMutations = 0;
        warnedFirstLate = false;
        warnedUrgentLate = false;
    }

    private void BindSystems()
    {
        if (boundStats == null)
        {
            boundStats = PlayerStats.Instance != null ? PlayerStats.Instance : FindAnyObjectByType<PlayerStats>();
            if (boundStats != null)
            {
                boundStats.OnPlayerFainted -= HandlePlayerFainted;
                boundStats.OnPlayerFainted += HandlePlayerFainted;
            }
        }

        if (boundEconomy == null)
        {
            boundEconomy = EconomyManager.Instance != null ? EconomyManager.Instance : FindAnyObjectByType<EconomyManager>();
            if (boundEconomy != null)
            {
                lastKnownGold = boundEconomy.currentGold;
                boundEconomy.OnGoldChanged -= HandleGoldChanged;
                boundEconomy.OnGoldChanged += HandleGoldChanged;
            }
        }

        if (boundHotbar == null)
        {
            boundHotbar = FindAnyObjectByType<HotbarManager>();
            if (boundHotbar != null)
            {
                boundHotbar.OnItemAdded -= HandleItemAdded;
                boundHotbar.OnItemAdded += HandleItemAdded;
            }
        }

        if (boundTime == null)
        {
            boundTime = TimeManager.Instance != null ? TimeManager.Instance : FindAnyObjectByType<TimeManager>();
            if (boundTime != null)
                boundTime.OnBeforeWakeUpFadeIn = HandleBeforeWakeUpFadeIn;
        }

        if (boundWeather == null)
            boundWeather = SeasonWeatherManager.Instance != null
                ? SeasonWeatherManager.Instance
                : FindAnyObjectByType<SeasonWeatherManager>();

        if (boundSave == null)
        {
            boundSave = SaveSystem.Instance != null ? SaveSystem.Instance : FindAnyObjectByType<SaveSystem>();
            if (boundSave != null)
            {
                boundSave.OnGameLoaded -= HandleGameLoaded;
                boundSave.OnGameLoaded += HandleGameLoaded;
            }
        }
    }

    private void UnbindSystems()
    {
        if (boundStats != null)
        {
            boundStats.OnPlayerFainted -= HandlePlayerFainted;
            boundStats = null;
        }
        if (boundEconomy != null)
        {
            boundEconomy.OnGoldChanged -= HandleGoldChanged;
            boundEconomy = null;
        }
        if (boundHotbar != null)
        {
            boundHotbar.OnItemAdded -= HandleItemAdded;
            boundHotbar = null;
        }
        if (boundTime != null)
        {
            if (boundTime.OnBeforeWakeUpFadeIn == (Func<Action, bool>)HandleBeforeWakeUpFadeIn)
                boundTime.OnBeforeWakeUpFadeIn = null;
            boundTime = null;
        }
        if (boundSave != null)
        {
            boundSave.OnGameLoaded -= HandleGameLoaded;
            boundSave = null;
        }
        boundWeather = null;
    }

    private void HandlePlayerFainted()
    {
        TriggerPassOut(DayEndReason.FaintedHP);
    }

    private void HandleGoldChanged(int newGold)
    {
        if (ignoreNextGoldDelta)
        {
            ignoreNextGoldDelta = false;
            lastKnownGold = newGold;
            return;
        }

        if (lastKnownGold >= 0)
        {
            int delta = newGold - lastKnownGold;
            if (delta > 0) dailyGoldEarned += delta;
            else if (delta < 0) dailyGoldSpent += -delta;
        }
        lastKnownGold = newGold;
    }

    private void HandleItemAdded(ItemData item, int amount, MutationInstance mut)
    {
        if (amount > 0)
            dailyItemsGathered += amount;
        if (mut != null && mut.IsValid && (int)mut.GetEffectiveRarity() >= (int)MutationRarity.Uncommon)
            dailyRareMutations++;
    }

    private void HandleGameLoaded(int slot, SaveSlotMetadata meta)
    {
        ResetDailyCounters();
        if (boundEconomy != null)
            lastKnownGold = boundEconomy.currentGold;
    }

    private static void NotifyPlayer(string msg)
    {
        if (string.IsNullOrEmpty(msg)) return;
        if (PlayerStats.Instance != null)
            PlayerStats.Instance.NotifyWarning(msg);
        else if (PlayerHUDController.Instance != null)
            PlayerHUDController.Instance.ShowWarning(msg);
        else
            Debug.Log(msg);
    }
}
