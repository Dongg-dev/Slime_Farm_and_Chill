using System;
using UnityEngine;

public enum BobberState
{
    Flying,
    Floating,
    BiteSubmerged,
    FightingFish
}

public class FishingBobber : MonoBehaviour
{
    [Header("Thông số Bay Parabol & Nổi trên Nước")]
    public float bobAmplitude = 0.045f;
    public float bobFrequency = 2.8f;
    public float nibbleDipDepth = 0.14f;
    public float nibbleRecoverSpeed = 3.2f;
    public float biteSubmergeDepth = 0.28f;

    [Header("Kiểm tra Mặt Nước & Hiệu ứng Bọt Nước")]
    public LayerMask solidCollisionMask = ~0;
    public ParticleSystem waterSplashVFX;

    public BobberState CurrentState { get; private set; } = BobberState.Flying;
    public float WaterSurfaceY { get; private set; }
    public bool IsInWater { get; private set; } = false;
    public WaterVolume CurrentWaterVolume { get; private set; }
    public float fishSwimDirection { get; private set; } = 0f;
    public FishShadow targetShadow { get; private set; }
    public FishShadowSpawner targetSpawner { get; private set; }

    public event Action<float> OnLandedInWater;
    public event Action OnHitGround;

    private Vector3 flightStartPos;
    private Vector3 flightTargetPos;
    private float flightArcHeight = 2.4f;
    private float flightDuration = 0.65f;
    private float flightElapsed = 0f;

    private float currentDipOffset = 0f;
    private float targetDepthOffset = 0f;
    private float wakeVfxTimer = 0f;
    private Vector3 shakeOffset = Vector3.zero;
    private Transform playerRef;
    private float currentWeightMultiplier = 1f;
    private bool hasCapturedSplashMetrics = false;
    private float baseSplashStartSize = 0.08f;
    private float baseSplashStartSpeed = 2.5f;

    private static Material cachedRedMat;
    private static Material cachedWhiteMat;
    private static Material cachedSplashMat;

    void Awake()
    {
        EnsureVisuals();
        EnsureSplashVfxMetrics();
    }

    public void LaunchParabolic(Transform playerTransform, Vector3 startPos, Vector3 targetLandingPos, float arcHeight, float duration)
    {
        EnsureVisuals();
        playerRef = playerTransform;
        flightStartPos = startPos;
        flightTargetPos = targetLandingPos;
        flightArcHeight = Mathf.Max(0.8f, arcHeight);
        flightDuration = Mathf.Max(0.25f, duration);
        flightElapsed = 0f;
        CurrentState = BobberState.Flying;
        IsInWater = false;
        currentDipOffset = 0f;
        targetDepthOffset = 0f;
        transform.position = startPos;
    }

    void Update()
    {
        switch (CurrentState)
        {
            case BobberState.Flying:
                UpdateParabolicFlight();
                break;

            case BobberState.Floating:
            case BobberState.BiteSubmerged:
                UpdateFloatingY(Time.deltaTime);
                break;

            case BobberState.FightingFish:
                break;
        }
    }

