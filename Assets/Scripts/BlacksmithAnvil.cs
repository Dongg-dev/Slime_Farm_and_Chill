using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public enum AnvilState
{
    Idle,
    HasBlankReady,
    MinigamePlaying
}

public class BlacksmithAnvil : MonoBehaviour
{
    public static BlacksmithAnvil ActiveAnvil { get; private set; }
    public static bool AnyMinigameActive =>
        ActiveAnvil != null && (ActiveAnvil.CurrentState == AnvilState.MinigamePlaying || ActiveAnvil.IsAnvilCameraActive);

    [Header("Tham chiếu hệ thống")]
    public HotbarManager hotbar;
    public CameraFollow cameraFollow;
    public ThirdPersonMovement playerMovement;
    [Tooltip("Vật phẩm đá/quặng vụn hoàn lại nếu phôi bị vỡ khi đập quá tay")]
    public ItemData scrapStoneFallback;

    [Header("Hệ thống Camera Cận Cảnh (AnvilCameraController)")]
    [Tooltip("Điểm neo Camera nhìn chếch xuống mặt đe (~1.2m)")]
    public Transform anvilCamPoint;
    [Min(0.1f)]
    public float cameraTransitionDuration = 0.42f;
    public bool hidePlayerWhileForging = true;
    [Min(0.05f)]
    public float impactShakeDuration = 0.12f;
    [Min(0.01f)]
    public float impactShakeAmplitude = 0.032f;

    [Header("Mô hình 3D Búa, Phôi & Hiệu ứng Va chạm")]
    public Transform anvilHammer3D;
    public Transform forgingBlankTransform;
    public Renderer hotBlankRenderer;
    public ParticleSystem sparkBurstVFX;
    public ParticleSystem breakShatterVFX;
    [Tooltip("Góc X cục bộ của Búa khi giữ sẵn sàng, giơ cao và chạm phôi")]
    public float hammerReadyPitch = -22f;
    public float hammerWindupPitch = -56f;
    public float hammerStrikePitch = 2f;
    [Min(0.08f)]
    public float normalSwingDuration = 0.24f;
    [Min(1f)]
    public float frenzySwingSpeedMultiplier = 2f;

    [Header("Cấu hình Đập Búa Cường Hóa (Risk vs. Reward)")]
    [Min(0.5f)]
    public float interactRadius = 3.2f;
    [Min(1f)]
    public float statusVisibleRadius = 8f;
    public KeyCode startMinigameKey = KeyCode.F;
    [Range(0.05f, 0.25f)]
    public float overLimitDropPerLevel = 0.12f;
    [Range(0.4f, 0.95f)]
    public float firstOverLimitBaseRate = 0.72f;
    [Range(0.05f, 0.4f)]
    public float minSuccessRate = 0.15f;

    [Header("Cấu hình Trạng thái Frenzy")]
    [Min(1f)]
    public float frenzyDuration = 6f;
    [Range(5f, 50f)]
    public float safeHitFrenzyGain = 24f;
    [Range(10f, 60f)]
    public float riskyHitFrenzyGain = 34f;
    [Range(0f, 0.3f)]
    public float frenzySuccessRateBoost = 0.12f;

    [Header("World Status UI")]
    public GameObject worldStatusCanvasRoot;
    public TMP_Text worldStatusText;
    public Image worldProgressFill;

    // Legacy hidden fields
    [HideInInspector] public float targetZoneProgress = 0.72f;
    [HideInInspector] public GameObject minigameCanvasRoot;
    [HideInInspector] public RectTransform shrinkingRingRect;
    [HideInInspector] public RectTransform targetZoneRingRect;
    [HideInInspector] public Image shrinkingRingImage;
    [HideInInspector] public Image temperatureFillImage;
    [HideInInspector] public TMP_Text minigameTitleText;
    [HideInInspector] public TMP_Text beatCounterText;
    [HideInInspector] public TMP_Text temperatureText;
    [HideInInspector] public TMP_Text hitFeedbackText;

    public AnvilState CurrentState { get; private set; } = AnvilState.Idle;
    public ForgedBlankData CurrentBlank { get; private set; }
    public int CurrentEnhanceLevel { get; private set; } = 0;
    public float FrenzyGauge { get; private set; } = 0f;
    public bool IsFrenzyActive { get; private set; } = false;
    public float FrenzyRemainingTime { get; private set; } = 0f;
    public string LastStrikeMessage { get; private set; } = string.Empty;
    public Color LastStrikeColor { get; private set; } = Color.white;
    public bool IsAnvilCameraActive { get; private set; } = false;
    public bool CanAcceptBlank => CurrentState == AnvilState.Idle;

    public static event Action<ItemData, ForgedEquipmentInstance> OnAnyEquipmentForged;
    public event Action OnAnvilStateChanged;
    public event Action<string, Color, bool> OnStrikeResult;
    public event Action<ItemData, ForgedEquipmentInstance> OnEquipmentForged;
    public event Action<ItemData> OnBlankShattered;

