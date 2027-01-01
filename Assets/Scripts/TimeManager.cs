using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using TMPro;

public class TimeManager : MonoBehaviour
{
    public static TimeManager Instance { get; private set; }

    [Header("Cài đặt Thời gian")]
    public float timeMultiplier = 3600f;
    public float currentTimeOfDay = 6f;
    public float wakeUpHour = 6f;
    public int currentDay = 1;

    [Header("Tham chiếu Scene")]
    public Light sunLight;
    public TextMeshProUGUI timeText;
    public TextMeshProUGUI dayText;
    public CanvasGroup fadeCanvasGroup; // Kéo SleepFadePanel vào đây (tùy chọn)

    [Header("Màu sắc Bầu trời & Ánh sáng")]
    [Tooltip("Dải màu của mặt trời chiếu xuống (Sáng đến tối)")]
    public Gradient directionalLightColor;
    [Tooltip("Dải màu của vùng bóng râm và môi trường tổng thể")]
    public Gradient ambientLightColor;
    public Material cloudMaterial;
    public Gradient cloudColor;
    public Material skyboxMaterial;
    public Gradient skyTintColor;

    [Header("Sự kiện Game")]
    public UnityEvent OnNewDay;

    /// <summary>
    /// Hook cho phép hệ thống khác (VD: PlayerLifecycleManager / DaySummaryUI) chặn trước khi màn hình sáng trở lại sau khi ngủ.
    /// Nhận vào callback continueWakeUp để gọi khi người chơi bấm Tiếp tục. Trả về true nếu đã tiếp quản.
    /// </summary>
    public System.Func<System.Action, bool> OnBeforeWakeUpFadeIn;

    public bool IsSleeping { get; private set; } = false;

    private float accumulatedGrowthHours = 0f;
    private const float GrowthTickHours = 0.25f; // Cứ 15 phút trong game cộng EXP cho cây 1 lần

    void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    void Start()
    {
        if (fadeCanvasGroup != null)
        {
            fadeCanvasGroup.alpha = 0f;
            fadeCanvasGroup.blocksRaycasts = false;
        }
        UpdateVisuals();
    }

    void Update()
    {
        if (IsSleeping) return;

        if (SeasonWeatherManager.Instance == null)
        {
            UpdateTime();
            UpdateVisuals();
        }
    }

    private void UpdateTime()
    {
        float deltaHours = (Time.deltaTime * timeMultiplier) / 3600f;
        currentTimeOfDay += deltaHours;

        // Tích lũy giờ để cộng EXP cho cây đang lớn theo thời gian thực
        accumulatedGrowthHours += deltaHours;
        if (accumulatedGrowthHours >= GrowthTickHours)
        {
            GrowAllCropsByHours(accumulatedGrowthHours);
            accumulatedGrowthHours = 0f;
        }

        if (currentTimeOfDay >= 24f)
        {
            // Cộng nốt phần giờ lẻ trước khi sang ngày mới
            if (accumulatedGrowthHours > 0f)
            {
                GrowAllCropsByHours(accumulatedGrowthHours);
                accumulatedGrowthHours = 0f;
            }

            currentTimeOfDay -= 24f;
            AdvanceToNewDay();
        }
    }

    public void NotifyDayAdvancedFromExternal(int newDay, float newHour)
    {
        currentDay = Mathf.Max(1, newDay);
        currentTimeOfDay = newHour;
        accumulatedGrowthHours = 0f;
        OnNewDay?.Invoke();
        UpdateVisuals();
    }

    private void AdvanceToNewDay()
    {
        if (SeasonWeatherManager.Instance != null)
        {
            SeasonWeatherManager.Instance.AdvanceToNextDay();
            return;
        }

        currentDay++;
        OnNewDay?.Invoke();
        Debug.Log($"Ngày {currentDay}: Bắt đầu ngày mới!");
    }

    // Gọi hàm này từ Giường (BedInteract) để đi ngủ qua ngày
    public void SleepToNextDay()
    {
        if (IsSleeping) return;
        StartCoroutine(SleepRoutine());
    }

