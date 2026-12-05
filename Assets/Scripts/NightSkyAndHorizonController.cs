using UnityEngine;

public class NightSkyAndHorizonController : MonoBehaviour
{
    [Header("Hòa mượt Đường Chân Trời (Horizon Blending)")]
    [Tooltip("Đồng bộ _GroundColor của Skybox với màu Fog để xóa vạch cắt chân trời")]
    public bool syncSkyboxGroundWithFog = true;
    [Tooltip("Mật độ sương mù xa tối thiểu vào ngày nắng để che mép map mượt mà")]
    [Range(0f, 0.015f)]
    public float minHorizonFogDensity = 0.0040f;

    [Header("Mặt Trăng & Ánh Trăng (Moon & MoonLight)")]
    public Transform moonVisualRoot;
    public Light moonLight;
    [Tooltip("Khoảng cách đặt khối Mặt Trăng tính từ Camera (giữ cảm giác ở vô cực)")]
    public float moonDistance = 420f;
    [Tooltip("Góc phương vị quỹ đạo Trăng (170° = vòm trời phía Biển Nam)")]
    public float moonAzimuthYaw = 170f;
    [Range(0f, 1.5f)]
    public float maxMoonLightIntensity = 0.42f;
    public Color moonLightColor = new Color(0.62f, 0.76f, 1.0f, 1f);

    [Header("Bầu Trời Sao (Starfield)")]
    public ParticleSystem starfieldVFX;
    public Color starBaseColor = new Color(0.92f, 0.96f, 1.0f, 0.85f);

    [Header("Shader Bầu Trời Anime (Custom Skybox & Pha Mặt Trăng)")]
    [Tooltip("Tự động đồng bộ Custom/AnimeSkyboxURP và ẩn MoonVisualRoot/StarfieldVFX cũ để tránh trùng lặp")]
    public bool useCustomAnimeSkybox = true;
    [Tooltip("Tự đổi pha Trăng tròn/khuyết theo số ngày trong game (chu kỳ lunarCycleDays ngày)")]
    public bool autoLunarPhaseByDay = true;
    [Min(2)]
    public int lunarCycleDays = 14;
    [Tooltip("Pha Trăng thủ công khi tắt autoLunarPhaseByDay: 0=Trăng non, 0.25=Lưỡi liềm/Bán nguyệt, 0.5=Trăng tròn, 0.75=Khuyết cuối tháng")]
    [Range(0f, 1f)]
    public float manualLunarPhase = 0.24f;
    [Tooltip("Tự lấy Directional Light Mặt Trời nếu để trống")]
    public Light sunLight;

    private Material moonDiscMat;
    private Material moonHaloMat;
    private Material starMat;
    private Camera cachedCam;

    private static readonly int WaterMoonDirId = Shader.PropertyToID("_WaterMoonDir");
    private static readonly int WaterMoonColorId = Shader.PropertyToID("_WaterMoonColor");
    private static readonly int WaterMoonIntensityId = Shader.PropertyToID("_WaterMoonIntensity");
    private static readonly int WaterNightFactorId = Shader.PropertyToID("_WaterNightFactor");

    private static readonly int AnimeSunDirId = Shader.PropertyToID("_AnimeSunDir");
    private static readonly int AnimeMoonDirId = Shader.PropertyToID("_AnimeMoonDir");
    private static readonly int AnimeSkyWeightsId = Shader.PropertyToID("_AnimeSkyWeights");
    private static readonly int AnimeSkyParamsId = Shader.PropertyToID("_AnimeSkyParams");

    public static void PushWaterMoonGlobals(Vector3 dirToMoon, Color moonColor, float reflectionIntensity, float nightFactor)
    {
        Vector3 nDir = dirToMoon.sqrMagnitude > 0.0001f ? dirToMoon.normalized : new Vector3(0.12f, 0.42f, -0.90f).normalized;
        Shader.SetGlobalVector(WaterMoonDirId, new Vector4(nDir.x, nDir.y, nDir.z, 1f));
        Shader.SetGlobalColor(WaterMoonColorId, moonColor);
        Shader.SetGlobalFloat(WaterMoonIntensityId, Mathf.Max(0f, reflectionIntensity));
        Shader.SetGlobalFloat(WaterNightFactorId, Mathf.Clamp01(nightFactor));
    }

