using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Anime Bow Combat + Dynamic 3D TileHighlight Aiming Reticle.
/// When holding a Bow and aiming/drawing, the ground TileHighlight square lifts into the air,
/// faces the camera along the aim ray, spins into a crisp diamond reticle, and converges its
/// 4 glowing bars tightly inward according to draw force (0% -> 100%).
/// </summary>
[DefaultExecutionOrder(120)]
public class PlayerBowCombat : MonoBehaviour
{
    public static PlayerBowCombat Instance { get; private set; }
    public static bool IsAnyBowAiming => Instance != null && Instance.IsAiming;
    public static bool IsTileHighlightClaimed => Instance != null && Instance.aimHighlightBlend > 0.01f;

    [Header("Tham chiếu hệ thống")]
    public HotbarManager hotbar;
    public PlayerStats playerStats;
    public PlayerFarming playerFarming;
    public ThirdPersonMovement movement;
    public CameraFollow cameraFollow;
    public HeldEquipmentVisual heldEquipmentVisual;
    public Transform tileHighlight;

    [Header("Cơ chế kéo cung & Bắn tên")]
    [Min(0.25f)]
    public float fullDrawDuration = 1.55f;
    [Min(0.05f)]
    public float minDrawToShoot = 0.12f;
    [Min(0.1f)]
    public float shotCooldown = 0.36f;
    [Header("Tiêu hao Thể lực theo lực kéo cung")]
    [Min(0f)]
    public float minStaminaCost = 2.5f;
    [Min(0f)]
    public float maxStaminaCost = 12.0f;
    [Header("Lực bắn & Quỹ đạo mũi tên")]
    public float minArrowSpeed = 14f;
    public float maxArrowSpeed = 54f;
    public float minArrowGravity = 14.5f;
    public float fullChargeGravity = 4.2f;
    public float minDamageMultiplier = 0.40f;
    public float fullChargeDamageMultiplier = 1.75f;
    public float defaultBowDamage = 20f;
    public float defaultBowKnockback = 10.5f;
    public float maxAimDistance = 46f;
    public float defaultFloatingReticleDist = 16f;
    public LayerMask aimCollisionMask = ~0;

    [Header("Hiệu ứng ô TileHighlight kéo lên & tụ vào làm Tâm Ngắm")]
    [Range(0.12f, 0.65f)]
    public float minConvergeRatio = 0.28f;
    public float reticleLiftSpeed = 11f;
    public float reticleReturnSpeed = 9f;
    public float reticleSpinDegrees = 45f;
    public float reticleEmissionIntensity = 2.0f;

    [Header("Màu tâm ngắm theo lực kéo cung")]
    public Color colorAimIdle = new Color(0.55f, 0.95f, 1.0f, 0.92f);
    public Color colorDrawing = new Color(0.28f, 1.0f, 0.88f, 0.96f);
    public Color colorFullCharge = new Color(1.0f, 0.86f, 0.20f, 1.0f);
    public Color colorEnemyLocked = new Color(1.0f, 0.28f, 0.20f, 1.0f);

    [Header("Đường cong dẫn hướng mũi tên (Trajectory Dots)")]
    public bool showTrajectoryArc = true;
    [Range(4, 14)]
    public int trajectoryDotCount = 8;

    public bool IsHoldingBow { get; private set; }
    public bool IsAiming { get; private set; }
    public bool IsDrawing { get; private set; }
    public float DrawCharge { get; private set; }
    public bool IsFullCharge => DrawCharge >= 0.98f;
    public bool IsTargetingEnemy { get; private set; }
    public float RecoilKick { get; private set; }
    public float LastShotTime { get; private set; } = -10f;
    public float LastShotCharge { get; private set; } = 0f;

    private float aimHighlightBlend = 0f;
    private float nextShotTime = 0f;
    private float drawTimer = 0f;
    private bool cancelledCurrentDraw = false;
    private bool wasAimingLastFrame = false;
    private bool triggeredFullChargeLock = false;
    private float fullChargeFlashTimer = 0f;
    private float postShotCamHoldTimer = 0f;

    private Vector3 currentAimPoint;
    private Vector3 currentAimDir = Vector3.forward;
    private float currentAimDist = 15f;
    private Vector3 cachedGroundAnchorPos;

