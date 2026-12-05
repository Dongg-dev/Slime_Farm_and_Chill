using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

public static class AdvancedWaterSetupTool
{
    private const string ShaderName = "Custom/AdvancedWaterURP";
    private const string MeshFolder = "Assets/Meshes/Water";
    private const string MatFolder = "Assets/Materials/Water";

    private const string OceanMeshPath = MeshFolder + "/Mesh_OceanWaterSurface_Subdiv.asset";
    private const string LakeMeshPath = MeshFolder + "/Mesh_LakeWaterSurface_Subdiv.asset";

    private const string OceanMatPath = MatFolder + "/Mat_AdvancedOceanWater.mat";
    private const string LakeMatPath = MatFolder + "/Mat_AdvancedLakeWater.mat";
    private const string HorizonMatPath = MatFolder + "/Mat_AdvancedOceanHorizon.mat";

    [MenuItem("Tools/Advanced Water/Setup Ocean & Lake Water")]
    public static void SetupOceanAndLakeWater()
    {
        Shader waterShader = Shader.Find(ShaderName);
        if (waterShader == null)
        {
            Debug.LogError($"[AdvancedWaterSetupTool] Could not find shader '{ShaderName}'. Make sure Assets/Shaders/AdvancedWater.shader compiled without errors.");
            return;
        }

        EnsureFolder("Assets/Meshes");
        EnsureFolder(MeshFolder);
        EnsureFolder("Assets/Materials");
        EnsureFolder(MatFolder);

        // 1. Build subdivided water meshes so Gerstner vertex waves deform smoothly
        Mesh oceanMesh = CreateOrUpdateSubdividedMesh(
            OceanMeshPath,
            "Mesh_OceanWaterSurface_Subdiv",
            width: 250f,
            length: 75f,
            segX: 160,
            segZ: 64,
            shoreBiasPositiveZ: 1.38f
        );

        Mesh lakeMesh = CreateOrUpdateSubdividedMesh(
            LakeMeshPath,
            "Mesh_LakeWaterSurface_Subdiv",
            width: 20f,
            length: 15f,
            segX: 48,
            segZ: 36,
            shoreBiasPositiveZ: 1.0f
        );

        // 2. Create / update tuned materials for Ocean, Lake, and Ocean Horizon
        Material oceanMat = CreateOrUpdateOceanMaterial(waterShader);
        Material lakeMat = CreateOrUpdateLakeMaterial(waterShader);
        Material horizonMat = CreateOrUpdateHorizonMaterial(waterShader);

        // 3. Apply to Beach Ocean in current scene
        GameObject oceanSurface = GameObject.Find("--- BEACH_ZONE ---/OceanWaterSurface");
        if (oceanSurface != null)
        {
            MeshFilter mf = oceanSurface.GetComponent<MeshFilter>();
            if (mf == null) mf = oceanSurface.AddComponent<MeshFilter>();
            mf.sharedMesh = oceanMesh;

            MeshRenderer mr = oceanSurface.GetComponent<MeshRenderer>();
            if (mr == null) mr = oceanSurface.AddComponent<MeshRenderer>();
            mr.sharedMaterial = oceanMat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = true;
            mr.enabled = true;

            EditorUtility.SetDirty(oceanSurface);
            Debug.Log("[AdvancedWaterSetupTool] Upgraded --- BEACH_ZONE ---/OceanWaterSurface.");
        }
        else
        {
            Debug.LogWarning("[AdvancedWaterSetupTool] --- BEACH_ZONE ---/OceanWaterSurface not found in active scene.");
        }

        // Disable OceanWater trigger volume renderer so it doesn't double-render behind OceanWaterSurface
        GameObject oceanVolume = GameObject.Find("--- BEACH_ZONE ---/OceanWater");
        if (oceanVolume != null)
        {
            MeshRenderer mr = oceanVolume.GetComponent<MeshRenderer>();
            if (mr != null && mr.enabled)
            {
                mr.enabled = false;
                EditorUtility.SetDirty(oceanVolume);
            }
        }

        // 4. Apply to Lake in current scene (keep WaterLake_15x20 intact as WaterVolume trigger)
        GameObject lakeVolume = GameObject.Find("--- WATER ---/WaterLake_15x20");
        Transform waterGroup = GameObject.Find("--- WATER ---")?.transform;
        if (lakeVolume != null && waterGroup != null)
        {
            MeshRenderer volMr = lakeVolume.GetComponent<MeshRenderer>();
            if (volMr != null)
            {
                volMr.enabled = false;
                EditorUtility.SetDirty(lakeVolume);
            }

            float surfaceY = 0.15f;
            WaterVolume wv = lakeVolume.GetComponent<WaterVolume>();
            if (wv != null)
                surfaceY = wv.SurfaceY;

            Transform existingLakeSurf = waterGroup.Find("WaterLakeSurface");
            GameObject lakeSurfGo = existingLakeSurf != null ? existingLakeSurf.gameObject : new GameObject("WaterLakeSurface");
            lakeSurfGo.transform.SetParent(waterGroup, false);
            lakeSurfGo.transform.position = new Vector3(lakeVolume.transform.position.x, surfaceY, lakeVolume.transform.position.z);
            lakeSurfGo.transform.rotation = Quaternion.identity;
            lakeSurfGo.transform.localScale = Vector3.one;

            int waterLayer = LayerMask.NameToLayer("Water");
            if (waterLayer >= 0) lakeSurfGo.layer = waterLayer;

            MeshFilter lmf = lakeSurfGo.GetComponent<MeshFilter>();
            if (lmf == null) lmf = lakeSurfGo.AddComponent<MeshFilter>();
            lmf.sharedMesh = lakeMesh;

            MeshRenderer lmr = lakeSurfGo.GetComponent<MeshRenderer>();
            if (lmr == null) lmr = lakeSurfGo.AddComponent<MeshRenderer>();
            lmr.sharedMaterial = lakeMat;
            lmr.shadowCastingMode = ShadowCastingMode.Off;
            lmr.receiveShadows = true;
            lmr.enabled = true;

            EditorUtility.SetDirty(lakeSurfGo);
            Debug.Log("[AdvancedWaterSetupTool] Upgraded --- WATER ---/WaterLakeSurface.");
        }
        else
        {
            Debug.LogWarning("[AdvancedWaterSetupTool] --- WATER ---/WaterLake_15x20 not found in active scene.");
        }

        // 5. Harmonize Ocean Horizon Backdrop planes so there is no visual seam at the ocean edge
        string[] horizonPaths =
        {
            "--- HORIZON_BACKDROP ---/OceanHorizonPlane",
            "--- HORIZON_BACKDROP ---/OceanHorizonWing_West",
            "--- HORIZON_BACKDROP ---/OceanHorizonWing_East"
        };
        foreach (string hPath in horizonPaths)
        {
            GameObject hGo = GameObject.Find(hPath);
            if (hGo != null && hGo.TryGetComponent<MeshRenderer>(out MeshRenderer hmr))
            {
                hmr.sharedMaterial = horizonMat;
                hmr.shadowCastingMode = ShadowCastingMode.Off;
                hmr.receiveShadows = false;
                EditorUtility.SetDirty(hGo);
            }
        }

        // 6. Push clean default daylight shader globals in Editor
        SyncPreviewLighting(isNight: false);

        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        EditorSceneManager.SaveOpenScenes();
        Debug.Log("[AdvancedWaterSetupTool] Advanced Water setup complete and scene saved!");
    }