    public static void PushAnimeSkyboxGlobals(
        Vector3 dirToSun,
        Vector3 dirToMoon,
        float dayWeight,
        float sunsetWeight,
        float nightWeight,
        float moonPhase,
        float weatherClear,
        float moonVisibility)
    {
        Vector3 nSun = dirToSun.sqrMagnitude > 0.0001f ? dirToSun.normalized : new Vector3(0.3f, 0.7f, 0.5f).normalized;
        Vector3 nMoon = dirToMoon.sqrMagnitude > 0.0001f ? dirToMoon.normalized : new Vector3(0.16f, 0.41f, -0.90f).normalized;

        Shader.SetGlobalVector(AnimeSunDirId, new Vector4(nSun.x, nSun.y, nSun.z, 1f));
        Shader.SetGlobalVector(AnimeMoonDirId, new Vector4(nMoon.x, nMoon.y, nMoon.z, 1f));
        Shader.SetGlobalVector(AnimeSkyWeightsId, new Vector4(
            Mathf.Clamp01(dayWeight),
            Mathf.Clamp01(sunsetWeight),
            Mathf.Clamp01(nightWeight),
            1f));
        Shader.SetGlobalVector(AnimeSkyParamsId, new Vector4(
            Mathf.Repeat(moonPhase, 1f),
            Mathf.Clamp01(weatherClear),
            Mathf.Clamp01(moonVisibility),
            1f));
    }