    // Cached original TileHighlight child bar layout so ground highlight restores 100% cleanly!
    private bool highlightCached = false;
    private Vector3 origHighlightRootScale = Vector3.one;
    private Transform barTop;
    private Transform barBottom;
    private Transform barLeft;
    private Transform barRight;
    private Vector3 origTopPos, origBottomPos, origLeftPos, origRightPos;
    private Vector3 origTopScale, origBottomScale, origLeftScale, origRightScale;
    private Renderer[] highlightRenderers;
    private Material highlightAimMat;
    private Transform centerDot;
    private Renderer centerDotRenderer;

    // Subtle trajectory arc dots
    private Transform trajectoryRoot;
    private Transform[] trajectoryDots;
    private Material trajectoryDotMat;

    // Preview hook for Editor/debug testing
    [HideInInspector] public bool debugForceAimPreview = false;
    [HideInInspector] [Range(0f, 1f)] public float debugPreviewCharge = 0f;

    void Awake()
    {
        Instance = this;
        ResolveDependencies();
        CacheTileHighlightStructure();
        CreateTrajectoryDotsIfNeeded();
    }

    void OnDestroy()
    {
        if (Instance == this)
            Instance = null;

        RestoreHighlightBarsToGroundLayout();

        if (highlightAimMat != null) Destroy(highlightAimMat);
        if (trajectoryDotMat != null) Destroy(trajectoryDotMat);
        if (trajectoryRoot != null) Destroy(trajectoryRoot.gameObject);
        if (centerDot != null) Destroy(centerDot.gameObject);
    }

    void OnDisable()
    {
        ResetAimState(immediateRestore: true);
    }

    void Update()
    {
        ResolveDependencies();

        if (debugForceAimPreview)
        {
            IsHoldingBow = true;
            IsAiming = true;
            IsDrawing = debugPreviewCharge > 0.01f;
            DrawCharge = Mathf.Clamp01(debugPreviewCharge);
            UpdateMovementAndCameraState();
            return;
        }

        if (TimeManager.Instance != null && TimeManager.Instance.IsSleeping)
        {
            ResetAimState(immediateRestore: false);
            return;
        }

        ItemData currentItem = hotbar != null ? hotbar.CurrentItem : null;
        IsHoldingBow = currentItem != null && currentItem.IsBow;

        if (!IsHoldingBow || IsBlockedByOtherSystems())
        {
            ResetAimState(immediateRestore: false);
            return;
        }

        bool cursorLocked = Cursor.lockState == CursorLockMode.Locked;
        bool rmbHeld = cursorLocked && Input.GetMouseButton(1);
        bool lmbDown = cursorLocked && Input.GetMouseButtonDown(0);
        bool lmbHeld = cursorLocked && Input.GetMouseButton(0);
        bool lmbUp = Input.GetMouseButtonUp(0);

        // Cancel shot cleanly if user taps RMB while already drawing with LMB (without starting from RMB aim)
        if (IsDrawing && !wasAimingLastFrame && Input.GetMouseButtonDown(1))
        {
            cancelledCurrentDraw = true;
            IsDrawing = false;
            drawTimer = 0f;
            DrawCharge = 0f;
        }

        if (lmbDown && Time.time >= nextShotTime)
        {
            if (playerStats != null && minStaminaCost > 0f && !playerStats.HasEnoughStamina(minStaminaCost))
            {
                playerStats.NotifyWarning($"Không đủ Thể lực để kéo cung (cần tối thiểu {minStaminaCost:0.#} Stamina)!");
                cancelledCurrentDraw = true;
                IsDrawing = false;
            }
            else
            {
                cancelledCurrentDraw = false;
                triggeredFullChargeLock = false;
                IsDrawing = true;
                drawTimer = 0f;
                DrawCharge = 0f;
            }
        }

        if (IsDrawing && lmbHeld && !cancelledCurrentDraw)
        {
            drawTimer += Time.deltaTime;
            float rawT = Mathf.Clamp01(drawTimer / Mathf.Max(0.25f, fullDrawDuration));
            // Weighted nonlinear tension curve so drawing feels heavy & deliberate near full draw
            float desiredCharge = Mathf.Pow(rawT, 0.85f);

            // Cap draw force cleanly to what remaining Stamina can pay for!
            float maxAffordableCharge = ComputeMaxAffordableCharge();
            DrawCharge = Mathf.Min(desiredCharge, maxAffordableCharge);

            if (!triggeredFullChargeLock && DrawCharge >= 0.98f)
            {
                triggeredFullChargeLock = true;
                fullChargeFlashTimer = 0.22f;
                if (cameraFollow != null)
                    cameraFollow.ShakeCamera(0.085f, 0.06f);
                SpawnShockwaveRing(GetArrowLaunchPosition(), currentAimDir, colorFullCharge, 0.22f, 0.58f, 0.18f);
            }
        }

        if (lmbUp)
        {
            if (IsDrawing && !cancelledCurrentDraw && drawTimer >= minDrawToShoot)
            {
                FireArrow(currentItem, DrawCharge);
            }
            IsDrawing = false;
            cancelledCurrentDraw = false;
            triggeredFullChargeLock = false;
            drawTimer = 0f;
            DrawCharge = 0f;
        }

        IsAiming = IsDrawing || rmbHeld;
        wasAimingLastFrame = rmbHeld;

        if (RecoilKick > 0.001f)
            RecoilKick = Mathf.MoveTowards(RecoilKick, 0f, Time.deltaTime * 3.8f);
        if (fullChargeFlashTimer > 0f)
            fullChargeFlashTimer = Mathf.Max(0f, fullChargeFlashTimer - Time.deltaTime);
        if (postShotCamHoldTimer > 0f)
            postShotCamHoldTimer = Mathf.Max(0f, postShotCamHoldTimer - Time.deltaTime);

        UpdateMovementAndCameraState();
    }

