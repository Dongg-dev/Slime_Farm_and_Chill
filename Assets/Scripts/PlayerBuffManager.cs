using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class ActiveBuff
{
    public MutationEffectType effectType;
    public string displayName;
    public float bonusValue;
    public bool isPercent;
    public float remainingDuration;
    public float maxDuration;
    public Sprite icon;
    public Color tintColor = Color.white;
}

public class PlayerBuffManager : MonoBehaviour
{
    public static PlayerBuffManager Instance { get; private set; }

    [Header("Tham chiếu hệ thống")]
    public PlayerStats playerStats;
    public ThirdPersonMovement movement;

    [Header("Danh sách Buff đang kích hoạt")]
    public List<ActiveBuff> activeBuffs = new List<ActiveBuff>();

    public event Action OnBuffsChanged;

    private float regenTickTimer = 0f;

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

    void Start()
    {
        ResolveDependencies();
        RecalculateMovementModifiers();
    }

    void OnDestroy()
    {
        if (movement != null)
        {
            movement.speedMultiplier = 1f;
            movement.jumpMultiplier = 1f;
        }

        if (Instance == this)
            Instance = null;
    }

    void Update()
    {
        AdvanceBuffs(Time.deltaTime);
    }

    public void ResolveDependencies()
    {
        if (playerStats == null)
            playerStats = GetComponent<PlayerStats>() ?? PlayerStats.Instance ?? FindAnyObjectByType<PlayerStats>();
        if (movement == null)
            movement = GetComponent<ThirdPersonMovement>() ?? FindAnyObjectByType<ThirdPersonMovement>();
    }

    public void ApplyEffect(RolledMutationEffect effect, Sprite sourceIcon = null)
    {
        if (!IsTimedBuffEffect(effect.effectType, effect.rolledDuration))
            return;

        float dur = effect.rolledDuration > 0.05f ? effect.rolledDuration : 10f;
        ApplyBuff(effect.effectType, effect.rolledValue, dur, effect.isPercent, effect.displayName, sourceIcon);
    }

    public void ApplyBuff(
        MutationEffectType effectType,
        float bonusValue,
        float durationSeconds,
        bool isPercent = false,
        string displayName = null,
        Sprite sourceIcon = null)
    {
        if (!IsTimedBuffEffect(effectType, durationSeconds))
            return;

        ResolveDependencies();
        float safeDuration = Mathf.Max(0.1f, durationSeconds);
        string resolvedName = string.IsNullOrWhiteSpace(displayName)
            ? RolledMutationEffect.GetDefaultEffectName(effectType)
            : displayName;

        for (int i = 0; i < activeBuffs.Count; i++)
        {
            ActiveBuff existing = activeBuffs[i];
            if (existing != null && existing.effectType == effectType)
            {
                // Trùng loại buff: làm mới thời gian và giữ chỉ số cao hơn
                existing.bonusValue = Mathf.Max(existing.bonusValue, bonusValue);
                existing.remainingDuration = safeDuration;
                existing.maxDuration = Mathf.Max(existing.maxDuration, safeDuration);
                existing.isPercent = existing.isPercent || isPercent;
                existing.displayName = resolvedName;
                if (sourceIcon != null)
                    existing.icon = sourceIcon;

                RecalculateMovementModifiers();
                OnBuffsChanged?.Invoke();
                return;
            }
        }

        ActiveBuff newBuff = new ActiveBuff
        {
            effectType = effectType,
            displayName = resolvedName,
            bonusValue = bonusValue,
            isPercent = isPercent,
            remainingDuration = safeDuration,
            maxDuration = safeDuration,
            icon = sourceIcon,
            tintColor = GetEffectColor(effectType)
        };

        activeBuffs.Add(newBuff);
        RecalculateMovementModifiers();
        OnBuffsChanged?.Invoke();
    }

