using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class AnimeWindSetupTool
{
    private const string FoliageWindShaderName = "Custom/AnimeFoliageWindURP";

    [MenuItem("Tools/Anime Wind/Setup Wind For Grass, Trees & Palms")]
    public static void SetupWindForFoliage()
    {
        Shader windShader = Shader.Find(FoliageWindShaderName);
        if (windShader == null)
        {
            Debug.LogError($"[AnimeWindSetupTool] Shader '{FoliageWindShaderName}' not found.");
            return;
        }

        // 1. Grass Patches & Forest Grass (580+ instanced grass clumps)
        UpgradeGrassMaterial("Assets/Art/grass/Shader Graphs_GrassShader.mat", windShader);

        // 2. Anime Tree Leaves (100+ Forest & Farm trees using leaf.png alpha cutout)
        UpgradeAnimeLeafMaterial("Assets/Art/moitruong/Shader Graphs_Shader_LaAnime.mat", windShader, "Assets/Art/moitruong/leaf.png");

        // 3. Blockout Tree Leaves & Trellis Leaves
        UpgradeSimpleCanopyMaterial("Assets/Materials/Blockout/Mat_Blockout_TreeLeaf.mat", windShader, windStrength: 0.14f, flutterStrength: 0.055f);
        UpgradeSimpleCanopyMaterial("Assets/Materials/Mat_TrellisLeaf.mat", windShader, windStrength: 0.09f, flutterStrength: 0.045f);
        UpgradeSimpleCanopyMaterial("Assets/Materials/Mat_TrellisLeafBright.mat", windShader, windStrength: 0.09f, flutterStrength: 0.045f);

        // 4. Beach Palm Fronds (synced via Custom/AnimeBeachPropURP)
        Material palmLeafMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/BeachAnime/Mat_AnimePalmLeaf.mat");
        if (palmLeafMat != null)
        {
            if (palmLeafMat.HasProperty("_WindStrength")) palmLeafMat.SetFloat("_WindStrength", 0.15f);
            if (palmLeafMat.HasProperty("_WindSpeed")) palmLeafMat.SetFloat("_WindSpeed", 1.55f);
            EditorUtility.SetDirty(palmLeafMat);
        }

        // 5. Ensure SeasonWeatherManager has weather wind enabled & SeasonalVisualController has fresh Anime Spring palette
        SeasonWeatherManager swm = Object.FindAnyObjectByType<SeasonWeatherManager>(FindObjectsInactive.Include);
        if (swm != null)
        {
            swm.enableWeatherWind = true;
            EditorUtility.SetDirty(swm);
        }

        SeasonalVisualController svc = Object.FindAnyObjectByType<SeasonalVisualController>(FindObjectsInactive.Include);
        if (svc != null)
        {
            svc.springPalette.multiplyTint = new Color(0.96f, 1.06f, 0.96f, 1f);
            svc.springPalette.hueTarget = new Color(0.30f, 0.88f, 0.40f, 1f);
            svc.springPalette.hueBlend = 0.22f;
            EditorUtility.SetDirty(svc);
        }

        // Default calm breeze in Editor
        PreviewCalmBreeze();

        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        EditorSceneManager.SaveOpenScenes();
        Debug.Log("[AnimeWindSetupTool] Weather-driven Anime Wind applied to Grass, Tree Leaves, Trellis, and Palm Fronds!");
    }

    [MenuItem("Tools/Anime Wind/Preview Calm Breeze (Sunny)")]
    public static void PreviewCalmBreeze()
    {
        SeasonWeatherManager.PushGlobalWind(new Vector2(0.92f, 0.39f), strength: 0.85f, speed: 1.0f, gustIntensity: 0.30f, phase: (float)EditorApplication.timeSinceStartup);
        SceneView.RepaintAll();
    }

    [MenuItem("Tools/Anime Wind/Preview Rainy Gusts (2x Wind)")]
    public static void PreviewRainyGusts()
    {
        SeasonWeatherManager.PushGlobalWind(new Vector2(0.92f, 0.39f), strength: 2.15f, speed: 1.65f, gustIntensity: 0.72f, phase: (float)EditorApplication.timeSinceStartup * 1.6f);
        SceneView.RepaintAll();
    }

    [MenuItem("Tools/Anime Wind/Preview Storm Gale (3.5x Wind)")]
    public static void PreviewStormGale()
    {
        SeasonWeatherManager.PushGlobalWind(new Vector2(0.92f, 0.39f), strength: 3.55f, speed: 2.45f, gustIntensity: 1.0f, phase: (float)EditorApplication.timeSinceStartup * 2.4f);
        SceneView.RepaintAll();
    }

    private static void UpgradeGrassMaterial(string matPath, Shader windShader)
    {
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
        if (mat == null) return;

        mat.shader = windShader;
        mat.enableInstancing = true;

        mat.SetTexture("_BaseMap", null);
        mat.SetColor("_BaseColor", new Color(0.24f, 0.68f, 0.22f, 1f));
        mat.SetColor("_TipColor", new Color(0.64f, 0.92f, 0.30f, 1f));
        mat.SetFloat("_TipBlend", 0.72f);
        mat.SetColor("_ShadowColor", new Color(0.32f, 0.48f, 0.68f, 1f));
        mat.SetFloat("_AlphaClip", 0f);

        mat.SetFloat("_CelThreshold", 0.08f);
        mat.SetFloat("_CelSoftness", 0.18f);
        mat.SetColor("_TranslucencyColor", new Color(0.80f, 0.96f, 0.36f, 1f));
        mat.SetFloat("_TranslucencyStrength", 0.45f);
        mat.SetColor("_RimColor", new Color(1.0f, 0.97f, 0.72f, 1f));
        mat.SetFloat("_RimStrength", 0.28f);
        mat.SetFloat("_GustHighlight", 0.22f);

        // Mode 0: Grass root anchored strictly at Object Y = 0
        mat.SetFloat("_AnchorMode", 0f);
        mat.SetFloat("_AnchorHeight", 0.65f);
        mat.SetFloat("_BendPower", 1.55f);
        mat.SetFloat("_WindStrength", 0.17f);
        mat.SetFloat("_WindSpeed", 1.45f);
        mat.SetFloat("_FlutterStrength", 0.032f);
        mat.SetFloat("_FlutterFreq", 4.5f);
        mat.SetFloat("_GustScale", 0.12f);
        mat.SetFloat("_GustBoost", 0.88f);
        mat.SetFloat("_WeatherWindResponse", 1.0f);
        mat.SetFloat("_SnowReceiveScale", 0.62f);
        mat.SetFloat("_RainWetScale", 0.78f);

        EditorUtility.SetDirty(mat);
    }

    private static void UpgradeAnimeLeafMaterial(string matPath, Shader windShader, string fallbackLeafTexPath)
    {
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
        if (mat == null) return;

        Texture leafTex = null;
        if (mat.HasProperty("_leaf") && mat.GetTexture("_leaf") != null)
            leafTex = mat.GetTexture("_leaf");
        else if (mat.HasProperty("_BaseMap") && mat.GetTexture("_BaseMap") != null)
            leafTex = mat.GetTexture("_BaseMap");
        else
            leafTex = AssetDatabase.LoadAssetAtPath<Texture>(fallbackLeafTexPath);

        mat.shader = windShader;
        mat.enableInstancing = true;

        if (leafTex != null) mat.SetTexture("_BaseMap", leafTex);
        // leaf.png is a white-on-black silhouette mask -> use brightness as alpha cutout
        // Fresh, rich Studio Ghibli / Anime emerald foliage palette with smooth 3-tone spherical canopy shading!
        mat.SetColor("_BaseColor", new Color(0.14f, 0.64f, 0.22f, 1f));
        mat.SetColor("_TipColor", new Color(0.46f, 0.86f, 0.22f, 1f));
        mat.SetFloat("_TipBlend", 0.42f);
        mat.SetColor("_ShadowColor", new Color(0.32f, 0.62f, 0.60f, 1f));
        mat.SetFloat("_AlphaClip", 1f);
        mat.SetFloat("_UseLumaAsAlpha", 1f);
        mat.SetFloat("_Cutoff", 0.42f);

        mat.SetFloat("_CelThreshold", 0.22f);
        mat.SetFloat("_CelSoftness", 0.20f);
        mat.SetFloat("_CanopySmoothNormal", 0.88f);
        mat.SetColor("_TranslucencyColor", new Color(0.54f, 0.92f, 0.32f, 1f));
        mat.SetFloat("_TranslucencyStrength", 0.36f);
        mat.SetColor("_RimColor", new Color(0.92f, 0.98f, 0.62f, 1f));
        mat.SetFloat("_RimStrength", 0.28f);
        mat.SetFloat("_GustHighlight", 0.14f);

        // Mode 1: Tree canopy gentle branch sway + lively individual leaf flutter
        mat.SetFloat("_AnchorMode", 1f);
        mat.SetFloat("_AnchorHeight", 1.0f);
        mat.SetFloat("_BendPower", 1.2f);
        mat.SetFloat("_WindStrength", 0.13f);
        mat.SetFloat("_WindSpeed", 1.25f);
        mat.SetFloat("_FlutterStrength", 0.068f);
        mat.SetFloat("_FlutterFreq", 4.6f);
        mat.SetFloat("_GustScale", 0.085f);
        mat.SetFloat("_GustBoost", 0.85f);
        mat.SetFloat("_WeatherWindResponse", 1.0f);
        mat.SetFloat("_SnowReceiveScale", 0.52f);
        mat.SetFloat("_RainWetScale", 0.70f);

        EditorUtility.SetDirty(mat);
    }

    private static void UpgradeSimpleCanopyMaterial(string matPath, Shader windShader, float windStrength, float flutterStrength)
    {
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
        if (mat == null) return;

        Color preservedColor = new Color(0.26f, 0.68f, 0.20f, 1f);
        if (mat.HasProperty("_BaseColor")) preservedColor = mat.GetColor("_BaseColor");
        else if (mat.HasProperty("_Color")) preservedColor = mat.GetColor("_Color");

        Texture preservedTex = null;
        if (mat.HasProperty("_BaseMap") && mat.GetTexture("_BaseMap") != null)
            preservedTex = mat.GetTexture("_BaseMap");

        mat.shader = windShader;
        mat.enableInstancing = true;

        if (preservedTex != null) mat.SetTexture("_BaseMap", preservedTex);
        mat.SetColor("_BaseColor", preservedColor);
        mat.SetColor("_TipColor", Color.Lerp(preservedColor, new Color(0.75f, 0.96f, 0.36f, 1f), 0.35f));
        mat.SetFloat("_TipBlend", 0.45f);
        mat.SetColor("_ShadowColor", new Color(0.34f, 0.48f, 0.68f, 1f));
        mat.SetFloat("_AlphaClip", preservedTex != null ? 1f : 0f);
        mat.SetFloat("_Cutoff", 0.42f);

        mat.SetFloat("_AnchorMode", 1f);
        mat.SetFloat("_WindStrength", windStrength);
        mat.SetFloat("_WindSpeed", 1.30f);
        mat.SetFloat("_FlutterStrength", flutterStrength);
        mat.SetFloat("_FlutterFreq", 4.4f);
        mat.SetFloat("_GustScale", 0.10f);
        mat.SetFloat("_GustBoost", 0.80f);
        mat.SetFloat("_WeatherWindResponse", 1.0f);
        mat.SetFloat("_SnowReceiveScale", 0.55f);
        mat.SetFloat("_RainWetScale", 0.72f);

        EditorUtility.SetDirty(mat);
    }
}