    void LateUpdate()
    {
        if (tileHighlight == null)
        {
            ResolveDependencies();
            if (tileHighlight == null) return;
        }

        CacheTileHighlightStructure();

        float targetBlend = IsAiming ? 1f : 0f;
        float speed = IsAiming ? reticleLiftSpeed : reticleReturnSpeed;
        aimHighlightBlend = Mathf.MoveTowards(aimHighlightBlend, targetBlend, Time.deltaTime * speed);

        if (aimHighlightBlend <= 0.005f)
        {
            if (centerDot != null && centerDot.gameObject.activeSelf)
                centerDot.gameObject.SetActive(false);
            RestoreHighlightBarsToGroundLayout();
            SetTrajectoryDotsVisible(false);
            return;
        }

        UpdateAimRayTarget();
        UpdateLiftedTileHighlightReticle();
        UpdateTrajectoryArcDots();
    }

    private void UpdateMovementAndCameraState()
    {
        if (movement != null)
        {
            movement.IsAimingStrafe = IsAiming || postShotCamHoldTimer > 0f;
            movement.aimDrawSlowdown = IsDrawing ? DrawCharge : 0f;
        }

        if (cameraFollow != null)
        {
            // Keep aim camera briefly anchored right after releasing the arrow so the backward recoil kick reads loud and clear!
            bool holdAimCam = IsAiming || postShotCamHoldTimer > 0f;
            cameraFollow.SetAimWeight(holdAimCam ? 1f : 0f, IsDrawing ? DrawCharge : 0f);
        }
    }

    private float ComputeStaminaCostForCharge(float charge)
    {
        float lo = Mathf.Max(0f, minStaminaCost);
        float hi = Mathf.Max(lo, maxStaminaCost);
        return Mathf.Lerp(lo, hi, Mathf.Clamp01(charge));
    }

    private float ComputeMaxAffordableCharge()
    {
        if (playerStats == null) return 1f;
        float lo = Mathf.Max(0f, minStaminaCost);
        float hi = Mathf.Max(lo, maxStaminaCost);
        if (hi <= lo + 0.001f)
            return playerStats.HasEnoughStamina(lo) ? 1f : 0f;

        return Mathf.Clamp01((playerStats.currentStamina - lo) / (hi - lo));
    }

    private void ResetAimState(bool immediateRestore)
    {
        IsAiming = false;
        IsDrawing = false;
        DrawCharge = 0f;
        drawTimer = 0f;
        cancelledCurrentDraw = false;
        IsTargetingEnemy = false;
        wasAimingLastFrame = false;

        if (movement != null)
            movement.IsAimingStrafe = false;
        if (cameraFollow != null)
            cameraFollow.SetAimWeight(0f);

        if (immediateRestore)
        {
            aimHighlightBlend = 0f;
            RestoreHighlightBarsToGroundLayout();
            SetTrajectoryDotsVisible(false);
            if (centerDot != null) centerDot.gameObject.SetActive(false);
        }
    }

