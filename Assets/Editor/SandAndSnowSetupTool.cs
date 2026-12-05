using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class SandAndSnowSetupTool
{
    private const string ShaderName = "Custom/SparklingSandAndSnowURP";
    private const string TerrainSnowShaderName = "Custom/ForestTerrainSnowURP";
    private const string TerrainMatFolder = "Assets/Materials/Terrain";
    private const string BeachSandMatPath = TerrainMatFolder + "/Mat_SparklingBeachSand.mat";
    private const string CoastalRockMatPath = TerrainMatFolder + "/Mat_CoastalRock_Snow.mat";
    private const string ForestTerrainMatPath = TerrainMatFolder + "/Mat_ForestTerrainSnow.mat";

    [MenuItem("Tools/Sand & Snow/Setup Sparkling Sand & Winter Snow")]
    public static void SetupSparklingSandAndSnow()
    {
        Shader shader = Shader.Find(ShaderName);
        if (shader == null)
        {
            Debug.LogError($"[SandAndSnowSetupTool] Shader '{ShaderName}' not found. Check Assets/Shaders/SparklingSandAndSnow.shader for compile errors.");
            return;
        }

        EnsureFolder("Assets/Materials");
        EnsureFolder(TerrainMatFolder);

        // 1. Upgrade BeachSandTerrain with Sparkling Sunlit Sand + Wet Shoreline + Light Winter Frost
        SetupBeachSand(shader);

        // 1b. Upgrade Unity Terrains (e.g. ForestTerrain_250x151) with Snow-Accumulating URP Terrain Shader
        SetupForestTerrains();

        // 2. Upgrade CoastalRocks & BeachEndCliffs with top-face snow accumulation
        SetupCoastalRocks(shader);

        // 3. Upgrade Roofs (thick cozy snow on top faces, clean eaves underneath)
        UpgradeExistingMaterial("Assets/Materials/Blockout/Mat_Blockout_HouseRoof.mat", shader,
            snowReceive: 1.15f, slopeThreshold: 0.34f, edgeSoftness: 0.14f, noiseScale: 0.36f, noiseStrength: 0.22f,
            displacement: 0.035f, snowSparkle: 2.6f, smoothness: 0.18f);
        UpgradeExistingMaterial("Assets/Materials/Blockout/Mat_Blockout_StallBlue.mat", shader,
            snowReceive: 1.05f, slopeThreshold: 0.38f, edgeSoftness: 0.14f, noiseScale: 0.42f, noiseStrength: 0.20f,
            displacement: 0.025f, snowSparkle: 2.4f, smoothness: 0.20f);
        UpgradeExistingMaterial("Assets/Materials/Blockout/Mat_Blockout_StallGreen.mat", shader,
            snowReceive: 1.05f, slopeThreshold: 0.38f, edgeSoftness: 0.14f, noiseScale: 0.42f, noiseStrength: 0.20f,
            displacement: 0.025f, snowSparkle: 2.4f, smoothness: 0.20f);
        UpgradeExistingMaterial("Assets/Materials/Blockout/Mat_Blockout_StallOrange.mat", shader,
            snowReceive: 1.05f, slopeThreshold: 0.38f, edgeSoftness: 0.14f, noiseScale: 0.42f, noiseStrength: 0.20f,
            displacement: 0.025f, snowSparkle: 2.4f, smoothness: 0.20f);

        // 4. Upgrade Outdoor Ground, Paths & Distant Horizon Hills/Mountains
        UpgradeExistingMaterial("Assets/Materials/Blockout/Mat_Blockout_Grass.mat", shader,
            snowReceive: 1.05f, slopeThreshold: 0.45f, edgeSoftness: 0.16f, noiseScale: 0.16f, noiseStrength: 0.26f,
            displacement: 0.0f, snowSparkle: 2.2f, smoothness: 0.12f);
        UpgradeExistingMaterial("Assets/Materials/Blockout/Mat_Blockout_Path.mat", shader,
            snowReceive: 0.78f, slopeThreshold: 0.50f, edgeSoftness: 0.18f, noiseScale: 0.24f, noiseStrength: 0.30f,
            displacement: 0.0f, snowSparkle: 2.0f, smoothness: 0.15f);
        UpgradeExistingMaterial("Assets/Materials/Mat_PathCobble.mat", shader,
            snowReceive: 0.75f, slopeThreshold: 0.50f, edgeSoftness: 0.18f, noiseScale: 0.30f, noiseStrength: 0.28f,
            displacement: 0.0f, snowSparkle: 2.0f, smoothness: 0.18f);
        UpgradeExistingMaterial("Assets/Materials/Sky/Mat_DistantLandSkirt.mat", shader,
            snowReceive: 1.0f, slopeThreshold: 0.45f, edgeSoftness: 0.16f, noiseScale: 0.05f, noiseStrength: 0.22f,
            displacement: 0.0f, snowSparkle: 0.6f, smoothness: 0.10f);
        UpgradeExistingMaterial("Assets/Materials/Sky/Mat_DistantMountain.mat", shader,
            snowReceive: 1.05f, slopeThreshold: 0.38f, edgeSoftness: 0.18f, noiseScale: 0.04f, noiseStrength: 0.25f,
            displacement: 0.0f, snowSparkle: 0.5f, smoothness: 0.10f);

        // 5. Upgrade Outdoor Rocks & Stone Walls (skip underground cave materials)
        UpgradeExistingMaterial("Assets/Materials/Blockout/Mat_Blockout_Stone.mat", shader,
            snowReceive: 1.05f, slopeThreshold: 0.46f, edgeSoftness: 0.14f, noiseScale: 0.32f, noiseStrength: 0.24f,
            displacement: 0.02f, snowSparkle: 2.4f, smoothness: 0.22f);
        UpgradeExistingMaterial("Assets/Art/moitruong/Mat_Rock.mat", shader,
            snowReceive: 1.10f, slopeThreshold: 0.42f, edgeSoftness: 0.15f, noiseScale: 0.35f, noiseStrength: 0.25f,
            displacement: 0.03f, snowSparkle: 2.5f, smoothness: 0.22f);
        UpgradeExistingMaterial("Assets/Materials/Blockout/Mat_Ore_BaseRock.mat", shader,
            snowReceive: 1.0f, slopeThreshold: 0.44f, edgeSoftness: 0.15f, noiseScale: 0.40f, noiseStrength: 0.24f,
            displacement: 0.02f, snowSparkle: 2.4f, smoothness: 0.25f);
        UpgradeExistingMaterial("Assets/Materials/Blockout/Mat_Ore_Stone.mat", shader,
            snowReceive: 1.0f, slopeThreshold: 0.44f, edgeSoftness: 0.15f, noiseScale: 0.40f, noiseStrength: 0.24f,
            displacement: 0.02f, snowSparkle: 2.4f, smoothness: 0.25f);

        // 6. Subtle snow dusting on outdoor wooden bridges / fence tops
        UpgradeExistingMaterial("Assets/Materials/Blockout/Mat_Blockout_Wood.mat", shader,
            snowReceive: 0.62f, slopeThreshold: 0.65f, edgeSoftness: 0.15f, noiseScale: 0.45f, noiseStrength: 0.26f,
            displacement: 0.0f, snowSparkle: 1.8f, smoothness: 0.16f);

        // 7. Give FarmHouse indoor floor its own dedicated dry cozy wood material so indoor floor NEVER receives snow/rain!
        SetupDryIndoorHouseFloor();
        SeasonWeatherManager.SyncIndoorShelterBoxes();

        // Ensure SeasonalVisualController has winter snow enabled
        SeasonalVisualController svc = Object.FindAnyObjectByType<SeasonalVisualController>(FindObjectsInactive.Include);
        if (svc != null)
        {
            svc.enableWinterSnowShader = true;
            EditorUtility.SetDirty(svc);
        }

        // Default clean Summer/Spring state (0 snow, bright sunlit beach sparkles)
        PreviewSummerSun();

        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        EditorSceneManager.SaveOpenScenes();
        Debug.Log("[SandAndSnowSetupTool] Sparkling Sand & Winter Snow setup complete and scene saved!");
    }

    [MenuItem("Tools/Sand & Snow/Preview Summer Sun (Sparkling Sand)")]
    public static void PreviewSummerSun()
    {
        SeasonalVisualController.PushGlobalSnowCoverage(0f, 0f);
        AnimeSkyboxSetupTool.PreviewDay();
        SceneView.RepaintAll();
    }

    [MenuItem("Tools/Sand & Snow/Preview Light Early Winter Snow (45%)")]
    public static void PreviewLightWinterSnow()
    {
        SeasonWeatherManager.SyncIndoorShelterBoxes();
        SeasonWeatherManager.PushGlobalRainGlobals(0f, 0f, 0f);
        SeasonalVisualController.PushGlobalSnowCoverage(0.45f, 0.15f);
        ApplyCrispWinterLighting(intensity: 1.08f, fogColor: new Color(0.76f, 0.84f, 0.94f, 1f));
        SceneView.RepaintAll();
    }

    [MenuItem("Tools/Sand & Snow/Preview Deep Winter Wonderland (95%)")]
    public static void PreviewDeepWinterSnow()
    {
        SeasonWeatherManager.SyncIndoorShelterBoxes();
        SeasonWeatherManager.PushGlobalRainGlobals(0f, 0f, 0f);
        SeasonalVisualController.PushGlobalSnowCoverage(0.95f, 0.45f);
        ApplyCrispWinterLighting(intensity: 1.02f, fogColor: new Color(0.78f, 0.86f, 0.96f, 1f));
        SceneView.RepaintAll();
    }

    private static void ApplyCrispWinterLighting(float intensity, Color fogColor)
    {
        Light sun = GameObject.Find("Directional Light")?.GetComponent<Light>();
        if (sun != null)
        {
            sun.transform.rotation = Quaternion.Euler(36f, -35f, 0f);
            sun.color = new Color(0.92f, 0.96f, 1.0f, 1f);
            sun.intensity = intensity;
        }
        RenderSettings.ambientLight = new Color(0.54f, 0.64f, 0.80f, 1f);
        RenderSettings.fog = true;
        RenderSettings.fogColor = fogColor;
        RenderSettings.fogDensity = 0.0046f;
        if (RenderSettings.skybox != null && RenderSettings.skybox.HasProperty("_GroundColor"))
            RenderSettings.skybox.SetColor("_GroundColor", fogColor);
        DynamicGI.UpdateEnvironment();
    }

    private static void SetupBeachSand(Shader shader)
    {
        GameObject beachGo = GameObject.Find("--- BEACH_ZONE ---/BeachSandTerrain");
        Color sandBaseColor = new Color(0.96f, 0.85f, 0.56f, 1f);
        Texture existingTex = null;

        if (beachGo != null && beachGo.TryGetComponent<MeshRenderer>(out MeshRenderer existingMr) && existingMr.sharedMaterial != null)
        {
            Material oldMat = existingMr.sharedMaterial;
            if (oldMat.HasProperty("_BaseColor")) sandBaseColor = oldMat.GetColor("_BaseColor");
            else if (oldMat.HasProperty("_Color")) sandBaseColor = oldMat.GetColor("_Color");
            if (oldMat.HasProperty("_BaseMap")) existingTex = oldMat.GetTexture("_BaseMap");
            else if (oldMat.HasProperty("_MainTex")) existingTex = oldMat.GetTexture("_MainTex");
        }

        Material sandMat = AssetDatabase.LoadAssetAtPath<Material>(BeachSandMatPath);
        if (sandMat == null)
        {
            sandMat = new Material(shader);
            AssetDatabase.CreateAsset(sandMat, BeachSandMatPath);
        }
        else
        {
            sandMat.shader = shader;
        }

        if (existingTex != null) sandMat.SetTexture("_BaseMap", existingTex);
        sandMat.SetColor("_BaseColor", sandBaseColor);
        sandMat.SetFloat("_Smoothness", 0.20f);
        sandMat.SetColor("_ShadowTint", new Color(0.68f, 0.66f, 0.78f, 1f));

        // Gentle wind ripples + realistic darkened wet shoreline near OceanWaterSurface (Y = -0.55)
        sandMat.SetFloat("_SandRippleStrength", 0.30f);
        sandMat.SetFloat("_SandRippleScale", 1.75f);
        sandMat.SetFloat("_EnableWetSand", 1.0f);
        sandMat.SetFloat("_WetSandLevel", -0.55f);
        sandMat.SetFloat("_WetSandRange", 0.60f);
        sandMat.SetColor("_WetSandColor", new Color(0.55f, 0.46f, 0.31f, 1f));
        sandMat.SetFloat("_WetSandSmoothness", 0.72f);

        // Delicate sunlit sparkling sand grains (fine pinpoint glints)
        sandMat.SetColor("_SparkleColor", new Color(1.0f, 0.97f, 0.84f, 1f));
        sandMat.SetFloat("_SparkleIntensity", 2.2f);
        sandMat.SetFloat("_SparkleDensity", 26.0f);
        sandMat.SetFloat("_SparkleSharpness", 14.0f);
        sandMat.SetFloat("_SparkleThreshold", 0.78f);
        sandMat.SetFloat("_SparkleFadeDistance", 52.0f);

        // Soft organic coastal winter snow drifts on dry upper beach dunes (keeps wet shore natural)
        sandMat.SetColor("_SnowColor", new Color(0.97f, 0.99f, 1.0f, 1f));
        sandMat.SetColor("_SnowShadowTint", new Color(0.66f, 0.80f, 0.96f, 1f));
        sandMat.SetColor("_SnowRimColor", new Color(0.86f, 0.95f, 1.0f, 1f));
        sandMat.SetFloat("_SnowRimStrength", 0.28f);
        sandMat.SetFloat("_SnowSmoothness", 0.36f);
        sandMat.SetFloat("_SnowReceiveScale", 0.82f);
        sandMat.SetFloat("_LocalSnowOverride", 0.0f);
        sandMat.SetFloat("_SnowSlopeThreshold", 0.52f);
        sandMat.SetFloat("_SnowEdgeSoftness", 0.14f);
        sandMat.SetFloat("_SnowNoiseScale", 0.08f);
        sandMat.SetFloat("_SnowNoiseStrength", 0.22f);
        sandMat.SetFloat("_SnowDisplacement", 0.0f);
        sandMat.SetFloat("_SnowSparkleIntensity", 1.85f);
        sandMat.SetColor("_SnowSparkleColor", new Color(0.88f, 0.96f, 1.0f, 1f));
        sandMat.SetFloat("_SnowMinWorldY", 0.05f);

        EditorUtility.SetDirty(sandMat);

        if (beachGo != null && beachGo.TryGetComponent<MeshRenderer>(out MeshRenderer mr))
        {
            mr.sharedMaterial = sandMat;
            EditorUtility.SetDirty(beachGo);
            Debug.Log("[SandAndSnowSetupTool] Upgraded --- BEACH_ZONE ---/BeachSandTerrain with Sparkling Sand & Wet Shore.");
        }
    }

    private static void SetupCoastalRocks(Shader shader)
    {
        Color rockBaseColor = new Color(0.52f, 0.50f, 0.48f, 1f);
        GameObject rocksRoot = GameObject.Find("--- BEACH_ZONE ---/CoastalRocks");
        if (rocksRoot != null)
        {
            MeshRenderer firstMr = rocksRoot.GetComponentInChildren<MeshRenderer>(true);
            if (firstMr != null && firstMr.sharedMaterial != null)
            {
                if (firstMr.sharedMaterial.HasProperty("_BaseColor"))
                    rockBaseColor = firstMr.sharedMaterial.GetColor("_BaseColor");
                else if (firstMr.sharedMaterial.HasProperty("_Color"))
                    rockBaseColor = firstMr.sharedMaterial.GetColor("_Color");
            }
        }

        Material rockMat = AssetDatabase.LoadAssetAtPath<Material>(CoastalRockMatPath);
        if (rockMat == null)
        {
            rockMat = new Material(shader);
            AssetDatabase.CreateAsset(rockMat, CoastalRockMatPath);
        }
        else
        {
            rockMat.shader = shader;
        }

        rockMat.SetColor("_BaseColor", rockBaseColor);
        rockMat.SetFloat("_Smoothness", 0.22f);
        rockMat.SetColor("_ShadowTint", new Color(0.55f, 0.62f, 0.78f, 1f));
        rockMat.SetFloat("_SandRippleStrength", 0f);
        rockMat.SetFloat("_EnableWetSand", 1.0f);
        rockMat.SetFloat("_WetSandLevel", -0.55f);
        rockMat.SetFloat("_WetSandRange", 0.45f);
        rockMat.SetColor("_WetSandColor", new Color(0.45f, 0.46f, 0.48f, 1f));
        rockMat.SetFloat("_WetSandSmoothness", 0.62f);
        rockMat.SetFloat("_SparkleIntensity", 0f);

        rockMat.SetColor("_SnowColor", new Color(0.97f, 0.99f, 1.0f, 1f));
        rockMat.SetColor("_SnowShadowTint", new Color(0.64f, 0.78f, 0.96f, 1f));
        rockMat.SetColor("_SnowRimColor", new Color(0.86f, 0.95f, 1.0f, 1f));
        rockMat.SetFloat("_SnowRimStrength", 0.34f);
        rockMat.SetFloat("_SnowSmoothness", 0.36f);
        rockMat.SetFloat("_SnowReceiveScale", 1.08f);
        rockMat.SetFloat("_LocalSnowOverride", 0.0f);
        rockMat.SetFloat("_SnowSlopeThreshold", 0.44f);
        rockMat.SetFloat("_SnowEdgeSoftness", 0.14f);
        rockMat.SetFloat("_SnowNoiseScale", 0.25f);
        rockMat.SetFloat("_SnowNoiseStrength", 0.24f);
        rockMat.SetFloat("_SnowDisplacement", 0.04f);
        rockMat.SetFloat("_SnowSparkleIntensity", 2.6f);
        rockMat.SetColor("_SnowSparkleColor", new Color(0.88f, 0.96f, 1.0f, 1f));
        rockMat.SetFloat("_SnowMinWorldY", -0.15f);

        EditorUtility.SetDirty(rockMat);

        string[] rockGroups =
        {
            "--- BEACH_ZONE ---/CoastalRocks",
            "--- BEACH_ZONE ---/BeachEndCliffs"
        };
        int count = 0;
        foreach (string groupPath in rockGroups)
        {
            GameObject group = GameObject.Find(groupPath);
            if (group == null) continue;
            foreach (MeshRenderer mr in group.GetComponentsInChildren<MeshRenderer>(true))
            {
                mr.sharedMaterial = rockMat;
                EditorUtility.SetDirty(mr);
                count++;
            }
        }
        Debug.Log($"[SandAndSnowSetupTool] Upgraded {count} coastal rock/cliff renderers.");
    }

    private static void SetupForestTerrains()
    {
        Shader terrainShader = Shader.Find(TerrainSnowShaderName);
        if (terrainShader == null)
        {
            Debug.LogError($"[SandAndSnowSetupTool] Terrain shader '{TerrainSnowShaderName}' not found.");
            return;
        }

        Material terrainMat = AssetDatabase.LoadAssetAtPath<Material>(ForestTerrainMatPath);
        if (terrainMat == null)
        {
            terrainMat = new Material(terrainShader);
            AssetDatabase.CreateAsset(terrainMat, ForestTerrainMatPath);
        }
        else if (terrainMat.shader != terrainShader)
        {
            terrainMat.shader = terrainShader;
        }

        terrainMat.SetColor("_SnowColor", new Color(0.97f, 0.99f, 1.0f, 1f));
        terrainMat.SetColor("_SnowShadowBoost", new Color(0.14f, 0.21f, 0.34f, 1f));
        terrainMat.SetFloat("_SnowSmoothness", 0.34f);
        terrainMat.SetFloat("_SnowReceiveScale", 1.10f);
        terrainMat.SetFloat("_LocalSnowOverride", 0f);
        terrainMat.SetFloat("_SnowSlopeThreshold", 0.56f);
        terrainMat.SetFloat("_SnowEdgeSoftness", 0.16f);
        terrainMat.SetFloat("_SnowNoiseScale", 0.10f);
        terrainMat.SetFloat("_SnowNoiseStrength", 0.24f);
        terrainMat.SetFloat("_PathSnowReduction", 0.24f);
        terrainMat.SetFloat("_SnowSparkleIntensity", 2.0f);
        terrainMat.SetColor("_SnowSparkleColor", new Color(0.88f, 0.96f, 1.0f, 1f));
        terrainMat.SetFloat("_SnowSparkleDensity", 26.0f);
        EditorUtility.SetDirty(terrainMat);

        Terrain[] terrains = Object.FindObjectsByType<Terrain>(FindObjectsInactive.Include);
        for (int i = 0; i < terrains.Length; i++)
        {
            Terrain t = terrains[i];
            if (t == null) continue;
            t.materialTemplate = terrainMat;
            t.basemapDistance = 400f;
            EditorUtility.SetDirty(t);
        }
        Debug.Log($"[SandAndSnowSetupTool] Upgraded {terrains.Length} Unity Terrain(s) with Winter Snow shader.");
    }

    private static void SetupDryIndoorHouseFloor()
    {
        GameObject floorGo = GameObject.Find("--- STRUCTURES ---/FarmHouse/House_Floor");
        if (floorGo == null) return;

        const string floorMatPath = "Assets/Materials/Blockout/Mat_HouseIndoorFloor.mat";
        Shader litShader = Shader.Find("Universal Render Pipeline/Lit");
        if (litShader == null) return;

        Material floorMat = AssetDatabase.LoadAssetAtPath<Material>(floorMatPath);
        if (floorMat == null)
        {
            floorMat = new Material(litShader);
            AssetDatabase.CreateAsset(floorMat, floorMatPath);
        }
        else
        {
            floorMat.shader = litShader;
        }

        floorMat.SetColor("_BaseColor", new Color(0.64f, 0.48f, 0.33f, 1f));
        floorMat.SetFloat("_Smoothness", 0.14f);
        EditorUtility.SetDirty(floorMat);

        if (floorGo.TryGetComponent<MeshRenderer>(out MeshRenderer mr))
        {
            mr.sharedMaterial = floorMat;
            EditorUtility.SetDirty(floorGo);
        }
    }

    private static void UpgradeExistingMaterial(
        string matPath,
        Shader shader,
        float snowReceive,
        float slopeThreshold,
        float edgeSoftness,
        float noiseScale,
        float noiseStrength,
        float displacement,
        float snowSparkle,
        float smoothness)
    {
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
        if (mat == null) return;

        // Preserve existing base color and main texture before switching shader
        Color preservedColor = Color.white;
        if (mat.HasProperty("_BaseColor")) preservedColor = mat.GetColor("_BaseColor");
        else if (mat.HasProperty("_Color")) preservedColor = mat.GetColor("_Color");

        Texture preservedTex = null;
        Vector2 preservedScale = Vector2.one;
        Vector2 preservedOffset = Vector2.zero;
        if (mat.HasProperty("_BaseMap") && mat.GetTexture("_BaseMap") != null)
        {
            preservedTex = mat.GetTexture("_BaseMap");
            preservedScale = mat.GetTextureScale("_BaseMap");
            preservedOffset = mat.GetTextureOffset("_BaseMap");
        }
        else if (mat.HasProperty("_MainTex") && mat.GetTexture("_MainTex") != null)
        {
            preservedTex = mat.GetTexture("_MainTex");
            preservedScale = mat.GetTextureScale("_MainTex");
            preservedOffset = mat.GetTextureOffset("_MainTex");
        }

        mat.shader = shader;

        mat.SetColor("_BaseColor", preservedColor);
        if (preservedTex != null)
        {
            mat.SetTexture("_BaseMap", preservedTex);
            mat.SetTextureScale("_BaseMap", preservedScale);
            mat.SetTextureOffset("_BaseMap", preservedOffset);
        }

        mat.SetFloat("_Smoothness", smoothness);
        mat.SetColor("_ShadowTint", new Color(0.58f, 0.66f, 0.82f, 1f));
        mat.SetFloat("_SandRippleStrength", 0f);
        mat.SetFloat("_EnableWetSand", 0f);
        mat.SetFloat("_SparkleIntensity", 0f);
        mat.SetFloat("_SparkleDensity", 26.0f);
        mat.SetFloat("_SparkleSharpness", 15.0f);
        mat.SetFloat("_SparkleThreshold", 0.80f);
        mat.SetFloat("_SparkleFadeDistance", 48.0f);

        mat.SetColor("_SnowColor", new Color(0.97f, 0.99f, 1.0f, 1f));
        mat.SetColor("_SnowShadowTint", new Color(0.64f, 0.78f, 0.96f, 1f));
        mat.SetColor("_SnowRimColor", new Color(0.86f, 0.95f, 1.0f, 1f));
        mat.SetFloat("_SnowRimStrength", 0.32f);
        mat.SetFloat("_SnowSmoothness", 0.36f);
        mat.SetFloat("_SnowReceiveScale", snowReceive);
        mat.SetFloat("_LocalSnowOverride", 0f);
        mat.SetFloat("_SnowSlopeThreshold", slopeThreshold);
        mat.SetFloat("_SnowEdgeSoftness", edgeSoftness);
        mat.SetFloat("_SnowNoiseScale", noiseScale);
        mat.SetFloat("_SnowNoiseStrength", noiseStrength);
        mat.SetFloat("_SnowDisplacement", displacement);
        mat.SetFloat("_SnowSparkleIntensity", snowSparkle);
        mat.SetColor("_SnowSparkleColor", new Color(0.88f, 0.96f, 1.0f, 1f));
        mat.SetFloat("_SnowMinWorldY", -0.35f);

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