    public static void EvaluateSkyTimeWeights(float hour, out float dayW, out float sunsetW, out float nightW)
    {
        float h = Mathf.Repeat(hour, 24f);
        if (h < 4.8f || h >= 19.6f)
        {
            dayW = 0f; sunsetW = 0f; nightW = 1f;
        }
        else if (h < 6.2f)
        {
            float t = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(4.8f, 6.2f, h));
            dayW = 0f; sunsetW = t; nightW = 1f - t;
        }
        else if (h < 7.8f)
        {
            float t = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(6.2f, 7.8f, h));
            dayW = t; sunsetW = 1f - t; nightW = 0f;
        }
        else if (h <= 16.4f)
        {
            dayW = 1f; sunsetW = 0f; nightW = 0f;
        }
        else if (h < 18.0f)
        {
            float t = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(16.4f, 18.0f, h));
            dayW = 1f - t; sunsetW = t; nightW = 0f;
        }
        else
        {
            float t = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(18.0f, 19.6f, h));
            dayW = 0f; sunsetW = 1f - t; nightW = t;
        }
    }

    void Start()
    {
        CacheMaterials();
    }

    void LateUpdate()
    {
        if (cachedCam == null)
            cachedCam = Camera.main;

        bool insideCave = CaveAtmosphereManager.Instance != null && CaveAtmosphereManager.Instance.IsInsideCave;
        if (insideCave)
        {
            SetNightSkyHidden();
            return;
        }

        // 1. Hòa mượt đường chân trời (không ghi đè khi camera đang lặn dưới nước)
        bool camUnderwater = cachedCam != null && WaterVolume.TryGetDeepestWaterAt(cachedCam.transform.position, out _, out _, out _);
        if (!camUnderwater)
        {
            if (minHorizonFogDensity > 0f)
            {
                if (!RenderSettings.fog)
                {
                    RenderSettings.fog = true;
                    RenderSettings.fogMode = FogMode.ExponentialSquared;
                }
                if (RenderSettings.fogMode == FogMode.ExponentialSquared && RenderSettings.fogDensity < minHorizonFogDensity)
                {
                    RenderSettings.fogDensity = minHorizonFogDensity;
                }
            }

            if (syncSkyboxGroundWithFog && RenderSettings.skybox != null && RenderSettings.skybox.HasProperty("_GroundColor"))
            {
                RenderSettings.skybox.SetColor("_GroundColor", RenderSettings.fogColor);
            }
        }

        // 2. Lấy giờ hiện tại, ngày & thời tiết
        float currentHour = 12f;
        int currentDay = 1;
        WeatherType weather = WeatherType.Sunny;
        if (SeasonWeatherManager.Instance != null)
        {
            currentHour = SeasonWeatherManager.Instance.currentHour;
            currentDay = SeasonWeatherManager.Instance.currentDay;
            weather = SeasonWeatherManager.Instance.currentWeather;
            if (sunLight == null)
                sunLight = SeasonWeatherManager.Instance.directionalLight;
        }
        else if (TimeManager.Instance != null)
        {
            currentHour = TimeManager.Instance.currentTimeOfDay;
            currentDay = TimeManager.Instance.currentDay;
            if (sunLight == null)
                sunLight = TimeManager.Instance.sunLight;
        }
        if (sunLight == null)
            sunLight = RenderSettings.sun;

        float weatherClearFactor = 1f;
        switch (weather)
        {
            case WeatherType.Rain: weatherClearFactor = 0.30f; break;
            case WeatherType.Storm: weatherClearFactor = 0.12f; break;
            case WeatherType.Snow: weatherClearFactor = 0.45f; break;
            case WeatherType.Foggy: weatherClearFactor = 0.25f; break;
        }

        // 3. Quỹ đạo Mặt Trăng đối diện Mặt Trời (mọc lúc ~18:00, lên đỉnh 00:00, lặn ~06:00)
        float sunAngleDeg = (currentHour / 24f) * 360f - 90f;
        float moonElevationDeg = Mathf.Repeat(sunAngleDeg + 180f + 180f, 360f) - 180f;
        // Khi 18:00 -> 0°, 00:00 -> 90°, 06:00 -> 180° (nhô trên chân trời khi 0..180)
        float moonHeightSin = Mathf.Sin(moonElevationDeg * Mathf.Deg2Rad);
        float moonVisibility = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-0.04f, 0.22f, moonHeightSin));

        Quaternion moonRot = Quaternion.Euler(moonElevationDeg, moonAzimuthYaw, 0f);
        Vector3 lightForward = moonRot * Vector3.forward; // hướng ánh sáng chiếu xuống
        Vector3 dirToMoon = -lightForward;                // hướng từ người chơi lên Mặt Trăng

        // Pha Mặt Trăng: 0 = Trăng non, 0.25 = Lưỡi liềm/Bán nguyệt, 0.5 = Trăng tròn, 0.75 = Trăng khuyết
        float lunarPhase = autoLunarPhaseByDay
            ? Mathf.Repeat((currentDay - 1 + 2.5f) / Mathf.Max(2, lunarCycleDays), 1f)
            : Mathf.Repeat(manualLunarPhase, 1f);
        float lunarIllum = 0.5f - 0.5f * Mathf.Cos(lunarPhase * Mathf.PI * 2f);
        float phaseLightScale = Mathf.Lerp(0.42f, 1.0f, lunarIllum);

        float moonClearMult = Mathf.Lerp(0.35f, 1f, weatherClearFactor);
        if (moonLight != null)
        {
            moonLight.transform.rotation = moonRot;
            moonLight.color = moonLightColor;
            float intensity = maxMoonLightIntensity * moonVisibility * moonClearMult * phaseLightScale;
            moonLight.intensity = intensity;
            moonLight.enabled = intensity > 0.01f;
        }

        // Đồng bộ hướng & cường độ ánh trăng cho Shader Nước biển / Hồ (phản chiếu dải sáng mặt trăng)
        PushWaterMoonGlobals(dirToMoon, moonLightColor, moonVisibility * moonClearMult * phaseLightScale, moonVisibility);

        // 3b. Đồng bộ Shader Bầu Trời Anime (Custom/AnimeSkyboxURP)
        bool activeAnimeSkybox = useCustomAnimeSkybox
            && RenderSettings.skybox != null
            && RenderSettings.skybox.shader != null
            && RenderSettings.skybox.shader.name == "Custom/AnimeSkyboxURP";

        EvaluateSkyTimeWeights(currentHour, out float dayW, out float sunsetW, out float nightW);
        Vector3 dirToSun = (sunLight != null && nightW < 0.85f)
            ? -sunLight.transform.forward
            : -(Quaternion.Euler(sunAngleDeg, -30f, 0f) * Vector3.forward);

        PushAnimeSkyboxGlobals(dirToSun, dirToMoon, dayW, sunsetW, nightW, lunarPhase, weatherClearFactor, moonVisibility);

        // Hòa màu sương mù ấm khi hoàng hôn/bình minh để chân trời hòa tan mượt mà
        if (!camUnderwater && activeAnimeSkybox && weather == WeatherType.Sunny && sunsetW > 0.01f)
        {
            Color sunsetFog = new Color(0.95f, 0.64f, 0.44f, 1f);
            RenderSettings.fogColor = Color.Lerp(RenderSettings.fogColor, sunsetFog, sunsetW * 0.72f);
            if (syncSkyboxGroundWithFog && RenderSettings.skybox.HasProperty("_GroundColor"))
                RenderSettings.skybox.SetColor("_GroundColor", RenderSettings.fogColor);
        }

        Vector3 anchorPos = cachedCam != null ? cachedCam.transform.position : Vector3.zero;
        if (moonVisualRoot != null)
        {
            bool showMoon = !activeAnimeSkybox && moonVisibility > 0.01f;
            if (moonVisualRoot.gameObject.activeSelf != showMoon)
                moonVisualRoot.gameObject.SetActive(showMoon);

            if (showMoon)
            {
                moonVisualRoot.position = anchorPos + dirToMoon * moonDistance;
                moonVisualRoot.LookAt(anchorPos);

                float alpha = moonVisibility * Mathf.Lerp(0.25f, 1f, weatherClearFactor);
                UpdateMoonVisualAlpha(alpha);
            }
        }

        // 4. Bầu trời sao legacy (tự ẩn khi dùng Custom/AnimeSkyboxURP tích hợp sẵn sao 3D & Ngân Hà)
        if (starfieldVFX != null)
        {
            starfieldVFX.transform.position = anchorPos;
            float starAlpha = Mathf.Clamp01((moonVisibility - 0.15f) / 0.85f) * weatherClearFactor;
            bool showStars = !activeAnimeSkybox && starAlpha > 0.02f;
            if (starfieldVFX.gameObject.activeSelf != showStars)
                starfieldVFX.gameObject.SetActive(showStars);

            if (showStars)
            {
                if (!starfieldVFX.isPlaying)
                    starfieldVFX.Play();
                UpdateStarAlpha(starAlpha);
            }
        }
    }

    private void SetNightSkyHidden()
    {
        if (moonLight != null)
        {
            moonLight.intensity = 0f;
            moonLight.enabled = false;
        }
        PushWaterMoonGlobals(Vector3.up, moonLightColor, 0f, 1f);
        if (moonVisualRoot != null && moonVisualRoot.gameObject.activeSelf)
            moonVisualRoot.gameObject.SetActive(false);
        if (starfieldVFX != null && starfieldVFX.gameObject.activeSelf)
            starfieldVFX.gameObject.SetActive(false);
    }

    private void CacheMaterials()
    {
        if (moonVisualRoot != null)
        {
            Transform disc = moonVisualRoot.Find("MoonDisc");
            if (disc != null && disc.TryGetComponent<Renderer>(out Renderer dr))
                moonDiscMat = dr.material;

            Transform halo = moonVisualRoot.Find("MoonHalo");
            if (halo != null && halo.TryGetComponent<Renderer>(out Renderer hr))
                moonHaloMat = hr.material;
        }

        if (starfieldVFX != null && starfieldVFX.TryGetComponent<ParticleSystemRenderer>(out ParticleSystemRenderer psr))
            starMat = psr.material;
    }

    private void UpdateMoonVisualAlpha(float alpha)
    {
        if (moonDiscMat == null && moonHaloMat == null)
            CacheMaterials();

        if (moonDiscMat != null)
        {
            Color c = new Color(1.0f, 0.96f, 0.82f, alpha);
            if (moonDiscMat.HasProperty("_BaseColor")) moonDiscMat.SetColor("_BaseColor", c);
            if (moonDiscMat.HasProperty("_Color")) moonDiscMat.SetColor("_Color", c);
        }

        if (moonHaloMat != null)
        {
            Color h = new Color(0.75f, 0.86f, 1.0f, alpha * 0.28f);
            if (moonHaloMat.HasProperty("_BaseColor")) moonHaloMat.SetColor("_BaseColor", h);
            if (moonHaloMat.HasProperty("_Color")) moonHaloMat.SetColor("_Color", h);
        }
    }

    private void UpdateStarAlpha(float alpha)
    {
        if (starMat == null)
            CacheMaterials();

        if (starMat != null)
        {
            Color c = starBaseColor;
            c.a = starBaseColor.a * alpha;
            if (starMat.HasProperty("_BaseColor")) starMat.SetColor("_BaseColor", c);
            if (starMat.HasProperty("_Color")) starMat.SetColor("_Color", c);
        }
    }
}
