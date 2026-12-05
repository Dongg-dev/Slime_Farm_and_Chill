using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class AnimeSkyboxSetupTool
{
    private const string ShaderName = "Custom/AnimeSkyboxURP";
    private const string SkyMatFolder = "Assets/Materials/Sky";
    private const string SkyMatPath = SkyMatFolder + "/Mat_AnimeSkybox.mat";

    [MenuItem("Tools/Anime Skybox/Setup & Apply Anime Skybox")]
    public static void SetupAndApplyAnimeSkybox()
    {
        Shader skyShader = Shader.Find(ShaderName);
        if (skyShader == null)
        {
            Debug.LogError($"[AnimeSkyboxSetupTool] Shader '{ShaderName}' not found. Check Assets/Shaders/AnimeSkybox.shader for compile errors.");
            return;
        }

        EnsureFolder("Assets/Materials");
        EnsureFolder(SkyMatFolder);

        Material skyMat = AssetDatabase.LoadAssetAtPath<Material>(SkyMatPath);
        if (skyMat == null)
        {
            skyMat = new Material(skyShader);
            AssetDatabase.CreateAsset(skyMat, SkyMatPath);
        }
        else if (skyMat.shader != skyShader)
        {
            skyMat.shader = skyShader;
        }

        ConfigureAnimePalette(skyMat);

        // Apply as active Scene Skybox
        RenderSettings.skybox = skyMat;
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;

        // Wire into SeasonWeatherManager & TimeManager so Play Mode uses the new Anime Skybox
        SeasonWeatherManager swm = Object.FindAnyObjectByType<SeasonWeatherManager>(FindObjectsInactive.Include);
        if (swm != null)
        {
            swm.skyboxMaterial = skyMat;
            EditorUtility.SetDirty(swm);
        }

        TimeManager tm = Object.FindAnyObjectByType<TimeManager>(FindObjectsInactive.Include);
        if (tm != null)
        {
            tm.skyboxMaterial = skyMat;
            EditorUtility.SetDirty(tm);
        }

        NightSkyAndHorizonController nshc = Object.FindAnyObjectByType<NightSkyAndHorizonController>(FindObjectsInactive.Include);
        if (nshc != null)
        {
            nshc.useCustomAnimeSkybox = true;
            if (nshc.sunLight == null)
                nshc.sunLight = GameObject.Find("Directional Light")?.GetComponent<Light>();
            EditorUtility.SetDirty(nshc);
        }

        // Hide redundant legacy billboard Moon & particle Starfield in Edit Mode (Skybox now renders them crisply)
        GameObject legacyMoon = GameObject.Find("NightSkyRig/MoonVisualRoot");
        if (legacyMoon != null && legacyMoon.activeSelf)
        {
            legacyMoon.SetActive(false);
            EditorUtility.SetDirty(legacyMoon);
        }

        GameObject legacyStars = GameObject.Find("NightSkyRig/StarfieldVFX");
        if (legacyStars != null && legacyStars.activeSelf)
        {
            legacyStars.SetActive(false);
            EditorUtility.SetDirty(legacyStars);
        }

        // Default clean Daylight preview before saving
        ApplyPreviewState(
            sunRot: Quaternion.Euler(46f, -30f, 0f),
            sunColor: new Color(1.0f, 0.96f, 0.88f, 1f),
            sunIntensity: 1.25f,
            moonRot: Quaternion.Euler(158f, 170f, 0f),
            moonColor: new Color(0.70f, 0.84f, 1.0f, 1f),
            moonLightIntensity: 0f,
            waterMoonStrength: 0f,
            dayW: 1f, sunsetW: 0f, nightW: 0f,
            moonPhase: 0.24f,
            moonVis: 0f,
            ambientColor: new Color(0.55f, 0.64f, 0.76f, 1f),
            fogColor: new Color(0.74f, 0.86f, 0.96f, 1f),
            fogDensity: 0.0038f
        );

        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        EditorSceneManager.SaveOpenScenes();
        Debug.Log("[AnimeSkyboxSetupTool] Anime Skybox applied and scene saved!");
    }

    [MenuItem("Tools/Anime Skybox/Preview Day (12:00)")]
    public static void PreviewDay()
    {
        ApplyPreviewState(
            sunRot: Quaternion.Euler(46f, -30f, 0f),
            sunColor: new Color(1.0f, 0.96f, 0.88f, 1f),
            sunIntensity: 1.25f,
            moonRot: Quaternion.Euler(158f, 170f, 0f),
            moonColor: new Color(0.70f, 0.84f, 1.0f, 1f),
            moonLightIntensity: 0f,
            waterMoonStrength: 0f,
            dayW: 1f, sunsetW: 0f, nightW: 0f,
            moonPhase: 0.24f,
            moonVis: 0f,
            ambientColor: new Color(0.55f, 0.64f, 0.76f, 1f),
            fogColor: new Color(0.74f, 0.86f, 0.96f, 1f),
            fogDensity: 0.0038f
        );
    }

    [MenuItem("Tools/Anime Skybox/Preview Anime Sunset (17:50)")]
    public static void PreviewAnimeSunset()
    {
        // Sun descending gracefully over the Southern-West Ocean horizon so both sky & water glow golden-rose!
        ApplyPreviewState(
            sunRot: Quaternion.Euler(169f, 162f, 0f), // dirToSun points South-West at ~11 deg above ocean horizon
            sunColor: new Color(1.0f, 0.62f, 0.34f, 1f),
            sunIntensity: 0.92f,
            moonRot: Quaternion.Euler(142f, 215f, 0f),
            moonColor: new Color(0.84f, 0.88f, 1.0f, 1f),
            moonLightIntensity: 0.06f,
            waterMoonStrength: 0.08f,
            dayW: 0.06f, sunsetW: 0.86f, nightW: 0.08f,
            moonPhase: 0.24f,
            moonVis: 0.45f,
            ambientColor: new Color(0.46f, 0.32f, 0.42f, 1f),
            fogColor: new Color(0.95f, 0.64f, 0.44f, 1f),
            fogDensity: 0.0040f
        );
    }

    [MenuItem("Tools/Anime Skybox/Preview Crescent Moon Night")]
    public static void PreviewCrescentMoonNight()
    {
        ApplyNightMoonPreview(moonPhase: 0.17f, moonIntensityMult: 0.68f);
    }

    [MenuItem("Tools/Anime Skybox/Preview Full Moon Night")]
    public static void PreviewFullMoonNight()
    {
        ApplyNightMoonPreview(moonPhase: 0.50f, moonIntensityMult: 1.0f);
    }

    [MenuItem("Tools/Anime Skybox/Preview Waning Crescent Night")]
    public static void PreviewWaningCrescentNight()
    {
        ApplyNightMoonPreview(moonPhase: 0.82f, moonIntensityMult: 0.64f);
    }

    private static void ApplyNightMoonPreview(float moonPhase, float moonIntensityMult)
    {
        // Moon placed ~22 deg above the Southern Ocean horizon (-Z) so it hangs framed above the Wooden Pier & reflects across the waves!
        ApplyPreviewState(
            sunRot: Quaternion.Euler(-22f, -30f, 0f),
            sunColor: new Color(0.18f, 0.28f, 0.52f, 1f),
            sunIntensity: 0.20f,
            moonRot: Quaternion.Euler(158f, 174f, 0f),
            moonColor: new Color(0.72f, 0.86f, 1.0f, 1f),
            moonLightIntensity: 0.50f * moonIntensityMult,
            waterMoonStrength: 1.0f * moonIntensityMult,
            dayW: 0f, sunsetW: 0f, nightW: 1f,
            moonPhase: moonPhase,
            moonVis: 1f,
            ambientColor: new Color(0.10f, 0.16f, 0.28f, 1f),
            fogColor: new Color(0.08f, 0.13f, 0.25f, 1f),
            fogDensity: 0.0042f
        );
    }

    private static void ApplyPreviewState(
        Quaternion sunRot, Color sunColor, float sunIntensity,
        Quaternion moonRot, Color moonColor, float moonLightIntensity, float waterMoonStrength,
        float dayW, float sunsetW, float nightW,
        float moonPhase, float moonVis,
        Color ambientColor, Color fogColor, float fogDensity)
    {
        Light sun = GameObject.Find("Directional Light")?.GetComponent<Light>();
        Light moon = GameObject.Find("NightSkyRig/MoonLight")?.GetComponent<Light>();

        if (sun != null)
        {
            sun.transform.rotation = sunRot;
            sun.color = sunColor;
            sun.intensity = sunIntensity;
        }

        if (moon != null)
        {
            moon.transform.rotation = moonRot;
            moon.color = moonColor;
            moon.intensity = moonLightIntensity;
            moon.enabled = moonLightIntensity > 0.01f;
        }

        Vector3 dirToSun = -(sunRot * Vector3.forward);
        Vector3 dirToMoon = -(moonRot * Vector3.forward);

        RenderSettings.ambientLight = ambientColor;
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = fogColor;
        RenderSettings.fogDensity = fogDensity;

        if (RenderSettings.skybox != null)
        {
            if (RenderSettings.skybox.HasProperty("_GroundColor"))
                RenderSettings.skybox.SetColor("_GroundColor", fogColor);
            if (RenderSettings.skybox.HasProperty("_MoonPhase"))
                RenderSettings.skybox.SetFloat("_MoonPhase", moonPhase);
        }

        // Sync 3D Anime Cloud material color so night previews stay crisp & starry (matches runtime SeasonWeatherManager)
        Material cloudMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Shaders/Mat_AnimeCloud.mat");
        if (cloudMat != null && cloudMat.HasProperty("_CloudColor"))
        {
            Color dayCloud = new Color(1.0f, 0.94f, 0.88f, 1.0f);
            Color sunsetCloud = new Color(1.0f, 0.68f, 0.50f, 1.0f);
            Color nightCloud = new Color(0.08f, 0.13f, 0.24f, 0.28f);
            Color targetCloud = dayCloud * dayW + sunsetCloud * sunsetW + nightCloud * nightW;
            cloudMat.SetColor("_CloudColor", targetCloud);
        }

        NightSkyAndHorizonController.PushAnimeSkyboxGlobals(dirToSun, dirToMoon, dayW, sunsetW, nightW, moonPhase, 1.0f, moonVis);
        NightSkyAndHorizonController.PushWaterMoonGlobals(dirToMoon, moonColor, waterMoonStrength, nightW);

        DynamicGI.UpdateEnvironment();
        SceneView.RepaintAll();
    }

    private static void ConfigureAnimePalette(Material mat)
    {
        // Day (crisp azure Makoto Shinkai sky)
        mat.SetColor("_DayZenithColor", new Color(0.09f, 0.39f, 0.84f, 1f));
        mat.SetColor("_DayMidColor", new Color(0.30f, 0.66f, 0.96f, 1f));
        mat.SetColor("_DayHorizonColor", new Color(0.76f, 0.91f, 0.99f, 1f));

        // Sunset / Dawn (indigo-violet zenith -> coral-rose mid -> golden-apricot horizon)
        mat.SetColor("_SunsetZenithColor", new Color(0.13f, 0.16f, 0.44f, 1f));
        mat.SetColor("_SunsetMidColor", new Color(0.86f, 0.38f, 0.50f, 1f));
        mat.SetColor("_SunsetHorizonColor", new Color(1.00f, 0.68f, 0.36f, 1f));
        mat.SetColor("_SunsetSunSideGlow", new Color(1.00f, 0.54f, 0.24f, 1f));
        mat.SetFloat("_SunsetGlowStrength", 0.82f);

        // Night (deep velvet indigo -> starry navy -> cool misty horizon)
        mat.SetColor("_NightZenithColor", new Color(0.015f, 0.032f, 0.11f, 1f));
        mat.SetColor("_NightMidColor", new Color(0.048f, 0.095f, 0.24f, 1f));
        mat.SetColor("_NightHorizonColor", new Color(0.10f, 0.17f, 0.32f, 1f));

        mat.SetFloat("_MidBandHeight", 0.28f);
        mat.SetFloat("_ZenithCurve", 0.85f);

        // Sun
        mat.SetColor("_SunColor", new Color(1.0f, 0.97f, 0.88f, 1f));
        mat.SetColor("_SunHaloColor", new Color(1.0f, 0.78f, 0.46f, 1f));
        mat.SetFloat("_SunRadius", 0.036f);
        mat.SetFloat("_SunSoftness", 0.008f);
        mat.SetFloat("_SunHaloIntensity", 1.30f);
        mat.SetFloat("_SunHaloPower", 22.0f);
        mat.SetFloat("_SunCoreIntensity", 2.4f);

        // Moon with crisp spherical lunar phases
        mat.SetColor("_MoonBrightColor", new Color(1.0f, 0.97f, 0.88f, 1f));
        mat.SetColor("_MoonCraterColor", new Color(0.76f, 0.82f, 0.92f, 1f));
        mat.SetColor("_MoonEarthshineColor", new Color(0.06f, 0.10f, 0.20f, 1f));
        mat.SetColor("_MoonHaloColor", new Color(0.64f, 0.80f, 1.0f, 1f));
        mat.SetFloat("_MoonRadius", 0.062f);
        mat.SetFloat("_MoonSoftness", 0.003f);
        mat.SetFloat("_MoonPhase", 0.18f);
        mat.SetFloat("_MoonPhaseSoftness", 0.06f);
        mat.SetFloat("_MoonBrightness", 2.5f);
        mat.SetFloat("_MoonHaloIntensity", 0.92f);
        mat.SetFloat("_MoonHaloPower", 24.0f);
        mat.SetFloat("_MoonCraterStrength", 0.36f);
        mat.SetVector("_MoonFallbackDir", new Vector4(0.10f, 0.38f, -0.92f, 0f));

        // Twinkling 3D Starfield & Anime Milky Way
        mat.SetFloat("_StarIntensity", 1.85f);
        mat.SetFloat("_StarDensity", 112.0f);
        mat.SetFloat("_StarTwinkleSpeed", 2.6f);
        mat.SetFloat("_StarThreshold", 0.84f);
        mat.SetFloat("_StarHorizonFade", 0.16f);

        mat.SetColor("_MilkyWayColorA", new Color(0.28f, 0.46f, 0.86f, 1f));
        mat.SetColor("_MilkyWayColorB", new Color(0.56f, 0.42f, 0.82f, 1f));
        mat.SetFloat("_MilkyWayIntensity", 0.52f);
        mat.SetFloat("_MilkyWayWidth", 0.32f);

        // Subtle high-altitude anime wispy clouds
        mat.SetFloat("_CirrusStrength", 0.24f);
        mat.SetFloat("_CirrusScale", 2.1f);
        mat.SetFloat("_CirrusSpeed", 0.015f);

        // Horizon fog dissolution
        mat.SetColor("_GroundColor", new Color(0.74f, 0.86f, 0.96f, 1f));
        mat.SetFloat("_HorizonFogHeight", 0.19f);
        mat.SetFloat("_HorizonFogStrength", 0.92f);
        mat.SetFloat("_HorizonFogCurve", 2.1f);
        mat.SetFloat("_UseUnityFogColor", 0.85f);

        mat.SetColor("_OvercastTint", new Color(0.48f, 0.54f, 0.62f, 1f));
        mat.SetFloat("_OvercastAmount", 0f);

        EditorUtility.SetDirty(mat);
    }

    private static void EnsureFolder(string folderPath)
    {
        if (AssetDatabase.IsValidFolder(folderPath))
            return;

        string parent = Path.GetDirectoryName(folderPath)?.Replace("\\", "/");
        string name = Path.GetFileName(folderPath);
        if (!string.IsNullOrEmpty(parent) && !AssetDatabase.IsValidFolder(parent))
            EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, name);
    }
}
