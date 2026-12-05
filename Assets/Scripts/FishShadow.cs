using System;
using UnityEngine;

public enum FishShadowState
{
    Wandering,
    Approaching,
    Nibbling,
    Hooked,
    Spooked
}

public class FishShadow : MonoBehaviour
{
    [Header("Dữ liệu Cá Thực Tế")]
    public ItemData fishSpecies;
    public CaughtFishInstance fishInstance;

    [Header("Hình Ảnh & Vật Liệu Bóng Cá")]
    public Transform tailTransform;
    public Material fishShadowMat;
    public Material goldenFishShadowMat;

    [Header("Chuyển động & Vẫy đuôi")]
    [Min(0.2f)]
    public float wanderSpeed = 0.85f;
    [Min(0.2f)]
    public float approachSpeed = 1.35f;
    [Min(1f)]
    public float spookSpeed = 4.6f;
    [Min(1f)]
    public float turnSpeed = 3.2f;
    [Range(0.15f, 0.95f)]
    public float baseShadowAlpha = 0.55f;

    public FishShadowState CurrentState { get; private set; } = FishShadowState.Wandering;
    public Transform TailTransform => tailTransform;

    public event Action<FishShadow> OnNibbleBobber;
    public event Action<FishShadow> OnBiteBobber;
    public event Action<FishShadow> OnRemovedFromWater;

    private Bounds swimBounds;
    private float waterSurfaceY = 0f;
    private float swimDepthOffset = 0.25f;
    private Vector3 wanderTarget;
    private float wanderPauseTimer = 0f;

    private FishingBobber targetBobber;
    private Material runtimeShadowMat;
    private Renderer[] shadowRenderers;
    private float currentAlpha = 0.55f;
    private float tailPhase = 0f;

    // Nibbling sequence
    private int nibblesRemaining = 0;
    private float nibbleSubTimer = 0f;
    private float nibbleApproachDist = 0.42f;
    private bool isNibbleLunging = false;
    private bool hasTriggeredBite = false;

    // Hooked feedback
    private bool hookedThrashing = false;
    private float hookedSwimDir = 0f;

    // Spooked & fade
    private Vector3 spookDirection = Vector3.forward;
    private float spookElapsed = 0f;
    private const float SpookFadeDuration = 1.25f;
    private bool removalNotified = false;
    private float biomeSizeMultiplier = 1f;

    public void SetBiomeSizeMultiplier(float multiplier)
    {
        biomeSizeMultiplier = Mathf.Clamp(multiplier, 0.4f, 2.5f);
        ApplyScaleByWeightAndRarity();
    }

    public void Initialize(ItemData species, CaughtFishInstance instance, Bounds areaBounds, float surfaceY, float depthOffset = 0.25f, float initialFadeAlpha = -1f)
    {
        fishSpecies = species;
        fishInstance = instance;
        swimBounds = areaBounds;
        waterSurfaceY = surfaceY;
        swimDepthOffset = Mathf.Max(0.08f, depthOffset);
        removalNotified = false;
        hasTriggeredBite = false;

        BuildSilhouetteIfNeeded();
        ApplyShadowMaterialInstance();
        ApplyScaleByWeightAndRarity();

        currentAlpha = initialFadeAlpha >= 0f ? initialFadeAlpha : baseShadowAlpha;
        SetShadowAlpha(currentAlpha);

        Vector3 startPos = transform.position;
        startPos.y = GetSwimY();
        transform.position = startPos;

        tailPhase = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
        CurrentState = FishShadowState.Wandering;
        PickNextWanderTarget();
    }

    void OnDestroy()
    {
        NotifyRemovalOnce();
        if (runtimeShadowMat != null)
            Destroy(runtimeShadowMat);
    }

    void Update()
    {
        float dt = Time.deltaTime;
        if (currentAlpha < baseShadowAlpha && CurrentState != FishShadowState.Spooked)
        {
            currentAlpha = Mathf.MoveTowards(currentAlpha, baseShadowAlpha, dt * 1.4f);
            SetShadowAlpha(currentAlpha);
        }

        switch (CurrentState)
        {
            case FishShadowState.Wandering:
                UpdateWandering(dt);
                break;
            case FishShadowState.Approaching:
                UpdateApproaching(dt);
                break;
            case FishShadowState.Nibbling:
                UpdateNibbling(dt);
                break;
            case FishShadowState.Hooked:
                UpdateHooked(dt);
                break;
            case FishShadowState.Spooked:
                UpdateSpooked(dt);
                break;
        }

        UpdateTailWag(dt);
    }