    private Transform player;
    private Material runtimeBlankMat;
    private Vector3 hammerBaseLocalRot;
    private bool hammerPoseCaptured = false;
    private bool isHammerSwinging = false;
    private bool isInReboundPhase = false;
    private Coroutine hammerSwingCoroutine;
    private Coroutine cameraTransitionCoroutine;
    private Coroutine cameraShakeCoroutine;
    private Coroutine joltCoroutine;

    private Camera lockedMainCamera;
    private Vector3 savedCamPos;
    private Quaternion savedCamRot;
    private bool hasSavedCameraPose = false;
    private Vector3 activeCamShakeOffset = Vector3.zero;
    private int lastCameraEnterFrame = -1;
    private readonly List<Renderer> hiddenPlayerRenderers = new List<Renderer>();

    private static Sprite cachedRingSprite;

    void Awake()
    {
        ResolveDependencies();
        CaptureHammerPose();
        EnsureWorldStatusUI();
        UpdateBlankVisual(0f);
        SetHammerReadyPose();
        RefreshWorldStatusUI();
    }

    void OnDisable()
    {
        RestorePlayerAndCameraImmediate();
        if (ActiveAnvil == this)
            ActiveAnvil = null;
    }

    void OnDestroy()
    {
        RestorePlayerAndCameraImmediate();
        if (runtimeBlankMat != null)
            Destroy(runtimeBlankMat);
    }

    void Update()
    {
        ResolveDependencies();

        if (IsFrenzyActive)
        {
            FrenzyRemainingTime -= Time.deltaTime;
            if (FrenzyRemainingTime <= 0f)
            {
                FrenzyRemainingTime = 0f;
                IsFrenzyActive = false;
                FrenzyGauge = 0f;
                LastStrikeMessage = "Hết thời gian Frenzy! Thanh Frenzy đã đặt lại về 0.";
                LastStrikeColor = new Color(0.85f, 0.88f, 0.94f, 1f);
                UpdateBlankVisual(GetBlankGlowLevel());
                RefreshWorldStatusUI();
                OnAnvilStateChanged?.Invoke();
            }
        }

        // Xử lý đập búa, chốt đồ (F) & Esc khi đang cận cảnh mặt đe
        if (IsAnvilCameraActive && CurrentState != AnvilState.Idle && CurrentBlank != null)
        {
            bool uiBlockingHandledExternally = BlacksmithUIController.Instance != null && BlacksmithUIController.Instance.IsOpen;
            if (!uiBlockingHandledExternally && Input.GetKeyDown(KeyCode.Escape))
            {
                ExitAnvilCameraMode();
                if (CurrentState == AnvilState.MinigamePlaying)
                    CurrentState = AnvilState.HasBlankReady;
                RefreshWorldStatusUI();
                return;
            }

            if (Time.frameCount <= lastCameraEnterFrame)
                return;

            if (!uiBlockingHandledExternally && Input.GetKeyDown(startMinigameKey))
            {
                FinalizeAndQuench();
                return;
            }

            bool clickedOnOpenViewport = Input.GetMouseButtonDown(0) &&
                                         (EventSystem.current == null || !EventSystem.current.IsPointerOverGameObject());
            bool pressedSpace = Input.GetKeyDown(KeyCode.Space) && !uiBlockingHandledExternally;

            if (clickedOnOpenViewport || pressedSpace)
                TryStrikeEnhance();

            return;
        }

        float dist = player != null ? Vector3.Distance(transform.position, player.position) : float.MaxValue;
        bool inRange = dist <= interactRadius;
        bool showWorldUI = (player != null && dist <= statusVisibleRadius) || CurrentState != AnvilState.Idle;

        if (worldStatusCanvasRoot != null)
        {
            if (worldStatusCanvasRoot.activeSelf != showWorldUI)
                worldStatusCanvasRoot.SetActive(showWorldUI);
            if (showWorldUI)
                RefreshWorldStatusUI();
        }

        if (inRange && CurrentState != AnvilState.Idle && !IsWorldInputBlocked() && Input.GetKeyDown(startMinigameKey))
        {
            if (BlacksmithUIController.Instance != null)
                BlacksmithUIController.Instance.OpenAnvilPanel(this);
            else
                StartMinigame();
        }
    }

    void LateUpdate()
    {
        if (worldStatusCanvasRoot != null && worldStatusCanvasRoot.activeSelf && Camera.main != null)
            worldStatusCanvasRoot.transform.forward = Camera.main.transform.forward;

        // Giữ camera cận cảnh ổn định tại AnvilCamPoint kèm độ rung va chạm (khi không đang tween)
        if (IsAnvilCameraActive && cameraTransitionCoroutine == null && anvilCamPoint != null)
        {
            Camera cam = lockedMainCamera != null ? lockedMainCamera : Camera.main;
            if (cam != null)
            {
                cam.transform.position = anvilCamPoint.position + activeCamShakeOffset;
                cam.transform.rotation = anvilCamPoint.rotation;
            }
        }
    }