    private void UpdateParabolicFlight()
    {
        Vector3 prevPos = transform.position;
        flightElapsed += Time.deltaTime;
        float t = Mathf.Clamp01(flightElapsed / Mathf.Max(0.05f, flightDuration));

        Vector3 nextPos = Vector3.Lerp(flightStartPos, flightTargetPos, t);
        nextPos.y += 4f * flightArcHeight * t * (1f - t);

        // 1. Kiểm tra chạm mặt nước trước tiên
        if (t > 0.12f && TryDetectWaterAt(nextPos, out float surfaceY, out WaterVolume waterVol))
        {
            WaterSurfaceY = surfaceY;
            CurrentWaterVolume = waterVol;
            IsInWater = true;
            CurrentState = BobberState.Floating;

            Vector3 splashPos = new Vector3(nextPos.x, surfaceY, nextPos.z);
            transform.position = splashPos;
            SpawnWaterSplash(splashPos, 12, 2.2f);
            OnLandedInWater?.Invoke(surfaceY);
            return;
        }

        // 2. Kiểm tra va chạm mặt đất / vật cản rắn trên đường bay
        Vector3 seg = nextPos - prevPos;
        float segLen = seg.magnitude;
        if (t > 0.14f && segLen > 0.001f)
        {
            int waterLayer = LayerMask.NameToLayer("Water");
            int mask = solidCollisionMask.value;
            if (waterLayer >= 0) mask &= ~(1 << waterLayer);

            RaycastHit[] hits = Physics.SphereCastAll(prevPos, 0.08f, seg.normalized, segLen, mask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < hits.Length; i++)
            {
                if (hits[i].collider == null) continue;
                if (playerRef != null && hits[i].collider.transform.IsChildOf(playerRef)) continue;
                if (IsWaterCollider(hits[i].collider, waterLayer)) continue;

                // Rơi lên mặt đất / đá / vật cản -> báo thu cần
                transform.position = hits[i].point + Vector3.up * 0.05f;
                OnHitGround?.Invoke();
                return;
            }
        }

        transform.position = nextPos;

        if (t >= 1f)
        {
            if (TryDetectWaterAt(nextPos + Vector3.down * 0.5f, out float finalWaterY, out WaterVolume finalVol) ||
                TryDetectWaterBelow(nextPos, 4.5f, out finalWaterY, out finalVol))
            {
                WaterSurfaceY = finalWaterY;
                CurrentWaterVolume = finalVol;
                IsInWater = true;
                CurrentState = BobberState.Floating;
                Vector3 splashPos = new Vector3(nextPos.x, finalWaterY, nextPos.z);
                transform.position = splashPos;
                SpawnWaterSplash(splashPos, 12, 2.2f);
                OnLandedInWater?.Invoke(finalWaterY);
            }
            else
            {
                OnHitGround?.Invoke();
            }
        }
    }

    private void UpdateFloatingY(float dt)
    {
        currentDipOffset = Mathf.Lerp(currentDipOffset, targetDepthOffset, dt * (CurrentState == BobberState.BiteSubmerged ? 14f : nibbleRecoverSpeed));
        float wave = Mathf.Sin(Time.time * bobFrequency) * bobAmplitude;
        Vector3 pos = transform.position;
        pos.y = WaterSurfaceY + wave - currentDipOffset;
        transform.position = pos;

        if (CurrentState == BobberState.BiteSubmerged)
        {
            wakeVfxTimer -= dt;
            if (wakeVfxTimer <= 0f)
            {
                wakeVfxTimer = 0.16f;
                SpawnWaterSplash(new Vector3(pos.x, WaterSurfaceY, pos.z), 8, 2.6f);
            }
        }
    }

    public void TriggerNibbleDip()
    {
        if (!IsInWater) return;
        currentDipOffset = Mathf.Max(currentDipOffset, nibbleDipDepth);
        SpawnWaterSplash(new Vector3(transform.position.x, WaterSurfaceY, transform.position.z), 6, 1.5f);
    }

    public void SetBiteSubmerged(bool submerged)
    {
        if (!IsInWater) return;
        CurrentState = submerged ? BobberState.BiteSubmerged : BobberState.Floating;
        targetDepthOffset = submerged ? biteSubmergeDepth : 0f;
        if (submerged)
        {
            currentDipOffset = biteSubmergeDepth * 0.85f;
            SpawnWaterSplash(new Vector3(transform.position.x, WaterSurfaceY, transform.position.z), 18, 3.6f);
        }
    }

    public void EnterFightingState(float weightMultiplier = 1f)
    {
        CurrentState = BobberState.FightingFish;
        currentWeightMultiplier = Mathf.Clamp(weightMultiplier, 0.8f, 1.8f);
        targetDepthOffset = 0.08f;
        wakeVfxTimer = 0f;
    }

    public void SetFishSwimDirection(float swimDir)
    {
        fishSwimDirection = Mathf.Abs(swimDir) > 0.05f ? Mathf.Sign(swimDir) : 0f;
    }

    public FishShadow AttractNearestShadow(
        float attractRadius,
        float spookRadius,
        Action<FishShadow> onNibble,
        Action<FishShadow> onBite)
    {
        targetSpawner = FishShadowSpawner.FindSpawnerForPosition(transform.position);
        if (targetSpawner == null)
        {
            targetShadow = null;
            return null;
        }

        targetShadow = targetSpawner.HandleBobberLanded(this, attractRadius, spookRadius, onNibble, onBite);
        return targetShadow;
    }

    public FishShadow TriggerFallbackShadow(Action<FishShadow> onNibble, Action<FishShadow> onBite)
    {
        if (targetSpawner == null)
            targetSpawner = FishShadowSpawner.FindSpawnerForPosition(transform.position);
        if (targetSpawner == null)
            return null;

        targetShadow = targetSpawner.SpawnOrAttractFallbackShadow(this, onNibble, onBite);
        return targetShadow;
    }