    private void UpdateAimRayTarget()
    {
        Camera cam = Camera.main;
        Vector3 rayOrigin;
        Vector3 rayDir;

        if (cam != null)
        {
            rayOrigin = cam.transform.position;
            rayDir = cam.transform.forward;
        }
        else
        {
            rayOrigin = transform.position + Vector3.up * 1.4f;
            rayDir = transform.forward;
        }

        currentAimDir = rayDir.normalized;
        currentAimDist = defaultFloatingReticleDist;
        currentAimPoint = rayOrigin + currentAimDir * defaultFloatingReticleDist;
        IsTargetingEnemy = false;

        // Cast from slightly ahead of camera along center-screen ray, ignoring Player's own collider
        RaycastHit[] hits = Physics.RaycastAll(rayOrigin, currentAimDir, maxAimDistance, aimCollisionMask, QueryTriggerInteraction.Collide);
        float bestDist = float.MaxValue;
        RaycastHit bestHit = default;
        bool hasHit = false;

        for (int i = 0; i < hits.Length; i++)
        {
            RaycastHit h = hits[i];
            if (h.collider == null) continue;
            if (h.collider.transform.IsChildOf(transform)) continue;
            if (h.distance < 1.2f) continue;

            EnemyHealth eh = h.collider.GetComponentInParent<EnemyHealth>();
            if (h.collider.isTrigger && eh == null) continue;

            if (h.distance < bestDist)
            {
                bestDist = h.distance;
                bestHit = h;
                hasHit = true;
            }
        }

        if (hasHit)
        {
            currentAimPoint = bestHit.point;
            currentAimDist = bestHit.distance;
            EnemyHealth enemy = bestHit.collider.GetComponentInParent<EnemyHealth>();
            IsTargetingEnemy = enemy != null && !enemy.IsDead;
        }

        // Also compute ground anchor position so TileHighlight lifts cleanly from the ground!
        Vector3 fwdTile = transform.position + transform.forward * (playerFarming != null ? playerFarming.interactDistance : 1.8f);
        cachedGroundAnchorPos = new Vector3(fwdTile.x, transform.position.y + 0.08f, fwdTile.z);
        if (Physics.Raycast(new Vector3(fwdTile.x, transform.position.y + 2.5f, fwdTile.z), Vector3.down, out RaycastHit gHit, 8f, aimCollisionMask, QueryTriggerInteraction.Ignore))
        {
            if (!gHit.collider.transform.IsChildOf(transform))
                cachedGroundAnchorPos = gHit.point + Vector3.up * 0.08f;
        }
    }

