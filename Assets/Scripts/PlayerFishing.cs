using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public enum FishingState
{
    Idle,
    ChargingCast,
    WaitingForBite,
    BiteWindow,
    FightingFish
}

public class PlayerFishing : MonoBehaviour
{
    public static PlayerFishing Instance { get; private set; }
    public static bool IsAnyFishingActive => Instance != null && Instance.CurrentState != FishingState.Idle;

    [Header("Tham chiếu Hệ thống")]
    public HotbarManager hotbar;
    public PlayerStats playerStats;
    public ThirdPersonMovement movement;
    public CameraFollow cameraFollow;
    public HeldEquipmentVisual heldVisual;
    public LineRenderer fishingLine;
    public Transform fallbackRodTip;
    public GameObject bobberPrefab;

    [Header("Danh sách Loài Cá Có Thể Câu")]
    public List<ItemData> availableFishSpecies = new List<ItemData>();

    [Header("Thông số Quăng Cần & Cắn Câu")]
    [Min(1f)]
    public float minCastDistance = 3.5f;
    [Min(0.2f)]
    public float chargeSpeed = 0.85f;
    [Min(2f)]
    public float biteStaminaCost = 5f;
    [Min(0.5f)]
    public float biteWindowDuration = 1.2f;
    [Min(0.5f)]
    public float catchDistanceThreshold = 1.5f;

    [Header("Camera Góc Chéo 3/4 Bố Cục 1/3 & Đổi Bên")]
    [Min(0.8f)]
    public float camDistance = 2.3f;
    [Min(0.4f)]
    public float camHeight = 1.75f;
    [Min(0f)]
    public float sideOffset = 1.8f;
    [Min(1f)]
    public float lookForwardDist = 5.0f;
    public float lookTargetHeight = 1.0f;
    public float lookSideOffset = 0.25f;
    [Min(0.5f)]
    public float sideSwapSpeed = 4f;
    public bool invertSideSwap = false;
    [Min(0.02f)]
    public float camSmoothTime = 0.14f;
    [Min(1f)]
    public float camRotSlerpSpeed = 8f;
    [Min(0.1f)]
    public float cameraReturnDuration = 0.32f;

    [Header("Rung Camera Theo Lực Kéo (Perlin Noise)")]
    [Min(0f)]
    public float hookBurstShakeAmplitude = 0.08f;
    [Min(0.05f)]
    public float hookBurstShakeDuration = 0.22f;
    [Min(1f)]
    public float perlinShakeFrequency = 22f;

    [Header("Thông số Độ Căng Dây (0.0 – 1.0)")]
    [SerializeField, Range(0f, 0.9f)]
    private float initialHookTension = 0.2f;
    [SerializeField, Min(0f)]
    private float thrashReelTensionRate = 0.45f;
    [SerializeField, Min(0f)]
    private float oppositeSideTensionRate = 0.28f;
    [SerializeField, Min(0f)]
    private float normalSideTensionRate = 0.12f;
    [SerializeField, Min(1f)]
    private float counterSteerTireSpeed = 2.0f;
    [SerializeField, Min(0f)]
    private float restReelTensionRate = 0.15f;
    [SerializeField, Min(0f)]
    private float slackRecoverTensionRate = 0.4f;

    [Header("Hệ thống Bóng Cá 3D Dưới Nước")]
    [Min(1f)]
    public float shadowAttractRadius = 7f;
    [Min(0.2f)]
    public float shadowSpookRadius = 0.7f;
    [Min(2f)]
    public float fallbackShadowMinDelay = 6f;
    [Min(3f)]
    public float fallbackShadowMaxDelay = 10f;

    [Header("Thông số Dây Câu (LineRenderer)")]
    [Range(8, 32)]
    public int lineSegmentCount = 22;
    [Min(0.005f)]
    public float lineWidth = 0.022f;

    [Header("Giao diện FishingHUD trên Canvas")]
    public GameObject fishingHudRoot;
    public GameObject castPowerGroup;
    public Image castPowerFill;
    public TMP_Text castPowerText;

    public GameObject waitingGroup;
    public TMP_Text waitingStatusText;

    public GameObject biteAlertGroup;
    public TMP_Text biteAlertText;

    public GameObject fightingGroup;
    public RectTransform tensionBarRect;
    public Image tensionBarFill;
    public TMP_Text tensionBarText;
    public Image fishDistanceBarFill;
    public TMP_Text fishDistanceText;
    public TMP_Text fightStatusText;

    public GameObject catchPopupGroup;
    public Outline catchPopupOutline;
    public TMP_Text catchTitleText;
    public TMP_Text catchDetailText;

    public FishingState CurrentState { get; private set; } = FishingState.Idle;
    public float CastPowerNormalized { get; private set; } = 0f;
    public float LineTension { get; private set; } = 0f;
    public bool IsFishThrashing { get; private set; } = false;
    public float ThrashDirection { get; private set; } = 1f;
    public bool IsReeling { get; private set; } = false;
    public bool IsPullingSide { get; private set; } = false;
    public float SteerInput { get; private set; } = 0f;
    public float BobberAngleOffsetDeg { get; private set; } = 0f;
    public float LastNibbleTime { get; private set; } = -10f;
    public ItemData HookedFishItem { get; private set; }

    private FishingBobber activeBobber;
    private bool isBobberInFlight = false;
    private float chargeTimer = 0f;
    private float waitRemaining = 0f;
    private readonly List<float> scheduledNibbleTimes = new List<float>();
    private float biteWindowRemaining = 0f;

    // Fighting fish state
    private float fishCurrentDistance = 6f;
    private float fishMaxDistanceLimit = 18f;
    private float fishPhaseRemaining = 0f;
    private float fishAngleRad = 0f;
    private Vector3 castForwardFlat = Vector3.forward;
    private CaughtFishInstance pendingFishInstance;
    private string pendingBaitSourceName = string.Empty;
    private float pendingWeightMultiplier = 1f;
    private float pendingRarityMultiplier = 1f;
    private float effectiveFightStrength = 10f;
    private FishShadow activeTargetShadow;
    private bool waitingForShadowCallback = false;
    private float fallbackShadowTimer = 0f;
    private bool isUsingTimerOnlyFallback = false;

    // Runtime HUD & Catch popup timers
    private float catchPopupRemaining = 0f;
    private Vector2 tensionBarBaseAnchoredPos;
    private bool hasCapturedTensionPos = false;
    private float fightMaxStartDistance = 12f;

    // Camera khóa trục thẳng bố cục 1/3 & Perlin noise shake state
    private Collider playerCollider;
    private Camera activeMainCamera;
    private Transform savedCamParent;
    private Vector3 savedCamPosition;
    private Quaternion savedCamRotation;
    private Behaviour cinemachineBrainBehaviour;
    private bool savedCameraFollowWasEnabled = false;
    private bool savedCinemachineWasEnabled = false;
    private bool hasSavedOriginalCamera = false;
    private bool isFishingCameraActive = false;
    private Vector3 castForward = Vector3.forward;
    private Vector3 castRight = Vector3.right;
    private float currentSide = 1f;
    private float targetSide = 1f;
    private Vector3 currentCamBasePos;
    private Quaternion currentCamBaseRot;
    private Vector3 camSmoothVelocity = Vector3.zero;
    private float perlinShakeClock = 0f;
    private float hookShakeTimer = 0f;
    private float hookShakeDuration = 0.22f;
    private float hookShakeStrength = 0f;
    private Coroutine cameraReturnCoroutine;

