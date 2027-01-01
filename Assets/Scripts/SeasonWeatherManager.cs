using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public enum Season
{
    Spring,
    Summer,
    Autumn,
    Winter
}

public enum WeatherType
{
    Sunny,
    Rain,
    Storm,
    Snow,
    Foggy
}

[Serializable]
public struct SeasonWeatherProbabilities
{
    [Min(0f)] public float sunnyWeight;
    [Min(0f)] public float rainWeight;
    [Min(0f)] public float stormWeight;
    [Min(0f)] public float snowWeight;
    [Min(0f)] public float foggyWeight;
}

public class SeasonWeatherManager : MonoBehaviour
{
    public static SeasonWeatherManager Instance { get; private set; }

    [Header("Quản lý Ngày, Giờ & Mùa")]
    [Min(1)]
    public int currentDay = 1;
    [Min(1)]
    public int daysPerSeason = 14;
    [Range(0f, 24f)]
    public float currentHour = 6.0f;
    [Range(0f, 23f)]
    public float startOfDayHour = 6.0f;
    [Tooltip("Số phút ngoài đời thực cho 1 ngày trong game (6.0f -> 24.0f)")]
    [Min(0.2f)]
    public float dayLengthInMinutes = 12f;

    [Header("Mùa & Thời tiết Hiện tại")]
    public Season currentSeason = Season.Spring;
    public WeatherType currentWeather = WeatherType.Sunny;
    public WeatherType tomorrowWeather = WeatherType.Sunny;

    [Header("Tỉ lệ Thời tiết theo từng Mùa")]
    public SeasonWeatherProbabilities springWeather = new SeasonWeatherProbabilities
    {
        sunnyWeight = 50f,
        rainWeight = 35f,
        stormWeight = 5f,
        snowWeight = 0f,
        foggyWeight = 10f
    };

    public SeasonWeatherProbabilities summerWeather = new SeasonWeatherProbabilities
    {
        sunnyWeight = 52f,
        rainWeight = 16f,
        stormWeight = 27f,
        snowWeight = 0f,
        foggyWeight = 5f
    };

    public SeasonWeatherProbabilities autumnWeather = new SeasonWeatherProbabilities
    {
        sunnyWeight = 38f,
        rainWeight = 32f,
        stormWeight = 8f,
        snowWeight = 0f,
        foggyWeight = 22f
    };

    public SeasonWeatherProbabilities winterWeather = new SeasonWeatherProbabilities
    {
        sunnyWeight = 22f,
        rainWeight = 3f,
        stormWeight = 0f,
        snowWeight = 57f,
        foggyWeight = 18f
    };

    [Header("Thông số Tác động Gameplay")]
    [Tooltip("Hệ số tốc độ lớn của cây thường khi vào mùa Đông (0 = tạm dừng, 0.2 = chậm còn 20%)")]
    [Range(0f, 1f)]
    public float winterUnsupportedCropGrowthMultiplier = 0.2f;
    [Min(0f)]
    public float stormMutationBonus = 0.15f;
    [Min(0f)]
    public float snowMutationBonus = 0.10f;
    [Range(0.1f, 1f)]
    public float rainFishingWaitMultiplier = 0.65f;
    [Range(0.1f, 1f)]
    public float stormFishingWaitMultiplier = 0.45f;
    [Min(1f)]
    public float rainRareFishWeightMultiplier = 1.85f;
    [Min(1f)]
    public float stormRareFishWeightMultiplier = 2.60f;

    [Header("Chu kỳ Ngày/Đêm & Ánh sáng Ngoài trời")]
    public Light directionalLight;
    public Gradient dayNightSunGradient;
    public Gradient dayNightAmbientGradient;
    public Color dawnLightColor = new Color(1.00f, 0.64f, 0.36f, 1f);
    public Color noonLightColor = new Color(1.00f, 0.97f, 0.92f, 1f);
    public Color duskLightColor = new Color(1.00f, 0.46f, 0.26f, 1f);
    public Color nightMoonLightColor = new Color(0.32f, 0.45f, 0.78f, 1f);
    [Range(0.05f, 1.5f)] public float nightLightIntensityMultiplier = 0.28f;
    [Range(0.1f, 1.5f)] public float dawnDuskLightIntensityMultiplier = 0.76f;

    [Header("Sắc thái Thời tiết & Sương mù Ngoài trời")]
    public Color sunnyLightTint = Color.white;
    public Color rainLightTint = new Color(0.76f, 0.84f, 0.96f, 1f);
    public Color stormLightTint = new Color(0.55f, 0.62f, 0.78f, 1f);
    public Color snowLightTint = new Color(0.88f, 0.94f, 1f, 1f);
    public Color foggyLightTint = new Color(0.80f, 0.84f, 0.88f, 1f);

    [Range(0.1f, 1.5f)] public float sunnyIntensityMult = 1.0f;
    [Range(0.1f, 1.5f)] public float rainIntensityMult = 0.68f;
    [Range(0.1f, 1.5f)] public float stormIntensityMult = 0.48f;
    [Range(0.1f, 1.5f)] public float snowIntensityMult = 0.82f;
    [Range(0.1f, 1.5f)] public float foggyIntensityMult = 0.72f;

    public Color dayFogColor = new Color(0.74f, 0.84f, 0.94f, 1f);
    public Color nightFogColor = new Color(0.10f, 0.14f, 0.24f, 1f);
    public Color rainFogColor = new Color(0.50f, 0.56f, 0.63f, 1f);
    public Color stormFogColor = new Color(0.32f, 0.37f, 0.45f, 1f);
    public Color snowFogColor = new Color(0.76f, 0.81f, 0.88f, 1f);
    public Color foggyFogColor = new Color(0.70f, 0.75f, 0.80f, 1f);

    [Min(0f)] public float sunnyFogDensity = 0.0012f;
    [Min(0f)] public float rainFogDensity = 0.015f;
    [Min(0f)] public float stormFogDensity = 0.022f;
    [Min(0f)] public float snowFogDensity = 0.018f;
    [Min(0f)] public float foggyFogDensity = 0.030f;

    [Header("Bầu trời & Mây (Skybox & Cloud Material)")]
    public Material skyboxMaterial;
    public Material cloudMaterial;

    [Header("Cụm Hiệu ứng Thời tiết 3D theo Player (WeatherVFXRig)")]
    public GameObject weatherVFXRig;
    public WeatherRoofDetector roofDetector;
    public ParticleSystem rainParticleSystem;
    public ParticleSystem stormParticleSystem;
    public ParticleSystem snowParticleSystem;
    public ParticleSystem overcastCloudsParticleSystem;
    public ParticleSystem groundMistParticleSystem;
    public ParticleSystem rainSplashParticleSystem;
    public ParticleSystem rainSprayParticleSystem;
    public ParticleSystem rainCurtainParticleSystem;
    public Transform followTarget;
    public Vector3 particleFollowOffset = new Vector3(0f, 12f, 0f);
    public bool autoCreateWeatherParticles = true;

    [Header("Hiệu ứng Mưa Điện Ảnh (Đất Ướt, Vũng Nước & Giọt Ống Kính)")]
    public bool enableWetSurfacesAndRipples = true;
    public bool enableScreenRaindrops = true;
    [Range(0f, 1f)] public float rainWetnessTarget = 0.86f;
    [Range(0f, 1f)] public float stormWetnessTarget = 1.0f;
    [Range(0f, 1f)] public float screenDropsRainIntensity = 0.58f;
    [Range(0f, 1f)] public float screenDropsStormIntensity = 0.92f;

    [Header("Hệ thống Gió Thổi Cỏ / Lá Cây / Tàu Lá Dừa (Global Wind)")]
    public bool enableWeatherWind = true;
    [Tooltip("Hướng gió chính trên mặt phẳng XZ (khớp hướng mưa tạt)")]
    public Vector2 windDirectionXZ = new Vector2(0.92f, 0.39f);
    [Range(0f, 5f)] public float sunnyWindStrength = 0.85f;
    [Range(0f, 5f)] public float rainWindStrength = 2.05f;
    [Range(0f, 5f)] public float stormWindStrength = 3.45f;
    [Range(0f, 5f)] public float snowWindStrength = 1.35f;
    [Range(0f, 5f)] public float foggyWindStrength = 0.55f;
    [Tooltip("Bật để tự kéo thanh chỉnh cường độ gió thủ công bất kỳ lúc nào")]
    public bool manualWindOverride = false;
    [Range(0f, 5f)] public float manualWindStrength = 1.0f;
    [Range(0.2f, 4f)] public float manualWindSpeed = 1.0f;

    [Header("Hiệu ứng Chớp Sét khi Bão (Storm Lightning)")]
    public Image lightningFlashOverlay;
    [Min(2f)] public float minLightningInterval = 8f;
    [Min(3f)] public float maxLightningInterval = 18f;
    [Min(1f)] public float lightningLightBoost = 2.6f;

    [Header("Hiển thị UI (Tùy chọn)")]
    public TMP_Text seasonWeatherHudText;

    [Header("Phím tắt Debug (Chỉ chạy trong Editor)")]
    public bool enableEditorDebugKeys = true;
    public KeyCode debugNextSeasonKey = KeyCode.F6;
    public KeyCode debugNextWeatherKey = KeyCode.F7;
    public KeyCode debugFastForwardHourKey = KeyCode.F8;
    [Min(0.25f)]
    public float debugFastForwardHours = 2.0f;

    public event Action<int> OnHourChanged;
    public event Action<int> OnNewDay;
    public event Action<Season> OnSeasonChanged;
    public event Action<WeatherType> OnWeatherChanged;

    public int DayInSeason => dayInCurrentSeason;
    public bool IsRainingOrStorming => currentWeather == WeatherType.Rain || currentWeather == WeatherType.Storm;
    public bool IsUnderRoof => roofDetector != null && roofDetector.IsUnderRoof;
    public bool IsSheltered => IsPlayerInsideCave() || IsUnderRoof;

    private int dayInCurrentSeason = 1;
    private int lastNotifiedHour = 6;
    private float accumulatedGrowthHours = 0f;
    private const float GrowthTickHours = 0.25f;

    private float baselineSunIntensity = 1.2f;
    private Color baselineSunColor = Color.white;
    private bool hasCapturedBaselineLight = false;
    private bool baselineFogEnabled = false;
    private Color baselineFogColor = Color.gray;
    private FogMode baselineFogMode = FogMode.ExponentialSquared;
    private float baselineFogDensity = 0.001f;
    private bool wasInsideCave = false;

    private Material runtimeRainMat;
    private Material runtimeStormMat;
    private Material runtimeSnowMat;
    private Material runtimeCloudPuffMat;
    private Material runtimeRainSplashMat;
    private Material runtimeRainSprayMat;
    private Material runtimeRainCurtainMat;
    private CaveAtmosphereManager boundCaveManager;

    private static readonly int GlobalRainWetnessId = Shader.PropertyToID("_GlobalRainWetness");
    private static readonly int GlobalRainIntensityId = Shader.PropertyToID("_GlobalRainIntensity");
    private static readonly int GlobalScreenRainDropsId = Shader.PropertyToID("_GlobalScreenRainDrops");

    private static readonly int ShelterBoxCountId = Shader.PropertyToID("_ShelterBoxCount");
    private static readonly int ShelterBoxMinId = Shader.PropertyToID("_ShelterBoxMin");
    private static readonly int ShelterBoxMaxId = Shader.PropertyToID("_ShelterBoxMax");