    [MenuItem("Tools/Advanced Water/Preview Moonlight Night")]
    public static void PreviewMoonlightNight()
    {
        SyncPreviewLighting(isNight: true);
        SceneView.RepaintAll();
    }

    [MenuItem("Tools/Advanced Water/Preview Daylight")]
    public static void PreviewDaylight()
    {
        SyncPreviewLighting(isNight: false);
        SceneView.RepaintAll();
    }

    private static void SyncPreviewLighting(bool isNight)
    {
        Light sun = GameObject.Find("Directional Light")?.GetComponent<Light>();
        Light moon = GameObject.Find("NightSkyRig/MoonLight")?.GetComponent<Light>();
        GameObject moonRoot = GameObject.Find("NightSkyRig/MoonVisualRoot");

        if (isNight)
        {
            if (sun != null)
            {
                sun.transform.rotation = Quaternion.Euler(22f, -30f, 0f);
                sun.color = new Color(0.20f, 0.30f, 0.54f, 1f);
                sun.intensity = 0.22f;
            }
            // Place Moon at ~24 deg elevation over the Southern Ocean (-Z), matching MoonVisualRoot
            Quaternion moonRot = Quaternion.Euler(156f, 170f, 0f);
            Vector3 dirToMoon = -(moonRot * Vector3.forward);
            if (moon != null)
            {
                moon.transform.rotation = moonRot;
                moon.color = new Color(0.70f, 0.84f, 1.0f, 1f);
                moon.intensity = 0.55f;
                moon.enabled = true;
            }
            if (moonRoot != null)
            {
                moonRoot.SetActive(true);
                moonRoot.transform.position = new Vector3(0f, 0f, -63f) + dirToMoon * 420f;
                moonRoot.transform.LookAt(new Vector3(0f, 0f, -63f));
            }

            NightSkyAndHorizonController.PushWaterMoonGlobals(dirToMoon, new Color(0.74f, 0.88f, 1.0f, 1f), 1.0f, 1.0f);

            RenderSettings.ambientLight = new Color(0.11f, 0.16f, 0.28f, 1f);
            RenderSettings.fogColor = new Color(0.08f, 0.12f, 0.22f, 1f);
            RenderSettings.fogDensity = 0.0042f;
            if (RenderSettings.skybox != null)
            {
                if (RenderSettings.skybox.HasProperty("_SkyTint"))
                    RenderSettings.skybox.SetColor("_SkyTint", new Color(0.06f, 0.10f, 0.22f, 1f));
                if (RenderSettings.skybox.HasProperty("_GroundColor"))
                    RenderSettings.skybox.SetColor("_GroundColor", RenderSettings.fogColor);
                if (RenderSettings.skybox.HasProperty("_Exposure"))
                    RenderSettings.skybox.SetFloat("_Exposure", 0.35f);
            }
        }
        else
        {
            if (sun != null)
            {
                sun.transform.rotation = Quaternion.Euler(46f, -30f, 0f);
                sun.color = new Color(1.0f, 0.96f, 0.88f, 1f);
                sun.intensity = 1.25f;
            }
            if (moon != null)
            {
                moon.intensity = 0f;
                moon.enabled = false;
            }
            if (moonRoot != null)
                moonRoot.SetActive(false);

            Quaternion moonRot = Quaternion.Euler(156f, 170f, 0f);
            Vector3 dirToMoon = -(moonRot * Vector3.forward);
            NightSkyAndHorizonController.PushWaterMoonGlobals(dirToMoon, new Color(0.70f, 0.84f, 1.0f, 1f), 0.0f, 0.0f);

            RenderSettings.ambientLight = new Color(0.55f, 0.62f, 0.72f, 1f);
            RenderSettings.fogColor = new Color(0.74f, 0.84f, 0.94f, 1f);
            RenderSettings.fogDensity = 0.0040f;
            if (RenderSettings.skybox != null)
            {
                if (RenderSettings.skybox.HasProperty("_SkyTint"))
                    RenderSettings.skybox.SetColor("_SkyTint", new Color(0.50f, 0.50f, 0.50f, 1f));
                if (RenderSettings.skybox.HasProperty("_GroundColor"))
                    RenderSettings.skybox.SetColor("_GroundColor", RenderSettings.fogColor);
                if (RenderSettings.skybox.HasProperty("_Exposure"))
                    RenderSettings.skybox.SetFloat("_Exposure", 1.3f);
            }
        }
    }