    public void StartApproaching(FishingBobber bobber)
    {
        if (bobber == null || CurrentState == FishShadowState.Hooked || CurrentState == FishShadowState.Spooked)
            return;

        targetBobber = bobber;
        hasTriggeredBite = false;
        CurrentState = FishShadowState.Approaching;
    }

    public void SetHooked(FishingBobber bobber)
    {
        targetBobber = bobber;
        hookedThrashing = true;
        CurrentState = FishShadowState.Hooked;
    }

    public void UpdateHookedFighting(bool isThrashing, float swimDir)
    {
        hookedThrashing = isThrashing;
        hookedSwimDir = swimDir;
    }

    public void ConsumeOnCaught()
    {
        NotifyRemovalOnce();
        Destroy(gameObject);
    }

    public void TriggerSpooked(Vector3 awayFromWorldPos)
    {
        if (CurrentState == FishShadowState.Spooked) return;

        CurrentState = FishShadowState.Spooked;
        targetBobber = null;
        spookElapsed = 0f;

        Vector3 away = transform.position - awayFromWorldPos;
        away.y = 0f;
        if (away.sqrMagnitude < 0.01f)
            away = -transform.forward;
        spookDirection = away.normalized;

        NotifyRemovalOnce();
    }

    public void ReleaseToWander()
    {
        if (CurrentState == FishShadowState.Spooked || CurrentState == FishShadowState.Hooked)
            return;

        targetBobber = null;
        hasTriggeredBite = false;
        CurrentState = FishShadowState.Wandering;
        PickNextWanderTarget();
    }

    private void UpdateWandering(float dt)
    {
        if (wanderPauseTimer > 0f)
        {
            wanderPauseTimer -= dt;
            return;
        }

        Vector3 pos = transform.position;
        Vector3 toTarget = wanderTarget - pos;
        toTarget.y = 0f;

        if (toTarget.sqrMagnitude < 0.35f)
        {
            wanderPauseTimer = UnityEngine.Random.Range(0.5f, 1.8f);
            PickNextWanderTarget();
            return;
        }

        Vector3 dir = toTarget.normalized;
        RotateTowardsDirection(dir, turnSpeed, dt);

        Vector3 nextPos = pos + transform.forward * (wanderSpeed * dt);
        nextPos.y = GetSwimY();

        // Tự quay đầu mượt khi tiến gần mép hồ
        if (!IsInsideSwimMargin(nextPos, 0.25f))
        {
            nextPos = ClampToSwimBounds(nextPos, 0.25f);
            PickNextWanderTarget();
        }

        transform.position = nextPos;
    }

    private void UpdateApproaching(float dt)
    {
        if (targetBobber == null || !targetBobber.IsInWater || targetBobber.CurrentState != BobberState.Floating)
        {
            ReleaseToWander();
            return;
        }

        Vector3 bobberPos = targetBobber.transform.position;
        Vector3 pos = transform.position;
        Vector3 toBobber = bobberPos - pos;
        toBobber.y = 0f;
        float dist = toBobber.magnitude;

        if (dist <= 0.52f)
        {
            EnterNibbling();
            return;
        }

        Vector3 dir = toBobber / Mathf.Max(0.001f, dist);
        RotateTowardsDirection(dir, turnSpeed * 1.45f, dt);

        float waitMult = SeasonWeatherManager.Instance != null ? SeasonWeatherManager.Instance.GetFishingWaitMultiplier() : 1f;
        float baseApproach = approachSpeed / Mathf.Clamp(waitMult, 0.35f, 1f);
        float speed = dist < 1.3f ? baseApproach * 0.72f : baseApproach;
        Vector3 nextPos = pos + dir * (speed * dt);
        nextPos.y = GetSwimY();
        transform.position = nextPos;
    }

    private void EnterNibbling()
    {
        float waitMult = SeasonWeatherManager.Instance != null ? SeasonWeatherManager.Instance.GetFishingWaitMultiplier() : 1f;
        CurrentState = FishShadowState.Nibbling;
        nibblesRemaining = UnityEngine.Random.Range(1, waitMult < 0.8f ? 3 : 4); // 1–2 lần khi Mưa/Bão, 1–3 lần ngày thường
        isNibbleLunging = false;
        nibbleSubTimer = UnityEngine.Random.Range(0.35f, 0.75f) * waitMult;
        nibbleApproachDist = 0.48f;
        hasTriggeredBite = false;
    }

