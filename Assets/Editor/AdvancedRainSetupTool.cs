using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

public static class AdvancedRainSetupTool
{
    private const string RainParticleShaderName = "Custom/AnimeRainParticleURP";
    private const string ScreenDropsShaderName = "Custom/ScreenRaindropsURP";
    private const string WeatherMatFolder = "Assets/Materials/Weather";
    private const string ScreenDropsMatPath = WeatherMatFolder + "/Mat_ScreenRaindrops.mat";
    private const string FeatureName = "ScreenRaindropsFeature";

    [MenuItem("Tools/Advanced Rain/Setup Full Rain System")]
    public static void SetupFullRainSystem()
    {
        Shader particleShader = Shader.Find(RainParticleShaderName);
        Shader screenDropsShader = Shader.Find(ScreenDropsShaderName);

        if (particleShader == null)
        {
            Debug.LogError($"[AdvancedRainSetupTool] Shader '{RainParticleShaderName}' not found.");
            return;
        }
        if (screenDropsShader == null)
        {
            Debug.LogError($"[AdvancedRainSetupTool] Shader '{ScreenDropsShaderName}' not found.");
            return;
        }

        EnsureFolder("Assets/Materials");
        EnsureFolder(WeatherMatFolder);

        // 1. Create / configure Screen Raindrops material
        Material screenDropsMat = GetOrCreateMaterial(ScreenDropsMatPath, screenDropsShader);
        screenDropsMat.SetFloat("_MaxRefraction", 0.028f);
        screenDropsMat.SetFloat("_DropDensity", 5.2f);
        screenDropsMat.SetFloat("_DropSpeed", 0.55f);
        screenDropsMat.SetFloat("_EdgeFocus", 0.72f);
        screenDropsMat.SetFloat("_SpecHighlight", 0.45f);
        screenDropsMat.SetColor("_RainTint", new Color(0.76f, 0.85f, 0.96f, 1f));
        screenDropsMat.SetFloat("_VignetteStrength", 0.10f);
        EditorUtility.SetDirty(screenDropsMat);

        // 2. Wire native URP 17 FullScreenPassRendererFeature into PC_Renderer & Mobile_Renderer
        AttachOrUpdateFullScreenFeature("Assets/Settings/PC_Renderer.asset", screenDropsMat);
        AttachOrUpdateFullScreenFeature("Assets/Settings/Mobile_Renderer.asset", screenDropsMat);

        // 3. Upgrade existing Rain, Storm & Snow particle materials + create Splash & Curtain presets
        ConfigureRainParticleMaterial(WeatherMatFolder + "/Mat_RainVFX.mat", particleShader,
            mode: 0f, baseColor: new Color(0.82f, 0.92f, 1f, 0.62f), softFade: 0.55f, nearFade: 1.5f);
        ConfigureRainParticleMaterial(WeatherMatFolder + "/Mat_StormVFX.mat", particleShader,
            mode: 0f, baseColor: new Color(0.76f, 0.88f, 1f, 0.72f), softFade: 0.55f, nearFade: 1.5f);
        ConfigureRainParticleMaterial(WeatherMatFolder + "/Mat_SnowVFX.mat", particleShader,
            mode: 4f, baseColor: new Color(0.95f, 0.98f, 1f, 0.90f), softFade: 0.35f, nearFade: 1.2f);
        ConfigureRainParticleMaterial(WeatherMatFolder + "/Mat_RainSplash_Anime.mat", particleShader,
            mode: 1f, baseColor: new Color(0.84f, 0.93f, 1f, 0.62f), softFade: 0.14f, nearFade: 0.5f);
        ConfigureRainParticleMaterial(WeatherMatFolder + "/Mat_RainCurtain_Anime.mat", particleShader,
            mode: 2f, baseColor: new Color(0.72f, 0.82f, 0.94f, 0.30f), softFade: 2.2f, nearFade: 14.0f);

        // Sync indoor shelter collider & shader bounds in scene
        SeasonWeatherManager.SyncIndoorShelterBoxes();

        // 4. Enable cinematic rain toggles on SeasonWeatherManager in active scene
        SeasonWeatherManager swm = Object.FindAnyObjectByType<SeasonWeatherManager>(FindObjectsInactive.Include);
        if (swm != null)
        {
            swm.enableWetSurfacesAndRipples = true;
            swm.enableScreenRaindrops = true;
            EditorUtility.SetDirty(swm);
        }

        // Default clean dry sunny state before saving
        PreviewClearSunny();

        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        EditorSceneManager.SaveOpenScenes();
        Debug.Log("[AdvancedRainSetupTool] Full Rain & Storm system setup complete and scene saved!");
    }

    [MenuItem("Tools/Advanced Rain/Preview Clear Sunny")]
    public static void PreviewClearSunny()
    {
        SeasonWeatherManager.PushGlobalRainGlobals(0f, 0f, 0f);
        SeasonalVisualController.PushGlobalSnowCoverage(0f, 0f);
        AnimeSkyboxSetupTool.PreviewDay();
        SceneView.RepaintAll();
    }

    [MenuItem("Tools/Advanced Rain/Preview Gentle Rain (Wet Puddles + Ripples)")]
    public static void PreviewGentleRain()
    {
        ApplyRainPreview(
            wetness: 0.88f,
            rainIntensity: 0.82f,
            screenDrops: 0.55f,
            weatherClear: 0.28f,
            sunIntensity: 0.62f,
            sunColor: new Color(0.72f, 0.80f, 0.92f, 1f),
            ambientColor: new Color(0.32f, 0.39f, 0.49f, 1f),
            fogColor: new Color(0.46f, 0.53f, 0.62f, 1f),
            fogDensity: 0.011f
        );
    }