    private static Mesh CreateOrUpdateSubdividedMesh(string assetPath, string meshName, float width, float length, int segX, int segZ, float shoreBiasPositiveZ)
    {
        Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(assetPath);
        bool isNew = mesh == null;
        if (isNew)
            mesh = new Mesh();

        mesh.Clear();
        mesh.name = meshName;
        mesh.indexFormat = (segX + 1) * (segZ + 1) > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;

        int vertsX = segX + 1;
        int vertsZ = segZ + 1;
        Vector3[] vertices = new Vector3[vertsX * vertsZ];
        Vector3[] normals = new Vector3[vertsX * vertsZ];
        Vector2[] uvs = new Vector2[vertsX * vertsZ];

        float halfW = width * 0.5f;
        float halfL = length * 0.5f;

        for (int iz = 0; iz < vertsZ; iz++)
        {
            float vz = (float)iz / segZ;
            // Bias density toward +Z (shoreline side) when shoreBiasPositiveZ > 1
            float biasedVz = shoreBiasPositiveZ > 1.001f
                ? 1f - Mathf.Pow(1f - vz, shoreBiasPositiveZ)
                : vz;
            float z = Mathf.Lerp(-halfL, halfL, biasedVz);

            for (int ix = 0; ix < vertsX; ix++)
            {
                float vx = (float)ix / segX;
                float x = Mathf.Lerp(-halfW, halfW, vx);

                int idx = iz * vertsX + ix;
                vertices[idx] = new Vector3(x, 0f, z);
                normals[idx] = Vector3.up;
                uvs[idx] = new Vector2(vx, biasedVz);
            }
        }

        int[] tris = new int[segX * segZ * 6];
        int ti = 0;
        for (int iz = 0; iz < segZ; iz++)
        {
            for (int ix = 0; ix < segX; ix++)
            {
                int v00 = iz * vertsX + ix;
                int v10 = v00 + 1;
                int v01 = v00 + vertsX;
                int v11 = v01 + 1;

                tris[ti++] = v00;
                tris[ti++] = v01;
                tris[ti++] = v11;

                tris[ti++] = v00;
                tris[ti++] = v11;
                tris[ti++] = v10;
            }
        }

        mesh.vertices = vertices;
        mesh.normals = normals;
        mesh.uv = uvs;
        mesh.triangles = tris;
        mesh.RecalculateBounds();
        // Expand vertical bounds slightly so frustum culling never clips displaced wave peaks
        Bounds b = mesh.bounds;
        b.Expand(new Vector3(1.0f, 2.5f, 1.0f));
        mesh.bounds = b;

        if (isNew)
            AssetDatabase.CreateAsset(mesh, assetPath);
        else
            EditorUtility.SetDirty(mesh);

        return mesh;
    }

