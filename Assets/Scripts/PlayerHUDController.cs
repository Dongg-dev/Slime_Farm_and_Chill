using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class PlayerHUDController : MonoBehaviour
{
    public static PlayerHUDController Instance { get; private set; }

    [Header("Tham chiếu hệ thống")]
    public PlayerStats playerStats;
    public EconomyManager economyManager;

    [Header("Thanh Máu (HPBar)")]
    public Image hpFillImage;
    public TMP_Text hpText;

    [Header("Thanh Thể lực (StaminaBar)")]
    public Image staminaFillImage;
    public TMP_Text staminaText;

    [Header("Khung Tiền Vàng (GoldHUD)")]
    public TMP_Text goldText;

    [Header("Cảnh báo ngắn (Stamina thấp)")]
    public GameObject warningBanner;
    public TMP_Text warningText;
    [Min(0.2f)]
    public float warningDuration = 1.5f;

    [Header("Hiệu ứng nháy đỏ toàn màn hình khi mất máu")]
    public Image damageFlashOverlay;
    public Color damageFlashColor = new Color(0.90f, 0.12f, 0.12f, 0.38f);
    [Min(0.05f)]
    public float damageFlashFadeDuration = 0.35f;

    [Header("Tốc độ trượt mượt thanh trạng thái")]
    [Min(1f)]
    public float barLerpSpeed = 10f;

    private float targetHpFill = 1f;
    private float targetStaminaFill = 1f;
    private float warningTimer = 0f;
    private float damageFlashAlpha = 0f;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }
        Instance = this;
        ResolveDependencies();
    }

    void OnEnable()
    {
        ResolveDependencies();
        SubscribeEvents();
    }

    void Start()
    {
        ResolveDependencies();
        SubscribeEvents();

        if (warningBanner != null)
            warningBanner.SetActive(false);

        if (damageFlashOverlay != null)
        {
            damageFlashOverlay.raycastTarget = false;
            Color c = damageFlashColor;
            c.a = 0f;
            damageFlashOverlay.color = c;
        }

        SyncAllImmediate();
    }

    void OnDisable()
    {
        UnsubscribeEvents();
    }

    void OnDestroy()
    {
        UnsubscribeEvents();
        if (Instance == this)
            Instance = null;
    }

    void Update()
    {
        if (playerStats == null || economyManager == null)
        {
            ResolveDependencies();
            SubscribeEvents();
        }

        if (hpFillImage != null && !Mathf.Approximately(hpFillImage.fillAmount, targetHpFill))
            hpFillImage.fillAmount = Mathf.MoveTowards(hpFillImage.fillAmount, targetHpFill, barLerpSpeed * Time.deltaTime);

        if (staminaFillImage != null && !Mathf.Approximately(staminaFillImage.fillAmount, targetStaminaFill))
            staminaFillImage.fillAmount = Mathf.MoveTowards(staminaFillImage.fillAmount, targetStaminaFill, barLerpSpeed * Time.deltaTime);

        if (warningTimer > 0f)
        {
            warningTimer -= Time.deltaTime;
            if (warningTimer <= 0f && warningBanner != null)
                warningBanner.SetActive(false);
        }

        if (damageFlashOverlay != null && damageFlashAlpha > 0f)
        {
            float fadeRate = damageFlashColor.a / Mathf.Max(0.05f, damageFlashFadeDuration);
            damageFlashAlpha = Mathf.Max(0f, damageFlashAlpha - fadeRate * Time.deltaTime);
            Color c = damageFlashColor;
            c.a = damageFlashAlpha;
            damageFlashOverlay.color = c;
        }
    }

    public void SyncAllImmediate()
    {
        if (playerStats != null)
        {
            HandleHPChanged(playerStats.currentHP, playerStats.maxHP);
            HandleStaminaChanged(playerStats.currentStamina, playerStats.maxStamina);
            if (hpFillImage != null) hpFillImage.fillAmount = targetHpFill;
            if (staminaFillImage != null) staminaFillImage.fillAmount = targetStaminaFill;
        }

        if (economyManager != null)
            HandleGoldChanged(economyManager.currentGold);
    }

    public void ShowWarning(string message)
    {
        if (string.IsNullOrEmpty(message)) return;
        warningTimer = warningDuration;

        if (warningText != null)
            warningText.text = message;
        if (warningBanner != null)
            warningBanner.SetActive(true);
    }

    private void ResolveDependencies()
    {
        if (playerStats == null)
            playerStats = PlayerStats.Instance != null ? PlayerStats.Instance : FindAnyObjectByType<PlayerStats>();
        if (economyManager == null)
            economyManager = EconomyManager.Instance != null ? EconomyManager.Instance : FindAnyObjectByType<EconomyManager>();
    }

    private void SubscribeEvents()
    {
        if (playerStats != null)
        {
            playerStats.OnHPChanged -= HandleHPChanged;
            playerStats.OnHPChanged += HandleHPChanged;
            playerStats.OnStaminaChanged -= HandleStaminaChanged;
            playerStats.OnStaminaChanged += HandleStaminaChanged;
            playerStats.OnWarningTriggered -= ShowWarning;
            playerStats.OnWarningTriggered += ShowWarning;
            playerStats.OnDamageTaken -= TriggerDamageFlash;
            playerStats.OnDamageTaken += TriggerDamageFlash;
            playerStats.TrySubscribeNewDay();
        }

        if (economyManager != null)
        {
            economyManager.OnGoldChanged -= HandleGoldChanged;
            economyManager.OnGoldChanged += HandleGoldChanged;
        }
    }

    private void UnsubscribeEvents()
    {
        if (playerStats != null)
        {
            playerStats.OnHPChanged -= HandleHPChanged;
            playerStats.OnStaminaChanged -= HandleStaminaChanged;
            playerStats.OnWarningTriggered -= ShowWarning;
            playerStats.OnDamageTaken -= TriggerDamageFlash;
        }

        if (economyManager != null)
        {
            economyManager.OnGoldChanged -= HandleGoldChanged;
        }
    }

    public void TriggerDamageFlash(float damageAmount = 0f)
    {
        if (damageFlashOverlay == null) return;
        damageFlashOverlay.raycastTarget = false;
        damageFlashAlpha = Mathf.Clamp01(damageFlashColor.a);
        Color c = damageFlashColor;
        c.a = damageFlashAlpha;
        damageFlashOverlay.color = c;
    }

    private void HandleHPChanged(float current, float max)
    {
        targetHpFill = max > 0f ? Mathf.Clamp01(current / max) : 0f;
        if (hpText != null)
            hpText.text = $"HP: {current:0}/{max:0}";
    }

    private void HandleStaminaChanged(float current, float max)
    {
        targetStaminaFill = max > 0f ? Mathf.Clamp01(current / max) : 0f;
        if (staminaText != null)
            staminaText.text = $"Stamina: {current:0}/{max:0}";
    }

    private void HandleGoldChanged(int newGold)
    {
        if (goldText != null)
            goldText.text = $"{newGold:N0} G";
    }
}