    private void UpdateLiftedTileHighlightReticle()
    {
        if (!tileHighlight.gameObject.activeSelf)
            tileHighlight.gameObject.SetActive(true);

        Camera cam = Camera.main;
        Vector3 camPos = cam != null ? cam.transform.position : (transform.position + Vector3.up * 1.5f);
        Vector3 camUp = cam != null ? cam.transform.up : Vector3.up;

        // Place reticle cleanly along the center sight-line ahead of floors/walls so it NEVER clips geometry,
        // while staying dead-center on the exact aim ray in screen space!
        float visualDist = Mathf.Clamp(currentAimDist * 0.52f, 2.2f, 7.5f);
        Vector3 desiredReticlePos = camPos + currentAimDir * visualDist;

        float liftEase = EaseOutCubic(aimHighlightBlend);
        tileHighlight.position = Vector3.Lerp(cachedGroundAnchorPos, desiredReticlePos, liftEase);

        // Rotate local +Y (normal to the 4-bar square) straight toward camera,
        // and smoothly spin 0 -> 45 degrees into a crisp anime diamond crosshair as draw force builds!
        float focusEase = DrawCharge * DrawCharge * (3f - 2f * DrawCharge);
        Quaternion groundRot = Quaternion.identity;
        Quaternion faceCamRot = Quaternion.LookRotation(camUp, -currentAimDir);
        Quaternion diamondSpin = Quaternion.AngleAxis(reticleSpinDegrees * focusEase, Vector3.up);
        Quaternion aimRot = faceCamRot * diamondSpin;
        tileHighlight.rotation = Quaternion.Slerp(groundRot, aimRot, liftEase);

        // Distance-compensated scale so reticle stays crisp at near & far range, with power-lock pop & subtle tension tremor!
        float distScale = Mathf.Clamp(visualDist * 0.11f, 0.44f, 1.15f);
        float lockPop = fullChargeFlashTimer > 0f ? (1f + Mathf.Sin((fullChargeFlashTimer / 0.22f) * Mathf.PI) * 0.26f) : 1f;
        float fullPulse = IsFullCharge ? (1f + Mathf.Sin(Time.time * 16f) * 0.045f) : 1f;
        float aimUniformScale = distScale * fullPulse * lockPop;
        Vector3 targetScale = new Vector3(aimUniformScale, origHighlightRootScale.y, aimUniformScale);
        tileHighlight.localScale = Vector3.Lerp(origHighlightRootScale, targetScale, liftEase);

        // Subtle muscular tension tremor on reticle when pulling past 78% heavy draw
        if (IsDrawing && DrawCharge > 0.78f && cam != null)
        {
            float strain = (DrawCharge - 0.78f) / 0.22f;
            float jx = (Mathf.PerlinNoise(Time.time * 18f, 1.7f) - 0.5f) * 0.032f * strain;
            float jy = (Mathf.PerlinNoise(5.3f, Time.time * 18f) - 0.5f) * 0.032f * strain;
            tileHighlight.position += cam.transform.right * jx + cam.transform.up * jy;
        }

        // Converge the 4 glowing bars (Top, Bottom, Left, Right) tightly inward into a razor-sharp hollow diamond!
        if (barTop != null && barBottom != null && barLeft != null && barRight != null)
        {
            float convergeFactor = Mathf.Lerp(1.0f, minConvergeRatio, focusEase) + RecoilKick * 0.36f;
            float appliedConverge = Mathf.Lerp(1.0f, convergeFactor, liftEase);
            float lengthScale = Mathf.Lerp(1.0f, Mathf.Lerp(0.88f, 0.36f, focusEase), liftEase);
            float thickScale = Mathf.Lerp(1.0f, Mathf.Lerp(0.82f, 0.95f, focusEase), liftEase);

            barTop.localPosition = origTopPos * appliedConverge;
            barBottom.localPosition = origBottomPos * appliedConverge;
            barLeft.localPosition = origLeftPos * appliedConverge;
            barRight.localPosition = origRightPos * appliedConverge;

            barTop.localScale = new Vector3(origTopScale.x * lengthScale, origTopScale.y, origTopScale.z * thickScale);
            barBottom.localScale = new Vector3(origBottomScale.x * lengthScale, origBottomScale.y, origBottomScale.z * thickScale);
            barLeft.localScale = new Vector3(origLeftScale.x * thickScale, origLeftScale.y, origLeftScale.z * lengthScale);
            barRight.localScale = new Vector3(origRightScale.x * thickScale, origRightScale.y, origRightScale.z * lengthScale);
        }

        // Dynamic color feedback: Aqua -> Cyan -> Golden Full Charge / Crimson Enemy Lock!
        Color reticleCol;
        if (IsTargetingEnemy)
        {
            reticleCol = IsFullCharge
                ? Color.Lerp(colorEnemyLocked, colorFullCharge, 0.35f + Mathf.Sin(Time.time * 18f) * 0.15f)
                : colorEnemyLocked;
        }
        else if (IsFullCharge)
        {
            reticleCol = colorFullCharge;
        }
        else
        {
            reticleCol = Color.Lerp(colorAimIdle, colorDrawing, focusEase);
        }

        ApplyReticleColor(reticleCol, reticleEmissionIntensity * (IsFullCharge ? 1.45f : 1.0f));

        // Center bullseye dot fades/scales in tightly as bow is drawn
        if (centerDot != null)
        {
            bool showDot = liftEase > 0.25f;
            if (centerDot.gameObject.activeSelf != showDot)
                centerDot.gameObject.SetActive(showDot);

            if (showDot)
            {
                float dotSize = Mathf.Lerp(0.055f, 0.115f, focusEase) * liftEase;
                centerDot.localPosition = Vector3.zero;
                centerDot.localScale = Vector3.one * dotSize;
            }
        }
    }