    private IEnumerator SleepRoutine()
    {
        IsSleeping = true;

        // 1. Màn hình tối dần
        yield return StartCoroutine(FadeScreen(0f, 1f, 0.7f));

        // 2. Tính chính xác số giờ đã ngủ để cộng EXP cho cây
        float hoursSlept = (currentTimeOfDay <= wakeUpHour)
            ? (wakeUpHour - currentTimeOfDay)
            : (24f - currentTimeOfDay) + wakeUpHour;

        GrowAllCropsByHours(hoursSlept + accumulatedGrowthHours);
        accumulatedGrowthHours = 0f;

        // 3. Sang ngày mới, đặt lại 6:00 sáng & làm khô đất
        currentTimeOfDay = wakeUpHour;
        AdvanceToNewDay();
        UpdateVisuals();

        // Cho phép hiển thị Bảng Tổng Kết Cuối Ngày khi màn hình đang tối
        if (OnBeforeWakeUpFadeIn != null)
        {
            bool summaryDone = false;
            bool intercepted = OnBeforeWakeUpFadeIn.Invoke(() => summaryDone = true);
            if (intercepted)
            {
                while (!summaryDone)
                    yield return null;
            }
        }

        yield return new WaitForSeconds(0.35f);

        // 4. Màn hình sáng dần trở lại
        yield return StartCoroutine(FadeScreen(1f, 0f, 0.7f));

        IsSleeping = false;
    }

    public void RestoreStateFromSave(int day, float hour)
    {
        currentDay = Mathf.Max(1, day);
        currentTimeOfDay = Mathf.Clamp(hour, 0f, 23.99f);
        accumulatedGrowthHours = 0f;
        UpdateVisuals();
    }

    private void GrowAllCropsByHours(float hours)
    {
        for (int i = 0; i < SoilPlot.ActivePlots.Count; i++)
            SoilPlot.ActivePlots[i].AddGrowthTime(hours);

        for (int i = 0; i < FruitTree.ActiveTrees.Count; i++)
            FruitTree.ActiveTrees[i].AddGrowthTime(hours);
    }

    private IEnumerator FadeScreen(float startAlpha, float endAlpha, float duration)
    {
        if (fadeCanvasGroup == null) yield break;

        fadeCanvasGroup.blocksRaycasts = true;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            fadeCanvasGroup.alpha = Mathf.Lerp(startAlpha, endAlpha, elapsed / duration);
            yield return null;
        }
        fadeCanvasGroup.alpha = endAlpha;
        fadeCanvasGroup.blocksRaycasts = (endAlpha > 0.5f);
    }

    public void RefreshVisualsNow()
    {
        UpdateVisuals();
    }

    private void UpdateVisuals()
    {
        // 1. Cập nhật UI Đồng hồ
        int hours = Mathf.FloorToInt(currentTimeOfDay);
        int minutes = Mathf.FloorToInt((currentTimeOfDay - hours) * 60f);

        if (timeText != null)
            timeText.text = string.Format("{0:00}:{1:00}", hours, minutes);
        if (dayText != null)
            dayText.text = "Ngày " + currentDay;

        bool inCave = CaveAtmosphereManager.Instance != null && CaveAtmosphereManager.Instance.IsInsideCave;
        if (SeasonWeatherManager.Instance != null)
            return;

        float timePercent = currentTimeOfDay / 24f;

        // 2. Xoay và đổi màu Mặt trời
        if (!inCave && sunLight != null)
        {
            float sunRotation = ((currentTimeOfDay - 6f) / 24f) * 360f;
            sunLight.transform.rotation = Quaternion.Euler(sunRotation, -30f, 0f);
            sunLight.color = directionalLightColor.Evaluate(timePercent);
        }

        // 3. Đổi màu ánh sáng môi trường (giữ nguyên ánh sáng hang động nếu người chơi đang ở dưới ngầm)
        if (!inCave)
            RenderSettings.ambientLight = ambientLightColor.Evaluate(timePercent);

        // 4. Đổi màu mây theo thời gian
        if (cloudMaterial != null)
            cloudMaterial.SetColor("_CloudColor", cloudColor.Evaluate(timePercent));

        // 5. Đổi màu nền trời theo thời gian
        if (skyboxMaterial != null)
            skyboxMaterial.SetColor("_SkyTint", skyTintColor.Evaluate(timePercent));
    }
}