    private void UpdateNibbling(float dt)
    {
        if (targetBobber == null || !targetBobber.IsInWater)
        {
            ReleaseToWander();
            return;
        }

        Vector3 bobberPos = targetBobber.transform.position;
        Vector3 toBobber = bobberPos - transform.position;
        toBobber.y = 0f;
        Vector3 dir = toBobber.sqrMagnitude > 0.0001f ? toBobber.normalized : transform.forward;
        RotateTowardsDirection(dir, turnSpeed * 2.2f, dt);

        if (hasTriggeredBite)
        {
            Vector3 biteAnchor = bobberPos - dir * 0.14f;
            biteAnchor.y = GetSwimY();
            transform.position = Vector3.Lerp(transform.position, biteAnchor, dt * 12f);
            return;
        }

        nibbleSubTimer -= dt;
        if (isNibbleLunging)
        {
            nibbleApproachDist = Mathf.MoveTowards(nibbleApproachDist, 0.16f, dt * 1.4f);
            if (nibbleApproachDist <= 0.17f)
            {
                float waitMult = SeasonWeatherManager.Instance != null ? SeasonWeatherManager.Instance.GetFishingWaitMultiplier() : 1f;
                isNibbleLunging = false;
                nibbleSubTimer = UnityEngine.Random.Range(0.65f, 1.35f) * waitMult;
                OnNibbleBobber?.Invoke(this);
            }
        }
        else
        {
            nibbleApproachDist = Mathf.MoveTowards(nibbleApproachDist, 0.50f, dt * 0.75f);
            if (nibbleSubTimer <= 0f)
            {
                if (nibblesRemaining > 0)
                {
                    nibblesRemaining--;
                    isNibbleLunging = true;
                }
                else
                {
                    // Hết lượt rỉa nhẹ -> cắn sâu kích hoạt BiteWindow
                    hasTriggeredBite = true;
                    OnBiteBobber?.Invoke(this);
                }
            }
        }

        Vector3 desired = bobberPos - dir * nibbleApproachDist;
        desired.y = GetSwimY();
        transform.position = Vector3.Lerp(transform.position, desired, dt * 8f);
    }

    private void UpdateHooked(float dt)
    {
        if (targetBobber == null)
        {
            TriggerSpooked(transform.position);
            return;
        }

        Vector3 bobberPos = targetBobber.transform.position;
        Vector3 desiredPos = new Vector3(bobberPos.x, GetSwimY() - (hookedThrashing ? 0.06f : 0.02f), bobberPos.z);

        Vector3 moveVec = desiredPos - transform.position;
        moveVec.y = 0f;
        if (moveVec.sqrMagnitude > 0.0004f)
        {
            RotateTowardsDirection(moveVec.normalized, turnSpeed * 3.5f, dt);
        }
        else if (Mathf.Abs(hookedSwimDir) > 0.1f)
        {
            Vector3 lateral = Vector3.Cross(Vector3.up, transform.forward) * hookedSwimDir;
            if (lateral.sqrMagnitude > 0.01f)
                RotateTowardsDirection((transform.forward + lateral * 0.45f).normalized, turnSpeed * 2f, dt);
        }

        transform.position = Vector3.Lerp(transform.position, desiredPos, dt * 14f);
    }

    private void UpdateSpooked(float dt)
    {
        spookElapsed += dt;
        RotateTowardsDirection(spookDirection, turnSpeed * 4f, dt);

        Vector3 pos = transform.position + spookDirection * (spookSpeed * dt);
        pos.y = GetSwimY() - Mathf.Lerp(0f, 0.35f, Mathf.Clamp01(spookElapsed / SpookFadeDuration));
        transform.position = pos;

        float fadeT = Mathf.Clamp01(spookElapsed / SpookFadeDuration);
        SetShadowAlpha(Mathf.Lerp(currentAlpha, 0f, fadeT));

        if (spookElapsed >= SpookFadeDuration)
            Destroy(gameObject);
    }

    private void UpdateTailWag(float dt)
    {
        if (tailTransform == null) return;

        float freq;
        float amp;
        switch (CurrentState)
        {
            case FishShadowState.Approaching:
                freq = 7.5f;
                amp = 16f;
                break;
            case FishShadowState.Nibbling:
                freq = 11.5f;
                amp = 19f;
                break;
            case FishShadowState.Hooked:
                freq = hookedThrashing ? 28f : 10f;
                amp = hookedThrashing ? 30f : 16f;
                break;
            case FishShadowState.Spooked:
                freq = 26f;
                amp = 28f;
                break;
            default:
                freq = 5.2f;
                amp = 14f;
                break;
        }

        tailPhase += dt * freq;
        float yaw = Mathf.Sin(tailPhase) * amp;
        tailTransform.localRotation = Quaternion.Euler(0f, yaw, 0f);
    }