    private static readonly int GlobalWindDirectionId = Shader.PropertyToID("_GlobalWindDirection");
    private static readonly int GlobalWindParamsId = Shader.PropertyToID("_GlobalWindParams");

    private static readonly Vector4[] CachedShelterMin = new Vector4[8];
    private static readonly Vector4[] CachedShelterMax = new Vector4[8];

    private float currentRainWetness = 0f;
    private float currentRainIntensity = 0f;
    private float currentScreenRainDrops = 0f;

    private float currentWindStrength = 0.85f;
    private float currentWindSpeed = 1.0f;
    private float currentWindGust = 0.30f;
    private float accumulatedWindPhase = 0f;

    public static void PushGlobalWind(Vector2 dirXZ, float strength, float speed, float gustIntensity, float phase)
    {
        Vector2 nDir = dirXZ.sqrMagnitude > 0.0001f ? dirXZ.normalized : new Vector2(0.92f, 0.39f).normalized;
        Shader.SetGlobalVector(GlobalWindDirectionId, new Vector4(nDir.x, 0f, nDir.y, 1f));
        Shader.SetGlobalVector(GlobalWindParamsId, new Vector4(
            Mathf.Max(0f, strength),
            Mathf.Max(0.1f, speed),
            Mathf.Clamp01(gustIntensity),
            phase));
    }

    public static void PushGlobalRainGlobals(float wetness, float rainIntensity, float screenDroplets)
    {
        Shader.SetGlobalFloat(GlobalRainWetnessId, Mathf.Clamp01(wetness));
        Shader.SetGlobalFloat(GlobalRainIntensityId, Mathf.Clamp01(rainIntensity));
        Shader.SetGlobalFloat(GlobalScreenRainDropsId, Mathf.Clamp01(screenDroplets));
    }

    public static BoxCollider SyncIndoorShelterBoxes()
    {
        int count = 0;
        BoxCollider houseBlocker = null;

        // 1. Register FarmHouse interior volume (strictly below roof top so roof still gets snow/rain while interior stays 100% dry & snow-free!)
        GameObject house = GameObject.Find("--- STRUCTURES ---/FarmHouse") ?? GameObject.Find("FarmHouse");
        if (house != null)
        {
            Vector3 p = house.transform.position;
            Vector3 minB = new Vector3(p.x - 4.95f, p.y - 0.50f, p.z - 3.95f);
            Vector3 maxB = new Vector3(p.x + 4.95f, p.y + 3.72f, p.z + 3.95f);

            CachedShelterMin[count] = new Vector4(minB.x, minB.y, minB.z, 0f);
            CachedShelterMax[count] = new Vector4(maxB.x, maxB.y, maxB.z, 1f);
            count++;

            Transform blockerT = house.transform.Find("IndoorWeatherBlocker");
            GameObject blockerGo = blockerT != null ? blockerT.gameObject : new GameObject("IndoorWeatherBlocker");
            blockerGo.transform.SetParent(house.transform, false);
            blockerGo.transform.localPosition = new Vector3(0f, 2.20f, 0f);
            blockerGo.transform.localRotation = Quaternion.identity;
            blockerGo.transform.localScale = Vector3.one;
            int ignoreLayer = LayerMask.NameToLayer("Ignore Raycast");
            if (ignoreLayer >= 0) blockerGo.layer = ignoreLayer;

            houseBlocker = blockerGo.GetComponent<BoxCollider>();
            if (houseBlocker == null) houseBlocker = blockerGo.AddComponent<BoxCollider>();
            houseBlocker.isTrigger = true;
            houseBlocker.size = new Vector3(9.8f, 4.6f, 7.9f);
        }

        // 2. Also shelter under Market Stall canopies if present
        GameObject marketZone = GameObject.Find("--- MARKET_ZONE ---");
        if (marketZone != null)
        {
            foreach (Transform child in marketZone.transform)
            {
                if (count >= 8) break;
                string n = child.name.ToLowerInvariant();
                if (!n.Contains("stall")) continue;

                Renderer[] rends = child.GetComponentsInChildren<Renderer>(true);
                if (rends.Length == 0) continue;
                Bounds b = rends[0].bounds;
                for (int r = 1; r < rends.Length; r++)
                    b.Encapsulate(rends[r].bounds);

                // Keep top 0.45m of stall canopy exposed so roof still gets snow/rain!
                float shelteredTopY = Mathf.Max(b.min.y + 0.5f, b.max.y - 0.48f);
                CachedShelterMin[count] = new Vector4(b.min.x + 0.1f, b.min.y - 0.3f, b.min.z + 0.1f, 0f);
                CachedShelterMax[count] = new Vector4(b.max.x - 0.1f, shelteredTopY, b.max.z - 0.1f, 1f);
                count++;
            }
        }

        for (int i = count; i < 8; i++)
        {
            CachedShelterMin[i] = Vector4.zero;
            CachedShelterMax[i] = Vector4.zero;
        }

        Shader.SetGlobalFloat(ShelterBoxCountId, (float)count);
        Shader.SetGlobalVectorArray(ShelterBoxMinId, CachedShelterMin);
        Shader.SetGlobalVectorArray(ShelterBoxMaxId, CachedShelterMax);
        return houseBlocker;
    }

    private bool hasCapturedSkyBaseline = false;
    private Color baselineSkyTint = Color.white;
    private Color baselineGroundColor = Color.gray;
    private float baselineAtmosphereThickness = 0.9f;
    private float baselineSkyExposure = 1.3f;
    private float baselineSunDisk = 2f;
    private Color baselineCloudMatColor = Color.white;

    private Coroutine stormLightningCoroutine;
    private float currentLightningIntensityBoost = 0f;
    private Color currentLightningFlashTint = Color.white;