    [MenuItem("Tools/Advanced Rain/Preview Heavy Storm (Dark Sky + Puddles + Lens Drops)")]
    public static void PreviewHeavyStorm()
    {
        ApplyRainPreview(
            wetness: 1.0f,
            rainIntensity: 1.0f,
            screenDrops: 0.95f,
            weatherClear: 0.12f,
            sunIntensity: 0.44f,
            sunColor: new Color(0.55f, 0.64f, 0.80f, 1f),
            ambientColor: new Color(0.22f, 0.28f, 0.38f, 1f),
            fogColor: new Color(0.30f, 0.36f, 0.45f, 1f),
            fogDensity: 0.015f
        );
    }

    private static void ApplyRainPreview(
        float wetness, float rainIntensity, float screenDrops, float weatherClear,
        float sunIntensity, Color sunColor, Color ambientColor, Color fogColor, float fogDensity)
    {
        SeasonWeatherManager.SyncIndoorShelterBoxes();
        SeasonalVisualController.PushGlobalSnowCoverage(0f, 0f);
        SeasonWeatherManager.PushGlobalRainGlobals(wetness, rainIntensity, screenDrops);

        Light sun = GameObject.Find("Directional Light")?.GetComponent<Light>();
        if (sun != null)
        {
            sun.transform.rotation = Quaternion.Euler(40f, -30f, 0f);
            sun.color = sunColor;
            sun.intensity = sunIntensity;
        }

        RenderSettings.ambientLight = ambientColor;
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = fogColor;
        RenderSettings.fogDensity = fogDensity;

        if (RenderSettings.skybox != null && RenderSettings.skybox.HasProperty("_GroundColor"))
            RenderSettings.skybox.SetColor("_GroundColor", fogColor);

        Vector3 dirToSun = sun != null ? -sun.transform.forward : new Vector3(0.3f, 0.7f, 0.5f).normalized;
        Vector3 dirToMoon = new Vector3(0.16f, 0.41f, -0.90f).normalized;
        NightSkyAndHorizonController.PushAnimeSkyboxGlobals(dirToSun, dirToMoon, 1f, 0f, 0f, 0.24f, weatherClear, 0f);
        NightSkyAndHorizonController.PushWaterMoonGlobals(dirToMoon, new Color(0.7f, 0.84f, 1f, 1f), 0f, 0f);

        Material cloudMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Shaders/Mat_AnimeCloud.mat");
        if (cloudMat != null && cloudMat.HasProperty("_CloudColor"))
            cloudMat.SetColor("_CloudColor", Color.Lerp(new Color(0.35f, 0.40f, 0.48f, 1f), new Color(0.55f, 0.60f, 0.68f, 1f), weatherClear));

        DynamicGI.UpdateEnvironment();
        SceneView.RepaintAll();
    }

    private static void AttachOrUpdateFullScreenFeature(string rendererAssetPath, Material passMaterial)
    {
        UniversalRendererData rendererData = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(rendererAssetPath);
        if (rendererData == null) return;

        FullScreenPassRendererFeature existing = null;
        foreach (ScriptableRendererFeature f in rendererData.rendererFeatures)
        {
            if (f is FullScreenPassRendererFeature fs && fs.name == FeatureName)
            {
                existing = fs;
                break;
            }
        }

        if (existing == null)
        {
            existing = ScriptableObject.CreateInstance<FullScreenPassRendererFeature>();
            existing.name = FeatureName;
            AssetDatabase.AddObjectToAsset(existing, rendererData);

            SerializedObject so = new SerializedObject(rendererData);
            SerializedProperty featuresProp = so.FindProperty("m_RendererFeatures");
            SerializedProperty mapProp = so.FindProperty("m_RendererFeatureMap");

            int newIdx = featuresProp.arraySize;
            featuresProp.InsertArrayElementAtIndex(newIdx);
            featuresProp.GetArrayElementAtIndex(newIdx).objectReferenceValue = existing;

            if (mapProp != null)
            {
                mapProp.InsertArrayElementAtIndex(newIdx);
                AssetDatabase.TryGetGUIDAndLocalFileIdentifier(existing, out _, out long localId);
                mapProp.GetArrayElementAtIndex(newIdx).longValue = localId;
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            Debug.Log($"[AdvancedRainSetupTool] Attached {FeatureName} to {rendererAssetPath}.");
        }

        existing.injectionPoint = FullScreenPassRendererFeature.InjectionPoint.AfterRenderingPostProcessing;
        existing.fetchColorBuffer = true;
        existing.requirements = ScriptableRenderPassInput.None;
        existing.passMaterial = passMaterial;
        existing.SetActive(true);

        EditorUtility.SetDirty(existing);
        EditorUtility.SetDirty(rendererData);
    }

    private static void ConfigureRainParticleMaterial(string path, Shader shader, float mode, Color baseColor, float softFade, float nearFade)
    {
        Material mat = GetOrCreateMaterial(path, shader);
        mat.SetColor("_BaseColor", baseColor);
        mat.SetColor("_HighlightColor", new Color(0.94f, 0.98f, 1f, 1f));
        mat.SetFloat("_Mode", mode);
        mat.SetFloat("_SoftParticlesFade", softFade);
        mat.SetFloat("_NearCameraFade", nearFade);
        if (mode > 1.5f)
            mat.SetVector("_CurtainTiling", new Vector4(7.0f, 1.4f, 0.32f, 3.8f));
        EditorUtility.SetDirty(mat);
    }

    private static Material GetOrCreateMaterial(string path, Shader shader)
    {
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, path);
        }
        else if (mat.shader != shader)
        {
            mat.shader = shader;
        }
        return mat;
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
