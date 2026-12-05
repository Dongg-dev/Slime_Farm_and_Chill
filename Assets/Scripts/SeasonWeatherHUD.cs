using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class SeasonWeatherHUD : MonoBehaviour
{
    [Header("Thành phần UI")]
    public TMP_Text seasonDayText;
    public TMP_Text clockText;
    public TMP_Text weatherText;
    public TMP_Text tomorrowText;
    public Image seasonAccentStrip;
    public Image weatherBadgeBg;
    public Image weatherIconGraphic;

    [Header("Màu theo Mùa")]
    public Color springColor = new Color(0.45f, 0.86f, 0.36f, 1f);
    public Color summerColor = new Color(0.98f, 0.72f, 0.22f, 1f);
    public Color autumnColor = new Color(0.92f, 0.44f, 0.18f, 1f);
    public Color winterColor = new Color(0.48f, 0.80f, 1.00f, 1f);

    [Header("Màu theo Thời tiết")]
    public Color sunnyBadgeColor = new Color(0.98f, 0.76f, 0.20f, 1f);
    public Color rainBadgeColor = new Color(0.32f, 0.64f, 0.96f, 1f);
    public Color stormBadgeColor = new Color(0.48f, 0.38f, 0.88f, 1f);
    public Color snowBadgeColor = new Color(0.72f, 0.90f, 1.00f, 1f);
    public Color foggyBadgeColor = new Color(0.68f, 0.73f, 0.78f, 1f);

    private SeasonWeatherManager boundManager;
    private int lastDisplayedMinute = -1;

    void OnEnable()
    {
        BindEvents();
        RefreshAll();
    }

    void Start()
    {
        BindEvents();
        RefreshAll();
    }

    void OnDisable()
    {
        UnbindEvents();
    }

    void Update()
    {
        if (boundManager == null)
            BindEvents();

        if (boundManager != null)
        {
            int totalMins = Mathf.FloorToInt(boundManager.currentHour * 60f);
            if (totalMins != lastDisplayedMinute)
            {
                lastDisplayedMinute = totalMins;
                UpdateClockText();
            }
        }
    }

    public void RefreshAll()
    {
        SeasonWeatherManager swm = boundManager != null ? boundManager : SeasonWeatherManager.Instance;
        if (swm == null) return;

        UpdateSeasonAndDay(swm.currentSeason, swm.DayInSeason);
        UpdateWeatherVisuals(swm.currentWeather, swm.tomorrowWeather);
        UpdateClockText();
    }

    private void UpdateSeasonAndDay(Season season, int dayInSeason)
    {
        if (seasonDayText != null)
            seasonDayText.text = $"Mùa {SeasonWeatherManager.GetSeasonDisplayName(season)} - Ngày {dayInSeason}";

        if (seasonAccentStrip != null)
            seasonAccentStrip.color = GetSeasonColor(season);
    }

    private void UpdateWeatherVisuals(WeatherType weather, WeatherType tomorrow)
    {
        Color wColor = GetWeatherColor(weather);

        if (weatherText != null)
        {
            weatherText.text = SeasonWeatherManager.GetWeatherDisplayName(weather);
            weatherText.color = Color.Lerp(Color.white, wColor, 0.35f);
        }

        if (weatherIconGraphic != null)
            weatherIconGraphic.color = wColor;

        if (weatherBadgeBg != null)
            weatherBadgeBg.color = new Color(wColor.r, wColor.g, wColor.b, 0.20f);

        if (tomorrowText != null)
            tomorrowText.text = $"Ngày mai: {SeasonWeatherManager.GetWeatherDisplayName(tomorrow)}";
    }

    private void UpdateClockText()
    {
        SeasonWeatherManager swm = boundManager != null ? boundManager : SeasonWeatherManager.Instance;
        if (swm == null || clockText == null) return;

        int h = Mathf.FloorToInt(swm.currentHour) % 24;
        int m = Mathf.FloorToInt((swm.currentHour - Mathf.Floor(swm.currentHour)) * 60f) % 60;
        clockText.text = $"{h:00}:{m:00}";
    }

    private Color GetSeasonColor(Season season)
    {
        switch (season)
        {
            case Season.Summer: return summerColor;
            case Season.Autumn: return autumnColor;
            case Season.Winter: return winterColor;
            default: return springColor;
        }
    }

    private Color GetWeatherColor(WeatherType weather)
    {
        switch (weather)
        {
            case WeatherType.Rain: return rainBadgeColor;
            case WeatherType.Storm: return stormBadgeColor;
            case WeatherType.Snow: return snowBadgeColor;
            case WeatherType.Foggy: return foggyBadgeColor;
            default: return sunnyBadgeColor;
        }
    }

    private void BindEvents()
    {
        SeasonWeatherManager swm = SeasonWeatherManager.Instance;
        if (swm == null || swm == boundManager) return;

        UnbindEvents();
        boundManager = swm;
        boundManager.OnHourChanged += HandleHourChanged;
        boundManager.OnNewDay += HandleNewDay;
        boundManager.OnSeasonChanged += HandleSeasonChanged;
        boundManager.OnWeatherChanged += HandleWeatherChanged;
    }

    private void UnbindEvents()
    {
        if (boundManager == null) return;
        boundManager.OnHourChanged -= HandleHourChanged;
        boundManager.OnNewDay -= HandleNewDay;
        boundManager.OnSeasonChanged -= HandleSeasonChanged;
        boundManager.OnWeatherChanged -= HandleWeatherChanged;
        boundManager = null;
    }

    private void HandleHourChanged(int _) => UpdateClockText();
    private void HandleNewDay(int _) => RefreshAll();
    private void HandleSeasonChanged(Season _) => RefreshAll();
    private void HandleWeatherChanged(WeatherType _) => RefreshAll();
}