    private void ApplyScaleByWeightAndRarity()
    {
        if (fishSpecies == null || fishInstance == null)
        {
            transform.localScale = Vector3.one;
            return;
        }

        // Kết hợp độ nặng tương đối trong loài + kích thước tổng thể + độ hiếm đột biến (hỗ trợ cá biển to khổng lồ ngoài khơi)
        float speciesT = Mathf.InverseLerp(fishSpecies.minWeight, Mathf.Max(fishSpecies.minWeight + 0.1f, fishSpecies.maxWeight), fishInstance.weightKg);
        float maxGlobalWeight = fishSpecies.maxWeight > 12f ? 38f : 10.5f;
        float globalT = Mathf.Clamp01((fishInstance.weightKg - 0.2f) / maxGlobalWeight);
        float rarityBoost = fishInstance.rarity >= MutationRarity.Legendary
            ? 0.25f
            : (fishInstance.rarity == MutationRarity.Epic ? 0.14f : (fishInstance.rarity == MutationRarity.Rare ? 0.06f : 0f));

        float combined = Mathf.Clamp01(Mathf.Lerp(speciesT, globalT, 0.55f) + rarityBoost);
        float maxVisualScale = fishSpecies.maxWeight > 12f ? 2.45f : 1.8f;
        float scale = Mathf.Clamp(Mathf.Lerp(0.55f, maxVisualScale, combined) * Mathf.Max(0.4f, biomeSizeMultiplier), 0.55f, 2.85f);
        transform.localScale = Vector3.one * scale;
    }

    private void BuildSilhouetteIfNeeded()
    {
        if (tailTransform == null)
            tailTransform = transform.Find("TailPivot") ?? transform.Find("FishTailPivot");

        if (tailTransform != null && transform.Find("FishBody") != null)
            return;

        // Thân bóng cá (thuôn dài theo trục Z)
        GameObject body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        body.name = "FishBody";
        Destroy(body.GetComponent<Collider>());
        body.transform.SetParent(transform, false);
        body.transform.localPosition = Vector3.zero;
        body.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        body.transform.localScale = new Vector3(0.24f, 0.42f, 0.16f);

        // Đầu cá
        GameObject head = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        head.name = "FishHead";
        Destroy(head.GetComponent<Collider>());
        head.transform.SetParent(transform, false);
        head.transform.localPosition = new Vector3(0f, 0f, 0.28f);
        head.transform.localScale = new Vector3(0.22f, 0.14f, 0.24f);

        // Vây ngực hai bên
        GameObject finL = GameObject.CreatePrimitive(PrimitiveType.Cube);
        finL.name = "FinLeft";
        Destroy(finL.GetComponent<Collider>());
        finL.transform.SetParent(transform, false);
        finL.transform.localPosition = new Vector3(-0.15f, -0.01f, 0.08f);
        finL.transform.localRotation = Quaternion.Euler(0f, 28f, 0f);
        finL.transform.localScale = new Vector3(0.16f, 0.03f, 0.11f);

        GameObject finR = GameObject.CreatePrimitive(PrimitiveType.Cube);
        finR.name = "FinRight";
        Destroy(finR.GetComponent<Collider>());
        finR.transform.SetParent(transform, false);
        finR.transform.localPosition = new Vector3(0.15f, -0.01f, 0.08f);
        finR.transform.localRotation = Quaternion.Euler(0f, -28f, 0f);
        finR.transform.localScale = new Vector3(0.16f, 0.03f, 0.11f);

        // Khớp đuôi & vây đuôi vẫy theo trục Y
        GameObject tailPivot = new GameObject("TailPivot");
        tailPivot.transform.SetParent(transform, false);
        tailPivot.transform.localPosition = new Vector3(0f, 0f, -0.34f);
        tailTransform = tailPivot.transform;

        GameObject tailFin = GameObject.CreatePrimitive(PrimitiveType.Cube);
        tailFin.name = "TailFin";
        Destroy(tailFin.GetComponent<Collider>());
        tailFin.transform.SetParent(tailTransform, false);
        tailFin.transform.localPosition = new Vector3(0f, 0f, -0.15f);
        tailFin.transform.localScale = new Vector3(0.05f, 0.18f, 0.28f);
    }