    private static Material CreateOrUpdateOceanMaterial(Shader shader)
    {
        Material mat = GetOrCreateMaterial(OceanMatPath, shader);

        // HoYoverse Petit Planet cozy storybook pastel turquoise -> sky azure -> cornflower star-sea palette
        mat.SetColor("_ShallowColor", new Color(0.34f, 0.96f, 0.91f, 1f));
        mat.SetColor("_MidColor", new Color(0.18f, 0.74f, 0.98f, 1f));
        mat.SetColor("_DeepColor", new Color(0.14f, 0.48f, 0.90f, 1f));
        mat.SetColor("_SubsurfaceColor", new Color(0.42f, 0.99f, 0.94f, 1f));
        mat.SetFloat("_SubsurfaceStrength", 0.58f);
        mat.SetFloat("_DepthDensity", 0.26f);
        mat.SetFloat("_ShallowDepthRange", 3.6f);
        mat.SetFloat("_DeepDepthRange", 11.5f);
        mat.SetFloat("_EdgeSoftness", 0.16f);
        mat.SetFloat("_WaterOpacity", 0.65f);
        mat.SetFloat("_MaxDepth", 25f);

        mat.SetFloat("_RefractionStrength", 0.018f);
        mat.SetColor("_CausticsColor", new Color(0.86f, 0.99f, 1.0f, 1f));
        mat.SetFloat("_CausticsStrength", 0.72f);
        mat.SetFloat("_CausticsScale", 0.42f);
        mat.SetFloat("_CausticsSpeed", 0.62f);
        mat.SetFloat("_CausticsDepthFade", 4.6f);

        // Soft, pillowy, playful rolling Petit Planet ocean swells moving gently toward the sandy shore (+Z)
        mat.SetFloat("_WaveAmplitude", 0.88f);
        mat.SetFloat("_WaveHorizontalScale", 0.72f);
        mat.SetFloat("_WaveSpeed", 0.92f);
        mat.SetVector("_WaveA", new Vector4(0.10f, 0.995f, 0.105f, 16.0f));
        mat.SetVector("_WaveB", new Vector4(-0.36f, 0.93f, 0.075f, 10.5f));
        mat.SetVector("_WaveC", new Vector4(0.58f, 0.81f, 0.052f, 6.4f));
        mat.SetVector("_WaveD", new Vector4(-0.68f, 0.73f, 0.036f, 4.2f));
        mat.SetFloat("_HorizonWaveFadeStart", 85f);
        mat.SetFloat("_HorizonWaveFadeEnd", 240f);

        // Silky, clay-smooth stylized water ripples (zero harsh high-frequency noise!)
        mat.SetFloat("_RippleScale", 0.42f);
        mat.SetFloat("_RippleSpeed", 0.46f);
        mat.SetFloat("_RippleStrength", 0.14f);
        mat.SetFloat("_MicroRippleScale", 1.45f);
        mat.SetFloat("_MicroRippleStrength", 0.035f);

        // Creamy scalloped Petit Planet shore swash ribbons + rounded contact foam around pier & rocks
        mat.SetColor("_FoamColor", new Color(0.99f, 0.995f, 1.0f, 1f));
        mat.SetFloat("_ShoreFoamDepth", 2.15f);
        mat.SetFloat("_ContactRingWidth", 0.42f);
        mat.SetFloat("_ObstacleProbeRadius", 0.56f);
        mat.SetFloat("_ShoreWaveFreq", 5.2f);
        mat.SetFloat("_ShoreWaveSpeed", 1.85f);
        mat.SetFloat("_FoamNoiseScale", 1.15f);
        mat.SetFloat("_FoamCutoff", 0.42f);
        mat.SetFloat("_FoamSoftness", 0.10f);
        mat.SetFloat("_CrestFoamStrength", 0.35f);
        mat.SetFloat("_CrestFoamThreshold", 0.12f);

        mat.SetFloat("_FresnelPower", 4.8f);
        mat.SetFloat("_FresnelStrength", 0.42f);
        mat.SetColor("_HorizonReflectTint", new Color(0.72f, 0.92f, 1.0f, 1f));
        mat.SetColor("_NightReflectTint", new Color(0.12f, 0.18f, 0.44f, 1f));

        mat.SetFloat("_SunSpecIntensity", 1.45f);
        mat.SetFloat("_SunSparklePower", 340f);
        mat.SetFloat("_SunBroadPower", 28f);
        mat.SetFloat("_SunBroadIntensity", 0.30f);

        mat.SetFloat("_MoonSpecIntensity", 1.85f);
        mat.SetFloat("_MoonSparklePower", 260f);
        mat.SetFloat("_MoonBroadPower", 28f);
        mat.SetFloat("_MoonBroadIntensity", 0.38f);
        mat.SetVector("_MoonFallbackDir", new Vector4(0.16f, 0.41f, -0.90f, 0f));
        mat.SetColor("_MoonFallbackColor", new Color(0.80f, 0.88f, 1.0f, 1f));
        mat.SetFloat("_MoonFallbackIntensity", 0.0f);

        mat.SetFloat("_ShadowStrength", 0.28f);
        mat.SetFloat("_DepthFadeEnabled", 1f);
        mat.SetFloat("_AnimeStylize", 1.0f);
        mat.SetFloat("_PetitPlanetStyle", 1.0f);
        mat.SetFloat("_ClarityBoost", 0.88f);
        mat.SetFloat("_AnimeWebStrength", 0.0f);
        mat.SetFloat("_AnimeWebScale", 0.34f);
        mat.SetFloat("_AnimeSparkleStrength", 1.85f);
        mat.SetFloat("_WaveStrokeStrength", 0.72f);

        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static Material CreateOrUpdateLakeMaterial(Shader shader)
    {
        Material mat = GetOrCreateMaterial(LakeMatPath, shader);

        // Ultra-clear Studio Ghibli crystal spring pond (bed, stones, bridge legs & fish shadows crystal clear!)
        mat.SetColor("_ShallowColor", new Color(0.28f, 0.95f, 0.92f, 1f));
        mat.SetColor("_MidColor", new Color(0.12f, 0.74f, 0.94f, 1f));
        mat.SetColor("_DeepColor", new Color(0.06f, 0.48f, 0.82f, 1f));
        mat.SetColor("_SubsurfaceColor", new Color(0.24f, 0.96f, 0.90f, 1f));
        mat.SetFloat("_SubsurfaceStrength", 0.36f);
        mat.SetFloat("_DepthDensity", 0.22f);
        mat.SetFloat("_ShallowDepthRange", 1.85f);
        mat.SetFloat("_DeepDepthRange", 4.5f);
        mat.SetFloat("_EdgeSoftness", 0.08f);
        mat.SetFloat("_WaterOpacity", 0.56f);
        mat.SetFloat("_MaxDepth", 10f);

        mat.SetFloat("_RefractionStrength", 0.015f);
        mat.SetColor("_CausticsColor", new Color(0.88f, 0.995f, 1.0f, 1f));
        mat.SetFloat("_CausticsStrength", 0.68f);
        mat.SetFloat("_CausticsScale", 0.54f);
        mat.SetFloat("_CausticsSpeed", 0.52f);
        mat.SetFloat("_CausticsDepthFade", 4.2f);

        // Gentle, serene lake ripples that stay strictly inside the stone basin banks
        mat.SetFloat("_WaveAmplitude", 0.18f);
        mat.SetFloat("_WaveHorizontalScale", 0.12f);
        mat.SetFloat("_WaveSpeed", 0.75f);
        mat.SetVector("_WaveA", new Vector4(0.84f, 0.54f, 0.055f, 5.8f));
        mat.SetVector("_WaveB", new Vector4(-0.60f, 0.80f, 0.045f, 4.1f));
        mat.SetVector("_WaveC", new Vector4(0.32f, -0.94f, 0.035f, 2.7f));
        mat.SetVector("_WaveD", new Vector4(-0.92f, -0.39f, 0.025f, 1.8f));
        mat.SetFloat("_HorizonWaveFadeStart", 40f);
        mat.SetFloat("_HorizonWaveFadeEnd", 100f);

        mat.SetFloat("_RippleScale", 0.62f);
        mat.SetFloat("_RippleSpeed", 0.42f);
        mat.SetFloat("_RippleStrength", 0.11f);
        mat.SetFloat("_MicroRippleScale", 2.0f);
        mat.SetFloat("_MicroRippleStrength", 0.05f);

        // Crisp delicate anime white contact line hugging stone lake banks & wooden bridge legs
        mat.SetColor("_FoamColor", new Color(0.97f, 0.995f, 1.0f, 1f));
        mat.SetFloat("_ShoreFoamDepth", 0.46f);
        mat.SetFloat("_ContactRingWidth", 0.26f);
        mat.SetFloat("_ObstacleProbeRadius", 0.36f);
        mat.SetFloat("_ShoreWaveFreq", 8.0f);
        mat.SetFloat("_ShoreWaveSpeed", 1.35f);
        mat.SetFloat("_FoamNoiseScale", 1.75f);
        mat.SetFloat("_FoamCutoff", 0.46f);
        mat.SetFloat("_FoamSoftness", 0.12f);
        mat.SetFloat("_CrestFoamStrength", 0.0f);
        mat.SetFloat("_CrestFoamThreshold", 0.25f);

        mat.SetFloat("_FresnelPower", 4.6f);
        mat.SetFloat("_FresnelStrength", 0.38f);
        mat.SetColor("_HorizonReflectTint", new Color(0.66f, 0.88f, 1.0f, 1f));
        mat.SetColor("_NightReflectTint", new Color(0.08f, 0.18f, 0.36f, 1f));

        mat.SetFloat("_SunSpecIntensity", 1.75f);
        mat.SetFloat("_SunSparklePower", 400f);
        mat.SetFloat("_SunBroadPower", 44f);
        mat.SetFloat("_SunBroadIntensity", 0.26f);

        mat.SetFloat("_MoonSpecIntensity", 2.6f);
        mat.SetFloat("_MoonSparklePower", 260f);
        mat.SetFloat("_MoonBroadPower", 28f);
        mat.SetFloat("_MoonBroadIntensity", 0.52f);
        mat.SetVector("_MoonFallbackDir", new Vector4(0.16f, 0.41f, -0.90f, 0f));
        mat.SetColor("_MoonFallbackColor", new Color(0.72f, 0.86f, 1.0f, 1f));
        mat.SetFloat("_MoonFallbackIntensity", 0.0f);

        mat.SetFloat("_ShadowStrength", 0.36f);
        mat.SetFloat("_DepthFadeEnabled", 1f);
        mat.SetFloat("_AnimeStylize", 1.0f);
        mat.SetFloat("_PetitPlanetStyle", 0.0f);
        mat.SetFloat("_ClarityBoost", 0.94f);
        mat.SetFloat("_AnimeWebStrength", 0.0f);
        mat.SetFloat("_AnimeWebScale", 0.52f);
        mat.SetFloat("_AnimeSparkleStrength", 1.35f);
        mat.SetFloat("_WaveStrokeStrength", 0.0f);

        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static Material CreateOrUpdateHorizonMaterial(Shader shader)
    {
        Material mat = GetOrCreateMaterial(HorizonMatPath, shader);

        Color deepSea = new Color(0.14f, 0.48f, 0.90f, 1f);
        mat.SetColor("_ShallowColor", deepSea);
        mat.SetColor("_MidColor", deepSea);
        mat.SetColor("_DeepColor", deepSea);
        mat.SetColor("_SubsurfaceColor", new Color(0.28f, 0.78f, 0.96f, 1f));
        mat.SetFloat("_SubsurfaceStrength", 0.22f);
        mat.SetFloat("_DepthDensity", 1.0f);
        mat.SetFloat("_WaterOpacity", 1.0f);

        mat.SetFloat("_RefractionStrength", 0f);
        mat.SetFloat("_CausticsStrength", 0f);

        mat.SetFloat("_WaveAmplitude", 0.16f);
        mat.SetFloat("_WaveHorizontalScale", 0.22f);
        mat.SetFloat("_WaveSpeed", 0.85f);
        mat.SetVector("_WaveA", new Vector4(0.10f, 0.995f, 0.105f, 16.0f));
        mat.SetVector("_WaveB", new Vector4(-0.36f, 0.93f, 0.075f, 10.5f));
        mat.SetVector("_WaveC", new Vector4(0.58f, 0.81f, 0.052f, 6.4f));
        mat.SetVector("_WaveD", new Vector4(-0.68f, 0.73f, 0.036f, 4.2f));
        mat.SetFloat("_HorizonWaveFadeStart", 60f);
        mat.SetFloat("_HorizonWaveFadeEnd", 180f);

        mat.SetFloat("_RippleScale", 0.24f);
        mat.SetFloat("_RippleSpeed", 0.40f);
        mat.SetFloat("_RippleStrength", 0.09f);
        mat.SetFloat("_MicroRippleScale", 1.2f);
        mat.SetFloat("_MicroRippleStrength", 0.02f);

        mat.SetFloat("_CrestFoamStrength", 0.0f);
        mat.SetFloat("_ObstacleProbeRadius", 0.0f);

        mat.SetFloat("_FresnelPower", 4.8f);
        mat.SetFloat("_FresnelStrength", 0.48f);
        mat.SetColor("_HorizonReflectTint", new Color(0.72f, 0.92f, 1.0f, 1f));
        mat.SetColor("_NightReflectTint", new Color(0.12f, 0.18f, 0.44f, 1f));

        mat.SetFloat("_SunSpecIntensity", 1.4f);
        mat.SetFloat("_SunSparklePower", 300f);
        mat.SetFloat("_SunBroadPower", 28f);
        mat.SetFloat("_SunBroadIntensity", 0.30f);

        mat.SetFloat("_MoonSpecIntensity", 1.85f);
        mat.SetFloat("_MoonSparklePower", 260f);
        mat.SetFloat("_MoonBroadPower", 28f);
        mat.SetFloat("_MoonBroadIntensity", 0.34f);

        mat.SetFloat("_ShadowStrength", 0.0f);
        mat.SetFloat("_DepthFadeEnabled", 0f);
        mat.SetFloat("_AnimeStylize", 1.0f);
        mat.SetFloat("_PetitPlanetStyle", 1.0f);
        mat.SetFloat("_ClarityBoost", 0.0f);
        mat.SetFloat("_AnimeWebStrength", 0.06f);
        mat.SetFloat("_AnimeWebScale", 0.24f);
        mat.SetFloat("_AnimeSparkleStrength", 1.15f);
        mat.SetFloat("_WaveStrokeStrength", 0.0f);

        EditorUtility.SetDirty(mat);
        return mat;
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
