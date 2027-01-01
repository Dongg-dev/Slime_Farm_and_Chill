using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Đồng bộ các thành phần HUD Pastel Anime mới + Hiệu ứng rút Máu / rút Thể Lực trực quan:
/// - Vòng Radial Stamina + Ghost Ring kéo đuôi + đổi màu Mint -> Honey -> Coral + rung & số nổi khi tốn lực
/// - Thanh HP hồng đào + Ghost Bar kéo đuôi + rung thanh HP + số nổi -HP + viền đỏ màn hình (Vignette) & nhịp tim khi máu thấp
/// - Pill Thời gian • Mùa/Ngày • Vàng, 4 nút tròn góc phải & nhãn tên vật phẩm Hotbar.
/// </summary>
public class PastelHUDAddon : MonoBehaviour
{
    [Header("Top-Left Avatar & Radial Stamina")]
    public RectTransform avatarRingRect;
    public Image staminaGhostRingFill;
    public Image staminaRingFill;
    public TMP_Text levelBadgeText;
    public TMP_Text timeSeasonText;
    public TMP_Text goldValueText;

    [Header("Compact Peach HP Bar & Drain FX")]
    public RectTransform hpPillRect;
    public Image hpGhostFill;
    public Image hpBarFill;
    public TMP_Text hpValueText;

    [Header("Full-Screen Soft Edge Vignette FX")]
    public Image damageVignetteImage;
    public Image staminaWarningVignetteImage;

    [Header("Top-Right Quick Action Buttons")]
    public Button mapQuickButton;
    public Button bagQuickButton;
    public Button journalQuickButton;
    public Button menuQuickButton;

    [Header("Bottom-Center Selected Item Pill")]
    public GameObject hotbarLabelPill;
    public TMP_Text hotbarLabelText;

    private HotbarManager hotbar;
    private PlayerStats stats;
    private EconomyManager eco;
    private SeasonWeatherManager weather;
    private float syncTimer;

    // Drain / Heal feedback state
    private bool statsBound;
    private bool initializedValues;
    private float lastHP = -1f;
    private float lastStamina = -1f;
    private float targetHpFill = 1f;
    private float targetStaminaFill = 1f;
    private float hpGhostHoldTimer;
    private float staminaGhostHoldTimer;
    private float hpShakeTimer;
    private float hpFlashTimer;
    private float staminaShakeTimer;
    private float staminaFlashTimer;
    private float avatarPunchScale = 1f;
    private float hpPunchScale = 1f;
    private float damageVignetteAlpha;
    private float staminaVignetteAlpha;
    private float pendingStaminaDrainPopup;
    private float staminaPopupCooldown;

    private Vector2 baseAvatarPos;
    private Vector2 baseHpPillPos;
    private bool basePositionsCaptured;

    private static readonly Color CoralDanger = PastelPalette.Hex("#FF5C77");
    private static readonly Color BerryText = PastelPalette.Hex("#D9384F");
    private static readonly Color HoneyDrainText = PastelPalette.Hex("#D4850A");
    private static readonly Color MintHealText = PastelPalette.Hex("#26A66D");

    void Awake()
    {
        if (mapQuickButton != null)
            mapQuickButton.onClick.AddListener(() =>
            {
                if (WorldMapUIController.Instance != null)
                    WorldMapUIController.Instance.OpenFullMap();
            });

        if (bagQuickButton != null)
            bagQuickButton.onClick.AddListener(() =>
            {
                InventoryUIController inv = FindAnyObjectByType<InventoryUIController>(FindObjectsInactive.Include);
                if (inv != null)
                {
                    if (inv.IsOpen) inv.CloseInventory();
                    else inv.OpenInventory();
                }
            });

        if (journalQuickButton != null)
            journalQuickButton.onClick.AddListener(() =>
            {
                if (JournalUIController.Instance != null)
                    JournalUIController.Instance.OpenJournal(JournalUIController.JournalTab.Quests);
            });

        if (menuQuickButton != null)
            menuQuickButton.onClick.AddListener(() =>
            {
                if (PauseSettingsUI.Instance != null)
                    PauseSettingsUI.Instance.OpenPauseMenu();
            });
    }

