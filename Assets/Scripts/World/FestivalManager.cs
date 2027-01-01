using System;
using UnityEngine;

/// <summary>
/// Quản lý 4 Lễ Hội Theo Mùa (diễn ra vào ngày 7 mỗi mùa trong chu kỳ 14 ngày của SeasonWeatherManager):
/// - Mùa Xuân (Ngày 7): Lễ Hội Hoa Anh Đào (+15% Đột biến cây trồng)
/// - Mùa Hè (Ngày 7): Lễ Hội Câu Cá Bãi Biển (+100% EXP Câu cá)
/// - Mùa Thu (Ngày 7): Lễ Hội Thu Hoạch Đột Biến (+20% Đột biến cây trồng)
/// - Mùa Đông (Ngày 7): Lễ Hội Ánh Sáng Slime (+300G quà làng & +50% EXP mọi nghề)
/// </summary>
public class FestivalManager : MonoBehaviour
{
    public static FestivalManager Instance { get; private set; }

    [Header("Ngày diễn ra Lễ hội trong mỗi mùa (1..14)")]
    [Min(1)] public int festivalDayInSeason = 7;

    public bool IsFestivalActiveToday { get; private set; }
    public string ActiveFestivalName { get; private set; } = string.Empty;
    public string ActiveFestivalBonusDescription { get; private set; } = string.Empty;
    public Season ActiveFestivalSeason { get; private set; } = Season.Spring;

    public event Action OnFestivalStateChanged;

    private SeasonWeatherManager boundWeather;
    private int lastRewardedWinterDay = -1;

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
        BindWeather();
    }

    void Start()
    {
        BindWeather();
        EvaluateFestivalForToday(notifyToast: false);
    }

    void OnDisable()
    {
        UnbindWeather();
    }

    void OnDestroy()
    {
        UnbindWeather();
        if (Instance == this) Instance = null;
    }

    public static float GetFestivalMutationBonus()
    {
        if (Instance == null || !Instance.IsFestivalActiveToday) return 0f;
        return Instance.ActiveFestivalSeason switch
        {
            Season.Spring => 0.15f,
            Season.Autumn => 0.20f,
            _ => 0f
        };
    }

    public void EvaluateFestivalForToday(bool notifyToast)
    {
        SeasonWeatherManager swm = boundWeather != null ? boundWeather : SeasonWeatherManager.Instance;
        if (swm == null) return;

        int dayInSeason = swm.DayInSeason;
        Season season = swm.currentSeason;

        if (dayInSeason == festivalDayInSeason)
        {
            IsFestivalActiveToday = true;
            ActiveFestivalSeason = season;

            switch (season)
            {
                case Season.Spring:
                    ActiveFestivalName = "Lễ Hội Hoa Anh Đào";
                    ActiveFestivalBonusDescription = "+15% Tỉ lệ Đột biến cây trồng cả ngày!";
                    break;
                case Season.Summer:
                    ActiveFestivalName = "Lễ Hội Câu Cá Bãi Biển";
                    ActiveFestivalBonusDescription = "Cả làng ra biển câu cá! Thưởng +100% EXP Câu Cá!";
                    break;
                case Season.Autumn:
                    ActiveFestivalName = "Lễ Hội Thu Hoạch Đột Biến";
                    ActiveFestivalBonusDescription = "+20% Tỉ lệ Đột biến & vụ mùa bội thu!";
                    break;
                case Season.Winter:
                    ActiveFestivalName = "Lễ Hội Ánh Sáng Slime";
                    ActiveFestivalBonusDescription = "Cư dân tặng quà +300 G chúc mừng mùa Đông!";
                    if (lastRewardedWinterDay != swm.currentDay)
                    {
                        lastRewardedWinterDay = swm.currentDay;
                        if (EconomyManager.Instance != null)
                            EconomyManager.Instance.AddGold(300);
                    }
                    break;
            }

            if (notifyToast)
            {
                AudioManager.Play(SoundId.MutationSparkle, 0.9f, 0.02f);
                ShowToast($"Hôm nay là {ActiveFestivalName}! {ActiveFestivalBonusDescription}");
            }
        }
        else
        {
            IsFestivalActiveToday = false;
            ActiveFestivalName = string.Empty;
            ActiveFestivalBonusDescription = string.Empty;

            if (notifyToast && dayInSeason == festivalDayInSeason - 1)
                ShowToast($"Nhắc lịch: Ngày mai sẽ diễn ra Lễ Hội mùa {GetSeasonNameVN(season)}!");
        }

        OnFestivalStateChanged?.Invoke();
    }

    private void BindWeather()
    {
        if (boundWeather != null) return;
        boundWeather = SeasonWeatherManager.Instance != null
            ? SeasonWeatherManager.Instance
            : FindAnyObjectByType<SeasonWeatherManager>();
        if (boundWeather != null)
        {
            boundWeather.OnNewDay -= HandleNewDay;
            boundWeather.OnNewDay += HandleNewDay;
            boundWeather.OnSeasonChanged -= HandleSeasonChanged;
            boundWeather.OnSeasonChanged += HandleSeasonChanged;
        }
    }

    private void UnbindWeather()
    {
        if (boundWeather != null)
        {
            boundWeather.OnNewDay -= HandleNewDay;
            boundWeather.OnSeasonChanged -= HandleSeasonChanged;
            boundWeather = null;
        }
    }

    private void HandleNewDay(int _) => EvaluateFestivalForToday(notifyToast: true);
    private void HandleSeasonChanged(Season _) => EvaluateFestivalForToday(notifyToast: false);

    private static string GetSeasonNameVN(Season s) => s switch
    {
        Season.Spring => "Xuân",
        Season.Summer => "Hè",
        Season.Autumn => "Thu",
        Season.Winter => "Đông",
        _ => s.ToString()
    };

    private static void ShowToast(string msg)
    {
        if (PauseSettingsUI.Instance != null) PauseSettingsUI.Instance.ShowToast(msg);
        else if (PlayerHUDController.Instance != null) PlayerHUDController.Instance.ShowWarning(msg);
    }
}