    private static Material cachedLineMat;
    private static Material cachedFishModelMat;
    private static Material cachedFishGoldMat;
    private static Sprite cachedWhiteSprite;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }
        Instance = this;
        ResolveDependencies();
        EnsureLineRenderer();
        EnsureFishingHUD();
        CaptureTensionBarPos();
        RefreshHudVisibility();
    }

    void OnDisable()
    {
        if (CurrentState != FishingState.Idle)
            CancelFishingImmediate();
        else
            RestoreFishingCameraImmediate();
    }

    void OnDestroy()
    {
        RestoreFishingCameraImmediate();
        if (Instance == this)
            Instance = null;
    }

    void Update()
    {
        ResolveDependencies();

        if (catchPopupRemaining > 0f)
        {
            catchPopupRemaining -= Time.deltaTime;
            if (catchPopupRemaining <= 0f)
            {
                catchPopupRemaining = 0f;
                RefreshHudVisibility();
            }
        }

        bool holdingRod = IsHoldingFishingRod();
        if (!holdingRod || IsInputBlockedByOtherSystems())
        {
            if (CurrentState != FishingState.Idle)
                CancelFishing(null);
            return;
        }

        // Bấm Esc hoặc Chuột phải bất cứ lúc nào để thu cần và mở khóa di chuyển
        if (CurrentState != FishingState.Idle && (Input.GetKeyDown(KeyCode.Escape) || Input.GetMouseButtonDown(1)))
        {
            CancelFishing("Đã thu cần câu.");
            return;
        }

        switch (CurrentState)
        {
            case FishingState.Idle:
                LineTension = 0f;
                UpdateIdleState();
                break;
            case FishingState.ChargingCast:
                LineTension = 0f;
                UpdateChargingCastState();
                break;
            case FishingState.WaitingForBite:
                LineTension = 0f;
                UpdateWaitingForBiteState();
                break;
            case FishingState.BiteWindow:
                LineTension = 0f;
                UpdateBiteWindowState();
                break;
            case FishingState.FightingFish:
                UpdateFightingFishState();
                break;
        }

        if (CurrentState != FishingState.FightingFish)
            LineTension = 0f;
    }

    void LateUpdate()
    {
        UpdateFishingCamera();
        UpdateFishingLineRenderer();
    }

    private void UpdateIdleState()
    {
        if (Cursor.lockState == CursorLockMode.Locked || (EventSystem.current == null || !EventSystem.current.IsPointerOverGameObject()))
        {
            if (Input.GetMouseButtonDown(0))
            {
                BeginChargingCast();
            }
        }
    }

    private void BeginChargingCast()
    {
        CurrentState = FishingState.ChargingCast;
        CastPowerNormalized = 0f;
        chargeTimer = 0f;
        LineTension = 0f;
        IsReeling = false;
        IsPullingSide = false;
        SteerInput = 0f;
        BobberAngleOffsetDeg = 0f;

        castForwardFlat = GetCameraAimForwardFlat();
        if (castForwardFlat.sqrMagnitude > 0.001f)
            transform.rotation = Quaternion.LookRotation(castForwardFlat, Vector3.up);

        if (movement != null)
            movement.enabled = false;

        EnterFishingCamera();
        SetHudVisible(true);
        UpdateHudVisuals();
    }

    private void UpdateChargingCastState()
    {
        chargeTimer += Time.deltaTime * chargeSpeed;
        CastPowerNormalized = Mathf.PingPong(chargeTimer, 1f);
        UpdateHudVisuals();

        if (Input.GetMouseButtonUp(0))
        {
            LaunchBobberCast(Mathf.Clamp(CastPowerNormalized, 0.15f, 1f));
        }
    }

    private void LaunchBobberCast(float power)
    {
        ItemData rod = hotbar != null ? hotbar.CurrentItem : null;
        float maxRange = rod != null ? Mathf.Max(minCastDistance + 1f, rod.maxCastDistance) : 12f;
        float castDist = Mathf.Lerp(minCastDistance, maxRange, power);

        Vector3 forward = castForwardFlat;
        if (forward.sqrMagnitude < 0.001f)
            forward = GetCameraAimForwardFlat();
        forward.Normalize();
        castForwardFlat = forward;
        transform.rotation = Quaternion.LookRotation(forward, Vector3.up);

        Vector3 startPos = GetRodTipWorldPosition();
        Vector3 targetPos = transform.position + forward * castDist;
        if (FishingBobber.TryDetectWaterBelow(new Vector3(targetPos.x, transform.position.y + 1.5f, targetPos.z), 8f, out float aimWaterY, out _))
            targetPos.y = aimWaterY;
        else
            targetPos.y = transform.position.y - 0.6f;

        GameObject bobberGo = bobberPrefab != null
            ? Instantiate(bobberPrefab, startPos, Quaternion.identity)
            : new GameObject("FishingBobber");
        activeBobber = bobberGo.GetComponent<FishingBobber>() ?? bobberGo.AddComponent<FishingBobber>();
        activeBobber.OnLandedInWater += HandleBobberLandedInWater;
        activeBobber.OnHitGround += HandleBobberHitGround;

        isBobberInFlight = true;
        activeTargetShadow = null;
        waitingForShadowCallback = false;
        fallbackShadowTimer = 0f;
        isUsingTimerOnlyFallback = false;
        CurrentState = FishingState.WaitingForBite;
        waitRemaining = UnityEngine.Random.Range(3.0f, 8.0f);
        scheduledNibbleTimes.Clear();

        float arc = Mathf.Lerp(1.5f, 3.2f, power);
        float flightTime = Mathf.Lerp(0.42f, 0.72f, power);
        activeBobber.LaunchParabolic(transform, startPos, targetPos, arc, flightTime);

        UpdateHudVisuals();
    }

    private void ScheduleNibbles(float totalWait)
    {
        scheduledNibbleTimes.Clear();
        int nibbleCount = UnityEngine.Random.Range(1, 4); // 1–3 lần rỉa mồi nhẹ
        for (int i = 0; i < nibbleCount; i++)
        {
            float t = totalWait * UnityEngine.Random.Range(0.22f, 0.85f);
            scheduledNibbleTimes.Add(t);
        }
        scheduledNibbleTimes.Sort((a, b) => b.CompareTo(a)); // giảm dần theo waitRemaining
    }

    private void HandleBobberLandedInWater(float surfaceY)
    {
        isBobberInFlight = false;

        if (activeBobber != null)
        {
            activeTargetShadow = activeBobber.AttractNearestShadow(
                shadowAttractRadius,
                shadowSpookRadius,
                HandleShadowNibble,
                HandleShadowBite);

            if (activeTargetShadow != null)
            {
                waitingForShadowCallback = true;
                isUsingTimerOnlyFallback = false;
                fallbackShadowTimer = 0f;
            }
            else if (activeBobber.targetSpawner != null)
            {
                // Fallback: không có bóng cá nào gần -> đợi 1 lúc để sinh/hút bóng cá mới từ xa bơi lại (nhanh hơn khi trời Mưa/Bão)
                waitingForShadowCallback = true;
                isUsingTimerOnlyFallback = false;
                float waitMult = GetWeatherWaitMultiplier();
                float minT = Mathf.Max(1.0f, (fallbackShadowMinDelay - 3.0f) * waitMult);
                float maxT = Mathf.Max(minT + 0.4f, (fallbackShadowMaxDelay - 3.2f) * waitMult);
                fallbackShadowTimer = UnityEngine.Random.Range(minT, maxT);
            }
            else
            {
                // Vùng nước động (như mương tự đào không thuộc hồ Spawner): giữ bộ đếm fallback chuẩn (rút ngắn khi Mưa/Bão)
                waitingForShadowCallback = false;
                isUsingTimerOnlyFallback = true;
                float waitMult = GetWeatherWaitMultiplier();
                waitRemaining = UnityEngine.Random.Range(fallbackShadowMinDelay, fallbackShadowMaxDelay) * waitMult;
                ScheduleNibbles(waitRemaining);
            }
        }

        UpdateHudVisuals();
    }

    private void HandleBobberHitGround()
    {
        isBobberInFlight = false;
        CancelFishing("Phao rơi lên mặt đất (không chạm nước) — đã thu cần!");
    }

    private void UpdateWaitingForBiteState()
    {
        if (isBobberInFlight)
        {
            UpdateHudVisuals();
            return;
        }

        // Giật quá sớm trước khi cá cắn sâu -> cá giật mình phóng đi
        if (Input.GetMouseButtonDown(0))
        {
            SpookOrReleaseTargetShadow(true);
            CancelFishing("Giật quá sớm trước khi cá cắn sâu! Cá đã chạy mất.");
            return;
        }

        if (waitingForShadowCallback)
        {
            if (activeTargetShadow != null && activeTargetShadow.CurrentState == FishShadowState.Spooked)
            {
                activeTargetShadow = null;
                fallbackShadowTimer = UnityEngine.Random.Range(3.5f, 5.5f) * GetWeatherWaitMultiplier();
            }

            if (activeTargetShadow == null && activeBobber != null)
            {
                fallbackShadowTimer -= Time.deltaTime;
                if (fallbackShadowTimer <= 0f)
                {
                    activeTargetShadow = activeBobber.TriggerFallbackShadow(HandleShadowNibble, HandleShadowBite);
                    if (activeTargetShadow == null)
                    {
                        waitingForShadowCallback = false;
                        isUsingTimerOnlyFallback = true;
                        waitRemaining = 2.5f * GetWeatherWaitMultiplier();
                        ScheduleNibbles(waitRemaining);
                    }
                }
            }

            UpdateHudVisuals();
            return;
        }

        if (isUsingTimerOnlyFallback)
        {
            waitRemaining -= Time.deltaTime;
            for (int i = scheduledNibbleTimes.Count - 1; i >= 0; i--)
            {
                if (waitRemaining <= scheduledNibbleTimes[i])
                {
                    scheduledNibbleTimes.RemoveAt(i);
                    LastNibbleTime = Time.time;
                    if (activeBobber != null)
                        activeBobber.TriggerNibbleDip();
                }
            }

            if (waitRemaining <= 0f)
                EnterBiteWindow();
            else
                UpdateHudVisuals();
        }
    }

    private void HandleShadowNibble(FishShadow shadow)
    {
        if (CurrentState != FishingState.WaitingForBite || shadow == null || shadow != activeTargetShadow)
            return;

        LastNibbleTime = Time.time;
        if (activeBobber != null)
            activeBobber.TriggerNibbleDip();
    }

    private void HandleShadowBite(FishShadow shadow)
    {
        if (CurrentState != FishingState.WaitingForBite || shadow == null || shadow != activeTargetShadow)
            return;

        EnterBiteWindow();
    }

    private void EnterBiteWindow()
    {
        CurrentState = FishingState.BiteWindow;
        biteWindowRemaining = biteWindowDuration;
        if (activeBobber != null)
            activeBobber.SetBiteSubmerged(true);

        UpdateHudVisuals();
    }

    private void UpdateBiteWindowState()
    {
        biteWindowRemaining -= Time.deltaTime;
        if (Input.GetMouseButtonDown(0))
        {
            TryHookFish();
            return;
        }

        if (biteWindowRemaining <= 0f)
        {
            SpookOrReleaseTargetShadow(true);
            CancelFishing("Cá đã nhả mồi vì giật quá chậm!");
            return;
        }

        UpdateHudVisuals();
    }

    private void TryHookFish()
    {
        if (playerStats != null && !playerStats.UseStamina(biteStaminaCost))
        {
            playerStats.NotifyWarning($"Không đủ {biteStaminaCost:0} Stamina để giật cá!");
            SpookOrReleaseTargetShadow(true);
            CancelFishing("Không đủ thể lực để kéo cá!");
            return;
        }

        if (activeTargetShadow != null && activeTargetShadow.fishSpecies != null && activeTargetShadow.fishInstance != null)
        {
            // Đồng bộ đúng cá thể từ bóng cá 3D đã thu hút lại phao
            HookedFishItem = activeTargetShadow.fishSpecies;
            pendingFishInstance = activeTargetShadow.fishInstance;
            pendingBaitSourceName = string.Empty;
        }
        else
        {
            HookedFishItem = PickWeightedFishSpecies();
            if (HookedFishItem == null)
            {
                CancelFishing("Không tìm thấy dữ liệu cá hợp lệ để câu!");
                return;
            }
            pendingFishInstance = RollPendingFishInstance(HookedFishItem, out pendingBaitSourceName);
        }

        float weightNormalized = Mathf.InverseLerp(HookedFishItem.minWeight, HookedFishItem.maxWeight, pendingFishInstance.weightKg);
        pendingWeightMultiplier = Mathf.Lerp(0.85f, 1.45f, weightNormalized);
        pendingRarityMultiplier = GetFishRarityFightMultiplier(pendingFishInstance.rarity);
        effectiveFightStrength = Mathf.Max(1f, HookedFishItem.fightStrength) * pendingWeightMultiplier * pendingRarityMultiplier;

        CurrentState = FishingState.FightingFish;
        LineTension = Mathf.Clamp(initialHookTension, 0f, 0.9f);

        Vector3 toBobber = activeBobber != null ? activeBobber.transform.position - transform.position : castForwardFlat * 6f;
        toBobber.y = 0f;
        fishCurrentDistance = Mathf.Clamp(toBobber.magnitude, 2.5f, 20f);
        fightMaxStartDistance = Mathf.Max(fishCurrentDistance, catchDistanceThreshold + 2f);
        fishAngleRad = Mathf.Atan2(toBobber.x, toBobber.z);

        ItemData rod = hotbar != null ? hotbar.CurrentItem : null;
        float maxRodRange = rod != null ? rod.maxCastDistance : 12f;
        fishMaxDistanceLimit = maxRodRange + 6f;

        BeginNextFishPhase(true);
        if (activeBobber != null)
            activeBobber.EnterFightingState(pendingWeightMultiplier);
        if (activeTargetShadow != null)
            activeTargetShadow.SetHooked(activeBobber);

        // Kích hoạt 1 nhịp rung ngắn khi giật đóng lưỡi câu thành công (BiteWindow -> FightingFish)
        TriggerPerlinCameraShake(hookBurstShakeDuration, hookBurstShakeAmplitude);

        UpdateHudVisuals();
    }

    private CaughtFishInstance RollPendingFishInstance(ItemData fishItem, out string baitSourceName)
    {
        CheckBaitBonusInInventory(out float weightBonusMult, out int rarityBonusSteps, out baitSourceName);

        SeasonWeatherManager swm = SeasonWeatherManager.Instance;
        if (swm != null)
        {
            if (swm.currentWeather == WeatherType.Storm)
            {
                weightBonusMult *= 1.25f;
                rarityBonusSteps += 1;
            }
            else if (swm.currentWeather == WeatherType.Rain)
            {
                weightBonusMult *= 1.12f;
            }
        }

        float minW = Mathf.Max(0.05f, fishItem.minWeight);
        float maxW = Mathf.Max(minW + 0.05f, fishItem.maxWeight);
        float rollT = Mathf.Pow(UnityEngine.Random.value, rarityBonusSteps > 0 ? 0.72f : 1.0f);
        float rolledWeight = Mathf.Round(Mathf.Lerp(minW, maxW, rollT) * weightBonusMult * 100f) * 0.01f;
        float weightNormalized = Mathf.InverseLerp(minW, maxW * weightBonusMult, rolledWeight);
        float rolledLength = Mathf.Round(Mathf.Lerp(18f, 92f, Mathf.Clamp01(weightNormalized)) * (0.85f + fishItem.maxWeight * 0.05f) * 10f) * 0.1f;

        MutationRarity rolledRarity = RollFishRarity(fishItem, weightNormalized, rarityBonusSteps);

        return new CaughtFishInstance
        {
            isCaught = true,
            weightKg = rolledWeight,
            lengthCm = Mathf.Max(10f, rolledLength),
            rarity = rolledRarity
        };
    }

    private static float GetFishRarityFightMultiplier(MutationRarity rarity)
    {
        switch (rarity)
        {
            case MutationRarity.Uncommon: return 1.1f;
            case MutationRarity.Rare: return 1.2f;
            case MutationRarity.Epic: return 1.35f;
            case MutationRarity.Legendary: return 1.5f;
            default: return 1.0f;
        }
    }

    private void BeginNextFishPhase(bool thrashing)
    {
        IsFishThrashing = thrashing;
        float difficultyScale = Mathf.InverseLerp(0.85f, 2.0f, Mathf.Clamp(pendingWeightMultiplier * pendingRarityMultiplier, 0.85f, 2.0f));
        if (thrashing)
        {
            float durationMult = Mathf.Lerp(0.90f, 1.55f, difficultyScale);
            fishPhaseRemaining = UnityEngine.Random.Range(1.5f, 3.0f) * durationMult;
            ThrashDirection = UnityEngine.Random.value < 0.5f ? -1f : 1f;
        }
        else
        {
            float restMult = Mathf.Lerp(1.08f, 0.75f, difficultyScale);
            fishPhaseRemaining = UnityEngine.Random.Range(2.0f, 3.5f) * restMult;
        }

        if (activeBobber != null)
            activeBobber.SetFishSwimDirection(IsFishThrashing ? ThrashDirection : 0f);
    }

    private void UpdateFightingFishState()
    {
        if (HookedFishItem == null || activeBobber == null)
        {
            CancelFishing(null);
            return;
        }

        float dt = Time.deltaTime;
        fishPhaseRemaining -= dt;
        if (fishPhaseRemaining <= 0f)
            BeginNextFishPhase(!IsFishThrashing);

        ItemData rod = hotbar != null ? hotbar.CurrentItem : null;
        float rodStrength = rod != null ? Mathf.Max(1f, rod.lineStrength) : 25f;
        float rodReelSpeed = rod != null ? Mathf.Max(1f, rod.reelSpeed) : 6f;
        float fishStrength = effectiveFightStrength > 0f ? effectiveFightStrength : Mathf.Max(1f, HookedFishItem.fightStrength);
        float fightRatio = fishStrength / rodStrength;

        // 1. Đọc lực kéo ngang từ phím A/D và so sánh dấu với fishSwimDirection từ FishingBobber
        float horizontalInput = Input.GetAxisRaw("Horizontal");
        if (Input.GetKey(KeyCode.A)) horizontalInput = -1f;
        else if (Input.GetKey(KeyCode.D)) horizontalInput = 1f;

        bool isPullingSide = Mathf.Abs(horizontalInput) > 0.1f;
        float steerInput = isPullingSide ? Mathf.Sign(horizontalInput) : 0f;

        if (steerInput > 0.1f)
            targetSide = invertSideSwap ? 1f : -1f;
        else if (steerInput < -0.1f)
            targetSide = invertSideSwap ? -1f : 1f;

        float swimDir = activeBobber.fishSwimDirection;
        if (Mathf.Abs(swimDir) < 0.05f && IsFishThrashing)
            swimDir = ThrashDirection;

        activeBobber.SetFishSwimDirection(IsFishThrashing ? swimDir : 0f);
        bool isPullingOpposite = IsFishThrashing && isPullingSide && Mathf.Abs(swimDir) > 0.05f && (horizontalInput * swimDir < 0f);

        if (isPullingOpposite && counterSteerTireSpeed > 1f)
        {
            // Kéo ngược hướng cá đang vùng vẫy giúp rút nhanh thời gian Thrashing (làm cá mau mệt)
            fishPhaseRemaining -= dt * (counterSteerTireSpeed - 1f);
        }

        float thrashMitigation = isPullingOpposite ? 0.55f : 1f;
        bool isReeling = Input.GetMouseButton(0);
        IsPullingSide = isPullingSide;
        SteerInput = steerInput;
        IsReeling = isReeling;

        // 2. Công thức độ căng dây chuẩn (0f -> 1f): A/D tạo lực giằng cộng dồn cùng Chuột trái; chỉ giảm khi nhả cả hai
        float tensionDelta = 0f;
        if (isReeling)
        {
            tensionDelta += (IsFishThrashing ? thrashReelTensionRate : restReelTensionRate) * fightRatio * dt;
        }

        if (isPullingSide)
        {
            float sideRate = (IsFishThrashing && isPullingOpposite)
                ? oppositeSideTensionRate
                : normalSideTensionRate;
            tensionDelta += sideRate * fightRatio * dt;
        }

        if (!isReeling && !isPullingSide)
        {
            tensionDelta -= slackRecoverTensionRate * dt;
        }

        LineTension = Mathf.Clamp01(LineTension + tensionDelta);
        if (LineTension >= 1f)
        {
            string snapMsg = "ĐỨT DÂY CÂU! Lực căng quá lớn — bạn đã mất cá!";
            if (playerStats != null)
                playerStats.NotifyWarning(snapMsg);
            CancelFishing(snapMsg);
            return;
        }

        if (isReeling)
        {
            float pullRate = IsFishThrashing
                ? Mathf.Max(0.35f, rodReelSpeed * 0.22f - fightRatio * 0.45f)
                : Mathf.Max(1.6f, rodReelSpeed * 0.78f);
            fishCurrentDistance -= pullRate * dt;
        }
        else
        {
            float fleeRate = IsFishThrashing
                ? (1.7f + fightRatio * 1.25f) * thrashMitigation
                : 0.35f;
            fishCurrentDistance += fleeRate * dt;
        }

        // Cá vùng vẫy kéo phao dạt ngang trái / phải (cá càng nặng kéo càng gắt)
        if (IsFishThrashing)
        {
            float angularSpeed = (0.55f + fightRatio * 0.45f) * Mathf.Clamp(pendingWeightMultiplier, 0.85f, 1.45f) * thrashMitigation;
            fishAngleRad += ThrashDirection * angularSpeed * dt;
        }
        else if (isPullingSide)
        {
            fishAngleRad += steerInput * 0.35f * dt;
        }

        // Giới hạn góc quanh hướng quăng ban đầu (±36 độ) để phao luôn nằm gọn trong khung hình camera cố định
        float baseAngle = Mathf.Atan2(castForwardFlat.x, castForwardFlat.z);
        float angleDiff = Mathf.DeltaAngle(baseAngle * Mathf.Rad2Deg, fishAngleRad * Mathf.Rad2Deg);
        angleDiff = Mathf.Clamp(angleDiff, -36f, 36f);
        BobberAngleOffsetDeg = angleDiff;
        fishAngleRad = (baseAngle * Mathf.Rad2Deg + angleDiff) * Mathf.Deg2Rad;

        Vector3 radialDir = new Vector3(Mathf.Sin(fishAngleRad), 0f, Mathf.Cos(fishAngleRad));
        Vector3 desiredFlatPos = transform.position + radialDir * fishCurrentDistance;
        activeBobber.UpdateFightingMotion(transform.position, desiredFlatPos, IsFishThrashing, dt, LineTension, pendingWeightMultiplier);

        if (activeTargetShadow != null)
            activeTargetShadow.UpdateHookedFighting(IsFishThrashing, ThrashDirection);

        // Giữ tư thế nhân vật cố định theo hướng quăng castForward (không quay theo phao)
        if (castForward.sqrMagnitude > 0.001f)
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(castForward, Vector3.up), dt * 10f);

        if (fishCurrentDistance > fishMaxDistanceLimit)
        {
            CancelFishing("Cá bơi quá xa khỏi tầm dây câu và đã sổng mất!");
            return;
        }

        if (fishCurrentDistance <= catchDistanceThreshold)
        {
            CompleteCatchFish();
            return;
        }

        UpdateHudVisuals(isPullingOpposite);
    }

    private void CompleteCatchFish()
    {
        ItemData fishItem = HookedFishItem;
        Vector3 catchWaterPos = activeBobber != null
            ? activeBobber.transform.position
            : transform.position + transform.forward * catchDistanceThreshold;

        string baitSourceName = pendingBaitSourceName;
        CaughtFishInstance caught = pendingFishInstance ?? RollPendingFishInstance(fishItem, out baitSourceName);

        if (activeTargetShadow != null)
        {
            activeTargetShadow.ConsumeOnCaught();
            activeTargetShadow = null;
        }

        CleanupBobberAndLine();
        CurrentState = FishingState.Idle;
        HookedFishItem = null;
        ClearPendingFishData();
        LineTension = 0f;
        IsReeling = false;
        IsPullingSide = false;
        SteerInput = 0f;
        BobberAngleOffsetDeg = 0f;
        ResetCameraShakeState();
        ExitFishingCameraSmooth();

        // Ném hiệu ứng cá 3D văng từ mặt nước vào bờ
        SpawnLeapingFishVisual(catchWaterPos, transform.position + transform.forward * 0.75f + Vector3.up * 1.05f, caught.rarity);

        bool added = hotbar != null && hotbar.AddItem(fishItem, 1, caught);
        string fishLabel = caught.FormatDisplayName(fishItem);
        int price = caught.GetActualSellPrice(fishItem);
        string baitMsg = !string.IsNullOrEmpty(baitSourceName) ? $" (Mồi {baitSourceName})" : string.Empty;

        ShowCatchPopup(fishItem, caught, price, baitSourceName);
        SetHudVisible(false);

        if (added)
            Debug.Log($"CÂU ĐƯỢC: [{caught.GetRarityDisplayName()}] {fishLabel} ({caught.lengthCm:0.#} cm) — Giá bán: {price} G{baitMsg}!");
        else
            Debug.LogWarning($"Túi đồ đầy, không thể cất {fishLabel}!");
    }

    private void ClearPendingFishData()
    {
        pendingFishInstance = null;
        pendingBaitSourceName = string.Empty;
        pendingWeightMultiplier = 1f;
        pendingRarityMultiplier = 1f;
        effectiveFightStrength = 10f;
        waitingForShadowCallback = false;
        fallbackShadowTimer = 0f;
        isUsingTimerOnlyFallback = false;
    }

    private void SpookOrReleaseTargetShadow(bool spook)
    {
        if (activeTargetShadow == null) return;
        Vector3 awayPos = activeBobber != null ? activeBobber.transform.position : transform.position;
        if (spook)
            activeTargetShadow.TriggerSpooked(awayPos);
        else
            activeTargetShadow.ReleaseToWander();
        activeTargetShadow = null;
    }

    private void CancelFishing(string reason)
    {
        bool shouldSpook = CurrentState == FishingState.BiteWindow ||
                           CurrentState == FishingState.FightingFish ||
                           (activeTargetShadow != null && activeTargetShadow.CurrentState == FishShadowState.Nibbling);
        SpookOrReleaseTargetShadow(shouldSpook);

        CleanupBobberAndLine();
        CurrentState = FishingState.Idle;
        HookedFishItem = null;
        ClearPendingFishData();
        isBobberInFlight = false;
        LineTension = 0f;
        CastPowerNormalized = 0f;
        IsReeling = false;
        IsPullingSide = false;
        SteerInput = 0f;
        BobberAngleOffsetDeg = 0f;
        ResetCameraShakeState();

        ExitFishingCameraSmooth();

        SetHudVisible(false);
        if (!string.IsNullOrEmpty(reason))
            Debug.Log(reason);
    }

    private void CancelFishingImmediate()
    {
        SpookOrReleaseTargetShadow(false);
        CleanupBobberAndLine();
        CurrentState = FishingState.Idle;
        HookedFishItem = null;
        ClearPendingFishData();
        isBobberInFlight = false;
        LineTension = 0f;
        CastPowerNormalized = 0f;
        IsReeling = false;
        IsPullingSide = false;
        SteerInput = 0f;
        BobberAngleOffsetDeg = 0f;
        ResetCameraShakeState();

        RestoreFishingCameraImmediate();
        SetHudVisible(false);
    }

    private void CleanupBobberAndLine()
    {
        if (activeBobber != null)
        {
            activeBobber.OnLandedInWater -= HandleBobberLandedInWater;
            activeBobber.OnHitGround -= HandleBobberHitGround;
            activeBobber.DetachShadowEvents(HandleShadowNibble, HandleShadowBite);
            Destroy(activeBobber.gameObject);
            activeBobber = null;
        }
        activeTargetShadow = null;

        if (fishingLine != null)
            fishingLine.enabled = false;
    }

    private static float GetWeatherWaitMultiplier()
    {
        return SeasonWeatherManager.Instance != null ? SeasonWeatherManager.Instance.GetFishingWaitMultiplier() : 1f;
    }

    private ItemData PickWeightedFishSpecies()
    {
        if (activeBobber != null && activeBobber.targetSpawner != null)
        {
            ItemData biomePick = activeBobber.targetSpawner.PickBiomeWeightedSpecies();
            if (biomePick != null)
                return biomePick;
        }

        SeasonWeatherManager swm = SeasonWeatherManager.Instance;
        float rareBoost = swm != null ? swm.GetRareFishSpawnWeightMultiplier() : 1f;

        List<ItemData> pool = new List<ItemData>();
        float totalWeight = 0f;
        for (int i = 0; i < availableFishSpecies.Count; i++)
        {
            ItemData f = availableFishSpecies[i];
            if (f != null && f.IsFish && f.rarityWeight > 0f)
            {
                float w = f.rarityWeight <= 22f ? f.rarityWeight * rareBoost : f.rarityWeight;
                pool.Add(f);
                totalWeight += w;
            }
        }

        if (pool.Count == 0 || totalWeight <= 0f) return null;

        float roll = UnityEngine.Random.Range(0f, totalWeight);
        float acc = 0f;
        for (int i = 0; i < pool.Count; i++)
        {
            float w = pool[i].rarityWeight <= 22f ? pool[i].rarityWeight * rareBoost : pool[i].rarityWeight;
            acc += w;
            if (roll <= acc)
                return pool[i];
        }
        return pool[pool.Count - 1];
    }

    private void CheckBaitBonusInInventory(out float weightMult, out int raritySteps, out string sourceLabel)
    {
        weightMult = 1f;
        raritySteps = 0;
        sourceLabel = string.Empty;
        if (hotbar == null || hotbar.slots == null) return;

        bool hasSlimeGel = false;
        bool hasMutatedCrop = false;
        bool hasSeaweed = false;

        for (int i = 0; i < hotbar.slots.Count; i++)
        {
            InventorySlot s = hotbar.slots[i];
            if (s == null || s.IsEmpty || s.item == null) continue;

            if (s.HasMutation)
                hasMutatedCrop = true;

            string id = $"{s.item.name} {s.item.itemName}".ToLowerInvariant();
            if (id.Contains("slimegel") || id.Contains("nhựa slime"))
                hasSlimeGel = true;
            if (id.Contains("seaweed") || id.Contains("rong biển"))
                hasSeaweed = true;
        }

        if (hasSlimeGel && hasMutatedCrop)
        {
            weightMult = 1.30f;
            raritySteps = 2;
            sourceLabel = "Nhựa Slime + Nông sản đột biến";
        }
        else if (hasMutatedCrop)
        {
            weightMult = 1.22f;
            raritySteps = 1;
            sourceLabel = "Nông sản đột biến";
        }
        else if (hasSlimeGel)
        {
            weightMult = 1.15f;
            raritySteps = 1;
            sourceLabel = "Nhựa Slime";
        }

        if (hasSeaweed)
        {
            weightMult *= 1.12f;
            raritySteps += 1;
            sourceLabel = string.IsNullOrEmpty(sourceLabel) ? "Rong Biển" : $"{sourceLabel} + Rong Biển";
        }
    }

    private static MutationRarity RollFishRarity(ItemData fish, float weightNormalized, int bonusSteps)
    {
        int tier = 0;
        if (fish.rarityWeight <= 8f) tier = 3;      // Cá hiếm (Cá Chép Vàng -> tối thiểu Epic)
        else if (fish.rarityWeight <= 18f) tier = 2; // Cá Trê Khổng Lồ -> tối thiểu Rare
        else if (fish.rarityWeight <= 35f) tier = 1; // Cá Chép -> tối thiểu Uncommon

        if (weightNormalized >= 0.85f) tier++;
        else if (weightNormalized >= 0.60f && UnityEngine.Random.value < 0.45f) tier++;

        tier += bonusSteps;
        return (MutationRarity)Mathf.Clamp(tier, (int)MutationRarity.Common, (int)MutationRarity.Legendary);
    }

    private void SpawnLeapingFishVisual(Vector3 fromPos, Vector3 toPos, MutationRarity rarity)
    {
        if (cachedFishModelMat == null)
        {
            Shader s = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            if (s != null)
            {
                cachedFishModelMat = new Material(s);
                Color fc = new Color(0.55f, 0.78f, 0.92f, 1f);
                if (cachedFishModelMat.HasProperty("_BaseColor")) cachedFishModelMat.SetColor("_BaseColor", fc);
                if (cachedFishModelMat.HasProperty("_Color")) cachedFishModelMat.SetColor("_Color", fc);

                cachedFishGoldMat = new Material(s);
                Color gc = new Color(1f, 0.78f, 0.22f, 1f);
                if (cachedFishGoldMat.HasProperty("_BaseColor")) cachedFishGoldMat.SetColor("_BaseColor", gc);
                if (cachedFishGoldMat.HasProperty("_Color")) cachedFishGoldMat.SetColor("_Color", gc);
            }
        }

        GameObject fishVis = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        fishVis.name = "LeapingCaughtFish";
        Destroy(fishVis.GetComponent<Collider>());
        fishVis.transform.position = fromPos;
        fishVis.transform.localScale = new Vector3(0.18f, 0.34f, 0.22f);
        fishVis.GetComponent<Renderer>().sharedMaterial = rarity >= MutationRarity.Epic && cachedFishGoldMat != null
            ? cachedFishGoldMat
            : cachedFishModelMat;

        StartCoroutine(AnimateLeapingFish(fishVis, fromPos, toPos, 0.58f));
    }

    private static IEnumerator AnimateLeapingFish(GameObject fishObj, Vector3 fromPos, Vector3 toPos, float duration)
    {
        float elapsed = 0f;
        float dur = Mathf.Max(0.2f, duration);
        while (elapsed < dur && fishObj != null)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / dur);
            Vector3 p = Vector3.Lerp(fromPos, toPos, t);
            p.y += 4f * 2.2f * t * (1f - t);
            fishObj.transform.position = p;
            fishObj.transform.Rotate(Vector3.right, 540f * Time.deltaTime, Space.Self);
            yield return null;
        }
        if (fishObj != null) Destroy(fishObj);
    }

    private void UpdateFishingLineRenderer()
    {
        if (fishingLine == null) return;

        bool shouldDraw = CurrentState != FishingState.Idle && CurrentState != FishingState.ChargingCast && activeBobber != null;
        if (fishingLine.enabled != shouldDraw)
            fishingLine.enabled = shouldDraw;

        if (!shouldDraw) return;

        Vector3 start = GetRodTipWorldPosition();
        Vector3 end = activeBobber.transform.position;
        int count = Mathf.Max(4, lineSegmentCount);
        if (fishingLine.positionCount != count)
            fishingLine.positionCount = count;

        float tensionNorm = CurrentState == FishingState.FightingFish ? Mathf.Clamp01(LineTension) : 0f;
        float dist = Vector3.Distance(start, end);
        float maxSag = CurrentState == FishingState.FightingFish
            ? Mathf.Lerp(0.75f, 0.015f, tensionNorm)
            : (isBobberInFlight ? 0.18f : 0.62f);
        float sag = Mathf.Min(maxSag, dist * 0.15f);

        // Đường cong Bezier bậc 2 tự nhiên từ đầu cần câu tới phao
        Vector3 midControl = Vector3.Lerp(start, end, 0.5f) - Vector3.up * sag;
        for (int i = 0; i < count; i++)
        {
            float t = (float)i / (count - 1);
            float u = 1f - t;
            Vector3 pt = (u * u) * start + (2f * u * t) * midControl + (t * t) * end;
            fishingLine.SetPosition(i, pt);
        }

        // Trắng khi thấp -> Vàng ở mức trung bình -> Đỏ rực khi vượt quá 0.75f
        Color lineCol;
        if (tensionNorm <= 0.45f)
            lineCol = Color.Lerp(Color.white, new Color(1f, 0.90f, 0.16f, 1f), tensionNorm / 0.45f);
        else if (tensionNorm <= 0.75f)
            lineCol = Color.Lerp(new Color(1f, 0.90f, 0.16f, 1f), new Color(1f, 0.48f, 0.12f, 1f), (tensionNorm - 0.45f) / 0.30f);
        else
            lineCol = Color.Lerp(new Color(1f, 0.48f, 0.12f, 1f), new Color(1f, 0.08f, 0.08f, 1f), (tensionNorm - 0.75f) / 0.25f);
        fishingLine.startColor = lineCol;
        fishingLine.endColor = lineCol;
    }

    private Vector3 GetRodTipWorldPosition()
    {
        if (heldVisual != null && heldVisual.RodTipTransform != null)
            return heldVisual.RodTipTransform.position;
        if (fallbackRodTip != null)
            return fallbackRodTip.position;
        return transform.position + transform.forward * 1.15f + transform.right * 0.35f + Vector3.up * 1.55f;
    }

    private void EnsureLineRenderer()
    {
        if (fishingLine == null)
            fishingLine = GetComponent<LineRenderer>() ?? gameObject.AddComponent<LineRenderer>();

        fishingLine.useWorldSpace = true;
        fishingLine.startWidth = lineWidth;
        fishingLine.endWidth = lineWidth * 0.72f;
        fishingLine.numCapVertices = 4;
        fishingLine.numCornerVertices = 4;
        fishingLine.enabled = false;

        if (cachedLineMat == null)
        {
            Shader s = Shader.Find("Sprites/Default") ?? Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Standard");
            if (s != null) cachedLineMat = new Material(s);
        }
        if (cachedLineMat != null)
            fishingLine.sharedMaterial = cachedLineMat;
    }

    private void CaptureTensionBarPos()
    {
        if (tensionBarRect != null && !hasCapturedTensionPos)
        {
            tensionBarBaseAnchoredPos = tensionBarRect.anchoredPosition;
            hasCapturedTensionPos = true;
        }
    }

    private void EnsureFishingHUD()
    {
        if (fishingHudRoot != null) return;

        Canvas mainCanvas = null;
        if (hotbar != null) mainCanvas = hotbar.GetComponentInParent<Canvas>();
        if (mainCanvas == null) mainCanvas = FindAnyObjectByType<Canvas>();
        if (mainCanvas == null) return;

        Transform existing = mainCanvas.transform.Find("FishingHUD");
        if (existing != null)
        {
            fishingHudRoot = existing.gameObject;
            castPowerGroup = existing.Find("CastPowerBarGroup")?.gameObject;
            castPowerFill = existing.Find("CastPowerBarGroup/BarBg/Fill")?.GetComponent<Image>();
            castPowerText = existing.Find("CastPowerBarGroup/BarBg/BarText")?.GetComponent<TMP_Text>();

            waitingGroup = existing.Find("WaitingGroup")?.gameObject;
            waitingStatusText = existing.Find("WaitingGroup/Text")?.GetComponent<TMP_Text>();

            biteAlertGroup = existing.Find("BiteAlertBadge")?.gameObject;
            biteAlertText = existing.Find("BiteAlertBadge/IconText")?.GetComponent<TMP_Text>();

            fightingGroup = existing.Find("FightingGroup")?.gameObject;
            Transform tb = existing.Find("FightingGroup/TensionBar");
            if (tb != null)
            {
                tensionBarRect = tb.GetComponent<RectTransform>();
                tensionBarFill = tb.Find("Fill")?.GetComponent<Image>();
                tensionBarText = tb.Find("Label")?.GetComponent<TMP_Text>();
            }
            fishDistanceBarFill = existing.Find("FightingGroup/FishDistanceBar/Fill")?.GetComponent<Image>();
            fishDistanceText = existing.Find("FightingGroup/FishDistanceBar/Label")?.GetComponent<TMP_Text>();
            fightStatusText = existing.Find("FightingGroup/FightStatusText")?.GetComponent<TMP_Text>();

            Transform cp = existing.Find("CatchPopupPanel");
            if (cp != null)
            {
                catchPopupGroup = cp.gameObject;
                catchPopupOutline = cp.GetComponent<Outline>();
                catchTitleText = cp.Find("Title")?.GetComponent<TMP_Text>();
                catchDetailText = cp.Find("Detail")?.GetComponent<TMP_Text>();
            }
            return;
        }
    }

    private void SetHudVisible(bool _)
    {
        RefreshHudVisibility();
    }

    private void RefreshHudVisibility()
    {
        if (fishingHudRoot == null) return;

        bool showCast = CurrentState == FishingState.ChargingCast;
        bool showWait = CurrentState == FishingState.WaitingForBite;
        bool showBite = CurrentState == FishingState.BiteWindow;
        bool showFight = CurrentState == FishingState.FightingFish;
        bool showPopup = catchPopupRemaining > 0f;

        if (castPowerGroup != null && castPowerGroup.activeSelf != showCast) castPowerGroup.SetActive(showCast);
        if (waitingGroup != null && waitingGroup.activeSelf != showWait) waitingGroup.SetActive(showWait);
        if (biteAlertGroup != null && biteAlertGroup.activeSelf != showBite) biteAlertGroup.SetActive(showBite);
        if (fightingGroup != null && fightingGroup.activeSelf != showFight) fightingGroup.SetActive(showFight);
        if (catchPopupGroup != null && catchPopupGroup.activeSelf != showPopup) catchPopupGroup.SetActive(showPopup);

        bool anyVisible = showCast || showWait || showBite || showFight || showPopup;
        if (fishingHudRoot.activeSelf != anyVisible)
            fishingHudRoot.SetActive(anyVisible);

        if (!showFight)
        {
            if (tensionBarFill != null) tensionBarFill.fillAmount = 0f;
            if (tensionBarRect != null && hasCapturedTensionPos)
                tensionBarRect.anchoredPosition = tensionBarBaseAnchoredPos;
        }
    }

    private void ShowCatchPopup(ItemData fishItem, CaughtFishInstance caught, int price, string baitSourceName)
    {
        if (catchPopupGroup == null) return;

        catchPopupRemaining = 2.5f;
        Color rCol = caught.GetRarityColor();
        string rarityName = caught.GetRarityDisplayName().ToUpperInvariant();

        if (catchPopupOutline != null)
            catchPopupOutline.effectColor = rCol;

        if (catchTitleText != null)
        {
            catchTitleText.text = $"[{rarityName}] {fishItem.itemName}";
            catchTitleText.color = rCol;
        }

        if (catchDetailText != null)
        {
            string baitLine = !string.IsNullOrEmpty(baitSourceName) ? $"\n<size=85%>Bonus mồi: {baitSourceName}</size>" : string.Empty;
            catchDetailText.text = $"Cân nặng: <b>{caught.weightKg:0.##} kg</b>  |  Độ dài: <b>{caught.lengthCm:0.#} cm</b>\nGiá bán ước tính: <color=#FFD147><b>{price:N0} G</b></color>{baitLine}";
        }

        RefreshHudVisibility();
    }

    private void UpdateHudVisuals(bool isCounterSteering = false)
    {
        RefreshHudVisibility();
        if (fishingHudRoot == null || !fishingHudRoot.activeSelf) return;

        switch (CurrentState)
        {
            case FishingState.ChargingCast:
                if (castPowerFill != null)
                {
                    castPowerFill.fillAmount = CastPowerNormalized;
                    castPowerFill.color = Color.Lerp(new Color(0.24f, 0.85f, 1f, 1f), new Color(1f, 0.85f, 0.18f, 1f), CastPowerNormalized);
                }
                if (castPowerText != null)
                    castPowerText.text = $"LỰC QUĂNG: {Mathf.RoundToInt(CastPowerNormalized * 100f)}%";
                break;

            case FishingState.WaitingForBite:
                if (waitingStatusText != null)
                {
                    waitingStatusText.text = isBobberInFlight
                        ? "ĐANG QUĂNG PHAO..."
                        : "Đang chờ cá cắn câu... (Không giật khi mới rỉa nhẹ!)";
                }
                break;

            case FishingState.BiteWindow:
                if (biteAlertGroup != null)
                {
                    float pulse = 1.0f + 0.16f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 16f));
                    biteAlertGroup.transform.localScale = new Vector3(pulse, pulse, 1f);
                }
                if (biteAlertText != null)
                    biteAlertText.text = $"! CÁ CẮN !\n<size=42%>BẤM CHUỘT TRÁI NGAY ({biteWindowRemaining:0.0}s)</size>";
                break;

            case FishingState.FightingFish:
                float tNorm = Mathf.Clamp01(LineTension);
                if (tensionBarFill != null)
                {
                    tensionBarFill.fillAmount = tNorm;
                    if (tNorm <= 0.45f)
                        tensionBarFill.color = Color.Lerp(new Color(0.24f, 0.88f, 0.45f, 1f), new Color(1f, 0.88f, 0.18f, 1f), tNorm / 0.45f);
                    else if (tNorm <= 0.75f)
                        tensionBarFill.color = Color.Lerp(new Color(1f, 0.88f, 0.18f, 1f), new Color(1f, 0.50f, 0.14f, 1f), (tNorm - 0.45f) / 0.30f);
                    else
                        tensionBarFill.color = Color.Lerp(new Color(1f, 0.50f, 0.14f, 1f), new Color(1f, 0.12f, 0.12f, 1f), (tNorm - 0.75f) / 0.25f);
                }
                if (tensionBarText != null)
                    tensionBarText.text = $"ĐỘ CĂNG DÂY: {Mathf.RoundToInt(tNorm * 100f)}%";

                // Rung nhẹ TensionBar khi độ căng vượt quá 0.75f (75%)
                CaptureTensionBarPos();
                if (tensionBarRect != null && hasCapturedTensionPos)
                {
                    if (tNorm > 0.75f)
                    {
                        float amp = Mathf.Lerp(2.5f, 6.5f, Mathf.Clamp01((tNorm - 0.75f) / 0.25f));
                        tensionBarRect.anchoredPosition = tensionBarBaseAnchoredPos + UnityEngine.Random.insideUnitCircle * amp;
                    }
                    else
                    {
                        tensionBarRect.anchoredPosition = tensionBarBaseAnchoredPos;
                    }
                }

                float distRatio = 1f - Mathf.Clamp01((fishCurrentDistance - catchDistanceThreshold) / Mathf.Max(1f, fightMaxStartDistance - catchDistanceThreshold));
                if (fishDistanceBarFill != null)
                    fishDistanceBarFill.fillAmount = distRatio;
                if (fishDistanceText != null)
                    fishDistanceText.text = $"KHOẢNG CÁCH CÁ: {fishCurrentDistance:0.1}m";

                if (fightStatusText != null)
                {
                    if (IsFishThrashing)
                    {
                        string steerTip = isCounterSteering
                            ? " <color=#6CFF8D>(ĐANG GHÌ TỐT!)</color>"
                            : $" <size=80%>(Nhấn {(ThrashDirection < 0 ? "[D]" : "[A]")} ghì!)</size>";
                        fightStatusText.text = $"<color=#FF4B45><b>CÁ ĐANG QUẪY — NHẢ DÂY!</b></color>{steerTip}";
                    }
                    else
                    {
                        fightStatusText.text = "<color=#5CFF8D><b>CÁ MỆT — KÉO MẠNH!</b></color> <size=80%>(Giữ Chuột Trái)</size>";
                    }
                }
                break;
        }
    }

    private bool IsHoldingFishingRod()
    {
        return hotbar != null && hotbar.CurrentItem != null && hotbar.CurrentItem.IsFishingRod;
    }

    private bool IsInputBlockedByOtherSystems()
    {
        if (TimeManager.Instance != null && TimeManager.Instance.IsSleeping) return true;
        if (hotbar != null && (hotbar.IsInventoryOpen || (hotbar.inventoryController != null && hotbar.inventoryController.IsOpen))) return true;
        if (ShopUIController.Instance != null && ShopUIController.Instance.IsOpen) return true;
        if (ForgeUIController.Instance != null && ForgeUIController.Instance.IsOpen) return true;
        if (BlacksmithUIController.Instance != null && BlacksmithUIController.Instance.IsOpen) return true;
        if (CraftingUIController.Instance != null && CraftingUIController.Instance.IsOpen) return true;
        if (ChestUIController.Instance != null && ChestUIController.Instance.IsOpen) return true;
        if (BlacksmithAnvil.AnyMinigameActive) return true;
        return false;
    }

    private void EnterFishingCamera()
    {
        if (cameraReturnCoroutine != null)
        {
            StopCoroutine(cameraReturnCoroutine);
            cameraReturnCoroutine = null;
        }

        Camera cam = activeMainCamera != null ? activeMainCamera : Camera.main;
        if (cam == null) return;
        activeMainCamera = cam;

        if (!hasSavedOriginalCamera)
        {
            savedCamParent = cam.transform.parent;
            savedCamPosition = cam.transform.position;
            savedCamRotation = cam.transform.rotation;

            if (cameraFollow != null)
                savedCameraFollowWasEnabled = cameraFollow.enabled;

            cinemachineBrainBehaviour = cam.GetComponent("CinemachineBrain") as Behaviour;
            if (cinemachineBrainBehaviour != null)
                savedCinemachineWasEnabled = cinemachineBrainBehaviour.enabled;

            hasSavedOriginalCamera = true;
        }

        if (cameraFollow != null)
            cameraFollow.enabled = false;
        if (cinemachineBrainBehaviour != null)
            cinemachineBrainBehaviour.enabled = false;

        if (cam.transform.parent != null)
            cam.transform.SetParent(null, true);

        // Lưu cố định 2 vector hướng lúc bắt đầu quăng (tuyệt đối không xoay camera bám theo FishingBobber)
        castForward = new Vector3(transform.forward.x, 0f, transform.forward.z);
        if (castForward.sqrMagnitude < 0.001f)
            castForward = GetCameraAimForwardFlat();
        castForward.Normalize();
        castRight = Vector3.Cross(Vector3.up, castForward).normalized;

        currentSide = 1f;
        targetSide = 1f;
        currentCamBasePos = cam.transform.position;
        currentCamBaseRot = cam.transform.rotation;
        camSmoothVelocity = Vector3.zero;
        ResetCameraShakeState();
        isFishingCameraActive = true;
    }

    private float GetPlayerBottomY()
    {
        if (playerCollider == null)
            playerCollider = GetComponent<Collider>();
        if (playerCollider != null)
            return playerCollider.bounds.min.y;
        return transform.position.y - 1.0f;
    }

    private void UpdateFishingCamera()
    {
        if (!isFishingCameraActive || activeMainCamera == null) return;

        float dt = Time.deltaTime;
        Vector3 playerPos = transform.position;
        Vector3 playerBottomOrigin = new Vector3(playerPos.x, GetPlayerBottomY(), playerPos.z);

        currentSide = Mathf.Lerp(currentSide, targetSide, dt * sideSwapSpeed);

        // Góc chéo 3/4 nhìn rõ nhân vật & thân cần câu, lấy độ cao từ đáy Collider playerBottomY
        Vector3 baseCamPos = playerBottomOrigin - castForward * camDistance + Vector3.up * camHeight + castRight * (currentSide * sideOffset);
        currentCamBasePos = Vector3.SmoothDamp(currentCamBasePos, baseCamPos, ref camSmoothVelocity, camSmoothTime);

        Vector3 lookTarget = playerBottomOrigin + castForward * lookForwardDist + Vector3.up * lookTargetHeight + castRight * (currentSide * lookSideOffset);
        Vector3 lookDir = lookTarget - currentCamBasePos;
        Quaternion desiredCamRot = lookDir.sqrMagnitude > 0.001f
            ? Quaternion.LookRotation(lookDir.normalized, Vector3.up)
            : currentCamBaseRot;
        currentCamBaseRot = Quaternion.Slerp(currentCamBaseRot, desiredCamRot, dt * camRotSlerpSpeed);

        ApplyPerlinCameraShake(currentCamBasePos, currentCamBaseRot, dt);
    }

    private void ResetCameraShakeState()
    {
        hookShakeTimer = 0f;
        hookShakeStrength = 0f;
        perlinShakeClock = 0f;
    }

    private void ApplyPerlinCameraShake(Vector3 basePos, Quaternion baseRot, float dt)
    {
        // Tuyệt đối chỉ rung camera khi đang đối đầu với cá (FightingFish)
        if (CurrentState != FishingState.FightingFish)
        {
            ResetCameraShakeState();
            activeMainCamera.transform.position = basePos;
            activeMainCamera.transform.rotation = baseRot;
            return;
        }

        float burstAmp = 0f;
        if (hookShakeTimer > 0f)
        {
            hookShakeTimer -= dt;
            if (hookShakeTimer <= 0f)
            {
                hookShakeTimer = 0f;
                hookShakeStrength = 0f;
            }
            else
            {
                float decay = Mathf.Clamp01(hookShakeTimer / Mathf.Max(0.01f, hookShakeDuration));
                burstAmp = hookShakeStrength * decay;
            }
        }

        float reelAmp = 0f;
        if (IsReeling || IsPullingSide || IsFishThrashing)
        {
            float tensionNorm = Mathf.Clamp01(LineTension);
            if (IsReeling)
                reelAmp = Mathf.Lerp(0.02f, 0.1f, tensionNorm);
            else if (IsPullingSide)
                reelAmp = Mathf.Lerp(0.015f, 0.065f, tensionNorm);
            else
                reelAmp = Mathf.Lerp(0.01f, 0.03f, tensionNorm);

            if ((IsReeling || IsPullingSide) && IsFishThrashing)
                reelAmp *= 1.5f;
        }

        float totalAmp = burstAmp + reelAmp;
        if (totalAmp <= 0.0001f)
        {
            activeMainCamera.transform.position = basePos;
            activeMainCamera.transform.rotation = baseRot;
            return;
        }

        perlinShakeClock += dt * perlinShakeFrequency;
        float nx = (Mathf.PerlinNoise(perlinShakeClock, 13.7f) - 0.5f) * 2f;
        float ny = (Mathf.PerlinNoise(47.3f, perlinShakeClock) - 0.5f) * 2f;
        float nz = (Mathf.PerlinNoise(perlinShakeClock * 0.85f, 89.1f) - 0.5f) * 2f;

        Vector3 camRight = baseRot * Vector3.right;
        Vector3 camUp = baseRot * Vector3.up;
        Vector3 posShake = (camRight * nx + camUp * ny) * totalAmp;

        float rotAmp = totalAmp * 14f;
        Quaternion rotShake = Quaternion.Euler(ny * rotAmp, nx * rotAmp, nz * rotAmp * 1.35f);

        activeMainCamera.transform.position = basePos + posShake;
        activeMainCamera.transform.rotation = baseRot * rotShake;
    }

    private void TriggerPerlinCameraShake(float duration, float strength)
    {
        if (CurrentState != FishingState.FightingFish || duration <= 0f || strength <= 0f) return;
        hookShakeDuration = duration;
        hookShakeTimer = duration;
        hookShakeStrength = strength;
    }

    private void ExitFishingCameraSmooth()
    {
        isFishingCameraActive = false;
        ResetCameraShakeState();

        if (!hasSavedOriginalCamera || activeMainCamera == null)
        {
            if (movement != null) movement.enabled = true;
            return;
        }

        if (!gameObject.activeInHierarchy)
        {
            RestoreFishingCameraImmediate();
            return;
        }

        if (cameraReturnCoroutine != null)
            StopCoroutine(cameraReturnCoroutine);
        cameraReturnCoroutine = StartCoroutine(ReturnFishingCameraRoutine());
    }

    private IEnumerator ReturnFishingCameraRoutine()
    {
        Camera cam = activeMainCamera;
        if (cam != null && hasSavedOriginalCamera)
        {
            Vector3 startPos = cam.transform.position;
            Quaternion startRot = cam.transform.rotation;
            float dur = Mathf.Max(0.08f, cameraReturnDuration);
            float elapsed = 0f;

            while (elapsed < dur && cam != null)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / dur);
                float smooth = t * t * (3f - 2f * t);
                cam.transform.position = Vector3.Lerp(startPos, savedCamPosition, smooth);
                cam.transform.rotation = Quaternion.Slerp(startRot, savedCamRotation, smooth);
                yield return null;
            }
        }

        cameraReturnCoroutine = null;
        RestoreFishingCameraImmediate();
    }

    private void RestoreFishingCameraImmediate()
    {
        if (cameraReturnCoroutine != null)
        {
            StopCoroutine(cameraReturnCoroutine);
            cameraReturnCoroutine = null;
        }

        isFishingCameraActive = false;
        ResetCameraShakeState();

        if (hasSavedOriginalCamera && activeMainCamera != null)
        {
            if (savedCamParent != null)
                activeMainCamera.transform.SetParent(savedCamParent, true);
            activeMainCamera.transform.position = savedCamPosition;
            activeMainCamera.transform.rotation = savedCamRotation;

            if (cameraFollow != null)
                cameraFollow.enabled = savedCameraFollowWasEnabled;
            if (cinemachineBrainBehaviour != null)
                cinemachineBrainBehaviour.enabled = savedCinemachineWasEnabled;
        }

        hasSavedOriginalCamera = false;
        if (movement != null)
            movement.enabled = true;
    }

    private Vector3 GetCameraAimForwardFlat()
    {
        Transform camT = cameraFollow != null ? cameraFollow.transform : (Camera.main != null ? Camera.main.transform : null);
        if (camT != null)
        {
            Vector3 fwd = camT.forward;
            fwd.y = 0f;
            if (fwd.sqrMagnitude > 0.001f)
                return fwd.normalized;
        }

        Vector3 fallback = transform.forward;
        fallback.y = 0f;
        return fallback.sqrMagnitude > 0.001f ? fallback.normalized : Vector3.forward;
    }

    private void ResolveDependencies()
    {
        if (hotbar == null) hotbar = FindAnyObjectByType<HotbarManager>();
        if (playerStats == null) playerStats = GetComponent<PlayerStats>() ?? PlayerStats.Instance ?? FindAnyObjectByType<PlayerStats>();
        if (movement == null) movement = GetComponent<ThirdPersonMovement>();
        if (playerCollider == null) playerCollider = GetComponent<Collider>();
        if (cameraFollow == null) cameraFollow = (Camera.main != null ? Camera.main.GetComponent<CameraFollow>() : null) ?? FindAnyObjectByType<CameraFollow>();
        if (heldVisual == null) heldVisual = GetComponent<HeldEquipmentVisual>();
    }
}