    void Start()
    {
        CaptureBasePositions();
        TryBindStats();
    }

    void OnDestroy()
    {
        UnbindStats();
    }

    private void CaptureBasePositions()
    {
        if (basePositionsCaptured) return;
        if (avatarRingRect != null) baseAvatarPos = avatarRingRect.anchoredPosition;
        if (hpPillRect != null) baseHpPillPos = hpPillRect.anchoredPosition;
        basePositionsCaptured = true;
    }

    private void TryBindStats()
    {
        if (statsBound && stats != null) return;
        stats = PlayerStats.Instance != null ? PlayerStats.Instance : FindAnyObjectByType<PlayerStats>();
        if (stats == null) return;

        stats.OnHPChanged -= HandleHPChanged;
        stats.OnStaminaChanged -= HandleStaminaChanged;
        stats.OnDamageTaken -= HandleDamageTaken;
        stats.OnWarningTriggered -= HandleWarningTriggered;

        stats.OnHPChanged += HandleHPChanged;
        stats.OnStaminaChanged += HandleStaminaChanged;
        stats.OnDamageTaken += HandleDamageTaken;
        stats.OnWarningTriggered += HandleWarningTriggered;
        statsBound = true;

        lastHP = stats.currentHP;
        lastStamina = stats.currentStamina;
        targetHpFill = stats.maxHP > 0f ? Mathf.Clamp01(stats.currentHP / stats.maxHP) : 1f;
        targetStaminaFill = stats.maxStamina > 0f ? Mathf.Clamp01(stats.currentStamina / stats.maxStamina) : 1f;
        if (hpBarFill != null) hpBarFill.fillAmount = targetHpFill;
        if (hpGhostFill != null) hpGhostFill.fillAmount = targetHpFill;
        if (staminaRingFill != null) staminaRingFill.fillAmount = targetStaminaFill;
        if (staminaGhostRingFill != null) staminaGhostRingFill.fillAmount = targetStaminaFill;
        if (hpValueText != null) hpValueText.text = Mathf.RoundToInt(stats.currentHP).ToString();
        initializedValues = true;
    }

    private void UnbindStats()
    {
        if (stats != null)
        {
            stats.OnHPChanged -= HandleHPChanged;
            stats.OnStaminaChanged -= HandleStaminaChanged;
            stats.OnDamageTaken -= HandleDamageTaken;
            stats.OnWarningTriggered -= HandleWarningTriggered;
        }
        statsBound = false;
    }

    private void HandleHPChanged(float current, float max)
    {
        float newFill = max > 0f ? Mathf.Clamp01(current / max) : 0f;
        targetHpFill = newFill;
        if (hpValueText != null) hpValueText.text = Mathf.RoundToInt(current).ToString();

        if (!initializedValues)
        {
            lastHP = current;
            if (hpBarFill != null) hpBarFill.fillAmount = newFill;
            if (hpGhostFill != null) hpGhostFill.fillAmount = newFill;
            return;
        }

        float delta = current - lastHP;
        lastHP = current;

        if (delta < -0.05f)
        {
            hpGhostHoldTimer = 0.30f;
            hpShakeTimer = 0.28f;
            hpFlashTimer = 0.22f;
            hpPunchScale = 1.09f;
            damageVignetteAlpha = Mathf.Clamp(damageVignetteAlpha + 0.56f, 0f, 0.80f);
            SpawnFloatingDelta(hpPillRect, $"-{Mathf.Max(1, Mathf.RoundToInt(-delta))} HP", BerryText, new Vector2(115f, 8f));
        }
        else if (delta > 0.5f)
        {
            if (hpGhostFill != null) hpGhostFill.fillAmount = newFill;
            hpPunchScale = 1.06f;
            SpawnFloatingDelta(hpPillRect, $"+{Mathf.RoundToInt(delta)} HP", MintHealText, new Vector2(115f, 8f));
        }
    }