    #region AnvilCameraController
    public void EnterAnvilCameraMode()
    {
        ResolveDependencies();
        CaptureHammerPose();

        if (anvilCamPoint == null)
            anvilCamPoint = transform.Find("AnvilCamPoint");
        if (anvilCamPoint == null)
            return;

        if (IsAnvilCameraActive)
        {
            SetHammerVisible(true);
            return;
        }

        ActiveAnvil = this;
        IsAnvilCameraActive = true;
        lastCameraEnterFrame = Time.frameCount;
        SetHammerVisible(true);
        SetHammerReadyPose();

        if (playerMovement != null)
            playerMovement.enabled = false;

        if (hidePlayerWhileForging)
            HidePlayerRenderers();

        Camera cam = Camera.main;
        lockedMainCamera = cam;

        if (cameraFollow != null)
        {
            cameraFollow.IsCameraPaused = true;
            cameraFollow.IsExternalOverride = true;
        }

        if (cam != null)
        {
            if (!hasSavedCameraPose)
            {
                savedCamPos = cam.transform.position;
                savedCamRot = cam.transform.rotation;
                hasSavedCameraPose = true;
            }

            if (cameraTransitionCoroutine != null)
                StopCoroutine(cameraTransitionCoroutine);
            cameraTransitionCoroutine = StartCoroutine(SmoothSlideCamera(
                cam.transform,
                anvilCamPoint.position,
                anvilCamPoint.rotation,
                cameraTransitionDuration,
                null));
        }

        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;
    }

    public void ExitAnvilCameraMode()
    {
        if (!IsAnvilCameraActive)
            return;

        IsAnvilCameraActive = false;
        activeCamShakeOffset = Vector3.zero;
        if (cameraShakeCoroutine != null)
        {
            StopCoroutine(cameraShakeCoroutine);
            cameraShakeCoroutine = null;
        }

        if (ActiveAnvil == this)
            ActiveAnvil = null;

        Camera cam = lockedMainCamera != null ? lockedMainCamera : Camera.main;
        if (cameraTransitionCoroutine != null)
        {
            StopCoroutine(cameraTransitionCoroutine);
            cameraTransitionCoroutine = null;
        }

        if (cam != null && hasSavedCameraPose)
        {
            cameraTransitionCoroutine = StartCoroutine(SmoothSlideCamera(
                cam.transform,
                savedCamPos,
                savedCamRot,
                Mathf.Max(0.2f, cameraTransitionDuration * 0.85f),
                CompleteCameraExitCleanup));
        }
        else
        {
            CompleteCameraExitCleanup();
        }
    }

    private void CompleteCameraExitCleanup()
    {
        cameraTransitionCoroutine = null;
        hasSavedCameraPose = false;
        activeCamShakeOffset = Vector3.zero;

        RestorePlayerRenderers();
        if (playerMovement != null)
            playerMovement.enabled = true;

        if (cameraFollow != null)
        {
            cameraFollow.IsExternalOverride = false;
            bool uiStillOpen = BlacksmithUIController.Instance != null && BlacksmithUIController.Instance.IsOpen;
            cameraFollow.IsCameraPaused = uiStillOpen;
        }
    }

    private void RestorePlayerAndCameraImmediate()
    {
        if (cameraTransitionCoroutine != null)
        {
            StopCoroutine(cameraTransitionCoroutine);
            cameraTransitionCoroutine = null;
        }
        if (cameraShakeCoroutine != null)
        {
            StopCoroutine(cameraShakeCoroutine);
            cameraShakeCoroutine = null;
        }

        IsAnvilCameraActive = false;
        activeCamShakeOffset = Vector3.zero;
        hasSavedCameraPose = false;

        RestorePlayerRenderers();
        if (playerMovement != null)
            playerMovement.enabled = true;

        if (cameraFollow != null)
        {
            cameraFollow.IsExternalOverride = false;
            cameraFollow.IsCameraPaused = false;
        }
    }

