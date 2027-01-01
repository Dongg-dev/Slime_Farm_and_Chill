using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Giao diện Bảng Tổng Kết Cuối Ngày (kiểu Stardew Valley / Coral Island).
/// Hiển thị thu nhập, chi tiêu, lợi nhuận ròng, nông sản thu hoạch, đột biến hiếm và dự báo thời tiết ngày mai.
/// </summary>
public class DaySummaryUI : MonoBehaviour
{
    public static DaySummaryUI Instance { get; private set; }

    [Header("Panel & Text hiển thị")]
    public GameObject rootPanel;
    public TMP_Text titleText;
    public TMP_Text subtitleText;
    public TMP_Text summaryBodyText;
    public TMP_Text forecastText;
    public TMP_Text autosaveBadgeText;
    public Button continueButton;

    private Action onContinueCallback;
    public bool IsOpen => rootPanel != null && rootPanel.activeSelf;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }
        Instance = this;

        if (continueButton != null)
        {
            continueButton.onClick.RemoveListener(HandleContinueClicked);
            continueButton.onClick.AddListener(HandleContinueClicked);
        }

        if (rootPanel != null)
            rootPanel.SetActive(false);
    }

    void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    void Update()
    {
        if (!IsOpen) return;

        if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
            HandleContinueClicked();
    }

    public void ShowReport(DaySummaryReport report, Action onContinue)
    {
        onContinueCallback = onContinue;

        if (titleText != null)
            titleText.text = $"TỔNG KẾT NGÀY {report.completedDay}";

        if (subtitleText != null)
        {
            subtitleText.text = report.reason switch
            {
                DayEndReason.FaintedHP => "<color=#FF7675>Bạn đã ngất vì hết máu và được cứu hộ về nhà</color>",
                DayEndReason.PassedOutLate => "<color=#FDCB6E>Bạn thức quá khuya và ngủ gục giữa đường</color>",
                _ => "<color=#A3E4D7>Một ngày làm việc hiệu quả tại nông trại!</color>"
            };
        }

        if (summaryBodyText != null)
        {
            int net = report.goldEarned - report.goldSpent - report.rescuePenalty;
            string netColor = net >= 0 ? "#55EFC4" : "#FF7675";
            string netSign = net >= 0 ? "+" : "";

            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            sb.AppendLine($"• Tiền kiếm được:         <color=#55EFC4>+{report.goldEarned:N0} G</color>");
            sb.AppendLine($"• Tiền đã chi tiêu:       <color=#FAB1A0>-{report.goldSpent:N0} G</color>");
            if (report.rescuePenalty > 0)
                sb.AppendLine($"• Phí cứu hộ / đưa về:    <color=#FF7675>-{report.rescuePenalty:N0} G</color>");
            sb.AppendLine($"• Lợi nhuận ròng:         <color={netColor}><b>{netSign}{net:N0} G</b></color>");
            sb.AppendLine($"• Tổng tài sản hiện tại:  <color=#FFEAA7><b>{report.totalGoldNow:N0} G</b></color>");
            sb.AppendLine();
            sb.AppendLine($"• Vật phẩm thu thập:      <b>{report.itemsGathered}</b>");
            sb.Append($"• Đột biến hiếm thu được: <color=#D6A2E8><b>{report.rareMutationsFound}</b></color>");
            summaryBodyText.text = sb.ToString();
        }

        if (forecastText != null)
        {
            string seasonVn = GetSeasonNameVN(report.nextSeason);
            string weatherVn = GetWeatherNameVN(report.nextWeather);
            forecastText.text = $"Ngày mai: <b>Ngày {report.nextDay} ({seasonVn})</b>  |  Thời tiết: <b>{weatherVn}</b>";
        }

        if (autosaveBadgeText != null)
        {
            autosaveBadgeText.text = report.autosaved
                ? "<color=#81ECEC>✓ Đã tự động lưu tiến trình (Autosave)</color>"
                : string.Empty;
        }

        if (rootPanel != null)
            rootPanel.SetActive(true);

        if (GameStateManager.Instance != null)
            GameStateManager.Instance.SetDaySummaryOpen(true);

        AudioManager.Play(SoundId.UIOpen, 0.7f, 0.02f);
    }

    public void HandleContinueClicked()
    {
        if (!IsOpen) return;

        AudioManager.Play(SoundId.UIClick, 0.8f, 0.02f);
        if (rootPanel != null)
            rootPanel.SetActive(false);

        if (GameStateManager.Instance != null)
            GameStateManager.Instance.SetDaySummaryOpen(false);

        Action cb = onContinueCallback;
        onContinueCallback = null;
        cb?.Invoke();
    }

    private static string GetSeasonNameVN(Season season)
    {
        return season switch
        {
            Season.Spring => "Mùa Xuân",
            Season.Summer => "Mùa Hè",
            Season.Autumn => "Mùa Thu",
            Season.Winter => "Mùa Đông",
            _ => season.ToString()
        };
    }

    private static string GetWeatherNameVN(WeatherType weather)
    {
        return weather switch
        {
            WeatherType.Sunny => "Nắng đẹp",
            WeatherType.Rain => "Mưa rào",
            WeatherType.Storm => "Mưa bão",
            WeatherType.Snow => "Tuyết rơi",
            WeatherType.Foggy => "Sương mù",
            _ => weather.ToString()
        };
    }
}