    private void ApplyShadowMaterialInstance()
    {
        shadowRenderers = GetComponentsInChildren<Renderer>(true);
        if (runtimeShadowMat != null)
            Destroy(runtimeShadowMat);

        bool isLegendary = fishInstance != null && fishInstance.rarity >= MutationRarity.Legendary;
        Material sourceMat = (isLegendary && goldenFishShadowMat != null)
            ? goldenFishShadowMat
            : fishShadowMat;

        if (sourceMat == null && shadowRenderers.Length > 0 && shadowRenderers[0] != null)
            sourceMat = shadowRenderers[0].sharedMaterial;

        if (sourceMat != null)
        {
            runtimeShadowMat = new Material(sourceMat);
            runtimeShadowMat.renderQueue = 2950;
            if (runtimeShadowMat.HasProperty("_BaseColor"))
                baseShadowAlpha = Mathf.Clamp(runtimeShadowMat.GetColor("_BaseColor").a, 0.2f, 0.9f);
            else if (runtimeShadowMat.HasProperty("_Color"))
                baseShadowAlpha = Mathf.Clamp(runtimeShadowMat.GetColor("_Color").a, 0.2f, 0.9f);
        }
        else
        {
            Shader s = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            if (s != null)
            {
                runtimeShadowMat = new Material(s);
                Color fallbackCol = isLegendary
                    ? new Color(0.75f, 0.58f, 0.14f, baseShadowAlpha)
                    : new Color(0.04f, 0.08f, 0.12f, baseShadowAlpha);
                ConfigureTranslucentShadowMaterial(runtimeShadowMat, fallbackCol);
            }
        }

        if (runtimeShadowMat != null)
        {
            for (int i = 0; i < shadowRenderers.Length; i++)
            {
                if (shadowRenderers[i] == null) continue;
                shadowRenderers[i].sharedMaterial = runtimeShadowMat;
                shadowRenderers[i].shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                shadowRenderers[i].receiveShadows = false;
            }
        }
    }

    private static void ConfigureTranslucentShadowMaterial(Material mat, Color color)
    {
        if (mat == null) return;
        if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
        if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", 0f);
        if (mat.HasProperty("_Mode")) mat.SetFloat("_Mode", 2f);
        mat.SetOverrideTag("RenderType", "Transparent");
        mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        mat.SetInt("_ZWrite", 0);
        mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        mat.EnableKeyword("_ALPHABLEND_ON");
        mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
        mat.renderQueue = 2950; // Vẽ lờ mờ dưới lớp mặt nước trong suốt

        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.1f);
    }

    private void SetShadowAlpha(float alpha)
    {
        if (runtimeShadowMat == null) return;
        float a = Mathf.Clamp01(alpha);
        if (runtimeShadowMat.HasProperty("_BaseColor"))
        {
            Color c = runtimeShadowMat.GetColor("_BaseColor");
            c.a = a;
            runtimeShadowMat.SetColor("_BaseColor", c);
        }
        if (runtimeShadowMat.HasProperty("_Color"))
        {
            Color c = runtimeShadowMat.GetColor("_Color");
            c.a = a;
            runtimeShadowMat.SetColor("_Color", c);
        }
    }

    private float GetSwimY()
    {
        return waterSurfaceY - swimDepthOffset;
    }

    private void PickNextWanderTarget()
    {
        Vector3 min = swimBounds.min;
        Vector3 max = swimBounds.max;
        float x = UnityEngine.Random.Range(min.x, max.x);
        float z = UnityEngine.Random.Range(min.z, max.z);
        wanderTarget = new Vector3(x, GetSwimY(), z);
    }

    private bool IsInsideSwimMargin(Vector3 p, float tolerance)
    {
        return p.x >= swimBounds.min.x - tolerance && p.x <= swimBounds.max.x + tolerance &&
               p.z >= swimBounds.min.z - tolerance && p.z <= swimBounds.max.z + tolerance;
    }

    private Vector3 ClampToSwimBounds(Vector3 p, float inset)
    {
        p.x = Mathf.Clamp(p.x, swimBounds.min.x + inset, swimBounds.max.x - inset);
        p.z = Mathf.Clamp(p.z, swimBounds.min.z + inset, swimBounds.max.z - inset);
        return p;
    }

    private void RotateTowardsDirection(Vector3 flatDir, float speed, float dt)
    {
        flatDir.y = 0f;
        if (flatDir.sqrMagnitude < 0.0001f) return;
        Quaternion targetRot = Quaternion.LookRotation(flatDir.normalized, Vector3.up);
        transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, dt * speed);
    }

    private void NotifyRemovalOnce()
    {
        if (removalNotified) return;
        removalNotified = true;
        OnRemovedFromWater?.Invoke(this);
    }
}