    private void UpdateTrajectoryArcDots()
    {
        if (!showTrajectoryArc || !IsDrawing || DrawCharge < 0.04f || trajectoryDots == null)
        {
            SetTrajectoryDotsVisible(false);
            return;
        }

        SetTrajectoryDotsVisible(true);

        Vector3 launchPos = GetArrowLaunchPosition();
        Vector3 launchVel = ComputeLaunchVelocity(launchPos, currentAimPoint, DrawCharge, out float grav);
        Color dotCol = IsTargetingEnemy ? colorEnemyLocked : (IsFullCharge ? colorFullCharge : colorDrawing);
        if (trajectoryDotMat != null)
        {
            if (trajectoryDotMat.HasProperty("_BaseColor")) trajectoryDotMat.SetColor("_BaseColor", dotCol);
            if (trajectoryDotMat.HasProperty("_EmissionColor"))
            {
                trajectoryDotMat.EnableKeyword("_EMISSION");
                trajectoryDotMat.SetColor("_EmissionColor", dotCol * 2.1f);
            }
        }

        float totalPreviewTime = Mathf.Clamp(Vector3.Distance(launchPos, currentAimPoint) / Mathf.Max(8f, launchVel.magnitude), 0.18f, 0.85f);
        for (int i = 0; i < trajectoryDots.Length; i++)
        {
            float frac = (i + 1f) / (trajectoryDots.Length + 1f);
            float t = frac * totalPreviewTime;
            Vector3 p = launchPos + launchVel * t + Vector3.down * (0.5f * grav * t * t);
            trajectoryDots[i].position = p;
            float s = Mathf.Lerp(0.075f, 0.035f, frac);
            trajectoryDots[i].localScale = Vector3.one * s;
        }
    }

    private void FireArrow(ItemData bowItem, float charge)
    {
        float requiredStamina = ComputeStaminaCostForCharge(charge);
        if (playerStats != null && requiredStamina > 0f)
        {
            // Fallback clamp if stamina changed mid-draw
            if (!playerStats.HasEnoughStamina(requiredStamina))
            {
                if (!playerStats.HasEnoughStamina(minStaminaCost))
                {
                    playerStats.NotifyWarning($"Không đủ Thể lực để bắn cung (cần {minStaminaCost:0.#} Stamina)!");
                    return;
                }
                charge = Mathf.Min(charge, ComputeMaxAffordableCharge());
                requiredStamina = ComputeStaminaCostForCharge(charge);
            }

            if (!playerStats.UseStamina(requiredStamina))
            {
                playerStats.NotifyWarning($"Không đủ Thể lực để bắn cung (cần {requiredStamina:0.#} Stamina)!");
                return;
            }
        }

        nextShotTime = Time.time + (bowItem != null ? bowItem.GetCombatCooldown(shotCooldown) : shotCooldown);
        RecoilKick = Mathf.Lerp(0.50f, 1.25f, charge);
        LastShotTime = Time.time;
        LastShotCharge = charge;
        postShotCamHoldTimer = Mathf.Lerp(0.32f, 0.45f, charge);

        Vector3 launchPos = GetArrowLaunchPosition();
        UpdateAimRayTarget();
        Vector3 launchVel = ComputeLaunchVelocity(launchPos, currentAimPoint, charge, out float grav);

        ForgedEquipmentInstance forged = hotbar != null ? hotbar.CurrentForgedData : null;
        bool hasForged = forged != null && forged.IsValid;
        float baseDmg = (hasForged && forged.GetEffectiveDamage() > 0f)
            ? forged.GetEffectiveDamage()
            : (bowItem != null && bowItem.GetCombatDamage() > 0f ? bowItem.GetCombatDamage() : defaultBowDamage);

        float chargeMult = Mathf.Lerp(minDamageMultiplier, fullChargeDamageMultiplier, charge * charge);
        float finalDmg = baseDmg * chargeMult;
        float finalKnockback = (bowItem != null ? bowItem.GetCombatKnockback(defaultBowKnockback) : defaultBowKnockback)
            * Mathf.Lerp(0.45f, 1.45f, charge);
        WeaponTrait trait = hasForged ? forged.specialTrait : WeaponTrait.None;
        bool fullCharge = charge >= 0.92f;

        ArrowProjectile.Spawn(
            launchPos,
            launchVel,
            grav,
            finalDmg,
            finalKnockback,
            fullCharge,
            trait,
            transform,
            playerStats,
            aimCollisionMask
        );

        // Visceral release air shockwave ring + heavy camera kickback + subtle archer step-back!
        if (charge >= 0.30f)
        {
            Color ringCol = fullCharge ? colorFullCharge : colorDrawing;
            SpawnShockwaveRing(launchPos, launchVel.normalized, ringCol, 0.14f, Mathf.Lerp(0.48f, 0.95f, charge), 0.22f);
        }

        if (cameraFollow != null)
            cameraFollow.TriggerBowRecoil(charge);

        if (movement != null && charge >= 0.55f)
        {
            Vector3 backDir = new Vector3(-currentAimDir.x, 0f, -currentAimDir.z);
            if (backDir.sqrMagnitude > 0.001f)
                movement.ApplyKnockback(backDir.normalized, Mathf.Lerp(0.9f, 2.3f, (charge - 0.55f) / 0.45f));
        }
    }