    public static SeasonWeatherManager EnsureInstance()
    {
        if (Instance != null) return Instance;

        SeasonWeatherManager existing = FindAnyObjectByType<SeasonWeatherManager>(FindObjectsInactive.Include);
        if (existing != null)
        {
            if (!existing.gameObject.activeInHierarchy)
                existing.gameObject.SetActive(true);
            return existing;
        }

        GameObject host = TimeManager.Instance != null ? TimeManager.Instance.gameObject : new GameObject("SeasonWeatherManager");
        return host.AddComponent<SeasonWeatherManager>();
    }

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }
        Instance = this;

        currentDay = Mathf.Max(1, currentDay);
        daysPerSeason = Mathf.Max(1, daysPerSeason);
        dayInCurrentSeason = ((currentDay - 1) % daysPerSeason) + 1;
        currentHour = Mathf.Clamp(currentHour, 0f, 23.99f);
        lastNotifiedHour = Mathf.FloorToInt(currentHour);

        EnsureDefaultGradients();
        ResolveSceneReferences();
        CaptureBaselineAtmosphere();
        EnsureWeatherVFXRig();
    }

    void OnEnable()
    {
        BindCaveManager();
    }

    void Start()
    {
        ResolveSceneReferences();
        CaptureBaselineAtmosphere();
        BindCaveManager();

        currentWeather = SanitizeWeatherForSeason(currentWeather, currentSeason);
        tomorrowWeather = RollWeatherForSeason(currentSeason);

        SyncToTimeManager();
        ApplyAtmosphereImmediate();
        UpdateHudLabel();

        OnSeasonChanged?.Invoke(currentSeason);
        OnWeatherChanged?.Invoke(currentWeather);
    }

    void OnDisable()
    {
        StopStormLightning();
        UnbindCaveManager();
    }

    void OnDestroy()
    {
        StopStormLightning();
        UnbindCaveManager();
        RestoreSkyAndCloudMaterials();
        PushGlobalRainGlobals(0f, 0f, 0f);
        Shader.SetGlobalVector(GlobalWindDirectionId, Vector4.zero);
        if (runtimeRainMat != null) Destroy(runtimeRainMat);
        if (runtimeStormMat != null) Destroy(runtimeStormMat);
        if (runtimeSnowMat != null) Destroy(runtimeSnowMat);
        if (runtimeCloudPuffMat != null) Destroy(runtimeCloudPuffMat);
        if (runtimeRainSplashMat != null) Destroy(runtimeRainSplashMat);
        if (runtimeRainSprayMat != null) Destroy(runtimeRainSprayMat);
        if (runtimeRainCurtainMat != null) Destroy(runtimeRainCurtainMat);
        if (Instance == this)
            Instance = null;
    }

    void OnApplicationQuit()
    {
        RestoreSkyAndCloudMaterials();
        PushGlobalRainGlobals(0f, 0f, 0f);
        Shader.SetGlobalVector(GlobalWindDirectionId, Vector4.zero);
    }

    void Update()
    {
        BindCaveManager();
        bool insideCave = IsPlayerInsideCave();

        if (insideCave != wasInsideCave)
        {
            wasInsideCave = insideCave;
            ApplyAtmosphereImmediate();
        }

        if (!insideCave)
        {
            UpdateParticleFollowPosition();
            SyncUnderRoofPrecipitationState();
        }
        UpdateRainShaderGlobals(insideCave, immediate: false);
        UpdateGlobalWind(insideCave, immediate: false);

        HandleEditorDebugHotkeys();

        if (TimeManager.Instance != null && TimeManager.Instance.IsSleeping)
            return;

        float activeDaySpanHours = Mathf.Max(1f, 24f - startOfDayHour);
        float hoursPerSecond = activeDaySpanHours / Mathf.Max(1f, dayLengthInMinutes * 60f);
        AdvanceTime(hoursPerSecond * Time.deltaTime);

        if (!insideCave)
        {
            UpdateOutdoorLightingAndAmbient();
            UpdateOutdoorFog();
            UpdateSkyAndClouds();
        }
    }

    public void AdvanceTime(float deltaHours)
    {
        if (deltaHours <= 0f) return;

        currentHour += deltaHours;
        accumulatedGrowthHours += deltaHours;

        if (accumulatedGrowthHours >= GrowthTickHours)
        {
            GrowAllCropsByHours(accumulatedGrowthHours);
            accumulatedGrowthHours = 0f;
        }

        int newIntHour = Mathf.FloorToInt(currentHour);
        if (newIntHour != lastNotifiedHour && currentHour < 24f)
        {
            lastNotifiedHour = newIntHour;
            OnHourChanged?.Invoke(lastNotifiedHour);
        }

        if (currentHour >= 24.0f)
        {
            if (accumulatedGrowthHours > 0f)
            {
                GrowAllCropsByHours(accumulatedGrowthHours);
                accumulatedGrowthHours = 0f;
            }

            float overflow = currentHour - 24.0f;
            AdvanceToNextDayInternal(false);
            if (overflow > 0f && overflow < (24f - startOfDayHour))
                currentHour = Mathf.Min(23.99f, startOfDayHour + overflow);
        }

        SyncToTimeManager();
        UpdateHudLabel();
    }

    public void AdvanceToNextDay()
    {
        AdvanceToNextDayInternal(true);
    }

    private void AdvanceToNextDayInternal(bool notifyTimeManagerEvents)
    {
        currentDay++;
        dayInCurrentSeason++;
        accumulatedGrowthHours = 0f;

        bool seasonChanged = false;
        if (dayInCurrentSeason > Mathf.Max(1, daysPerSeason))
        {
            dayInCurrentSeason = 1;
            currentSeason = (Season)(((int)currentSeason + 1) % 4);
            seasonChanged = true;
        }

        WeatherType nextDayWeather = SanitizeWeatherForSeason(tomorrowWeather, currentSeason);
        currentWeather = nextDayWeather;
        tomorrowWeather = RollWeatherForSeason(currentSeason);

        currentHour = startOfDayHour;
        lastNotifiedHour = Mathf.FloorToInt(currentHour);

        SyncToTimeManager();
        if (notifyTimeManagerEvents && TimeManager.Instance != null)
            TimeManager.Instance.NotifyDayAdvancedFromExternal(currentDay, currentHour);

        ApplyAtmosphereImmediate();
        UpdateHudLabel();

        OnNewDay?.Invoke(currentDay);
        if (seasonChanged)
            OnSeasonChanged?.Invoke(currentSeason);
        OnWeatherChanged?.Invoke(currentWeather);
        OnHourChanged?.Invoke(lastNotifiedHour);

        Debug.Log($"Ngày {currentDay} ({GetSeasonDisplayName(currentSeason)} - Ngày {dayInCurrentSeason}/{daysPerSeason}) | Thời tiết: {GetWeatherDisplayName(currentWeather)} | Dự báo ngày mai: {GetWeatherDisplayName(tomorrowWeather)}");
    }

    public void SetSeason(Season newSeason, bool rerollTomorrowWeather = true)
    {
        if (currentSeason == newSeason) return;

        currentSeason = newSeason;
        if (currentSeason != Season.Winter && currentWeather == WeatherType.Snow)
        {
            currentWeather = WeatherType.Sunny;
            OnWeatherChanged?.Invoke(currentWeather);
        }

        if (rerollTomorrowWeather)
            tomorrowWeather = RollWeatherForSeason(currentSeason);

        ApplyAtmosphereImmediate();
        UpdateHudLabel();
        OnSeasonChanged?.Invoke(currentSeason);
    }

    public void SetWeather(WeatherType newWeather, bool enforceSeasonRules = true)
    {
        WeatherType target = enforceSeasonRules ? SanitizeWeatherForSeason(newWeather, currentSeason) : newWeather;
        currentWeather = target;
        ApplyAtmosphereImmediate();
        UpdateHudLabel();
        OnWeatherChanged?.Invoke(currentWeather);
    }

    public void RestoreStateFromSave(int day, Season season, WeatherType weather, WeatherType nextWeather, float hour)
    {
        currentDay = Mathf.Max(1, day);
        daysPerSeason = Mathf.Max(1, daysPerSeason);
        dayInCurrentSeason = ((currentDay - 1) % daysPerSeason) + 1;
        currentSeason = season;
        currentWeather = SanitizeWeatherForSeason(weather, currentSeason);
        tomorrowWeather = SanitizeWeatherForSeason(nextWeather, currentSeason);
        currentHour = Mathf.Clamp(hour, 0f, 23.99f);
        lastNotifiedHour = Mathf.FloorToInt(currentHour);
        accumulatedGrowthHours = 0f;

        SyncToTimeManager();
        ApplyAtmosphereImmediate();
        UpdateHudLabel();

        OnSeasonChanged?.Invoke(currentSeason);
        OnWeatherChanged?.Invoke(currentWeather);
        OnHourChanged?.Invoke(lastNotifiedHour);
    }

    public float GetCropMutationWeatherBonus()
    {
        switch (currentWeather)
        {
            case WeatherType.Storm: return Mathf.Max(0f, stormMutationBonus);
            case WeatherType.Snow: return Mathf.Max(0f, snowMutationBonus);
            default: return 0f;
        }
    }

    public float GetFishingWaitMultiplier()
    {
        switch (currentWeather)
        {
            case WeatherType.Storm: return Mathf.Clamp(stormFishingWaitMultiplier, 0.1f, 1f);
            case WeatherType.Rain: return Mathf.Clamp(rainFishingWaitMultiplier, 0.1f, 1f);
            default: return 1f;
        }
    }

    public float GetRareFishSpawnWeightMultiplier()
    {
        switch (currentWeather)
        {
            case WeatherType.Storm: return Mathf.Max(1f, stormRareFishWeightMultiplier);
            case WeatherType.Rain: return Mathf.Max(1f, rainRareFishWeightMultiplier);
            default: return 1f;
        }
    }

    public void RefreshAtmosphereNow()
    {
        wasInsideCave = IsPlayerInsideCave();
        ApplyAtmosphereImmediate();
        UpdateHudLabel();
    }

    public WeatherType RollWeatherForSeason(Season season)
    {
        SeasonWeatherProbabilities p = GetWeightsForSeason(season);
        float wSunny = Mathf.Max(0f, p.sunnyWeight);
        float wRain = Mathf.Max(0f, p.rainWeight);
        float wStorm = Mathf.Max(0f, p.stormWeight);
        float wSnow = season == Season.Winter ? Mathf.Max(0f, p.snowWeight) : 0f;
        float wFoggy = Mathf.Max(0f, p.foggyWeight);

        float total = wSunny + wRain + wStorm + wSnow + wFoggy;
        if (total <= 0.0001f)
            return season == Season.Winter ? WeatherType.Snow : WeatherType.Sunny;

        float roll = UnityEngine.Random.Range(0f, total);
        float acc = wSunny;
        if (roll <= acc) return WeatherType.Sunny;

        acc += wRain;
        if (roll <= acc) return WeatherType.Rain;

        acc += wStorm;
        if (roll <= acc) return WeatherType.Storm;

        acc += wSnow;
        if (roll <= acc) return WeatherType.Snow;

        return WeatherType.Foggy;
    }

    private SeasonWeatherProbabilities GetWeightsForSeason(Season season)
    {
        switch (season)
        {
            case Season.Summer: return summerWeather;
            case Season.Autumn: return autumnWeather;
            case Season.Winter: return winterWeather;
            default: return springWeather;
        }
    }

    private static WeatherType SanitizeWeatherForSeason(WeatherType weather, Season season)
    {
        if (weather == WeatherType.Snow && season != Season.Winter)
            return WeatherType.Rain;
        return weather;
    }

    private void GrowAllCropsByHours(float hours)
    {
        if (hours <= 0f) return;

        for (int i = 0; i < SoilPlot.ActivePlots.Count; i++)
        {
            if (SoilPlot.ActivePlots[i] != null)
                SoilPlot.ActivePlots[i].AddGrowthTime(hours);
        }

        for (int i = 0; i < FruitTree.ActiveTrees.Count; i++)
        {
            if (FruitTree.ActiveTrees[i] != null)
                FruitTree.ActiveTrees[i].AddGrowthTime(hours);
        }
    }

    private void SyncToTimeManager()
    {
        TimeManager tm = TimeManager.Instance;
        if (tm == null) return;

        tm.currentTimeOfDay = currentHour;
        tm.currentDay = currentDay;
        if (directionalLight == null && tm.sunLight != null)
            directionalLight = tm.sunLight;
        tm.RefreshVisualsNow();
    }

    private void HandleEditorDebugHotkeys()
    {
#if UNITY_EDITOR
        if (!enableEditorDebugKeys) return;

        if (Input.GetKeyDown(debugNextSeasonKey))
        {
            Season nextSeason = (Season)(((int)currentSeason + 1) % 4);
            SetSeason(nextSeason, true);
            Debug.Log($"[Debug F6] Chuyển mùa -> {GetSeasonDisplayName(currentSeason)}");
        }

        if (Input.GetKeyDown(debugNextWeatherKey))
        {
            WeatherType nextWeather = (WeatherType)(((int)currentWeather + 1) % 5);
            SetWeather(nextWeather, false);
            Debug.Log($"[Debug F7] Đổi thời tiết -> {GetWeatherDisplayName(currentWeather)}");
        }

        if (Input.GetKeyDown(debugFastForwardHourKey))
        {
            AdvanceTime(debugFastForwardHours);
            Debug.Log($"[Debug F8] Tua nhanh +{debugFastForwardHours:0.#}h -> {currentHour:0.0}h (Ngày {currentDay})");
        }
#endif
    }

    private void ApplyAtmosphereImmediate()
    {
        bool insideCave = IsPlayerInsideCave();

        if (insideCave)
        {
            // Ẩn toàn bộ cụm WeatherVFXRig & ngưng chớp sáng / sương mù ngoài trời khi ở trong hang
            StopStormLightning();
            SetParticleActive(rainParticleSystem, false);
            SetParticleActive(stormParticleSystem, false);
            SetParticleActive(snowParticleSystem, false);
            SetParticleActive(overcastCloudsParticleSystem, false);
            SetParticleActive(groundMistParticleSystem, false);
            SetParticleActive(rainSplashParticleSystem, false);
            SetParticleActive(rainSprayParticleSystem, false);
            SetParticleActive(rainCurtainParticleSystem, false);
            UpdateRainShaderGlobals(insideCave: true, immediate: true);
            if (weatherVFXRig != null && weatherVFXRig.activeSelf)
                weatherVFXRig.SetActive(false);
            return;
        }

        if (weatherVFXRig != null && !weatherVFXRig.activeSelf)
            weatherVFXRig.SetActive(true);

        UpdateParticleFollowPosition();
        UpdateOutdoorLightingAndAmbient();
        UpdateOutdoorFog();
        UpdateSkyAndClouds();

        bool showRain = currentWeather == WeatherType.Rain;
        bool showStorm = currentWeather == WeatherType.Storm;
        bool showSnow = currentWeather == WeatherType.Snow;
        bool showOvercast = currentWeather != WeatherType.Sunny;

        SetParticleActive(rainParticleSystem, showRain);
        SetParticleActive(stormParticleSystem, showStorm);
        SetParticleActive(snowParticleSystem, showSnow);
        SetParticleActive(rainSplashParticleSystem, showRain || showStorm);
        SetParticleActive(rainSprayParticleSystem, showRain || showStorm);
        SetParticleActive(rainCurtainParticleSystem, showRain || showStorm);
        SyncUnderRoofPrecipitationState();
        UpdateRainShaderGlobals(insideCave: false, immediate: false);

        ConfigureOvercastCloudAppearance();
        SetParticleActive(overcastCloudsParticleSystem, showOvercast);
        SetParticleActive(groundMistParticleSystem, showOvercast);

        if (showStorm)
            StartStormLightningIfNeeded();
        else
            StopStormLightning();
    }

    private void UpdateOutdoorLightingAndAmbient()
    {
        if (IsPlayerInsideCave()) return;

        ResolveSceneReferences();
        if (directionalLight == null) return;

        float tDay = Mathf.Clamp01(currentHour / 24f);
        float sunPitch;
        if (currentHour >= 6f && currentHour <= 19.5f)
        {
            // Mặt trời mọc ở Đông (~12°), lên đỉnh trưa (~75°) và lặn hướng Tây (~168°)
            float dayNorm = Mathf.InverseLerp(6f, 19.5f, currentHour);
            sunPitch = Mathf.Lerp(12f, 168f, dayNorm);
        }
        else
        {
            // Ánh trăng đêm dịu từ trên cao xuống (~32°..65°)
            float nightHours = currentHour > 19.5f ? (currentHour - 19.5f) : (currentHour + 4.5f);
            float nightNorm = Mathf.Clamp01(nightHours / 10.5f);
            sunPitch = Mathf.Lerp(26f, 148f, nightNorm);
        }

        directionalLight.transform.rotation = Quaternion.Euler(sunPitch, -30f, 0f);

        EvaluateTimeOfDayLight(currentHour, out Color timeSunColor, out float timeIntensityMult, out Color timeAmbientColor);

        GetWeatherLightSettings(out Color weatherTint, out float weatherIntensityMult);
        Color finalSunColor = Color.Lerp(timeSunColor, timeSunColor * weatherTint, 0.85f);
        if (currentLightningIntensityBoost > 0.01f)
            finalSunColor = Color.Lerp(finalSunColor, currentLightningFlashTint, Mathf.Clamp01(currentLightningIntensityBoost * 0.45f));

        directionalLight.color = finalSunColor;
        directionalLight.intensity = Mathf.Max(0.12f, baselineSunIntensity * timeIntensityMult * weatherIntensityMult + currentLightningIntensityBoost);

        // Đồng bộ ánh sáng môi trường (hòa sắc dịu theo thời tiết)
        Color weatherAmbient = Color.Lerp(timeAmbientColor, weatherTint * timeAmbientColor.grayscale * 1.1f, currentWeather == WeatherType.Sunny ? 0f : 0.42f);
        if (currentLightningIntensityBoost > 0.01f)
            weatherAmbient = Color.Lerp(weatherAmbient, currentLightningFlashTint, Mathf.Clamp01(currentLightningIntensityBoost * 0.25f));
        RenderSettings.ambientLight = weatherAmbient;
    }

    private void EvaluateTimeOfDayLight(float hour, out Color sunColor, out float intensityMult, out Color ambientColor)
    {
        float t = Mathf.Clamp01(hour / 24f);

        TimeManager tm = TimeManager.Instance;
        if (dayNightSunGradient != null && dayNightSunGradient.colorKeys != null && dayNightSunGradient.colorKeys.Length > 0)
            sunColor = dayNightSunGradient.Evaluate(t);
        else if (tm != null && tm.directionalLightColor != null)
            sunColor = tm.directionalLightColor.Evaluate(t);
        else
            sunColor = noonLightColor;

        if (dayNightAmbientGradient != null && dayNightAmbientGradient.colorKeys != null && dayNightAmbientGradient.colorKeys.Length > 0)
            ambientColor = dayNightAmbientGradient.Evaluate(t);
        else if (tm != null && tm.ambientLightColor != null)
            ambientColor = tm.ambientLightColor.Evaluate(t);
        else
            ambientColor = sunColor * 0.45f;

        // Cường độ mượt theo giờ: đêm thấp, bình minh/hoàng hôn vừa, trưa cao nhất
        if (hour < 5.5f || hour >= 20.5f)
            intensityMult = nightLightIntensityMultiplier;
        else if (hour < 7.8f)
            intensityMult = Mathf.Lerp(nightLightIntensityMultiplier, 1f, Mathf.SmoothStep(0f, 1f, (hour - 5.5f) / 2.3f));
        else if (hour <= 16.5f)
            intensityMult = Mathf.Lerp(dawnDuskLightIntensityMultiplier, 1f, Mathf.Sin(Mathf.InverseLerp(7.8f, 16.5f, hour) * Mathf.PI) * 0.35f + 0.65f);
        else
            intensityMult = Mathf.Lerp(1f, nightLightIntensityMultiplier, Mathf.SmoothStep(0f, 1f, (hour - 16.5f) / 4.0f));
    }

    private void UpdateOutdoorFog()
    {
        if (IsPlayerInsideCave()) return;

        bool isNight = currentHour < 6f || currentHour >= 19.5f;
        float nightFactor = isNight ? 1f : (currentHour < 7.5f ? Mathf.InverseLerp(7.5f, 6f, currentHour) : (currentHour > 17.8f ? Mathf.InverseLerp(17.8f, 19.5f, currentHour) : 0f));

        switch (currentWeather)
        {
            case WeatherType.Rain:
                RenderSettings.fog = true;
                RenderSettings.fogMode = FogMode.ExponentialSquared;
                RenderSettings.fogColor = Color.Lerp(rainFogColor, nightFogColor * 1.15f, nightFactor * 0.65f);
                RenderSettings.fogDensity = rainFogDensity;
                break;
            case WeatherType.Storm:
                RenderSettings.fog = true;
                RenderSettings.fogMode = FogMode.ExponentialSquared;
                RenderSettings.fogColor = Color.Lerp(stormFogColor, nightFogColor, nightFactor * 0.7f);
                RenderSettings.fogDensity = stormFogDensity;
                break;
            case WeatherType.Snow:
                RenderSettings.fog = true;
                RenderSettings.fogMode = FogMode.ExponentialSquared;
                RenderSettings.fogColor = Color.Lerp(snowFogColor, nightFogColor * 1.45f, nightFactor * 0.65f);
                RenderSettings.fogDensity = snowFogDensity;
                break;
            case WeatherType.Foggy:
                RenderSettings.fog = true;
                RenderSettings.fogMode = FogMode.ExponentialSquared;
                RenderSettings.fogColor = Color.Lerp(foggyFogColor, nightFogColor * 1.25f, nightFactor * 0.6f);
                RenderSettings.fogDensity = foggyFogDensity;
                break;
            default:
                RenderSettings.fog = baselineFogEnabled || sunnyFogDensity > 0.0001f || nightFactor > 0.1f;
                RenderSettings.fogMode = baselineFogMode;
                Color sunnyFog = dayFogColor;
                if (currentSeason == Season.Autumn)
                    sunnyFog = Color.Lerp(dayFogColor, new Color(0.88f, 0.76f, 0.60f, 1f), 0.35f);
                else if (currentSeason == Season.Winter)
                    sunnyFog = Color.Lerp(dayFogColor, snowFogColor, 0.45f);
                RenderSettings.fogColor = Color.Lerp(sunnyFog, nightFogColor, nightFactor * 0.85f);
                RenderSettings.fogDensity = Mathf.Lerp(sunnyFogDensity, 0.0038f, nightFactor);
                break;
        }
    }

    private void GetWeatherLightSettings(out Color tint, out float intensityMult)
    {
        switch (currentWeather)
        {
            case WeatherType.Rain:
                tint = rainLightTint;
                intensityMult = rainIntensityMult;
                break;
            case WeatherType.Storm:
                tint = stormLightTint;
                intensityMult = stormIntensityMult;
                break;
            case WeatherType.Snow:
                tint = snowLightTint;
                intensityMult = snowIntensityMult;
                break;
            case WeatherType.Foggy:
                tint = foggyLightTint;
                intensityMult = foggyIntensityMult;
                break;
            default:
                tint = sunnyLightTint;
                intensityMult = sunnyIntensityMult;
                break;
        }
    }

    private void StartStormLightningIfNeeded()
    {
        if (stormLightningCoroutine != null) return;
        stormLightningCoroutine = StartCoroutine(StormLightningRoutine());
    }

    private void StopStormLightning()
    {
        if (stormLightningCoroutine != null)
        {
            StopCoroutine(stormLightningCoroutine);
            stormLightningCoroutine = null;
        }
        currentLightningIntensityBoost = 0f;
        SetLightningOverlayAlpha(0f);
    }

    private IEnumerator StormLightningRoutine()
    {
        while (currentWeather == WeatherType.Storm && !IsPlayerInsideCave())
        {
            float waitSec = UnityEngine.Random.Range(minLightningInterval, Mathf.Max(minLightningInterval + 1f, maxLightningInterval));
            yield return new WaitForSeconds(waitSec);

            if (currentWeather != WeatherType.Storm || IsPlayerInsideCave())
                break;

            currentLightningFlashTint = new Color(0.82f, 0.90f, 1f, 1f);

            // Chớp sáng 2 nhịp ngắn chân thực
            yield return StartCoroutine(LightningPulse(0.06f, 0.9f));
            yield return new WaitForSeconds(0.06f);
            yield return StartCoroutine(LightningPulse(0.18f, 1.0f));
        }

        stormLightningCoroutine = null;
    }

    private IEnumerator LightningPulse(float duration, float strength)
    {
        float shelterFactor = IsUnderRoof ? 0.30f : 1.0f;
        float peakBoost = lightningLightBoost * strength * shelterFactor;
        float peakOverlayAlpha = 0.26f * strength * shelterFactor;

        currentLightningIntensityBoost = peakBoost;
        SetLightningOverlayAlpha(peakOverlayAlpha);
        yield return new WaitForSeconds(duration * 0.35f);

        float elapsed = 0f;
        float fadeTime = Mathf.Max(0.04f, duration * 0.65f);
        while (elapsed < fadeTime)
        {
            elapsed += Time.deltaTime;
            float k = 1f - Mathf.Clamp01(elapsed / fadeTime);
            currentLightningIntensityBoost = peakBoost * k;
            SetLightningOverlayAlpha(peakOverlayAlpha * k);
            yield return null;
        }

        currentLightningIntensityBoost = 0f;
        SetLightningOverlayAlpha(0f);
    }

    private void SetLightningOverlayAlpha(float alpha)
    {
        if (lightningFlashOverlay == null) return;
        Color c = lightningFlashOverlay.color;
        c.a = Mathf.Clamp01(alpha);
        lightningFlashOverlay.color = c;
    }

    private void UpdateParticleFollowPosition()
    {
        Transform target = ResolveFollowTarget();
        if (target == null) return;

        // Căn tâm WeatherVFXRig hơi lệch về phía trước tầm nhìn Camera để mưa/tuyết phủ khắp đồng ruộng & rừng cây
        Vector3 forwardOffset = Vector3.zero;
        if (Camera.main != null)
        {
            Vector3 camFwd = Camera.main.transform.forward;
            camFwd.y = 0f;
            if (camFwd.sqrMagnitude > 0.001f)
                forwardOffset = camFwd.normalized * 14f;
        }

        Vector3 rigPos = new Vector3(
            target.position.x + forwardOffset.x,
            target.position.y + particleFollowOffset.y,
            target.position.z + forwardOffset.z);

        if (weatherVFXRig != null)
            weatherVFXRig.transform.position = rigPos;
    }

    private Transform ResolveFollowTarget()
    {
        if (followTarget != null) return followTarget;
        if (PlayerStats.Instance != null)
            followTarget = PlayerStats.Instance.transform;
        else if (Camera.main != null)
            followTarget = Camera.main.transform;
        return followTarget;
    }

    private void ResolveSceneReferences()
    {
        if (directionalLight == null)
        {
            if (TimeManager.Instance != null && TimeManager.Instance.sunLight != null)
                directionalLight = TimeManager.Instance.sunLight;
            else if (CaveAtmosphereManager.Instance != null && CaveAtmosphereManager.Instance.directionalLight != null)
                directionalLight = CaveAtmosphereManager.Instance.directionalLight;
            else if (RenderSettings.sun != null)
                directionalLight = RenderSettings.sun;
            else
            {
                Light[] lights = FindObjectsByType<Light>(FindObjectsInactive.Include);
                for (int i = 0; i < lights.Length; i++)
                {
                    if (lights[i] != null && lights[i].type == LightType.Directional)
                    {
                        directionalLight = lights[i];
                        break;
                    }
                }
            }
        }

        if (skyboxMaterial == null)
            skyboxMaterial = RenderSettings.skybox ?? (TimeManager.Instance != null ? TimeManager.Instance.skyboxMaterial : null);
        if (cloudMaterial == null && TimeManager.Instance != null)
            cloudMaterial = TimeManager.Instance.cloudMaterial;
    }

    private void UpdateSkyAndClouds()
    {
        if (IsPlayerInsideCave()) return;

        ResolveSceneReferences();
        float timePercent = Mathf.Clamp01(currentHour / 24f);
        bool isNight = currentHour < 5.8f || currentHour >= 19.5f;
        float nightFactor = isNight ? 1f : (currentHour < 7.5f ? Mathf.InverseLerp(7.5f, 5.8f, currentHour) : (currentHour > 17.8f ? Mathf.InverseLerp(17.8f, 19.5f, currentHour) : 0f));

        TimeManager tm = TimeManager.Instance;
        Color clearSky = (tm != null && tm.skyTintColor != null) ? tm.skyTintColor.Evaluate(timePercent) : baselineSkyTint;
        Color clearCloud = (tm != null && tm.cloudColor != null) ? tm.cloudColor.Evaluate(timePercent) : baselineCloudMatColor;

        Color skyTint = clearSky;
        Color groundTint = baselineGroundColor;
        Color cloudTint = clearCloud;
        float thickness = baselineAtmosphereThickness;
        float exposure = baselineSkyExposure;
        float sunDisk = baselineSunDisk;

        switch (currentWeather)
        {
            case WeatherType.Rain:
                skyTint = Color.Lerp(new Color(0.46f, 0.53f, 0.62f, 1f), new Color(0.14f, 0.17f, 0.24f, 1f), nightFactor);
                groundTint = Color.Lerp(rainFogColor, nightFogColor, nightFactor * 0.7f);
                cloudTint = Color.Lerp(new Color(0.52f, 0.58f, 0.66f, 1f), new Color(0.20f, 0.24f, 0.30f, 1f), nightFactor);
                thickness = 1.95f;
                exposure = Mathf.Lerp(0.65f, 0.38f, nightFactor);
                sunDisk = 0f;
                break;

            case WeatherType.Storm:
                skyTint = Color.Lerp(new Color(0.28f, 0.33f, 0.42f, 1f), new Color(0.10f, 0.12f, 0.18f, 1f), nightFactor);
                groundTint = Color.Lerp(stormFogColor, nightFogColor, nightFactor * 0.75f);
                cloudTint = Color.Lerp(new Color(0.32f, 0.36f, 0.45f, 1f), new Color(0.14f, 0.16f, 0.22f, 1f), nightFactor);
                thickness = 2.45f;
                exposure = Mathf.Lerp(0.44f, 0.28f, nightFactor) + currentLightningIntensityBoost * 0.18f;
                sunDisk = 0f;
                break;

            case WeatherType.Snow:
                skyTint = Color.Lerp(new Color(0.74f, 0.79f, 0.86f, 1f), new Color(0.22f, 0.27f, 0.38f, 1f), nightFactor);
                groundTint = Color.Lerp(snowFogColor, nightFogColor * 1.35f, nightFactor * 0.65f);
                cloudTint = Color.Lerp(new Color(0.80f, 0.85f, 0.92f, 1f), new Color(0.32f, 0.37f, 0.46f, 1f), nightFactor);
                thickness = 2.05f;
                exposure = Mathf.Lerp(0.84f, 0.45f, nightFactor);
                sunDisk = 0f;
                break;

            case WeatherType.Foggy:
                skyTint = Color.Lerp(new Color(0.66f, 0.72f, 0.78f, 1f), new Color(0.18f, 0.22f, 0.30f, 1f), nightFactor);
                groundTint = Color.Lerp(foggyFogColor, nightFogColor * 1.2f, nightFactor * 0.65f);
                cloudTint = Color.Lerp(new Color(0.74f, 0.78f, 0.84f, 1f), new Color(0.28f, 0.32f, 0.40f, 1f), nightFactor);
                thickness = 2.30f;
                exposure = Mathf.Lerp(0.76f, 0.42f, nightFactor);
                sunDisk = 0f;
                break;

            default:
                groundTint = Color.Lerp(baselineGroundColor, nightFogColor, nightFactor * 0.65f);
                break;
        }

        if (skyboxMaterial != null)
        {
            if (skyboxMaterial.HasProperty("_SkyTint")) skyboxMaterial.SetColor("_SkyTint", skyTint);
            if (skyboxMaterial.HasProperty("_GroundColor")) skyboxMaterial.SetColor("_GroundColor", groundTint);
            if (skyboxMaterial.HasProperty("_AtmosphereThickness")) skyboxMaterial.SetFloat("_AtmosphereThickness", thickness);
            if (skyboxMaterial.HasProperty("_Exposure")) skyboxMaterial.SetFloat("_Exposure", exposure);
            if (skyboxMaterial.HasProperty("_SunDisk")) skyboxMaterial.SetFloat("_SunDisk", sunDisk);
        }

        if (cloudMaterial != null && cloudMaterial.HasProperty("_CloudColor"))
            cloudMaterial.SetColor("_CloudColor", cloudTint);
    }

    private void ConfigureOvercastCloudAppearance()
    {
        Color cloudCol;
        Color mistCol;
        float cloudRate;
        float mistRate;

        switch (currentWeather)
        {
            case WeatherType.Storm:
                cloudCol = new Color(0.30f, 0.34f, 0.42f, 0.62f);
                mistCol = new Color(0.45f, 0.50f, 0.58f, 0.17f);
                cloudRate = 38f;
                mistRate = 30f;
                break;
            case WeatherType.Rain:
                cloudCol = new Color(0.54f, 0.60f, 0.68f, 0.50f);
                mistCol = new Color(0.62f, 0.68f, 0.75f, 0.14f);
                cloudRate = 28f;
                mistRate = 22f;
                break;
            case WeatherType.Snow:
                cloudCol = new Color(0.84f, 0.88f, 0.94f, 0.48f);
                mistCol = new Color(0.88f, 0.92f, 0.98f, 0.14f);
                cloudRate = 28f;
                mistRate = 24f;
                break;
            case WeatherType.Foggy:
                cloudCol = new Color(0.76f, 0.80f, 0.85f, 0.45f);
                mistCol = new Color(0.80f, 0.85f, 0.90f, 0.20f);
                cloudRate = 24f;
                mistRate = 34f;
                break;
            default:
                return;
        }

        if (overcastCloudsParticleSystem != null)
        {
            var m = overcastCloudsParticleSystem.main;
            m.startColor = cloudCol;
            var e = overcastCloudsParticleSystem.emission;
            e.rateOverTime = cloudRate;
        }

        if (groundMistParticleSystem != null)
        {
            var m = groundMistParticleSystem.main;
            m.startColor = mistCol;
            var e = groundMistParticleSystem.emission;
            e.rateOverTime = mistRate;
        }
    }

    private void RestoreSkyAndCloudMaterials()
    {
        if (!hasCapturedSkyBaseline) return;

        if (skyboxMaterial != null)
        {
            if (skyboxMaterial.HasProperty("_SkyTint")) skyboxMaterial.SetColor("_SkyTint", baselineSkyTint);
            if (skyboxMaterial.HasProperty("_GroundColor")) skyboxMaterial.SetColor("_GroundColor", baselineGroundColor);
            if (skyboxMaterial.HasProperty("_AtmosphereThickness")) skyboxMaterial.SetFloat("_AtmosphereThickness", baselineAtmosphereThickness);
            if (skyboxMaterial.HasProperty("_Exposure")) skyboxMaterial.SetFloat("_Exposure", baselineSkyExposure);
            if (skyboxMaterial.HasProperty("_SunDisk")) skyboxMaterial.SetFloat("_SunDisk", baselineSunDisk);
        }

        if (cloudMaterial != null && cloudMaterial.HasProperty("_CloudColor"))
            cloudMaterial.SetColor("_CloudColor", baselineCloudMatColor);
    }

    private void EnsureDefaultGradients()
    {
        if (dayNightSunGradient == null || dayNightSunGradient.colorKeys == null || dayNightSunGradient.colorKeys.Length <= 2)
        {
            dayNightSunGradient = new Gradient();
            dayNightSunGradient.SetKeys(
                new GradientColorKey[]
                {
                    new GradientColorKey(nightMoonLightColor, 0.00f),
                    new GradientColorKey(nightMoonLightColor, 0.21f),
                    new GradientColorKey(dawnLightColor,      0.27f),
                    new GradientColorKey(noonLightColor,      0.42f),
                    new GradientColorKey(noonLightColor,      0.65f),
                    new GradientColorKey(duskLightColor,      0.77f),
                    new GradientColorKey(nightMoonLightColor, 0.85f),
                    new GradientColorKey(nightMoonLightColor, 1.00f)
                },
                new GradientAlphaKey[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) }
            );
        }

        if (dayNightAmbientGradient == null || dayNightAmbientGradient.colorKeys == null || dayNightAmbientGradient.colorKeys.Length <= 2)
        {
            dayNightAmbientGradient = new Gradient();
            dayNightAmbientGradient.SetKeys(
                new GradientColorKey[]
                {
                    new GradientColorKey(new Color(0.14f, 0.19f, 0.34f), 0.00f),
                    new GradientColorKey(new Color(0.16f, 0.21f, 0.36f), 0.21f),
                    new GradientColorKey(new Color(0.58f, 0.44f, 0.36f), 0.27f),
                    new GradientColorKey(new Color(0.56f, 0.62f, 0.66f), 0.46f),
                    new GradientColorKey(new Color(0.56f, 0.60f, 0.64f), 0.66f),
                    new GradientColorKey(new Color(0.56f, 0.36f, 0.28f), 0.77f),
                    new GradientColorKey(new Color(0.15f, 0.20f, 0.35f), 0.85f),
                    new GradientColorKey(new Color(0.14f, 0.19f, 0.34f), 1.00f)
                },
                new GradientAlphaKey[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) }
            );
        }
    }

    private void CaptureBaselineAtmosphere()
    {
        if (!hasCapturedBaselineLight && directionalLight != null)
        {
            baselineSunIntensity = Mathf.Max(0.2f, directionalLight.intensity);
            baselineSunColor = directionalLight.color;
            hasCapturedBaselineLight = true;
        }

        baselineFogEnabled = RenderSettings.fog;
        baselineFogColor = RenderSettings.fogColor;
        baselineFogMode = RenderSettings.fogMode;
        baselineFogDensity = RenderSettings.fogDensity;

        if (!hasCapturedSkyBaseline)
        {
            if (skyboxMaterial != null)
            {
                if (skyboxMaterial.HasProperty("_SkyTint")) baselineSkyTint = skyboxMaterial.GetColor("_SkyTint");
                if (skyboxMaterial.HasProperty("_GroundColor")) baselineGroundColor = skyboxMaterial.GetColor("_GroundColor");
                if (skyboxMaterial.HasProperty("_AtmosphereThickness")) baselineAtmosphereThickness = skyboxMaterial.GetFloat("_AtmosphereThickness");
                if (skyboxMaterial.HasProperty("_Exposure")) baselineSkyExposure = skyboxMaterial.GetFloat("_Exposure");
                if (skyboxMaterial.HasProperty("_SunDisk")) baselineSunDisk = skyboxMaterial.GetFloat("_SunDisk");
            }
            if (cloudMaterial != null && cloudMaterial.HasProperty("_CloudColor"))
                baselineCloudMatColor = cloudMaterial.GetColor("_CloudColor");
            hasCapturedSkyBaseline = true;
        }
    }

    private void EnsureWeatherVFXRig()
    {
        if (weatherVFXRig == null)
        {
            Transform existingRig = transform.Find("WeatherVFXRig");
            if (existingRig != null)
            {
                weatherVFXRig = existingRig.gameObject;
            }
            else if (autoCreateWeatherParticles)
            {
                weatherVFXRig = new GameObject("WeatherVFXRig");
                weatherVFXRig.transform.SetParent(transform, false);
            }
        }

        if (weatherVFXRig != null && roofDetector == null)
        {
            roofDetector = weatherVFXRig.GetComponent<WeatherRoofDetector>();
            if (roofDetector == null)
                roofDetector = weatherVFXRig.AddComponent<WeatherRoofDetector>();
            roofDetector.playerTransform = followTarget;
            roofDetector.EnsureDefaultLayerMask();
        }

        if (!autoCreateWeatherParticles || weatherVFXRig == null) return;

        if (rainParticleSystem == null)
            rainParticleSystem = CreatePrecipitationSystem(weatherVFXRig.transform, "RainVFX", true, false, new Color(0.82f, 0.92f, 1f, 0.62f), 2100f, 24f, 0.028f, 0.85f, 3.2f, ref runtimeRainMat);
        else
            PolishExistingRainSystem(rainParticleSystem, isStorm: false, ref runtimeRainMat);

        if (stormParticleSystem == null)
            stormParticleSystem = CreatePrecipitationSystem(weatherVFXRig.transform, "StormVFX", true, true, new Color(0.76f, 0.88f, 1f, 0.72f), 3200f, 30f, 0.032f, 0.72f, 8.2f, ref runtimeStormMat);
        else
            PolishExistingRainSystem(stormParticleSystem, isStorm: true, ref runtimeStormMat);

        if (snowParticleSystem == null)
            snowParticleSystem = CreatePrecipitationSystem(weatherVFXRig.transform, "SnowVFX", false, false, new Color(0.95f, 0.98f, 1f, 0.88f), 750f, 3.2f, 0.10f, 6.2f, 0.9f, ref runtimeSnowMat);
        else
            PolishExistingSnowSystem(snowParticleSystem, ref runtimeSnowMat);

        BoxCollider houseBlocker = SyncIndoorShelterBoxes();
        ApplyPrecipitationCollision(rainParticleSystem, houseBlocker);
        ApplyPrecipitationCollision(stormParticleSystem, houseBlocker);
        ApplyPrecipitationCollision(snowParticleSystem, houseBlocker);

        if (rainSplashParticleSystem == null)
            rainSplashParticleSystem = CreateRainSplashSystem(weatherVFXRig.transform, "RainSplashVFX");

        if (rainSprayParticleSystem == null)
            rainSprayParticleSystem = CreateRainSpraySystem(weatherVFXRig.transform, "RainSprayVFX");

        ApplyIndoorKillTrigger(rainSplashParticleSystem, houseBlocker);
        ApplyIndoorKillTrigger(rainSprayParticleSystem, houseBlocker);

        BindRainSplashSubEmitter(rainParticleSystem, rainSplashParticleSystem, 0.34f);
        BindRainSplashSubEmitter(stormParticleSystem, rainSplashParticleSystem, 0.42f);
        BindRainSplashSubEmitter(rainParticleSystem, rainSprayParticleSystem, 0.24f);
        BindRainSplashSubEmitter(stormParticleSystem, rainSprayParticleSystem, 0.32f);

        if (rainCurtainParticleSystem == null)
            rainCurtainParticleSystem = CreateRainCurtainSystem(weatherVFXRig.transform, "RainCurtainVFX");

        if (overcastCloudsParticleSystem == null)
            overcastCloudsParticleSystem = CreateCloudOrMistSystem(weatherVFXRig.transform, "OvercastCloudsVFX", true);

        if (groundMistParticleSystem == null)
            groundMistParticleSystem = CreateCloudOrMistSystem(weatherVFXRig.transform, "GroundMistVFX", false);
    }

    private ParticleSystem CreateCloudOrMistSystem(Transform rigParent, string goName, bool isHighCloudDeck)
    {
        Transform existing = rigParent.Find(goName);
        GameObject go = existing != null ? existing.gameObject : new GameObject(goName);
        go.transform.SetParent(rigParent, false);
        go.transform.localPosition = isHighCloudDeck ? new Vector3(0f, 12f, 0f) : new Vector3(0f, -8f, 0f);

        ParticleSystem ps = go.GetComponent<ParticleSystem>();
        if (ps == null) ps = go.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.loop = true;
        main.prewarm = true;
        main.playOnAwake = false;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startLifetime = isHighCloudDeck ? 9f : 7f;
        main.startSpeed = 0f;
        main.startSize = isHighCloudDeck ? new ParticleSystem.MinMaxCurve(22f, 36f) : new ParticleSystem.MinMaxCurve(12f, 20f);
        main.startColor = isHighCloudDeck ? new Color(0.65f, 0.70f, 0.78f, 0.50f) : new Color(0.75f, 0.80f, 0.88f, 0.14f);
        main.maxParticles = 320;
        main.gravityModifier = 0f;

        var emission = ps.emission;
        emission.rateOverTime = isHighCloudDeck ? 28f : 24f;

        var shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = isHighCloudDeck ? new Vector3(135f, 6f, 135f) : new Vector3(95f, 6f, 95f);
        shape.rotation = Vector3.zero;

        var vel = ps.velocityOverLifetime;
        vel.enabled = true;
        vel.space = ParticleSystemSimulationSpace.World;
        vel.x = new ParticleSystem.MinMaxCurve(isHighCloudDeck ? 1.6f : 1.0f, isHighCloudDeck ? 2.6f : 1.8f);
        vel.y = new ParticleSystem.MinMaxCurve(-0.1f, 0.1f);
        vel.z = new ParticleSystem.MinMaxCurve(-0.4f, 0.4f);

        var colLife = ps.colorOverLifetime;
        colLife.enabled = true;
        Gradient g = new Gradient();
        g.SetKeys(
            new GradientColorKey[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new GradientAlphaKey[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(1f, 0.8f), new GradientAlphaKey(0f, 1f) }
        );
        colLife.color = g;

        ParticleSystemRenderer psr = go.GetComponent<ParticleSystemRenderer>();
        if (psr != null)
        {
            psr.renderMode = ParticleSystemRenderMode.Billboard;
            if (runtimeCloudPuffMat == null)
            {
                Shader sh = Shader.Find("Universal Render Pipeline/Particles/Unlit")
                    ?? Shader.Find("Particles/Standard Unlit")
                    ?? Shader.Find("Sprites/Default");
                if (sh != null)
                {
                    runtimeCloudPuffMat = new Material(sh);
                    ConfigureTransparentParticleMaterial(runtimeCloudPuffMat, Color.white, CreateSoftCircleTexture(false));
                }
            }
            if (runtimeCloudPuffMat != null)
                psr.sharedMaterial = runtimeCloudPuffMat;
        }

        go.SetActive(false);
        return ps;
    }

    private ParticleSystem CreatePrecipitationSystem(
        Transform rigParent,
        string goName,
        bool isRain,
        bool isStorm,
        Color color,
        float rate,
        float fallSpeed,
        float size,
        float lifetime,
        float windX,
        ref Material matOut)
    {
        Transform existing = rigParent.Find(goName);
        GameObject go = existing != null ? existing.gameObject : new GameObject(goName);
        go.transform.SetParent(rigParent, false);

        ParticleSystem ps = go.GetComponent<ParticleSystem>();
        if (ps == null) ps = go.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.loop = true;
        main.prewarm = true;
        main.playOnAwake = false;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startLifetime = lifetime;
        main.startSpeed = 0f;
        main.startSize = isRain
            ? new ParticleSystem.MinMaxCurve(size * 0.78f, size * 1.32f)
            : new ParticleSystem.MinMaxCurve(size * 0.65f, size * 1.25f);
        main.startColor = isRain
            ? new ParticleSystem.MinMaxGradient(new Color(color.r, color.g, color.b, color.a * 0.58f), color)
            : new ParticleSystem.MinMaxGradient(color);
        main.maxParticles = isStorm ? 4500 : 3200;
        main.gravityModifier = 0f;

        var emission = ps.emission;
        emission.rateOverTime = rate;

        var shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Box;
        // Concentrate crisp anime rain needles around the active camera corridor (far denser & livelier than 88m!)
        shape.scale = isRain ? new Vector3(38f, 3.5f, 38f) : new Vector3(88f, 3.5f, 88f);
        shape.rotation = Vector3.zero;

        var vel = ps.velocityOverLifetime;
        vel.enabled = true;
        vel.space = ParticleSystemSimulationSpace.World;
        if (isRain)
        {
            vel.x = new ParticleSystem.MinMaxCurve(windX * 0.8f, windX * 1.2f);
            vel.y = new ParticleSystem.MinMaxCurve(-fallSpeed * 1.05f, -fallSpeed * 0.90f);
            vel.z = new ParticleSystem.MinMaxCurve(-0.8f, 0.8f);
        }
        else
        {
            vel.x = new ParticleSystem.MinMaxCurve(-windX, windX);
            vel.y = new ParticleSystem.MinMaxCurve(-fallSpeed * 1.15f, -fallSpeed * 0.80f);
            vel.z = new ParticleSystem.MinMaxCurve(-windX, windX);
            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = 0.75f;
            noise.frequency = 0.45f;
        }

        ApplyPrecipitationCollision(ps);

        ParticleSystemRenderer psr = go.GetComponent<ParticleSystemRenderer>();
        if (psr != null)
        {
            psr.renderMode = isRain ? ParticleSystemRenderMode.Stretch : ParticleSystemRenderMode.Billboard;
            if (isRain)
            {
                psr.lengthScale = isStorm ? 30.0f : 22.0f;
                psr.velocityScale = isStorm ? 0.085f : 0.070f;

                Shader animeRainSh = Shader.Find("Custom/AnimeRainParticleURP");
                if (animeRainSh != null)
                {
                    matOut = new Material(animeRainSh);
                    matOut.SetColor("_BaseColor", color);
                    matOut.SetColor("_HighlightColor", new Color(0.97f, 0.99f, 1f, 1f));
                    matOut.SetFloat("_Mode", 0f);
                    matOut.SetFloat("_SoftParticlesFade", 0.55f);
                    matOut.SetFloat("_NearCameraFade", 1.5f);
                    matOut.SetFloat("_LightResponse", 0.78f);
                    psr.sharedMaterial = matOut;
                }
            }
            else
            {
                Shader animeSnowSh = Shader.Find("Custom/AnimeRainParticleURP");
                if (animeSnowSh != null)
                {
                    matOut = new Material(animeSnowSh);
                    matOut.SetColor("_BaseColor", color);
                    matOut.SetColor("_HighlightColor", Color.white);
                    matOut.SetFloat("_Mode", 4f);
                    matOut.SetFloat("_SoftParticlesFade", 0.35f);
                    matOut.SetFloat("_NearCameraFade", 1.2f);
                    matOut.SetFloat("_LightResponse", 0.65f);
                    psr.sharedMaterial = matOut;
                }
            }

            if (matOut == null)
            {
                Shader sh = Shader.Find("Universal Render Pipeline/Particles/Unlit")
                    ?? Shader.Find("Particles/Standard Unlit")
                    ?? Shader.Find("Sprites/Default");
                if (sh != null)
                {
                    matOut = new Material(sh);
                    ConfigureTransparentParticleMaterial(matOut, color, CreateSoftCircleTexture(isRain));
                    psr.sharedMaterial = matOut;
                }
            }
        }

        go.SetActive(false);
        return ps;
    }

    private ParticleSystem CreateRainSplashSystem(Transform rigParent, string goName)
    {
        Transform existing = rigParent.Find(goName);
        GameObject go = existing != null ? existing.gameObject : new GameObject(goName);
        go.transform.SetParent(rigParent, false);
        go.transform.localPosition = Vector3.zero;

        ParticleSystem ps = go.GetComponent<ParticleSystem>();
        if (ps == null) ps = go.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.loop = true;
        main.playOnAwake = false;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.18f, 0.30f);
        main.startSpeed = 0f;
        main.startSize = new ParticleSystem.MinMaxCurve(0.22f, 0.42f);
        main.startColor = new Color(0.84f, 0.92f, 1f, 0.55f);
        main.maxParticles = 900;
        main.gravityModifier = 0f;

        var emission = ps.emission;
        emission.rateOverTime = 0f; // Triggered directly by RainVFX & StormVFX collision sub-emitter!

        var sizeOverLife = ps.sizeOverLifetime;
        sizeOverLife.enabled = true;
        AnimationCurve expand = new AnimationCurve(
            new Keyframe(0f, 0.25f),
            new Keyframe(0.75f, 1.0f),
            new Keyframe(1f, 1.2f)
        );
        sizeOverLife.size = new ParticleSystem.MinMaxCurve(1f, expand);

        var colLife = ps.colorOverLifetime;
        colLife.enabled = true;
        Gradient g = new Gradient();
        g.SetKeys(
            new GradientColorKey[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new GradientAlphaKey[] { new GradientAlphaKey(0.85f, 0f), new GradientAlphaKey(0.45f, 0.55f), new GradientAlphaKey(0f, 1f) }
        );
        colLife.color = g;

        ParticleSystemRenderer psr = go.GetComponent<ParticleSystemRenderer>();
        if (psr != null)
        {
            psr.renderMode = ParticleSystemRenderMode.HorizontalBillboard;
            Shader animeRainSh = Shader.Find("Custom/AnimeRainParticleURP");
            if (animeRainSh != null)
            {
                runtimeRainSplashMat = new Material(animeRainSh);
                runtimeRainSplashMat.SetColor("_BaseColor", new Color(0.84f, 0.93f, 1f, 0.62f));
                runtimeRainSplashMat.SetColor("_HighlightColor", Color.white);
                runtimeRainSplashMat.SetFloat("_Mode", 1f);
                runtimeRainSplashMat.SetFloat("_SoftParticlesFade", 0.12f);
                runtimeRainSplashMat.SetFloat("_NearCameraFade", 0.5f);
                psr.sharedMaterial = runtimeRainSplashMat;
            }
        }

        go.SetActive(false);
        return ps;
    }

    private void PolishExistingRainSystem(ParticleSystem ps, bool isStorm, ref Material matOut)
    {
        if (ps == null) return;
        var main = ps.main;
        float size = isStorm ? 0.032f : 0.028f;
        Color col = isStorm ? new Color(0.76f, 0.88f, 1f, 0.72f) : new Color(0.82f, 0.92f, 1f, 0.62f);
        main.startSize = new ParticleSystem.MinMaxCurve(size * 0.78f, size * 1.32f);
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(col.r, col.g, col.b, col.a * 0.58f), col);
        main.startLifetime = isStorm ? 0.72f : 0.85f;

        var emission = ps.emission;
        emission.rateOverTime = isStorm ? 3200f : 2100f;

        var shape = ps.shape;
        shape.scale = new Vector3(38f, 3.5f, 38f);

        var vel = ps.velocityOverLifetime;
        vel.enabled = true;
        vel.space = ParticleSystemSimulationSpace.World;
        float fallSpeed = isStorm ? 30f : 24f;
        float windX = isStorm ? 8.2f : 3.2f;
        vel.x = new ParticleSystem.MinMaxCurve(windX * 0.8f, windX * 1.2f);
        vel.y = new ParticleSystem.MinMaxCurve(-fallSpeed * 1.05f, -fallSpeed * 0.90f);

        ParticleSystemRenderer psr = ps.GetComponent<ParticleSystemRenderer>();
        if (psr != null)
        {
            psr.renderMode = ParticleSystemRenderMode.Stretch;
            psr.lengthScale = isStorm ? 30.0f : 22.0f;
            psr.velocityScale = isStorm ? 0.085f : 0.070f;
            Shader animeRainSh = Shader.Find("Custom/AnimeRainParticleURP");
            if (animeRainSh != null)
            {
                if (matOut == null) matOut = new Material(animeRainSh);
                matOut.SetColor("_BaseColor", col);
                matOut.SetColor("_HighlightColor", new Color(0.97f, 0.99f, 1f, 1f));
                matOut.SetFloat("_Mode", 0f);
                matOut.SetFloat("_SoftParticlesFade", 0.55f);
                matOut.SetFloat("_NearCameraFade", 1.5f);
                matOut.SetFloat("_LightResponse", 0.78f);
                psr.sharedMaterial = matOut;
            }
        }
    }

    private ParticleSystem CreateRainSpraySystem(Transform rigParent, string goName)
    {
        Transform existing = rigParent.Find(goName);
        GameObject go = existing != null ? existing.gameObject : new GameObject(goName);
        go.transform.SetParent(rigParent, false);
        go.transform.localPosition = Vector3.zero;
        go.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);

        ParticleSystem ps = go.GetComponent<ParticleSystem>();
        if (ps == null) ps = go.AddComponent<ParticleSystem>();

        var main = ps.main;
        main.loop = true;
        main.playOnAwake = false;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.16f, 0.28f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(1.4f, 2.8f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.045f, 0.085f);
        main.startColor = new Color(0.88f, 0.95f, 1f, 0.75f);
        main.maxParticles = 1200;
        main.gravityModifier = 1.85f;

        var emission = ps.emission;
        emission.rateOverTime = 0f;

        var shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 38f;
        shape.radius = 0.04f;

        var colLife = ps.colorOverLifetime;
        colLife.enabled = true;
        Gradient g = new Gradient();
        g.SetKeys(
            new GradientColorKey[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new GradientAlphaKey[] { new GradientAlphaKey(0.95f, 0f), new GradientAlphaKey(0.55f, 0.5f), new GradientAlphaKey(0f, 1f) }
        );
        colLife.color = g;

        ParticleSystemRenderer psr = go.GetComponent<ParticleSystemRenderer>();
        if (psr != null)
        {
            psr.renderMode = ParticleSystemRenderMode.Billboard;
            Shader animeRainSh = Shader.Find("Custom/AnimeRainParticleURP");
            if (animeRainSh != null)
            {
                runtimeRainSprayMat = new Material(animeRainSh);
                runtimeRainSprayMat.SetColor("_BaseColor", new Color(0.88f, 0.95f, 1f, 0.78f));
                runtimeRainSprayMat.SetColor("_HighlightColor", Color.white);
                runtimeRainSprayMat.SetFloat("_Mode", 3f);
                runtimeRainSprayMat.SetFloat("_SoftParticlesFade", 0.08f);
                runtimeRainSprayMat.SetFloat("_NearCameraFade", 0.5f);
                psr.sharedMaterial = runtimeRainSprayMat;
            }
        }

        go.SetActive(false);
        return ps;
    }

    private static void BindRainSplashSubEmitter(ParticleSystem sourceRain, ParticleSystem splashTarget, float probability)
    {
        if (sourceRain == null || splashTarget == null) return;
        var sub = sourceRain.subEmitters;
        sub.enabled = true;
        bool alreadyBound = false;
        for (int i = 0; i < sub.subEmittersCount; i++)
        {
            if (sub.GetSubEmitterSystem(i) == splashTarget)
            {
                alreadyBound = true;
                break;
            }
        }
        if (!alreadyBound)
        {
            sub.AddSubEmitter(
                splashTarget,
                ParticleSystemSubEmitterType.Collision,
                ParticleSystemSubEmitterProperties.InheritNothing,
                probability
            );
        }
    }

    private ParticleSystem CreateRainCurtainSystem(Transform rigParent, string goName)
    {
        Transform existing = rigParent.Find(goName);
        GameObject go = existing != null ? existing.gameObject : new GameObject(goName);
        go.transform.SetParent(rigParent, false);
        go.transform.localPosition = new Vector3(0f, -3f, 0f);

        ParticleSystem ps = go.GetComponent<ParticleSystem>();
        if (ps == null) ps = go.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.loop = true;
        main.prewarm = true;
        main.playOnAwake = false;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startLifetime = new ParticleSystem.MinMaxCurve(4.5f, 6.5f);
        main.startSpeed = 0f;
        main.startSize = new ParticleSystem.MinMaxCurve(22f, 34f);
        main.startColor = new Color(0.74f, 0.84f, 0.96f, 0.24f);
        main.maxParticles = 48;
        main.gravityModifier = 0f;

        var emission = ps.emission;
        emission.rateOverTime = 8f;

        var shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Donut;
        shape.radius = 36f;
        shape.donutRadius = 14f;
        shape.rotation = new Vector3(90f, 0f, 0f);

        var vel = ps.velocityOverLifetime;
        vel.enabled = true;
        vel.space = ParticleSystemSimulationSpace.World;
        vel.x = new ParticleSystem.MinMaxCurve(1.4f, 2.8f);
        vel.y = new ParticleSystem.MinMaxCurve(-0.1f, 0.1f);
        vel.z = new ParticleSystem.MinMaxCurve(-0.4f, 0.4f);

        var colLife = ps.colorOverLifetime;
        colLife.enabled = true;
        Gradient g = new Gradient();
        g.SetKeys(
            new GradientColorKey[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new GradientAlphaKey[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.22f), new GradientAlphaKey(1f, 0.78f), new GradientAlphaKey(0f, 1f) }
        );
        colLife.color = g;

        ParticleSystemRenderer psr = go.GetComponent<ParticleSystemRenderer>();
        if (psr != null)
        {
            psr.renderMode = ParticleSystemRenderMode.VerticalBillboard;
            Shader animeRainSh = Shader.Find("Custom/AnimeRainParticleURP");
            if (animeRainSh != null)
            {
                runtimeRainCurtainMat = new Material(animeRainSh);
                runtimeRainCurtainMat.SetColor("_BaseColor", new Color(0.72f, 0.82f, 0.94f, 0.30f));
                runtimeRainCurtainMat.SetColor("_HighlightColor", new Color(0.90f, 0.95f, 1f, 1f));
                runtimeRainCurtainMat.SetFloat("_Mode", 2f);
                runtimeRainCurtainMat.SetFloat("_SoftParticlesFade", 2.2f);
                runtimeRainCurtainMat.SetFloat("_NearCameraFade", 14.0f);
                runtimeRainCurtainMat.SetVector("_CurtainTiling", new Vector4(7.0f, 1.4f, 0.32f, 3.8f));
                psr.sharedMaterial = runtimeRainCurtainMat;
            }
        }

        go.SetActive(false);
        return ps;
    }

    private void UpdateRainShaderGlobals(bool insideCave, bool immediate)
    {
        float targetWet = 0f;
        float targetRainInt = 0f;
        float targetLensDrops = 0f;

        if (!insideCave && enableWetSurfacesAndRipples)
        {
            if (currentWeather == WeatherType.Rain)
            {
                targetWet = rainWetnessTarget;
                targetRainInt = 0.78f;
            }
            else if (currentWeather == WeatherType.Storm)
            {
                targetWet = stormWetnessTarget;
                targetRainInt = 1.0f;
            }
        }

        if (!insideCave && enableScreenRaindrops && !IsUnderRoof)
        {
            if (currentWeather == WeatherType.Rain)
                targetLensDrops = screenDropsRainIntensity;
            else if (currentWeather == WeatherType.Storm)
                targetLensDrops = screenDropsStormIntensity;
        }

        if (immediate)
        {
            currentRainWetness = targetWet;
            currentRainIntensity = targetRainInt;
            currentScreenRainDrops = targetLensDrops;
        }
        else
        {
            float wetSpeed = targetWet > currentRainWetness ? 0.24f : 0.08f; // gets wet smoothly, dries naturally slower!
            currentRainWetness = Mathf.MoveTowards(currentRainWetness, targetWet, wetSpeed * Time.deltaTime);
            currentRainIntensity = Mathf.MoveTowards(currentRainIntensity, targetRainInt, 0.85f * Time.deltaTime);
            currentScreenRainDrops = Mathf.MoveTowards(currentScreenRainDrops, targetLensDrops, 1.15f * Time.deltaTime);
        }

        PushGlobalRainGlobals(currentRainWetness, currentRainIntensity, currentScreenRainDrops);
    }

    private void UpdateGlobalWind(bool insideCave, bool immediate)
    {
        if (!enableWeatherWind)
        {
            PushGlobalWind(windDirectionXZ, 0f, 1f, 0f, accumulatedWindPhase);
            return;
        }

        float targetStrength;
        float targetSpeed;
        float targetGust;

        if (insideCave)
        {
            targetStrength = 0.08f;
            targetSpeed = 0.5f;
            targetGust = 0.05f;
        }
        else if (manualWindOverride)
        {
            targetStrength = Mathf.Max(0f, manualWindStrength);
            targetSpeed = Mathf.Max(0.2f, manualWindSpeed);
            targetGust = Mathf.Clamp01(targetStrength / 3.5f);
        }
        else
        {
            switch (currentWeather)
            {
                case WeatherType.Rain:
                    targetStrength = rainWindStrength;
                    targetSpeed = 1.65f;
                    targetGust = 0.68f;
                    break;
                case WeatherType.Storm:
                    targetStrength = stormWindStrength;
                    targetSpeed = 2.45f;
                    targetGust = 1.0f;
                    break;
                case WeatherType.Snow:
                    targetStrength = snowWindStrength;
                    targetSpeed = 1.25f;
                    targetGust = 0.45f;
                    break;
                case WeatherType.Foggy:
                    targetStrength = foggyWindStrength;
                    targetSpeed = 0.78f;
                    targetGust = 0.20f;
                    break;
                default:
                    targetStrength = sunnyWindStrength;
                    targetSpeed = 1.0f;
                    targetGust = 0.30f;
                    break;
            }
        }

        if (immediate)
        {
            currentWindStrength = targetStrength;
            currentWindSpeed = targetSpeed;
            currentWindGust = targetGust;
        }
        else
        {
            float blend = 1f - Mathf.Exp(-Time.deltaTime * 1.6f);
            currentWindStrength = Mathf.Lerp(currentWindStrength, targetStrength, blend);
            currentWindSpeed = Mathf.Lerp(currentWindSpeed, targetSpeed, blend);
            currentWindGust = Mathf.Lerp(currentWindGust, targetGust, blend);
        }

        // Accumulate phase continuously so changing wind speed during Rain/Storm NEVER snaps or jerks!
        accumulatedWindPhase += Time.deltaTime * currentWindSpeed;
        PushGlobalWind(windDirectionXZ, currentWindStrength, currentWindSpeed, currentWindGust, accumulatedWindPhase);
    }

    private static void ConfigureTransparentParticleMaterial(Material mat, Color color, Texture2D tex)
    {
        if (mat == null) return;
        if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
        if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", 0f);
        if (mat.HasProperty("_SrcBlend")) mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
        if (mat.HasProperty("_DstBlend")) mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 0f);
        mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        mat.renderQueue = 3000;
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
        if (tex != null)
        {
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
            if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", tex);
        }
    }

    private static Texture2D CreateSoftCircleTexture(bool streak)
    {
        int w = streak ? 16 : 64;
        int h = 64;
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        for (int y = 0; y < h; y++)
        {
            float ny = (y + 0.5f) / h * 2f - 1f;
            for (int x = 0; x < w; x++)
            {
                float nx = (x + 0.5f) / w * 2f - 1f;
                float dist = Mathf.Sqrt(nx * nx + ny * ny);
                float alpha = Mathf.Pow(Mathf.Clamp01(1f - dist), streak ? 1.3f : 1.8f);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }
        tex.Apply();
        return tex;
    }

    private void PolishExistingSnowSystem(ParticleSystem ps, ref Material matOut)
    {
        if (ps == null) return;
        ParticleSystemRenderer psr = ps.GetComponent<ParticleSystemRenderer>();
        if (psr == null) return;

        Shader animeSnowSh = Shader.Find("Custom/AnimeRainParticleURP");
        if (animeSnowSh != null)
        {
            if (matOut == null) matOut = new Material(animeSnowSh);
            matOut.SetColor("_BaseColor", new Color(0.95f, 0.98f, 1f, 0.90f));
            matOut.SetColor("_HighlightColor", Color.white);
            matOut.SetFloat("_Mode", 4f);
            matOut.SetFloat("_SoftParticlesFade", 0.35f);
            matOut.SetFloat("_NearCameraFade", 1.2f);
            matOut.SetFloat("_LightResponse", 0.65f);
            psr.sharedMaterial = matOut;
        }
    }

    private void SyncUnderRoofPrecipitationState()
    {
        bool pauseByRoof = roofDetector != null && roofDetector.stopEmissionWhenUnderRoof && roofDetector.IsUnderRoof;
        SetPrecipitationEmission(rainParticleSystem, currentWeather == WeatherType.Rain && !pauseByRoof);
        SetPrecipitationEmission(stormParticleSystem, currentWeather == WeatherType.Storm && !pauseByRoof);
        SetPrecipitationEmission(snowParticleSystem, currentWeather == WeatherType.Snow && !pauseByRoof);
        SetPrecipitationEmission(rainCurtainParticleSystem, (currentWeather == WeatherType.Rain || currentWeather == WeatherType.Storm) && !pauseByRoof);
    }

    private static void SetPrecipitationEmission(ParticleSystem ps, bool enabled)
    {
        if (ps == null || !ps.gameObject.activeInHierarchy) return;
        var em = ps.emission;
        if (em.enabled != enabled)
            em.enabled = enabled;
    }

    private void ApplyPrecipitationCollision(ParticleSystem ps, BoxCollider indoorKillTrigger = null)
    {
        if (ps == null) return;
        LayerMask mask = roofDetector != null
            ? roofDetector.roofLayerMask
            : ~LayerMask.GetMask("Player", "Ignore Raycast", "Water", "UI", "Pickup", "TerrainDecal");
        if (mask.value == 0)
            mask = ~LayerMask.GetMask("Player", "Ignore Raycast", "Water", "UI", "Pickup", "TerrainDecal");

        var col = ps.collision;
        col.enabled = true;
        col.type = ParticleSystemCollisionType.World;
        col.mode = ParticleSystemCollisionMode.Collision3D;
        col.quality = ParticleSystemCollisionQuality.High;
        col.lifetimeLoss = 1f;
        col.bounce = 0f;
        col.dampen = 1f;
        col.collidesWith = mask;

        ApplyIndoorKillTrigger(ps, indoorKillTrigger);
    }

    private static void ApplyIndoorKillTrigger(ParticleSystem ps, BoxCollider indoorKillTrigger)
    {
        if (ps == null || indoorKillTrigger == null) return;
        var trig = ps.trigger;
        trig.enabled = true;
        trig.inside = ParticleSystemOverlapAction.Kill;
        trig.enter = ParticleSystemOverlapAction.Kill;
        trig.outside = ParticleSystemOverlapAction.Ignore;
        trig.exit = ParticleSystemOverlapAction.Ignore;
        trig.colliderQueryMode = ParticleSystemColliderQueryMode.One;
        trig.SetCollider(0, indoorKillTrigger);
    }

    private static void SetParticleActive(ParticleSystem ps, bool active)
    {
        if (ps == null) return;

        if (active)
        {
            bool wasOff = !ps.gameObject.activeSelf;
            if (wasOff)
                ps.gameObject.SetActive(true);
            if (wasOff || !ps.isPlaying)
            {
                ps.Clear();
                ps.Play();
            }
        }
        else
        {
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            if (ps.gameObject.activeSelf)
                ps.gameObject.SetActive(false);
        }
    }

    private void BindCaveManager()
    {
        CaveAtmosphereManager cave = CaveAtmosphereManager.Instance;
        if (cave == null || cave == boundCaveManager) return;

        UnbindCaveManager();
        boundCaveManager = cave;
        boundCaveManager.OnCaveStateChanged += HandleCaveStateChanged;
        wasInsideCave = boundCaveManager.IsInsideCave;
    }

    private void UnbindCaveManager()
    {
        if (boundCaveManager != null)
        {
            boundCaveManager.OnCaveStateChanged -= HandleCaveStateChanged;
            boundCaveManager = null;
        }
    }

    private void HandleCaveStateChanged(bool insideCave)
    {
        wasInsideCave = insideCave;
        ApplyAtmosphereImmediate();
    }

    private static bool IsPlayerInsideCave()
    {
        return CaveAtmosphereManager.Instance != null && CaveAtmosphereManager.Instance.IsInsideCave;
    }

    private void UpdateHudLabel()
    {
        if (seasonWeatherHudText != null)
        {
            seasonWeatherHudText.text = $"{GetSeasonDisplayName(currentSeason)} - Ngày {dayInCurrentSeason} | {GetWeatherDisplayName(currentWeather)}";
        }
    }

    public static string GetSeasonDisplayName(Season season)
    {
        switch (season)
        {
            case Season.Spring: return "Xuân";
            case Season.Summer: return "Hạ";
            case Season.Autumn: return "Thu";
            case Season.Winter: return "Đông";
            default: return season.ToString();
        }
    }

    public static string GetWeatherDisplayName(WeatherType weather)
    {
        switch (weather)
        {
            case WeatherType.Sunny: return "Nắng";
            case WeatherType.Rain: return "Mưa";
            case WeatherType.Storm: return "Bão";
            case WeatherType.Snow: return "Tuyết";
            case WeatherType.Foggy: return "Sương mù";
            default: return weather.ToString();
        }
    }
}