    private void HandleDamageTaken(float amount)
    {
        damageVignetteAlpha = Mathf.Clamp(damageVignetteAlpha + 0.42f, 0f, 0.85f);
        hpShakeTimer = Mathf.Max(hpShakeTimer, 0.32f);
    }

    private void HandleStaminaChanged(float current, float max)
    {
        float newFill = max > 0f ? Mathf.Clamp01(current / max) : 0f;
        targetStaminaFill = newFill;

        if (!initializedValues)
        {
            lastStamina = current;
            if (staminaRingFill != null) staminaRingFill.fillAmount = newFill;
            if (staminaGhostRingFill != null) staminaGhostRingFill.fillAmount = newFill;
            return;
        }

        float delta = current - lastStamina;
        lastStamina = current;

        if (delta < -0.05f)
        {
            staminaGhostHoldTimer = 0.24f;
            staminaFlashTimer = 0.16f;
            avatarPunchScale = 0.93f;
            pendingStaminaDrainPopup += (-delta);

            if (newFill < 0.22f)
                staminaVignetteAlpha = Mathf.Max(staminaVignetteAlpha, 0.24f);
        }
        else if (delta > 0.8f)
        {
            if (staminaGhostRingFill != null) staminaGhostRingFill.fillAmount = newFill;
            avatarPunchScale = 1.07f;
            SpawnFloatingDelta(avatarRingRect, $"+{Mathf.RoundToInt(delta)} ⚡", MintHealText, new Vector2(36f, -12f));
        }
    }

    private void HandleWarningTriggered(string message)
    {
        staminaShakeTimer = 0.34f;
        staminaFlashTimer = 0.28f;
        staminaVignetteAlpha = Mathf.Max(staminaVignetteAlpha, 0.38f);
        SpawnFloatingDelta(avatarRingRect, "Hết lực!", BerryText, new Vector2(36f, -16f));

        if (!string.IsNullOrEmpty(message) && PauseSettingsUI.Instance != null)
            PauseSettingsUI.Instance.ShowToast(message);
    }

    void Update()
    {
        CaptureBasePositions();
        if (!statsBound || stats == null) TryBindStats();
        if (eco == null) eco = EconomyManager.Instance ?? FindAnyObjectByType<EconomyManager>();
        if (weather == null) weather = SeasonWeatherManager.Instance ?? FindAnyObjectByType<SeasonWeatherManager>();
        if (hotbar == null) hotbar = FindAnyObjectByType<HotbarManager>();

        float dt = Time.deltaTime;
        float udt = Time.unscaledDeltaTime;

        UpdateBarsAndDrainFX(dt, udt);
        UpdatePeriodicLabels(udt);
    }

    private void UpdateBarsAndDrainFX(float dt, float udt)
    {
        if (hpBarFill != null)
            hpBarFill.fillAmount = Mathf.MoveTowards(hpBarFill.fillAmount, targetHpFill, dt * 6.5f);

        if (hpGhostFill != null)
        {
            if (hpGhostFill.fillAmount < targetHpFill)
                hpGhostFill.fillAmount = targetHpFill;
            else if (hpGhostHoldTimer > 0f)
                hpGhostHoldTimer -= udt;
            else
                hpGhostFill.fillAmount = Mathf.MoveTowards(hpGhostFill.fillAmount, targetHpFill, dt * 0.95f);
        }

        if (staminaRingFill != null)
            staminaRingFill.fillAmount = Mathf.MoveTowards(staminaRingFill.fillAmount, targetStaminaFill, dt * 6.5f);

        if (staminaGhostRingFill != null)
        {
            if (staminaGhostRingFill.fillAmount < targetStaminaFill)
                staminaGhostRingFill.fillAmount = targetStaminaFill;
            else if (staminaGhostHoldTimer > 0f)
                staminaGhostHoldTimer -= udt;
            else
                staminaGhostRingFill.fillAmount = Mathf.MoveTowards(staminaGhostRingFill.fillAmount, targetStaminaFill, dt * 1.15f);
        }

        if (staminaPopupCooldown > 0f) staminaPopupCooldown -= udt;
        if (pendingStaminaDrainPopup >= 1f && staminaPopupCooldown <= 0f)
        {
            int amt = Mathf.RoundToInt(pendingStaminaDrainPopup);
            pendingStaminaDrainPopup = 0f;
            staminaPopupCooldown = 0.28f;
            SpawnFloatingDelta(avatarRingRect, $"-{amt} ⚡", HoneyDrainText, new Vector2(36f, -12f));
        }

        bool lowHp = targetHpFill > 0f && targetHpFill < 0.25f;
        bool lowStamina = targetStaminaFill > 0f && targetStaminaFill < 0.22f;
        float heartbeat = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 7.5f);