    private static void SpawnShockwaveRing(Vector3 pos, Vector3 forwardDir, Color color, float startRadius, float endRadius, float duration)
    {
        GameObject ringObj = new GameObject("BowShockwaveRing");
        ringObj.transform.position = pos;
        if (forwardDir.sqrMagnitude > 0.001f)
            ringObj.transform.rotation = Quaternion.LookRotation(forwardDir, Vector3.up);

        BowShockwaveRing ring = ringObj.AddComponent<BowShockwaveRing>();
        ring.Initialize(color, startRadius, endRadius, duration);
    }

    public Vector3 GetArrowLaunchPosition()
    {
        if (heldEquipmentVisual != null && heldEquipmentVisual.BowArrowSpawnPoint != null)
            return heldEquipmentVisual.BowArrowSpawnPoint.position;

        return transform.position + Vector3.up * 1.32f + transform.right * 0.35f + transform.forward * 0.65f;
    }

    private Vector3 ComputeLaunchVelocity(Vector3 launchPos, Vector3 targetPoint, float charge, out float grav)
    {
        float speed = Mathf.Lerp(minArrowSpeed, maxArrowSpeed, charge);
        grav = Mathf.Lerp(minArrowGravity, fullChargeGravity, charge);

        Vector3 toTarget = targetPoint - launchPos;
        float dist = toTarget.magnitude;
        if (dist < 0.5f)
            return currentAimDir * speed;

        // Subtle gravity compensation so the arrow actually lands right inside the converging reticle!
        float flightTime = Mathf.Clamp(dist / Mathf.Max(speed, 1f), 0.05f, 1.35f);
        Vector3 compensatedTarget = targetPoint + Vector3.up * (0.5f * grav * flightTime * flightTime * 0.82f);
        return (compensatedTarget - launchPos).normalized * speed;
    }

    private void CacheTileHighlightStructure()
    {
        if (highlightCached || tileHighlight == null) return;

        origHighlightRootScale = tileHighlight.localScale;
        barTop = tileHighlight.Find("Top");
        barBottom = tileHighlight.Find("Bottom");
        barLeft = tileHighlight.Find("Left");
        barRight = tileHighlight.Find("Right");

        if (barTop != null) { origTopPos = barTop.localPosition; origTopScale = barTop.localScale; }
        if (barBottom != null) { origBottomPos = barBottom.localPosition; origBottomScale = barBottom.localScale; }
        if (barLeft != null) { origLeftPos = barLeft.localPosition; origLeftScale = barLeft.localScale; }
        if (barRight != null) { origRightPos = barRight.localPosition; origRightScale = barRight.localScale; }

        highlightRenderers = tileHighlight.GetComponentsInChildren<Renderer>(true);
        if (highlightRenderers != null && highlightRenderers.Length > 0 && highlightRenderers[0].sharedMaterial != null)
        {
            highlightAimMat = new Material(highlightRenderers[0].sharedMaterial);
            highlightAimMat.EnableKeyword("_EMISSION");
        }

        // Create crisp glowing center bullseye dot inside TileHighlight
        Transform existingDot = tileHighlight.Find("BowAimCenterDot");
        if (existingDot != null)
        {
            centerDot = existingDot;
        }
        else
        {
            GameObject dotObj = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            dotObj.name = "BowAimCenterDot";
            dotObj.transform.SetParent(tileHighlight, false);
            dotObj.transform.localPosition = Vector3.zero;
            dotObj.transform.localScale = Vector3.one * 0.08f;
            Collider c = dotObj.GetComponent<Collider>();
            if (c != null) Destroy(c);
            dotObj.SetActive(false);
            centerDot = dotObj.transform;
        }

        centerDotRenderer = centerDot.GetComponent<Renderer>();
        if (centerDotRenderer != null)
        {
            centerDotRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            centerDotRenderer.receiveShadows = false;
            if (highlightAimMat != null)
                centerDotRenderer.sharedMaterial = highlightAimMat;
        }

        highlightCached = true;
    }