    public void DetachShadowEvents(Action<FishShadow> onNibble, Action<FishShadow> onBite)
    {
        if (targetSpawner != null && targetShadow != null)
            targetSpawner.UnwireShadowEvents(targetShadow, onNibble, onBite);
        else if (targetShadow != null)
        {
            targetShadow.OnNibbleBobber -= onNibble;
            targetShadow.OnBiteBobber -= onBite;
        }
        targetShadow = null;
    }

    public Vector3 UpdateFightingMotion(Vector3 playerPos, Vector3 targetWorldFlatPos, bool isThrashing, float dt, float lineTension = 0f, float weightMultiplier = 1f)
    {
        if (CurrentState != BobberState.FightingFish)
            CurrentState = BobberState.FightingFish;
        if (!isThrashing)
            fishSwimDirection = 0f;

        currentWeightMultiplier = Mathf.Clamp(weightMultiplier, 0.8f, 1.8f);
        float sizeScale = Mathf.Lerp(0.85f, 1.65f, Mathf.InverseLerp(0.85f, 1.45f, currentWeightMultiplier));

        if (TryDetectWaterAt(new Vector3(targetWorldFlatPos.x, WaterSurfaceY, targetWorldFlatPos.z), out float newSurfaceY, out WaterVolume vol))
        {
            WaterSurfaceY = newSurfaceY;
            CurrentWaterVolume = vol;
        }

        float tensionNorm = Mathf.Clamp01(lineTension);
        if (isThrashing)
        {
            float shakeScale = Mathf.Lerp(0.10f, 0.19f, tensionNorm) * currentWeightMultiplier;
            shakeOffset = new Vector3(
                UnityEngine.Random.Range(-shakeScale, shakeScale),
                UnityEngine.Random.Range(-0.08f * currentWeightMultiplier, 0.045f * currentWeightMultiplier),
                UnityEngine.Random.Range(-shakeScale, shakeScale));
            targetDepthOffset = Mathf.Lerp(0.10f, 0.19f, tensionNorm) * Mathf.Lerp(0.95f, 1.18f, Mathf.InverseLerp(0.85f, 1.45f, currentWeightMultiplier));

            wakeVfxTimer -= dt;
            if (wakeVfxTimer <= 0f)
            {
                wakeVfxTimer = Mathf.Lerp(0.12f, 0.055f, Mathf.Max(tensionNorm, Mathf.InverseLerp(0.85f, 1.45f, currentWeightMultiplier)));
                int droplets = Mathf.RoundToInt(Mathf.Lerp(6f, 13f, tensionNorm) * sizeScale);
                float splashSpeed = Mathf.Lerp(2.1f, 3.2f, tensionNorm) * Mathf.Lerp(0.9f, 1.35f, sizeScale - 0.85f);
                SpawnWaterSplash(new Vector3(transform.position.x, WaterSurfaceY, transform.position.z), droplets, splashSpeed, sizeScale);
            }
        }
        else
        {
            shakeOffset = Vector3.Lerp(shakeOffset, Vector3.zero, dt * 10f);
            targetDepthOffset = Mathf.Lerp(0.03f, 0.09f, tensionNorm);

            wakeVfxTimer -= dt;
            if (wakeVfxTimer <= 0f)
            {
                wakeVfxTimer = Mathf.Lerp(0.32f, 0.18f, tensionNorm);
                int droplets = Mathf.RoundToInt((tensionNorm > 0.5f ? 4 : 3) * Mathf.Lerp(0.9f, 1.25f, sizeScale - 0.85f));
                SpawnWaterSplash(new Vector3(transform.position.x, WaterSurfaceY, transform.position.z), droplets, 1.35f * currentWeightMultiplier, Mathf.Lerp(0.9f, 1.2f, sizeScale - 0.85f));
            }
        }

        float waveFreq = (isThrashing ? 9.5f : 3.5f) * Mathf.Lerp(0.95f, 1.2f, Mathf.InverseLerp(0.85f, 1.45f, currentWeightMultiplier));
        float wave = Mathf.Sin(Time.time * waveFreq) * (isThrashing ? 0.06f * currentWeightMultiplier : 0.03f);
        Vector3 finalPos = new Vector3(
            targetWorldFlatPos.x + shakeOffset.x,
            WaterSurfaceY + wave - targetDepthOffset + shakeOffset.y,
            targetWorldFlatPos.z + shakeOffset.z);

        transform.position = finalPos;
        return finalPos;
    }