    private IEnumerator SmoothSlideCamera(Transform camTf, Vector3 targetPos, Quaternion targetRot, float duration, Action onComplete)
    {
        Vector3 startPos = camTf.position;
        Quaternion startRot = camTf.rotation;
        float elapsed = 0f;
        float safeDur = Mathf.Max(0.05f, duration);

        while (elapsed < safeDur && camTf != null)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / safeDur));
            camTf.position = Vector3.Lerp(startPos, targetPos, t) + activeCamShakeOffset;
            camTf.rotation = Quaternion.Slerp(startRot, targetRot, t);
            yield return null;
        }

        if (camTf != null)
        {
            camTf.position = targetPos + activeCamShakeOffset;
            camTf.rotation = targetRot;
        }

        cameraTransitionCoroutine = null;
        onComplete?.Invoke();
    }

    private void HidePlayerRenderers()
    {
        if (player == null) return;
        hiddenPlayerRenderers.Clear();
        Renderer[] renderers = player.GetComponentsInChildren<Renderer>(true);
        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i] != null && renderers[i].enabled)
            {
                hiddenPlayerRenderers.Add(renderers[i]);
                renderers[i].enabled = false;
            }
        }
    }

    private void RestorePlayerRenderers()
    {
        for (int i = 0; i < hiddenPlayerRenderers.Count; i++)
        {
            if (hiddenPlayerRenderers[i] != null)
                hiddenPlayerRenderers[i].enabled = true;
        }
        hiddenPlayerRenderers.Clear();
    }
    #endregion

    public bool ReceiveHotBlank(ForgedBlankData blank)
    {
        return ReceiveForgedBlank(blank);
    }

    public bool ReceiveForgedBlank(ForgedBlankData blank)
    {
        if (!CanAcceptBlank || blank == null) return false;

        CurrentBlank = blank;
        CurrentEnhanceLevel = 0;
        CurrentState = AnvilState.HasBlankReady;
        LastStrikeMessage = $"Đặt Phôi [{MutationRarityUtility.GetDisplayName(blank.blankRarity)}] lên đe. Bấm Chuột trái hoặc [Space] để đập búa!";
        LastStrikeColor = MutationRarityUtility.GetColor(blank.blankRarity);
        UpdateBlankVisual(GetBlankGlowLevel());
        SetHammerReadyPose();
        RefreshWorldStatusUI();
        OnAnvilStateChanged?.Invoke();

        string alloyLabel = !string.IsNullOrWhiteSpace(blank.alloyName)
            ? blank.alloyName
            : (blank.alloyData != null ? blank.alloyData.alloyName : "Hợp kim");
        Debug.Log($"Đe Rèn đã nhận Phôi Đúc [{MutationRarityUtility.GetDisplayName(blank.blankRarity)}] {alloyLabel} (An toàn +{blank.safeEnhanceLimit})!");
        return true;
    }

    public void StartMinigame()
    {
        if (CurrentState == AnvilState.Idle || CurrentBlank == null) return;
        ActiveAnvil = this;
        CurrentState = AnvilState.MinigamePlaying;
        EnterAnvilCameraMode();
        RefreshWorldStatusUI();
        OnAnvilStateChanged?.Invoke();
    }

    public void GetNextEnhanceRates(out float successChance, out float breakChance)
    {
        if (CurrentBlank == null)
        {
            successChance = 0f;
            breakChance = 0f;
            return;
        }

        if (CurrentEnhanceLevel < CurrentBlank.safeEnhanceLimit)
        {
            successChance = 1f;
            breakChance = 0f;
            return;
        }

        int overLevels = CurrentEnhanceLevel - CurrentBlank.safeEnhanceLimit;
        float raw = firstOverLimitBaseRate - (overLevels * overLimitDropPerLevel) + CurrentBlank.successRateBonus;
        if (IsFrenzyActive)
            raw += frenzySuccessRateBoost;

        successChance = Mathf.Clamp(raw, minSuccessRate, 0.96f);
        breakChance = IsFrenzyActive ? 0f : Mathf.Clamp01(1f - successChance);
    }

    public ForgedEquipmentInstance BuildPreviewInstance(int enhanceLevelOverride)
    {
        if (CurrentBlank == null) return null;

        MoltenAlloyData alloy = CurrentBlank.alloyData;
        float lightFactor = alloy != null ? Mathf.Clamp01(alloy.averageLightness / 100f) : 0.25f;
        float rolledSpeed = Mathf.Round((0.92f + lightFactor * 0.45f) * 100f) * 0.01f;
        float polishScore = Mathf.Clamp01(CurrentBlank.blankScore * 0.72f + Mathf.Min(0.28f, enhanceLevelOverride * 0.03f));

        MutationRarity effectiveRarity = CurrentBlank.blankRarity;
        if (enhanceLevelOverride >= 8 && effectiveRarity < MutationRarity.Legendary)
            effectiveRarity = (MutationRarity)Mathf.Min((int)MutationRarity.Legendary, (int)effectiveRarity + 1);

        WeaponTrait trait = CurrentBlank.specialTrait;
        if (trait == WeaponTrait.None && (effectiveRarity == MutationRarity.Epic || effectiveRarity == MutationRarity.Legendary))
            trait = RollTraitForEquipment(CurrentBlank.moldType, alloy);

        ForgedEquipmentInstance inst = new ForgedEquipmentInstance
        {
            isForged = true,
            blankRarity = CurrentBlank.blankRarity,
            blankScore = CurrentBlank.blankScore,
            alloyName = CurrentBlank.alloyName,
            alloyColor = CurrentBlank.alloyColor,
            customAlloyName = CurrentBlank.alloyName,
            enhanceLevel = Mathf.Max(0, enhanceLevelOverride),
            safeEnhanceLimit = CurrentBlank.safeEnhanceLimit,
            successRateBonus = CurrentBlank.successRateBonus,
            baseDamage = CurrentBlank.baseDamage,
            baseToolPower = CurrentBlank.baseToolPower,
            rolledAttackSpeed = rolledSpeed,
            specialTrait = trait,
            forgeScore = polishScore,
            rarity = effectiveRarity
        };
        inst.rolledDamage = inst.GetEffectiveDamage();
        inst.rolledToolPower = inst.GetEffectiveToolPower();
        return inst;
    }

    public bool TryStrikeEnhance()
    {
        if (CurrentBlank == null || CurrentState == AnvilState.Idle)
            return false;

        if (isHammerSwinging && !isInReboundPhase)
            return false;

        if (hammerSwingCoroutine != null)
            StopCoroutine(hammerSwingCoroutine);

        hammerSwingCoroutine = StartCoroutine(HammerStrikeRoutine());
        return true;
    }

    private IEnumerator HammerStrikeRoutine()
    {
        CaptureHammerPose();
        isHammerSwinging = true;
        isInReboundPhase = false;

        float speedMult = IsFrenzyActive ? Mathf.Max(1f, frenzySwingSpeedMultiplier) : 1f;
        float totalDur = Mathf.Max(0.08f, normalSwingDuration / speedMult);
        float windupDur = totalDur * 0.36f;
        float slamDur = totalDur * 0.24f;
        float reboundDur = totalDur * 0.40f;

        // 1. Giơ búa lên cao
        float t = 0f;
        while (t < windupDur)
        {
            t += Time.unscaledDeltaTime;
            float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / windupDur));
            SetHammerPitch(Mathf.Lerp(hammerReadyPitch, hammerWindupPitch, k));
            yield return null;
        }

        // 2. Nện mạnh đầu búa xuống mặt phôi
        t = 0f;
        while (t < slamDur)
        {
            t += Time.unscaledDeltaTime;
            float p = Mathf.Clamp01(t / slamDur);
            float k = p * p; // gia tốc nện xuống
            SetHammerPitch(Mathf.Lerp(hammerWindupPitch, hammerStrikePitch, k));
            yield return null;
        }
        SetHammerPitch(hammerStrikePitch);

        // 3. Đúng khoảnh khắc đầu búa chạm phôi: tính kết quả & tung Impact Juice!
        ResolveStrikeImpact();

        // 4. Nảy búa hồi về tư thế sẵn sàng
        isInReboundPhase = true;
        t = 0f;
        while (t < reboundDur)
        {
            t += Time.unscaledDeltaTime;
            float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / reboundDur));
            SetHammerPitch(Mathf.Lerp(hammerStrikePitch, hammerReadyPitch, k));
            yield return null;
        }

        SetHammerReadyPose();
        isHammerSwinging = false;
        isInReboundPhase = false;
        hammerSwingCoroutine = null;
    }

    private void ResolveStrikeImpact()
    {
        if (CurrentBlank == null || CurrentState == AnvilState.Idle)
            return;

        GetNextEnhanceRates(out float successChance, out float breakChance);
        float roll = UnityEngine.Random.value;

        if (roll <= successChance)
        {
            CurrentEnhanceLevel++;
            TriggerSparkBurst();
            TriggerImpactCameraShake(impactShakeDuration, impactShakeAmplitude * (IsFrenzyActive ? 1.3f : 1f));
            TriggerBlankBounce();

            bool triggeredFrenzyNow = false;
            if (!IsFrenzyActive)
            {
                bool wasSafe = CurrentEnhanceLevel <= CurrentBlank.safeEnhanceLimit;
                float gain = wasSafe ? safeHitFrenzyGain : riskyHitFrenzyGain;
                FrenzyGauge = Mathf.Min(100f, FrenzyGauge + gain);

                if (FrenzyGauge >= 100f)
                {
                    IsFrenzyActive = true;
                    FrenzyRemainingTime = frenzyDuration;
                    triggeredFrenzyNow = true;
                }
            }

            if (triggeredFrenzyNow)
            {
                LastStrikeMessage = "FRENZY!";
                LastStrikeColor = new Color(1f, 0.86f, 0.20f, 1f);
            }
            else if (IsFrenzyActive)
            {
                LastStrikeMessage = $"FRENZY! +{CurrentEnhanceLevel}";
                LastStrikeColor = new Color(1f, 0.82f, 0.24f, 1f);
            }
            else
            {
                LastStrikeMessage = "THÀNH CÔNG!";
                LastStrikeColor = new Color(0.36f, 0.95f, 0.52f, 1f);
            }

            UpdateBlankVisual(GetBlankGlowLevel());
            RefreshWorldStatusUI();
            OnStrikeResult?.Invoke(LastStrikeMessage, LastStrikeColor, true);
            OnAnvilStateChanged?.Invoke();
            return;
        }

        // Trong chế độ Frenzy: 0% vỡ, chỉ hụt nhịp không lên cấp
        if (IsFrenzyActive || breakChance <= 0f)
        {
            TriggerSparkBurst();
            TriggerImpactCameraShake(impactShakeDuration * 0.75f, impactShakeAmplitude * 0.65f);
            TriggerBlankBounce();
            LastStrikeMessage = "TRƯỢT NHỊP! (0% VỠ)";
            LastStrikeColor = new Color(1f, 0.72f, 0.26f, 1f);
            RefreshWorldStatusUI();
            OnStrikeResult?.Invoke(LastStrikeMessage, LastStrikeColor, false);
            OnAnvilStateChanged?.Invoke();
            return;
        }

        // Thất bại ngoài Frenzy -> Phôi vỡ nát!
        OnStrikeResult?.Invoke("PHÔI VỠ!", new Color(1f, 0.30f, 0.28f, 1f), false);
        ShatterCurrentBlank();
    }

    public bool FinalizeAndQuench()
    {
        if (CurrentBlank == null || CurrentState == AnvilState.Idle)
            return false;

        ForgedBlankData blank = CurrentBlank;
        ForgedEquipmentInstance forged = BuildPreviewInstance(CurrentEnhanceLevel);
        ItemData baseItem = blank.targetBaseItem;

        TriggerSparkBurst();
        ExitAnvilCameraMode();

        CurrentBlank = null;
        CurrentEnhanceLevel = 0;
        CurrentState = AnvilState.Idle;
        IsFrenzyActive = false;
        FrenzyRemainingTime = 0f;
        LastStrikeMessage = string.Empty;

        UpdateBlankVisual(0f);
        RefreshWorldStatusUI();

        if (baseItem != null && hotbar != null && forged != null)
        {
            bool added = hotbar.AddItem(baseItem, 1, null, forged);
            if (added)
                Debug.Log($"Nhúng nước chốt đồ thành công: {forged.FormatDisplayName(baseItem)}!\n{forged.GetSummary(true)}");
            else
                Debug.LogWarning("Túi đồ đầy khi nhận trang bị vừa chốt!");
        }

        OnAnvilStateChanged?.Invoke();
        OnEquipmentForged?.Invoke(baseItem, forged);
        OnAnyEquipmentForged?.Invoke(baseItem, forged);
        return true;
    }

    private void ShatterCurrentBlank()
    {
        ForgedBlankData brokenBlank = CurrentBlank;
        ItemData scrapItem = ResolveScrapItem(brokenBlank);

        TriggerBreakShatter();
        TriggerImpactCameraShake(impactShakeDuration, impactShakeAmplitude * 1.9f);

        CurrentBlank = null;
        CurrentEnhanceLevel = 0;
        CurrentState = AnvilState.Idle;
        IsFrenzyActive = false;
        FrenzyRemainingTime = 0f;
        LastStrikeMessage = scrapItem != null
            ? $"PHÔI ĐÃ VỠ NÁT! Thu hồi được x1 {scrapItem.itemName}."
            : "PHÔI ĐÃ VỠ NÁT!";
        LastStrikeColor = new Color(1f, 0.34f, 0.32f, 1f);

        UpdateBlankVisual(0f); // Ẩn ForgingBlank3D ngay khi vỡ
        RefreshWorldStatusUI();

        if (scrapItem != null && hotbar != null)
            hotbar.AddItem(scrapItem, 1);

        Debug.LogWarning(LastStrikeMessage);
        OnAnvilStateChanged?.Invoke();
        OnBlankShattered?.Invoke(scrapItem);
    }

    private ItemData ResolveScrapItem(ForgedBlankData blank)
    {
        if (scrapStoneFallback != null)
            return scrapStoneFallback;

        if (blank != null && blank.alloyData != null && blank.alloyData.sourceOres != null && blank.alloyData.sourceOres.Count > 0)
            return blank.alloyData.sourceOres[0];

        return null;
    }

    private void TriggerSparkBurst()
    {
        if (sparkBurstVFX != null)
        {
            sparkBurstVFX.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            sparkBurstVFX.Play(true);
        }
    }

    private void TriggerBreakShatter()
    {
        if (breakShatterVFX != null)
        {
            breakShatterVFX.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            breakShatterVFX.Play(true);
        }
    }

    private void TriggerImpactCameraShake(float duration, float amplitude)
    {
        if (IsAnvilCameraActive)
        {
            if (cameraShakeCoroutine != null)
                StopCoroutine(cameraShakeCoroutine);
            cameraShakeCoroutine = StartCoroutine(AnvilCameraShakeRoutine(duration, amplitude));
        }
        else if (cameraFollow != null)
        {
            cameraFollow.ShakeCamera(duration, amplitude);
        }
    }

    private IEnumerator AnvilCameraShakeRoutine(float duration, float amplitude)
    {
        float elapsed = 0f;
        float safeDur = Mathf.Max(0.02f, duration);
        while (elapsed < safeDur)
        {
            elapsed += Time.unscaledDeltaTime;
            float decay = 1f - Mathf.Clamp01(elapsed / safeDur);
            activeCamShakeOffset = UnityEngine.Random.insideUnitSphere * (amplitude * decay);
            yield return null;
        }
        activeCamShakeOffset = Vector3.zero;
        cameraShakeCoroutine = null;
    }

    private void TriggerBlankBounce()
    {
        if (joltCoroutine != null)
            StopCoroutine(joltCoroutine);
        joltCoroutine = StartCoroutine(JoltRoutine());
    }

    private IEnumerator JoltRoutine()
    {
        Transform visual = forgingBlankTransform != null
            ? forgingBlankTransform
            : (hotBlankRenderer != null ? hotBlankRenderer.transform : null);
        if (visual == null) yield break;

        Vector3 origScale = visual.localScale;
        Vector3 origPos = visual.localPosition;
        visual.localScale = new Vector3(origScale.x * 1.18f, origScale.y * 0.68f, origScale.z * 1.18f);
        visual.localPosition = origPos + Vector3.up * 0.02f;
        yield return new WaitForSecondsRealtime(0.07f);
        visual.localScale = origScale;
        visual.localPosition = origPos;
        joltCoroutine = null;
    }

    private float GetBlankGlowLevel()
    {
        if (CurrentBlank == null || CurrentState == AnvilState.Idle) return 0f;
        float rarityBoost = (int)CurrentBlank.blankRarity * 0.45f;
        float levelBoost = CurrentEnhanceLevel * 0.32f;
        float frenzyBoost = IsFrenzyActive ? 1.15f : 0f;
        return Mathf.Clamp(0.85f + rarityBoost + levelBoost + frenzyBoost, 0.5f, 5.0f);
    }

    private void UpdateBlankVisual(float glowIntensity)
    {
        if (hotBlankRenderer == null) return;

        bool visible = CurrentState != AnvilState.Idle && CurrentBlank != null;
        if (forgingBlankTransform != null)
            forgingBlankTransform.gameObject.SetActive(visible);
        hotBlankRenderer.enabled = visible;
        if (!visible) return;

        if (runtimeBlankMat == null)
        {
            Shader s = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            if (s != null)
            {
                runtimeBlankMat = new Material(s);
                hotBlankRenderer.sharedMaterial = runtimeBlankMat;
            }
        }

        if (runtimeBlankMat != null)
        {
            Color rarityCol = GetRarityGlowColor(CurrentBlank.blankRarity);
            Color baseAlloy = CurrentBlank.alloyColor;
            Color albedo = Color.Lerp(baseAlloy, rarityCol, Mathf.Clamp01(0.45f + CurrentEnhanceLevel * 0.04f));
            Color emissionCol = IsFrenzyActive
                ? Color.Lerp(rarityCol, new Color(1f, 0.85f, 0.25f, 1f), 0.65f)
                : rarityCol;

            if (runtimeBlankMat.HasProperty("_BaseColor")) runtimeBlankMat.SetColor("_BaseColor", albedo);
            if (runtimeBlankMat.HasProperty("_Color")) runtimeBlankMat.SetColor("_Color", albedo);
            if (runtimeBlankMat.HasProperty("_EmissionColor"))
            {
                runtimeBlankMat.EnableKeyword("_EMISSION");
                runtimeBlankMat.SetColor("_EmissionColor", emissionCol * glowIntensity);
            }
        }
    }

    private static Color GetRarityGlowColor(MutationRarity rarity)
    {
        return rarity switch
        {
            MutationRarity.Common => new Color(1.00f, 0.48f, 0.16f, 1f),
            MutationRarity.Uncommon => new Color(0.35f, 0.95f, 0.46f, 1f),
            MutationRarity.Rare => new Color(0.24f, 0.74f, 1.00f, 1f),
            MutationRarity.Epic => new Color(0.78f, 0.34f, 1.00f, 1f),
            MutationRarity.Legendary => new Color(1.00f, 0.84f, 0.22f, 1f),
            _ => new Color(1.00f, 0.48f, 0.16f, 1f)
        };
    }

    private void CaptureHammerPose()
    {
        if (hammerPoseCaptured || anvilHammer3D == null) return;
        hammerBaseLocalRot = anvilHammer3D.localEulerAngles;
        hammerPoseCaptured = true;
    }

    private void SetHammerReadyPose()
    {
        if (anvilHammer3D == null) return;
        CaptureHammerPose();
        SetHammerPitch(hammerReadyPitch);
    }

    private void SetHammerPitch(float pitchOffset)
    {
        if (anvilHammer3D == null) return;
        anvilHammer3D.localEulerAngles = new Vector3(hammerBaseLocalRot.x + pitchOffset, hammerBaseLocalRot.y, hammerBaseLocalRot.z);
    }

    private void SetHammerVisible(bool visible)
    {
        if (anvilHammer3D != null && anvilHammer3D.gameObject.activeSelf != visible)
            anvilHammer3D.gameObject.SetActive(visible);
    }

    private static WeaponTrait RollTraitForEquipment(CastingMoldType mold, MoltenAlloyData alloy)
    {
        if (alloy != null && alloy.guaranteedTraitHint != WeaponTrait.None)
            return alloy.guaranteedTraitHint;

        if (mold == CastingMoldType.Pickaxe || mold == CastingMoldType.Axe || mold == CastingMoldType.Hoe)
        {
            WeaponTrait[] toolPool = { WeaponTrait.DoubleDrop, WeaponTrait.FireStrike, WeaponTrait.CriticalStrike };
            return toolPool[UnityEngine.Random.Range(0, toolPool.Length)];
        }

        WeaponTrait[] weaponPool = { WeaponTrait.FireStrike, WeaponTrait.Vampiric, WeaponTrait.CriticalStrike, WeaponTrait.DoubleDrop };
        return weaponPool[UnityEngine.Random.Range(0, weaponPool.Length)];
    }

    public void EnsureWorldStatusUI()
    {
        Transform existing = transform.Find("AnvilStatusCanvas");
        if (existing != null) worldStatusCanvasRoot = existing.gameObject;

        if (worldStatusCanvasRoot == null)
        {
            worldStatusCanvasRoot = new GameObject("AnvilStatusCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            worldStatusCanvasRoot.transform.SetParent(transform, false);
            worldStatusCanvasRoot.transform.localPosition = new Vector3(0f, 1.95f, 0f);
            worldStatusCanvasRoot.transform.localScale = Vector3.one * 0.01f;
        }

        worldStatusCanvasRoot.GetComponent<RectTransform>().sizeDelta = new Vector2(400f, 92f);
        worldStatusCanvasRoot.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;

        worldStatusText = worldStatusCanvasRoot.GetComponentInChildren<TMP_Text>(true);
        worldProgressFill = worldStatusCanvasRoot.transform.Find("Panel/ProgressBg/Fill")?.GetComponent<Image>();
        if (worldStatusText == null || worldProgressFill == null)
            SmeltingFurnace.BuildWorldStatusChildren(worldStatusCanvasRoot.transform, out worldStatusText, out worldProgressFill);
    }

    private void RefreshWorldStatusUI()
    {
        if (worldStatusText == null) return;

        if (CurrentState == AnvilState.Idle || CurrentBlank == null)
        {
            if (worldProgressFill != null) worldProgressFill.fillAmount = 0f;
            worldStatusText.text = "Đe Rèn (Trống)\nCần Phôi Đúc từ Bàn Khuôn Đúc";
        }
        else
        {
            if (worldProgressFill != null)
            {
                worldProgressFill.fillAmount = Mathf.Clamp01(FrenzyGauge / 100f);
                worldProgressFill.color = IsFrenzyActive ? new Color(1f, 0.82f, 0.16f, 1f) : new Color(1f, 0.45f, 0.14f, 1f);
            }
            string alloyLabel = !string.IsNullOrWhiteSpace(CurrentBlank.alloyName) ? CurrentBlank.alloyName : "Hợp kim";
            worldStatusText.text = $"Phôi {alloyLabel} +{CurrentEnhanceLevel}\nNhấn [{startMinigameKey}] Rèn Cận Cảnh";
        }
    }

    public static Sprite GetRingSprite()
    {
        if (cachedRingSprite != null) return cachedRingSprite;

        const int size = 128;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        float half = size * 0.5f;
        float outerR = half - 3f;
        float innerR = half - 13f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = x - half + 0.5f;
                float dy = y - half + 0.5f;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float alpha = (d <= outerR && d >= innerR) ? 1f : 0f;
                if (alpha > 0f)
                {
                    float edgeOuter = Mathf.Clamp01(outerR - d);
                    float edgeInner = Mathf.Clamp01(d - innerR);
                    alpha = Mathf.Min(edgeOuter, edgeInner);
                }
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }
        tex.Apply();
        cachedRingSprite = Sprite.Create(tex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f));
        return cachedRingSprite;
    }

    private bool IsWorldInputBlocked()
    {
        if (TimeManager.Instance != null && TimeManager.Instance.IsSleeping) return true;
        if (hotbar != null && (hotbar.IsInventoryOpen || (hotbar.inventoryController != null && hotbar.inventoryController.IsOpen))) return true;
        if (ShopUIController.Instance != null && ShopUIController.Instance.IsOpen) return true;
        if (ForgeUIController.Instance != null && ForgeUIController.Instance.IsOpen) return true;
        if (BlacksmithUIController.Instance != null && BlacksmithUIController.Instance.IsOpen) return true;
        return false;
    }

    private void ResolveDependencies()
    {
        if (player == null)
        {
            GameObject p = GameObject.FindGameObjectWithTag("Player");
            if (p != null) player = p.transform;
        }
        if (playerMovement == null && player != null)
            playerMovement = player.GetComponent<ThirdPersonMovement>();
        if (hotbar == null)
            hotbar = FindAnyObjectByType<HotbarManager>();
        if (cameraFollow == null)
            cameraFollow = FindAnyObjectByType<CameraFollow>();
    }
}