        if (hpBarFill != null)
        {
            Color baseHpCol = lowHp ? Color.Lerp(PastelPalette.Peach, CoralDanger, heartbeat) : PastelPalette.Peach;
            if (hpFlashTimer > 0f)
            {
                hpFlashTimer -= udt;
                hpBarFill.color = Color.Lerp(baseHpCol, Color.white, Mathf.Clamp01(hpFlashTimer / 0.22f) * 0.85f);
            }
            else
            {
                hpBarFill.color = baseHpCol;
            }
        }

        if (staminaRingFill != null)
        {
            Color baseStCol;
            if (targetStaminaFill >= 0.50f)
                baseStCol = PastelPalette.Mint;
            else if (targetStaminaFill >= 0.22f)
                baseStCol = Color.Lerp(PastelPalette.Honey, PastelPalette.Mint, Mathf.InverseLerp(0.22f, 0.50f, targetStaminaFill));
            else
                baseStCol = Color.Lerp(CoralDanger, PastelPalette.Honey, heartbeat * 0.45f);

            if (staminaFlashTimer > 0f)
            {
                staminaFlashTimer -= udt;
                Color flashTint = staminaShakeTimer > 0f ? CoralDanger : Color.white;
                staminaRingFill.color = Color.Lerp(baseStCol, flashTint, Mathf.Clamp01(staminaFlashTimer / 0.20f) * 0.85f);
            }
            else
            {
                staminaRingFill.color = baseStCol;
            }
        }

        if (hpPillRect != null)
        {
            if (hpShakeTimer > 0f)
            {
                hpShakeTimer -= udt;
                float amp = (hpShakeTimer / 0.28f) * 7f;
                hpPillRect.anchoredPosition = baseHpPillPos + new Vector2(Mathf.Sin(Time.unscaledTime * 68f) * amp, 0f);
            }
            else
            {
                hpPillRect.anchoredPosition = baseHpPillPos;
            }

            hpPunchScale = Mathf.Lerp(hpPunchScale, 1f, udt * 12f);
            float hpPulse = lowHp ? (1f + heartbeat * 0.035f) : 1f;
            hpPillRect.localScale = Vector3.one * (hpPunchScale * hpPulse);
        }

        if (avatarRingRect != null)
        {
            if (staminaShakeTimer > 0f)
            {
                staminaShakeTimer -= udt;
                float amp = (staminaShakeTimer / 0.34f) * 7f;
                avatarRingRect.anchoredPosition = baseAvatarPos + new Vector2(Mathf.Sin(Time.unscaledTime * 72f) * amp, 0f);
            }
            else
            {
                avatarRingRect.anchoredPosition = baseAvatarPos;
            }

            avatarPunchScale = Mathf.Lerp(avatarPunchScale, 1f, udt * 12f);
            float stPulse = lowStamina ? (1f + heartbeat * 0.045f) : 1f;
            avatarRingRect.localScale = Vector3.one * (avatarPunchScale * stPulse);
        }

        if (damageVignetteImage != null)
        {
            damageVignetteAlpha = Mathf.MoveTowards(damageVignetteAlpha, 0f, udt * 1.45f);
            float lowHpFloor = lowHp ? (0.12f + heartbeat * 0.18f) : 0f;
            float a = Mathf.Max(damageVignetteAlpha, lowHpFloor);
            damageVignetteImage.color = new Color(0.95f, 0.28f, 0.38f, a);
        }