    private static bool IsWaterCollider(Collider col, int waterLayer)
    {
        if (col == null) return false;
        if (waterLayer >= 0 && col.gameObject.layer == waterLayer) return true;
        if (col.GetComponent<WaterVolume>() != null || col.GetComponentInParent<WaterVolume>() != null) return true;
        return string.Equals(col.tag, "Water", StringComparison.OrdinalIgnoreCase);
    }

    public static bool TryDetectWaterBelow(Vector3 worldPos, float maxDropDistance, out float surfaceY, out WaterVolume hitVolume)
    {
        hitVolume = null;
        surfaceY = 0f;

        if (CanalWaterSystem.Instance != null &&
            CanalWaterSystem.Instance.TryGetWaterSurfaceYAt(worldPos, out float canalY) &&
            worldPos.y >= canalY - 0.5f && worldPos.y <= canalY + maxDropDistance)
        {
            surfaceY = canalY;
            return true;
        }

        for (int i = WaterVolume.AllVolumes.Count - 1; i >= 0; i--)
        {
            WaterVolume wv = WaterVolume.AllVolumes[i];
            if (wv == null || !wv.isActiveAndEnabled) continue;
            BoxCollider bc = wv.GetComponent<BoxCollider>();
            if (bc == null) continue;
            Bounds b = bc.bounds;
            if (worldPos.x >= b.min.x && worldPos.x <= b.max.x &&
                worldPos.z >= b.min.z && worldPos.z <= b.max.z)
            {
                float sy = wv.SurfaceY;
                if (worldPos.y <= sy + maxDropDistance && worldPos.y >= wv.BottomY - 0.5f)
                {
                    hitVolume = wv;
                    surfaceY = sy;
                    return true;
                }
            }
        }

        return false;
    }

    public static bool TryDetectWaterAt(Vector3 worldPos, out float surfaceY, out WaterVolume hitVolume)
    {
        hitVolume = null;
        surfaceY = 0f;

        if (CanalWaterSystem.Instance != null &&
            CanalWaterSystem.Instance.TryGetWaterSurfaceYAt(worldPos, out float canalY) &&
            worldPos.y <= canalY + 0.35f)
        {
            surfaceY = canalY;
            return true;
        }

        if (TryDetectWaterBelow(worldPos, 0.55f, out surfaceY, out hitVolume))
            return true;

        Collider[] cols = Physics.OverlapSphere(worldPos, 0.38f, ~0, QueryTriggerInteraction.Collide);
        int waterLayer = LayerMask.NameToLayer("Water");
        for (int i = 0; i < cols.Length; i++)
        {
            if (cols[i] == null) continue;
            WaterVolume wv = cols[i].GetComponent<WaterVolume>() ?? cols[i].GetComponentInParent<WaterVolume>();
            if (wv != null)
            {
                float sy = wv.SurfaceY;
                if (worldPos.y <= sy + 0.45f && worldPos.y >= wv.BottomY - 0.5f)
                {
                    hitVolume = wv;
                    surfaceY = sy;
                    return true;
                }
            }

            if (IsWaterCollider(cols[i], waterLayer))
            {
                float topY = cols[i].bounds.max.y;
                if (worldPos.y <= topY + 0.45f && worldPos.y >= cols[i].bounds.min.y - 0.5f)
                {
                    surfaceY = topY;
                    return true;
                }
            }
        }

        return false;
    }

    private void EnsureSplashVfxMetrics()
    {
        if (waterSplashVFX == null)
            waterSplashVFX = GetComponentInChildren<ParticleSystem>(true);
        if (waterSplashVFX != null && !hasCapturedSplashMetrics)
        {
            var main = waterSplashVFX.main;
            baseSplashStartSize = Mathf.Max(0.02f, main.startSizeMultiplier);
            baseSplashStartSpeed = Mathf.Max(0.5f, main.startSpeedMultiplier);
            hasCapturedSplashMetrics = true;
        }
    }