    private void ApplyReticleColor(Color col, float emissionMult)
    {
        if (highlightAimMat == null) return;

        if (highlightAimMat.HasProperty("_BaseColor"))
            highlightAimMat.SetColor("_BaseColor", col);
        if (highlightAimMat.HasProperty("_Color"))
            highlightAimMat.SetColor("_Color", col);
        if (highlightAimMat.HasProperty("_EmissionColor"))
        {
            highlightAimMat.EnableKeyword("_EMISSION");
            highlightAimMat.SetColor("_EmissionColor", new Color(col.r, col.g, col.b) * emissionMult);
        }

        if (highlightRenderers != null)
        {
            for (int i = 0; i < highlightRenderers.Length; i++)
            {
                if (highlightRenderers[i] != null)
                    highlightRenderers[i].sharedMaterial = highlightAimMat;
            }
        }
        if (centerDotRenderer != null)
            centerDotRenderer.sharedMaterial = highlightAimMat;
    }

    private void RestoreHighlightBarsToGroundLayout()
    {
        if (!highlightCached) return;
        if (barTop != null) { barTop.localPosition = origTopPos; barTop.localScale = origTopScale; }
        if (barBottom != null) { barBottom.localPosition = origBottomPos; barBottom.localScale = origBottomScale; }
        if (barLeft != null) { barLeft.localPosition = origLeftPos; barLeft.localScale = origLeftScale; }
        if (barRight != null) { barRight.localPosition = origRightPos; barRight.localScale = origRightScale; }
    }

    private void CreateTrajectoryDotsIfNeeded()
    {
        if (trajectoryRoot != null || !showTrajectoryArc) return;

        GameObject root = new GameObject("BowTrajectoryArcDots");
        trajectoryRoot = root.transform;
        trajectoryDots = new Transform[trajectoryDotCount];

        Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Sprites/Default");
        trajectoryDotMat = new Material(shader);

        for (int i = 0; i < trajectoryDotCount; i++)
        {
            GameObject dot = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            dot.name = $"ArcDot_{i}";
            dot.transform.SetParent(trajectoryRoot, false);
            Collider c = dot.GetComponent<Collider>();
            if (c != null) Destroy(c);

            Renderer r = dot.GetComponent<Renderer>();
            if (r != null)
            {
                r.sharedMaterial = trajectoryDotMat;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
            }
            trajectoryDots[i] = dot.transform;
        }

        trajectoryRoot.gameObject.SetActive(false);
    }

    private void SetTrajectoryDotsVisible(bool visible)
    {
        if (trajectoryRoot != null && trajectoryRoot.gameObject.activeSelf != visible)
            trajectoryRoot.gameObject.SetActive(visible);
    }

    private void ResolveDependencies()
    {
        if (hotbar == null) hotbar = FindAnyObjectByType<HotbarManager>();
        if (playerStats == null) playerStats = GetComponent<PlayerStats>() ?? PlayerStats.Instance ?? FindAnyObjectByType<PlayerStats>();
        if (playerFarming == null) playerFarming = GetComponent<PlayerFarming>();
        if (movement == null) movement = GetComponent<ThirdPersonMovement>();
        if (cameraFollow == null && Camera.main != null) cameraFollow = Camera.main.GetComponent<CameraFollow>();
        if (heldEquipmentVisual == null) heldEquipmentVisual = GetComponent<HeldEquipmentVisual>();
        if (tileHighlight == null && playerFarming != null) tileHighlight = playerFarming.tileHighlight;
        if (tileHighlight == null)
        {
            GameObject th = GameObject.Find("TileHighlight");
            if (th != null) tileHighlight = th.transform;
        }
    }

    private bool IsBlockedByOtherSystems()
    {
        if (hotbar != null && (hotbar.IsInventoryOpen || (hotbar.inventoryController != null && hotbar.inventoryController.IsOpen)))
            return true;
        if (ShopUIController.Instance != null && ShopUIController.Instance.IsOpen) return true;
        if (ForgeUIController.Instance != null && ForgeUIController.Instance.IsOpen) return true;
        if (BlacksmithUIController.Instance != null && BlacksmithUIController.Instance.IsOpen) return true;
        if (CraftingUIController.Instance != null && CraftingUIController.Instance.IsOpen) return true;
        if (ChestUIController.Instance != null && ChestUIController.Instance.IsOpen) return true;
        if (BlacksmithAnvil.AnyMinigameActive) return true;
        if (PlayerFishing.IsAnyFishingActive || BuildPlacementController.IsAnyBuildModeActive) return true;
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return true;
        return false;
    }

    private static float EaseOutCubic(float t)
    {
        t = Mathf.Clamp01(t);
        float inv = 1f - t;
        return 1f - inv * inv * inv;
    }
}