        if (staminaWarningVignetteImage != null)
        {
            staminaVignetteAlpha = Mathf.MoveTowards(staminaVignetteAlpha, 0f, udt * 1.25f);
            float lowStFloor = lowStamina ? (0.06f + heartbeat * 0.10f) : 0f;
            float a = Mathf.Max(staminaVignetteAlpha, lowStFloor);
            staminaWarningVignetteImage.color = new Color(1.00f, 0.72f, 0.25f, a);
        }
    }

    private void UpdatePeriodicLabels(float udt)
    {
        syncTimer -= udt;
        if (syncTimer > 0f) return;
        syncTimer = 0.12f;

        if (eco != null && goldValueText != null)
            goldValueText.text = eco.currentGold.ToString("N0");

        if (weather != null && timeSeasonText != null)
        {
            int h = Mathf.FloorToInt(weather.currentHour);
            int m = Mathf.FloorToInt((weather.currentHour - h) * 60f);
            string seasonVn = weather.currentSeason switch
            {
                Season.Summer => "Hạ",
                Season.Autumn => "Thu",
                Season.Winter => "Đông",
                _ => "Xuân"
            };
            string weatherSym = weather.currentWeather switch
            {
                WeatherType.Rain => "Mưa",
                WeatherType.Storm => "Bão",
                WeatherType.Snow => "Tuyết",
                WeatherType.Foggy => "Sương mù",
                _ => "Nắng"
            };
            timeSeasonText.text = $"<b>{h:00}:{m:00}</b>  •  {seasonVn} • Ngày {weather.currentDay}  •  {weatherSym}";
        }

        if (levelBadgeText != null)
        {
            int lv = 1;
            if (SkillProgressionManager.Instance != null)
            {
                lv = Mathf.Max(
                    SkillProgressionManager.Instance.GetLevel(SkillType.Farming),
                    SkillProgressionManager.Instance.GetLevel(SkillType.Foraging),
                    SkillProgressionManager.Instance.GetLevel(SkillType.Blacksmithing));
            }
            levelBadgeText.text = $"Lv.{lv}";
        }

        if (hotbar != null && hotbarLabelText != null)
        {
            ItemData cur = hotbar.CurrentItem;
            bool hasItem = cur != null;
            if (hotbarLabelPill != null) hotbarLabelPill.SetActive(hasItem);
            if (hasItem)
            {
                string extra = string.Empty;
                if (cur.toolType == ToolType.Hoe || cur.toolType == ToolType.WateringCan)
                {
                    int tier = SkillProgressionManager.GetHybridToolAreaTier(hotbar.CurrentForgedData);
                    if (tier == 2) extra = "  <color=#48C78E>[1×3]</color>";
                    else if (tier >= 3) extra = "  <color=#FFC857>[3×3]</color>";
                }
                hotbarLabelText.text = cur.itemName + extra;
            }
        }
    }

    private void SpawnFloatingDelta(RectTransform anchorParent, string text, Color color, Vector2 localOffset)
    {
        if (anchorParent == null) return;
        GameObject go = new GameObject("DeltaPop", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        go.transform.SetParent(anchorParent, false);

        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = localOffset + new Vector2(Random.Range(-8f, 8f), Random.Range(-4f, 4f));
        rt.sizeDelta = new Vector2(140f, 32f);

        TextMeshProUGUI tmp = go.GetComponent<TextMeshProUGUI>();
        tmp.text = $"<b>{text}</b>";
        tmp.fontSize = 16f;
        tmp.alignment = TextAlignmentOptions.MidlineLeft;
        tmp.color = color;
        tmp.raycastTarget = false;

        Outline ol = go.AddComponent<Outline>();
        ol.effectColor = new Color(1f, 1f, 1f, 0.92f);
        ol.effectDistance = new Vector2(1.4f, -1.4f);

        go.AddComponent<PastelFloatingDeltaPop>();
    }
}