    public void SpawnWaterSplash(Vector3 pos, int dropletCount, float speed, float sizeScale = 1f)
    {
        EnsureSplashVfxMetrics();
        float clampedScale = Mathf.Clamp(sizeScale, 0.7f, 2.0f);

        if (waterSplashVFX != null)
        {
            var main = waterSplashVFX.main;
            main.startSizeMultiplier = baseSplashStartSize * clampedScale;
            main.startSpeedMultiplier = baseSplashStartSpeed * Mathf.Lerp(0.9f, 1.35f, Mathf.Clamp01((clampedScale - 0.85f) / 0.65f));
            waterSplashVFX.transform.position = pos + Vector3.up * 0.03f;
            waterSplashVFX.Emit(Mathf.Max(3, dropletCount));
            return;
        }

        if (cachedSplashMat == null)
        {
            Shader s = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            if (s != null)
            {
                cachedSplashMat = new Material(s);
                Color col = new Color(0.84f, 0.95f, 1f, 0.9f);
                if (cachedSplashMat.HasProperty("_BaseColor")) cachedSplashMat.SetColor("_BaseColor", col);
                if (cachedSplashMat.HasProperty("_Color")) cachedSplashMat.SetColor("_Color", col);
            }
        }

        for (int i = 0; i < dropletCount; i++)
        {
            GameObject drop = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            drop.name = "WaterSplashDroplet";
            Destroy(drop.GetComponent<Collider>());
            drop.transform.position = pos + new Vector3(UnityEngine.Random.Range(-0.12f, 0.12f), 0.04f, UnityEngine.Random.Range(-0.12f, 0.12f));
            drop.transform.localScale = Vector3.one * (UnityEngine.Random.Range(0.05f, 0.11f) * clampedScale);
            if (cachedSplashMat != null)
                drop.GetComponent<Renderer>().sharedMaterial = cachedSplashMat;

            Vector3 vel = new Vector3(
                UnityEngine.Random.Range(-speed * 0.7f, speed * 0.7f),
                UnityEngine.Random.Range(speed * 0.65f, speed * 1.25f),
                UnityEngine.Random.Range(-speed * 0.7f, speed * 0.7f));
            StartCoroutine(AnimateDroplet(drop, vel, 0.45f));
        }
    }

    private static System.Collections.IEnumerator AnimateDroplet(GameObject obj, Vector3 velocity, float life)
    {
        float elapsed = 0f;
        while (elapsed < life && obj != null)
        {
            float dt = Time.deltaTime;
            elapsed += dt;
            velocity.y -= 9.8f * dt;
            obj.transform.position += velocity * dt;
            yield return null;
        }
        if (obj != null) Destroy(obj);
    }

    private void EnsureVisuals()
    {
        if (transform.Find("BobberBody") != null) return;

        Shader s = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        if (cachedRedMat == null && s != null)
        {
            cachedRedMat = new Material(s);
            Color rc = new Color(0.95f, 0.18f, 0.15f, 1f);
            if (cachedRedMat.HasProperty("_BaseColor")) cachedRedMat.SetColor("_BaseColor", rc);
            if (cachedRedMat.HasProperty("_Color")) cachedRedMat.SetColor("_Color", rc);
        }
        if (cachedWhiteMat == null && s != null)
        {
            cachedWhiteMat = new Material(s);
            Color wc = new Color(0.96f, 0.96f, 0.96f, 1f);
            if (cachedWhiteMat.HasProperty("_BaseColor")) cachedWhiteMat.SetColor("_BaseColor", wc);
            if (cachedWhiteMat.HasProperty("_Color")) cachedWhiteMat.SetColor("_Color", wc);
        }

        GameObject body = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        body.name = "BobberBody";
        Destroy(body.GetComponent<Collider>());
        body.transform.SetParent(transform, false);
        body.transform.localPosition = new Vector3(0f, 0.05f, 0f);
        body.transform.localScale = new Vector3(0.18f, 0.18f, 0.18f);
        if (cachedRedMat != null) body.GetComponent<Renderer>().sharedMaterial = cachedRedMat;

        GameObject bottom = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        bottom.name = "BobberBottom";
        Destroy(bottom.GetComponent<Collider>());
        bottom.transform.SetParent(transform, false);
        bottom.transform.localPosition = new Vector3(0f, -0.05f, 0f);
        bottom.transform.localScale = new Vector3(0.16f, 0.16f, 0.16f);
        if (cachedWhiteMat != null) bottom.GetComponent<Renderer>().sharedMaterial = cachedWhiteMat;

        GameObject antenna = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        antenna.name = "BobberTip";
        Destroy(antenna.GetComponent<Collider>());
        antenna.transform.SetParent(transform, false);
        antenna.transform.localPosition = new Vector3(0f, 0.16f, 0f);
        antenna.transform.localScale = new Vector3(0.03f, 0.10f, 0.03f);
        if (cachedWhiteMat != null) antenna.GetComponent<Renderer>().sharedMaterial = cachedWhiteMat;
    }
}