    public void AdvanceBuffs(float deltaTime)
    {
        if (deltaTime <= 0f || activeBuffs.Count == 0)
            return;

        ResolveDependencies();

        regenTickTimer += deltaTime;
        while (regenTickTimer >= 1f)
        {
            regenTickTimer -= 1f;
            ApplyPerSecondRegen();
        }

        bool anyRemoved = false;
        for (int i = activeBuffs.Count - 1; i >= 0; i--)
        {
            ActiveBuff buff = activeBuffs[i];
            if (buff == null)
            {
                activeBuffs.RemoveAt(i);
                anyRemoved = true;
                continue;
            }

            buff.remainingDuration -= deltaTime;
            if (buff.remainingDuration <= 0f)
            {
                activeBuffs.RemoveAt(i);
                anyRemoved = true;
            }
        }

        if (anyRemoved)
        {
            RecalculateMovementModifiers();
            OnBuffsChanged?.Invoke();
        }
    }

    public void ClearAllBuffs()
    {
        activeBuffs.Clear();
        regenTickTimer = 0f;
        RecalculateMovementModifiers();
        OnBuffsChanged?.Invoke();
    }

    public float GetLuckBonus()
    {
        float luck = 0f;
        for (int i = 0; i < activeBuffs.Count; i++)
        {
            if (activeBuffs[i] != null && activeBuffs[i].effectType == MutationEffectType.LuckBoost)
                luck += activeBuffs[i].bonusValue;
        }
        return luck;
    }

    private void ApplyPerSecondRegen()
    {
        if (playerStats == null) return;

        for (int i = 0; i < activeBuffs.Count; i++)
        {
            ActiveBuff buff = activeBuffs[i];
            if (buff == null || buff.bonusValue <= 0f) continue;

            if (buff.effectType == MutationEffectType.EnergyRegen || buff.effectType == MutationEffectType.RestoreStamina)
                playerStats.RestoreStamina(buff.bonusValue);
            else if (buff.effectType == MutationEffectType.HealHP)
                playerStats.Heal(buff.bonusValue);
        }
    }

    private void RecalculateMovementModifiers()
    {
        if (movement == null) return;

        float speedOffset = 0f;
        float jumpOffset = 0f;

        for (int i = 0; i < activeBuffs.Count; i++)
        {
            ActiveBuff buff = activeBuffs[i];
            if (buff == null) continue;

            if (buff.effectType == MutationEffectType.SpeedBoost)
            {
                speedOffset += buff.isPercent
                    ? (buff.bonusValue / 100f)
                    : (buff.bonusValue / Mathf.Max(1f, movement.walkSpeed));
            }
            else if (buff.effectType == MutationEffectType.JumpBoost)
            {
                jumpOffset += buff.isPercent
                    ? (buff.bonusValue / 100f)
                    : (buff.bonusValue / Mathf.Max(1f, movement.jumpHeight));
            }
        }

        movement.speedMultiplier = Mathf.Clamp(1f + speedOffset, 0.25f, 3.0f);
        movement.jumpMultiplier = Mathf.Clamp(1f + jumpOffset, 0.25f, 2.5f);
    }

    public static bool IsTimedBuffEffect(MutationEffectType type, float duration)
    {
        return type switch
        {
            MutationEffectType.SpeedBoost => true,
            MutationEffectType.JumpBoost => true,
            MutationEffectType.LuckBoost => true,
            MutationEffectType.EnergyRegen => true,
            MutationEffectType.HealHP => duration > 0.05f,
            MutationEffectType.RestoreStamina => duration > 0.05f,
            _ => false
        };
    }

    public static Color GetEffectColor(MutationEffectType type)
    {
        return type switch
        {
            MutationEffectType.SpeedBoost => new Color32(56, 204, 255, 255),
            MutationEffectType.JumpBoost => new Color32(180, 110, 255, 255),
            MutationEffectType.LuckBoost => new Color32(255, 209, 71, 255),
            MutationEffectType.EnergyRegen => new Color32(76, 217, 100, 255),
            MutationEffectType.HealHP => new Color32(235, 82, 82, 255),
            MutationEffectType.RestoreStamina => new Color32(76, 217, 100, 255),
            _ => new Color32(200, 210, 225, 255)
        };
    }

    public static string GetShortEffectLabel(MutationEffectType type)
    {
        return type switch
        {
            MutationEffectType.SpeedBoost => "SPD",
            MutationEffectType.JumpBoost => "JMP",
            MutationEffectType.LuckBoost => "LCK",
            MutationEffectType.EnergyRegen => "REG",
            MutationEffectType.HealHP => "HP+",
            MutationEffectType.RestoreStamina => "STM",
            _ => "BUF"
        };
    }
}
