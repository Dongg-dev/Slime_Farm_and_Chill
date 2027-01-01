using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PlayerStats : MonoBehaviour
{
    public static PlayerStats Instance { get; private set; }

    [Header("Chỉ số Máu (HP)")]
    [Min(1f)]
    public float maxHP = 100f;
    public float currentHP = 100f;

    [Header("Chỉ số Thể lực (Stamina)")]
    [Min(1f)]
    public float maxStamina = 100f;
    public float currentStamina = 100f;

    [Header("Hiệu ứng khi bị đánh")]
    [Min(0f)]
    public float invincibilityDuration = 0.8f;
    public Color hitFlashColor = new Color(1f, 0.22f, 0.22f, 1f);
    [Min(0.02f)]
    public float hitFlashDuration = 0.15f;
    [Min(0f)]
    public float defaultKnockbackForce = 6.5f;
    [Min(0f)]
    public float cameraShakeDuration = 0.15f;
    [Min(0f)]
    public float cameraShakeIntensity = 0.18f;

    public bool IsInvincible => invincibilityTimer > 0f;

    public event Action<float, float> OnHPChanged;
    public event Action<float, float> OnStaminaChanged;
    public event Action<string> OnWarningTriggered;
    public event Action<float> OnDamageTaken;
    public event Action OnPlayerFainted;

    private readonly List<HitFlashMaterialEntry> flashMaterials = new List<HitFlashMaterialEntry>();
    private readonly List<Material> ownedRuntimeMaterials = new List<Material>();
    private bool materialsCaptured = false;
    private Coroutine flashCoroutine;
    private float invincibilityTimer = 0f;
    private ThirdPersonMovement movement;
    private CameraFollow cameraFollow;
    private TimeManager boundTimeManager;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }
        Instance = this;

        maxHP = Mathf.Max(1f, maxHP);
        maxStamina = Mathf.Max(1f, maxStamina);
        currentHP = Mathf.Clamp(currentHP <= 0f ? maxHP : currentHP, 0f, maxHP);
        currentStamina = Mathf.Clamp(currentStamina <= 0f ? maxStamina : currentStamina, 0f, maxStamina);
        movement = GetComponent<ThirdPersonMovement>();
    }

    void Update()
    {
        if (invincibilityTimer > 0f)
            invincibilityTimer = Mathf.Max(0f, invincibilityTimer - Time.deltaTime);
    }

    void OnEnable()
    {
        TrySubscribeNewDay();
    }

    void Start()
    {
        TrySubscribeNewDay();
        OnHPChanged?.Invoke(currentHP, maxHP);
        OnStaminaChanged?.Invoke(currentStamina, maxStamina);
    }

    void OnDisable()
    {
        UnsubscribeNewDay();
    }

    void OnDestroy()
    {
        UnsubscribeNewDay();
        HitFlashHelper.DestroyOwnedMaterials(flashMaterials, ownedRuntimeMaterials);

        if (Instance == this)
            Instance = null;
    }

    public void TrySubscribeNewDay()
    {
        TimeManager tm = TimeManager.Instance != null ? TimeManager.Instance : FindAnyObjectByType<TimeManager>();
        if (tm == null || tm == boundTimeManager) return;

        UnsubscribeNewDay();
        boundTimeManager = tm;
        boundTimeManager.OnNewDay.AddListener(RestoreAllStats);
    }

    private void UnsubscribeNewDay()
    {
        if (boundTimeManager != null)
        {
            boundTimeManager.OnNewDay.RemoveListener(RestoreAllStats);
            boundTimeManager = null;
        }
    }

    public void TakeDamage(float amount)
    {
        TakeDamage(amount, Vector3.zero, 0f);
    }

    public void TakeDamage(float damage, Vector3 attackerPosition, float knockbackForce = -1f)
    {
        if (damage <= 0f || IsInvincible) return;

        invincibilityTimer = invincibilityDuration;
        currentHP = Mathf.Max(0f, currentHP - damage);
        OnHPChanged?.Invoke(currentHP, maxHP);
        OnDamageTaken?.Invoke(damage);

        TriggerHitFlash();

        if (attackerPosition != Vector3.zero)
        {
            if (movement == null)
                movement = GetComponent<ThirdPersonMovement>();

            float resolvedForce = knockbackForce >= 0f ? knockbackForce : defaultKnockbackForce;
            if (movement != null && resolvedForce > 0f)
            {
                Vector3 knockDir = transform.position - attackerPosition;
                knockDir.y = 0f;
                if (knockDir.sqrMagnitude < 0.001f)
                    knockDir = -transform.forward;
                movement.ApplyKnockback(knockDir.normalized, resolvedForce);
            }
        }

        if (cameraFollow == null)
            cameraFollow = FindAnyObjectByType<CameraFollow>();
        if (cameraFollow != null)
            cameraFollow.ShakeCamera(cameraShakeDuration, cameraShakeIntensity);

        if (currentHP <= 0f)
            OnPlayerFainted?.Invoke();
    }

    private void TriggerHitFlash()
    {
        if (!Application.isPlaying) return;
        if (!materialsCaptured)
        {
            materialsCaptured = true;
            HitFlashHelper.CaptureMaterials(gameObject, flashMaterials, ownedRuntimeMaterials);
        }
        if (flashMaterials.Count == 0) return;

        if (flashCoroutine != null)
            StopCoroutine(flashCoroutine);
        flashCoroutine = StartCoroutine(HitFlashRoutine());
    }

    private IEnumerator HitFlashRoutine()
    {
        HitFlashHelper.SetColors(flashMaterials, true, hitFlashColor);
        yield return new WaitForSeconds(hitFlashDuration);
        HitFlashHelper.SetColors(flashMaterials, false, hitFlashColor);
        flashCoroutine = null;
    }

    public void Heal(float amount)
    {
        if (amount <= 0f) return;
        currentHP = Mathf.Min(maxHP, currentHP + amount);
        OnHPChanged?.Invoke(currentHP, maxHP);
    }

    public bool HasEnoughStamina(float amount)
    {
        return amount <= 0f || currentStamina >= amount;
    }

    public bool UseStamina(float amount)
    {
        if (amount < 0f) return false;
        if (amount == 0f) return true;
        if (currentStamina < amount) return false;

        currentStamina = Mathf.Max(0f, currentStamina - amount);
        OnStaminaChanged?.Invoke(currentStamina, maxStamina);
        return true;
    }

    public void RestoreStamina(float amount)
    {
        if (amount <= 0f) return;
        currentStamina = Mathf.Min(maxStamina, currentStamina + amount);
        OnStaminaChanged?.Invoke(currentStamina, maxStamina);
    }

    public void RestoreAllStats()
    {
        maxHP = Mathf.Max(1f, maxHP);
        maxStamina = Mathf.Max(1f, maxStamina);
        currentHP = maxHP;
        currentStamina = maxStamina;

        OnHPChanged?.Invoke(currentHP, maxHP);
        OnStaminaChanged?.Invoke(currentStamina, maxStamina);
    }

    public void SetStatsFromSave(float hp, float maxHpValue, float stamina, float maxStaminaValue)
    {
        maxHP = Mathf.Max(1f, maxHpValue);
        maxStamina = Mathf.Max(1f, maxStaminaValue);
        currentHP = Mathf.Clamp(hp, 1f, maxHP);
        currentStamina = Mathf.Clamp(stamina, 0f, maxStamina);

        OnHPChanged?.Invoke(currentHP, maxHP);
        OnStaminaChanged?.Invoke(currentStamina, maxStamina);
    }

    public void RestoreStatsRatio(float hpRatio, float staminaRatio)
    {
        maxHP = Mathf.Max(1f, maxHP);
        maxStamina = Mathf.Max(1f, maxStamina);
        currentHP = Mathf.Clamp(maxHP * Mathf.Clamp01(hpRatio), 1f, maxHP);
        currentStamina = Mathf.Clamp(maxStamina * Mathf.Clamp01(staminaRatio), 0f, maxStamina);

        OnHPChanged?.Invoke(currentHP, maxHP);
        OnStaminaChanged?.Invoke(currentStamina, maxStamina);
    }

    public void NotifyWarning(string message)
    {
        if (!string.IsNullOrEmpty(message))
            OnWarningTriggered?.Invoke(message);
    }
}
