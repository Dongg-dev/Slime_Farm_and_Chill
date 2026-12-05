using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

public static class AnimeBeachUpgradeTool
{
    private const string PropShaderName = "Custom/AnimeBeachPropURP";
    private const string BeachMatFolder = "Assets/Materials/BeachAnime";
    private const string BeachMeshFolder = "Assets/Meshes/Beach";

    [MenuItem("Tools/Anime Beach/Upgrade Beach To Anime Style")]
    public static void UpgradeBeachToAnimeStyle()
    {
        Shader propShader = Shader.Find(PropShaderName);
        if (propShader == null)
        {
            Debug.LogError($"[AnimeBeachUpgradeTool] Shader '{PropShaderName}' not found.");
            return;
        }

        EnsureFolder("Assets/Materials");
        EnsureFolder(BeachMatFolder);
        EnsureFolder("Assets/Meshes");
        EnsureFolder(BeachMeshFolder);

        // 1. Stylize Ocean Water & Horizon to radiant Makoto Shinkai / Genshin turquoise-cobalt
        UpgradeOceanToAnimePalette();

        // 2. Stylize Beach Sand to warm luminous anime ivory-peach with lilac shadows
        UpgradeBeachSandToAnimePalette();

        // 3. Upgrade all 15 Palm Trees with curved anime frond meshes + wind-swaying cel shader
        UpgradePalmTrees(propShader);

        // 4. Upgrade Coastal Rocks, Cliffs & Distant Ocean Islands (green-capped tropical anime islands!)
        UpgradeCoastalRocksAndIslands(propShader);

        // 5. Upgrade Wooden Pier with warm anime cedar + cozy glowing pier lanterns
        UpgradeWoodenPier(propShader);

        // 6. Add charming stylized anime beach props (pastel umbrellas, towels, lifebuoy, starfish)
        BuildAnimeBeachProps(propShader);

        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        EditorSceneManager.SaveOpenScenes();
        Debug.Log("[AnimeBeachUpgradeTool] Anime Beach transformation complete and scene saved!");
    }

    private static void UpgradeOceanToAnimePalette()
    {
        Material oceanMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Water/Mat_AdvancedOceanWater.mat");
        if (oceanMat != null)
        {
            oceanMat.SetColor("_ShallowColor", new Color(0.24f, 0.94f, 0.88f, 1f));
            oceanMat.SetColor("_MidColor", new Color(0.07f, 0.58f, 0.92f, 1f));
            oceanMat.SetColor("_DeepColor", new Color(0.05f, 0.28f, 0.66f, 1f));
            oceanMat.SetColor("_SubsurfaceColor", new Color(0.26f, 0.98f, 0.90f, 1f));
            oceanMat.SetFloat("_SubsurfaceStrength", 0.65f);
            oceanMat.SetFloat("_DepthDensity", 0.50f);
            oceanMat.SetFloat("_ShallowDepthRange", 2.8f);
            oceanMat.SetFloat("_DeepDepthRange", 8.5f);
            oceanMat.SetColor("_FoamColor", new Color(0.98f, 0.995f, 1.0f, 1f));
            oceanMat.SetFloat("_ShoreFoamDepth", 1.48f);
            oceanMat.SetFloat("_ContactRingWidth", 0.44f);
            oceanMat.SetFloat("_FoamCutoff", 0.34f);
            oceanMat.SetFloat("_FoamSoftness", 0.14f);
            oceanMat.SetFloat("_CrestFoamStrength", 0.36f);
            oceanMat.SetColor("_HorizonReflectTint", new Color(0.68f, 0.88f, 1.0f, 1f));
            oceanMat.SetFloat("_SunSpecIntensity", 3.0f);
            if (oceanMat.HasProperty("_AnimeStylize"))
                oceanMat.SetFloat("_AnimeStylize", 0.78f);
            EditorUtility.SetDirty(oceanMat);
        }

        Material horizonMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Water/Mat_AdvancedOceanHorizon.mat");
        if (horizonMat != null)
        {
            Color deepAnimeSea = new Color(0.05f, 0.28f, 0.66f, 1f);
            horizonMat.SetColor("_ShallowColor", deepAnimeSea);
            horizonMat.SetColor("_MidColor", deepAnimeSea);
            horizonMat.SetColor("_DeepColor", deepAnimeSea);
            horizonMat.SetColor("_HorizonReflectTint", new Color(0.68f, 0.88f, 1.0f, 1f));
            if (horizonMat.HasProperty("_AnimeStylize"))
                horizonMat.SetFloat("_AnimeStylize", 0.78f);
            EditorUtility.SetDirty(horizonMat);
        }
    }

    private static void UpgradeBeachSandToAnimePalette()
    {
        Material sandMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Terrain/Mat_SparklingBeachSand.mat");
        if (sandMat == null) return;

        // Luminous warm ivory-cream anime sand dunes with warm apricot troughs & pastel lilac-blue shadows!
        sandMat.SetColor("_BaseColor", new Color(1.00f, 0.94f, 0.78f, 1f));
        sandMat.SetColor("_SandWarmColor", new Color(0.95f, 0.80f, 0.56f, 1f));
        sandMat.SetFloat("_AnimeSandBlend", 0.88f);
        sandMat.SetColor("_ShadowTint", new Color(0.58f, 0.68f, 0.94f, 1f));

        // Glossy warm caramel-golden wet tide-line kissing the turquoise anime seafoam
        sandMat.SetFloat("_EnableWetSand", 1.0f);
        sandMat.SetFloat("_WetSandLevel", -0.55f);
        sandMat.SetFloat("_WetSandRange", 0.65f);
        sandMat.SetColor("_WetSandColor", new Color(0.76f, 0.58f, 0.36f, 1f));
        sandMat.SetFloat("_WetSandSmoothness", 0.78f);

        // Soft painterly breeze ripples + refined pinpoint sunlit diamond sand glints
        sandMat.SetFloat("_SandRippleStrength", 0.28f);
        sandMat.SetFloat("_SandRippleScale", 1.35f);
        sandMat.SetFloat("_SparkleIntensity", 2.8f);
        sandMat.SetFloat("_SparkleDensity", 24.0f);
        sandMat.SetFloat("_SparkleSharpness", 12.0f);
        sandMat.SetFloat("_SparkleThreshold", 0.76f);
        sandMat.SetFloat("_SparkleFadeDistance", 58.0f);
        sandMat.SetColor("_SparkleColor", new Color(1.0f, 0.98f, 0.88f, 1f));
        EditorUtility.SetDirty(sandMat);
    }

    private static void UpgradePalmTrees(Shader propShader)
    {
        Mesh baseFrondMesh = CreateOrUpdatePalmFrondMesh(BeachMeshFolder + "/Mesh_AnimePalmBase.asset", "Mesh_AnimePalmBase", isTip: false);
        Mesh tipFrondMesh = CreateOrUpdatePalmFrondMesh(BeachMeshFolder + "/Mesh_AnimePalmTip.asset", "Mesh_AnimePalmTip", isTip: true);

        Material leafMat = GetOrCreatePropMat(BeachMatFolder + "/Mat_AnimePalmLeaf.mat", propShader);
        leafMat.SetColor("_BaseColor", new Color(0.22f, 0.76f, 0.34f, 1f));
        leafMat.SetColor("_TopColor", new Color(0.64f, 0.94f, 0.34f, 1f));
        leafMat.SetFloat("_TopBlend", 0.82f);
        leafMat.SetFloat("_TopThreshold", 0.32f);
        leafMat.SetColor("_ShadowColor", new Color(0.24f, 0.54f, 0.66f, 1f));
        leafMat.SetFloat("_CelThreshold", 0.14f);
        leafMat.SetFloat("_CelSoftness", 0.10f);
        leafMat.SetColor("_RimColor", new Color(1.0f, 0.98f, 0.68f, 1f));
        leafMat.SetFloat("_RimStrength", 0.62f);
        leafMat.SetFloat("_RimPower", 2.6f);
        leafMat.SetFloat("_WindStrength", 0.13f);
        leafMat.SetFloat("_WindSpeed", 1.75f);
        leafMat.SetFloat("_SnowReceiveScale", 0.25f);
        EditorUtility.SetDirty(leafMat);

        Material trunkMat = GetOrCreatePropMat(BeachMatFolder + "/Mat_AnimePalmTrunk.mat", propShader);
        trunkMat.SetColor("_BaseColor", new Color(0.68f, 0.48f, 0.30f, 1f));
        trunkMat.SetColor("_TopColor", new Color(0.80f, 0.62f, 0.42f, 1f));
        trunkMat.SetFloat("_TopBlend", 0.28f);
        trunkMat.SetColor("_ShadowColor", new Color(0.56f, 0.52f, 0.72f, 1f));
        trunkMat.SetFloat("_CelThreshold", 0.10f);
        trunkMat.SetFloat("_CelSoftness", 0.14f);
        trunkMat.SetColor("_RimColor", new Color(1.0f, 0.92f, 0.72f, 1f));
        trunkMat.SetFloat("_RimStrength", 0.38f);
        trunkMat.SetFloat("_DetailScale", 3.2f);
        trunkMat.SetFloat("_DetailStrength", 0.14f);
        trunkMat.SetFloat("_WindStrength", 0.0f);
        trunkMat.SetFloat("_SnowReceiveScale", 0.35f);
        EditorUtility.SetDirty(trunkMat);

        Material coconutMat = GetOrCreatePropMat(BeachMatFolder + "/Mat_AnimeCoconut.mat", propShader);
        coconutMat.SetColor("_BaseColor", new Color(0.46f, 0.28f, 0.14f, 1f));
        coconutMat.SetColor("_ShadowColor", new Color(0.32f, 0.26f, 0.44f, 1f));
        coconutMat.SetFloat("_RimStrength", 0.45f);
        coconutMat.SetFloat("_SpecStrength", 0.32f);
        coconutMat.SetFloat("_WindStrength", 0.0f);
        EditorUtility.SetDirty(coconutMat);

        GameObject palmRoot = GameObject.Find("--- BEACH_ZONE ---/PalmTrees");
        if (palmRoot == null) return;

        int frondsUpgraded = 0;
        foreach (MeshRenderer mr in palmRoot.GetComponentsInChildren<MeshRenderer>(true))
        {
            string n = mr.gameObject.name;
            MeshFilter mf = mr.GetComponent<MeshFilter>();
            if (n.StartsWith("PalmFrondBase"))
            {
                if (mf != null) mf.sharedMesh = baseFrondMesh;
                mr.sharedMaterial = leafMat;
                frondsUpgraded++;
            }
            else if (n.StartsWith("PalmFrondTip"))
            {
                if (mf != null) mf.sharedMesh = tipFrondMesh;
                mr.sharedMaterial = leafMat;
                frondsUpgraded++;
            }
            else if (n.StartsWith("PalmTrunk"))
            {
                mr.sharedMaterial = trunkMat;
            }
            else if (n.StartsWith("PalmCoconut"))
            {
                mr.sharedMaterial = coconutMat;
            }
            EditorUtility.SetDirty(mr.gameObject);
        }
        Debug.Log($"[AnimeBeachUpgradeTool] Upgraded {frondsUpgraded} anime palm frond meshes across PalmTrees.");
    }

    private static void UpgradeCoastalRocksAndIslands(Shader propShader)
    {
        // Warm anime sandstone/granite coastal rocks with subtle mossy sunlit top & wet base
        Material rockMat = GetOrCreatePropMat(BeachMatFolder + "/Mat_AnimeCoastalRock.mat", propShader);
        rockMat.SetColor("_BaseColor", new Color(0.74f, 0.68f, 0.60f, 1f));
        rockMat.SetColor("_TopColor", new Color(0.84f, 0.80f, 0.70f, 1f));
        rockMat.SetFloat("_TopBlend", 0.55f);
        rockMat.SetFloat("_TopThreshold", 0.52f);
        rockMat.SetColor("_ShadowColor", new Color(0.42f, 0.52f, 0.76f, 1f));
        rockMat.SetFloat("_CelThreshold", 0.16f);
        rockMat.SetFloat("_CelSoftness", 0.12f);
        rockMat.SetColor("_RimColor", new Color(1.0f, 0.95f, 0.78f, 1f));
        rockMat.SetFloat("_RimStrength", 0.45f);
        rockMat.SetFloat("_DetailScale", 0.75f);
        rockMat.SetFloat("_DetailStrength", 0.14f);
        rockMat.SetFloat("_EnableWetBase", 1f);
        rockMat.SetFloat("_WaterLevel", -0.55f);
        rockMat.SetFloat("_SnowReceiveScale", 1.08f);
        rockMat.SetFloat("_SnowSlopeThreshold", 0.45f);
        EditorUtility.SetDirty(rockMat);

        string[] coastalGroups = { "--- BEACH_ZONE ---/CoastalRocks", "--- BEACH_ZONE ---/BeachEndCliffs" };
        foreach (string gp in coastalGroups)
        {
            GameObject g = GameObject.Find(gp);
            if (g == null) continue;
            foreach (MeshRenderer mr in g.GetComponentsInChildren<MeshRenderer>(true))
            {
                mr.sharedMaterial = rockMat;
                EditorUtility.SetDirty(mr);
            }
        }

        // Transform the 3 grey distant ocean ellipsoids into lush green-capped Ghibli tropical islands!
        Material islandMat = GetOrCreatePropMat(BeachMatFolder + "/Mat_AnimeTropicalIsland.mat", propShader);
        islandMat.SetColor("_BaseColor", new Color(0.68f, 0.62f, 0.54f, 1f));
        islandMat.SetColor("_TopColor", new Color(0.28f, 0.76f, 0.42f, 1f));
        islandMat.SetFloat("_TopBlend", 0.95f);
        islandMat.SetFloat("_TopThreshold", 0.36f);
        islandMat.SetColor("_ShadowColor", new Color(0.36f, 0.50f, 0.74f, 1f));
        islandMat.SetFloat("_CelThreshold", 0.15f);
        islandMat.SetFloat("_CelSoftness", 0.14f);
        islandMat.SetColor("_RimColor", new Color(1.0f, 0.96f, 0.80f, 1f));
        islandMat.SetFloat("_RimStrength", 0.50f);
        islandMat.SetFloat("_DetailScale", 0.08f);
        islandMat.SetFloat("_DetailStrength", 0.16f);
        islandMat.SetFloat("_EnableWetBase", 1f);
        islandMat.SetFloat("_WaterLevel", -0.55f);
        islandMat.SetFloat("_SnowReceiveScale", 1.0f);
        islandMat.SetFloat("_SnowSlopeThreshold", 0.42f);
        EditorUtility.SetDirty(islandMat);

        GameObject islands = GameObject.Find("--- HORIZON_BACKDROP ---/DistantOceanIslands");
        if (islands != null)
        {
            foreach (MeshRenderer mr in islands.GetComponentsInChildren<MeshRenderer>(true))
            {
                mr.sharedMaterial = islandMat;
                EditorUtility.SetDirty(mr);
            }
        }
    }

    private static void UpgradeWoodenPier(Shader propShader)
    {
        Material pierWoodMat = GetOrCreatePropMat(BeachMatFolder + "/Mat_AnimePierWood.mat", propShader);
        pierWoodMat.SetColor("_BaseColor", new Color(0.76f, 0.52f, 0.32f, 1f));
        pierWoodMat.SetColor("_TopColor", new Color(0.84f, 0.62f, 0.40f, 1f));
        pierWoodMat.SetFloat("_TopBlend", 0.45f);
        pierWoodMat.SetFloat("_TopThreshold", 0.65f);
        pierWoodMat.SetColor("_ShadowColor", new Color(0.42f, 0.46f, 0.68f, 1f));
        pierWoodMat.SetFloat("_CelThreshold", 0.14f);
        pierWoodMat.SetFloat("_CelSoftness", 0.12f);
        pierWoodMat.SetColor("_RimColor", new Color(1.0f, 0.92f, 0.74f, 1f));
        pierWoodMat.SetFloat("_RimStrength", 0.38f);
        pierWoodMat.SetFloat("_DetailScale", 1.6f);
        pierWoodMat.SetFloat("_DetailStrength", 0.12f);
        pierWoodMat.SetFloat("_EnableWetBase", 1f);
        pierWoodMat.SetFloat("_WaterLevel", -0.55f);
        pierWoodMat.SetFloat("_SnowReceiveScale", 0.72f);
        pierWoodMat.SetFloat("_SnowSlopeThreshold", 0.62f);
        EditorUtility.SetDirty(pierWoodMat);

        Material pierDarkWoodMat = GetOrCreatePropMat(BeachMatFolder + "/Mat_AnimePierPiling.mat", propShader);
        pierDarkWoodMat.SetColor("_BaseColor", new Color(0.54f, 0.35f, 0.22f, 1f));
        pierDarkWoodMat.SetColor("_ShadowColor", new Color(0.32f, 0.38f, 0.58f, 1f));
        pierDarkWoodMat.SetFloat("_CelThreshold", 0.16f);
        pierDarkWoodMat.SetFloat("_CelSoftness", 0.12f);
        pierDarkWoodMat.SetFloat("_RimStrength", 0.35f);
        pierDarkWoodMat.SetFloat("_EnableWetBase", 1f);
        pierDarkWoodMat.SetFloat("_WaterLevel", -0.55f);
        pierDarkWoodMat.SetFloat("_SnowReceiveScale", 0.72f);
        EditorUtility.SetDirty(pierDarkWoodMat);

        Material lanternGlowMat = GetOrCreatePropMat(BeachMatFolder + "/Mat_AnimeLanternGlow.mat", propShader);
        lanternGlowMat.SetColor("_BaseColor", new Color(1.0f, 0.88f, 0.54f, 1f));
        lanternGlowMat.SetColor("_EmissionColor", new Color(1.4f, 0.96f, 0.42f, 1f));
        lanternGlowMat.SetFloat("_SnowReceiveScale", 0f);
        EditorUtility.SetDirty(lanternGlowMat);

        GameObject pier = GameObject.Find("--- BEACH_ZONE ---/WoodenPier");
        if (pier == null) return;

        int lanternCount = 0;
        foreach (MeshRenderer mr in pier.GetComponentsInChildren<MeshRenderer>(true))
        {
            string n = mr.gameObject.name.ToLowerInvariant();
            if (n.Contains("lantern") && (n.Contains("glass") || n.Contains("bulb") || n.Contains("glow") || n.Contains("head") || n.Contains("lamp")))
            {
                mr.sharedMaterial = lanternGlowMat;
                EnsureLanternPointLight(mr.transform, ++lanternCount);
            }
            else if (n.Contains("piling") || n.Contains("post") || n.Contains("pole") || n.Contains("pillar"))
            {
                mr.sharedMaterial = pierDarkWoodMat;
            }
            else if (!n.Contains("lantern"))
            {
                mr.sharedMaterial = pierWoodMat;
            }
            EditorUtility.SetDirty(mr.gameObject);
        }
    }

    private static void EnsureLanternPointLight(Transform lanternT, int index)
    {
        Transform existing = lanternT.Find("PierLanternPointLight");
        GameObject lightGo = existing != null ? existing.gameObject : new GameObject("PierLanternPointLight");
        lightGo.transform.SetParent(lanternT, false);
        lightGo.transform.localPosition = new Vector3(0f, 0.05f, 0f);

        Light pt = lightGo.GetComponent<Light>();
        if (pt == null) pt = lightGo.AddComponent<Light>();
        pt.type = LightType.Point;
        pt.color = new Color(1.0f, 0.78f, 0.44f, 1f);
        pt.intensity = 2.6f;
        pt.range = 11.5f;
        pt.shadows = LightShadows.None;
        EditorUtility.SetDirty(lightGo);
    }

    private static void BuildAnimeBeachProps(Shader propShader)
    {
        GameObject beachZone = GameObject.Find("--- BEACH_ZONE ---");
        if (beachZone == null) return;

        Transform existingProps = beachZone.transform.Find("AnimeBeachProps");
        if (existingProps != null)
            Object.DestroyImmediate(existingProps.gameObject);

        GameObject propsRoot = new GameObject("AnimeBeachProps");
        propsRoot.transform.SetParent(beachZone.transform, false);

        Mesh umbrellaCanopyMesh = CreateOrUpdateUmbrellaCanopyMesh(BeachMeshFolder + "/Mesh_AnimeUmbrellaCanopy.asset");
        Mesh torusMesh = CreateOrUpdateLifebuoyMesh(BeachMeshFolder + "/Mesh_AnimeLifebuoy.asset");

        Material coralMat = CreatePastelMat(BeachMatFolder + "/Mat_AnimeCoralPink.mat", propShader, new Color(0.98f, 0.44f, 0.48f, 1f));
        Material creamMat = CreatePastelMat(BeachMatFolder + "/Mat_AnimeCreamWhite.mat", propShader, new Color(0.99f, 0.96f, 0.88f, 1f));
        Material skyBlueMat = CreatePastelMat(BeachMatFolder + "/Mat_AnimeSkyBlue.mat", propShader, new Color(0.28f, 0.74f, 0.98f, 1f));
        Material mintMat = CreatePastelMat(BeachMatFolder + "/Mat_AnimeMintTowel.mat", propShader, new Color(0.46f, 0.90f, 0.78f, 1f));
        Material peachMat = CreatePastelMat(BeachMatFolder + "/Mat_AnimePeachTowel.mat", propShader, new Color(1.0f, 0.74f, 0.56f, 1f));
        Material starOrangeMat = CreatePastelMat(BeachMatFolder + "/Mat_AnimeStarfish.mat", propShader, new Color(1.0f, 0.52f, 0.34f, 1f));
        Material poleWoodMat = AssetDatabase.LoadAssetAtPath<Material>(BeachMatFolder + "/Mat_AnimePierWood.mat");

        // 1. Coral-Pink & Cream Anime Beach Umbrella + Mint Beach Towel (West of Pier)
        CreateBeachUmbrella(propsRoot.transform, "AnimeUmbrella_West", new Vector3(-9.5f, 0.10f, -61.0f), 14f, -8f, umbrellaCanopyMesh, coralMat, creamMat, poleWoodMat);
        CreateBeachTowel(propsRoot.transform, "BeachTowel_West", new Vector3(-8.4f, 0.14f, -62.2f), 18f, mintMat);

        // 2. Sky-Blue & Cream Anime Beach Umbrella + Peach Beach Towel (East of Pier)
        CreateBeachUmbrella(propsRoot.transform, "AnimeUmbrella_East", new Vector3(11.5f, 0.14f, -60.5f), -12f, 9f, umbrellaCanopyMesh, skyBlueMat, creamMat, poleWoodMat);
        CreateBeachTowel(propsRoot.transform, "BeachTowel_East", new Vector3(12.6f, 0.17f, -61.8f), -15f, peachMat);

        // 3. Red-White Lifebuoy resting charmingly near the Pier deck!
        GameObject lifebuoy = new GameObject("PierLifebuoy");
        lifebuoy.transform.SetParent(propsRoot.transform, false);
        lifebuoy.transform.position = new Vector3(-2.35f, 0.56f, -74.5f);
        lifebuoy.transform.rotation = Quaternion.Euler(15f, 30f, 78f);
        lifebuoy.transform.localScale = Vector3.one * 0.42f;
        lifebuoy.AddComponent<MeshFilter>().sharedMesh = torusMesh;
        lifebuoy.AddComponent<MeshRenderer>().sharedMaterial = coralMat;

        // 4. Cute starfish dotting the warm sunlit sand near the shoreline
        Vector3[] starfishPos =
        {
            new Vector3(-5.8f, -0.22f, -65.8f),
            new Vector3(6.4f, -0.18f, -65.2f),
            new Vector3(15.2f, -0.24f, -66.0f),
            new Vector3(-14.5f, -0.20f, -65.6f)
        };
        for (int i = 0; i < starfishPos.Length; i++)
        {
            CreateStarfish(propsRoot.transform, $"BeachStarfish_{i}", starfishPos[i], i * 47f, starOrangeMat);
        }

        EditorUtility.SetDirty(propsRoot);
    }

    private static void CreateBeachUmbrella(Transform parent, string name, Vector3 pos, float tiltX, float tiltZ, Mesh canopyMesh, Material colorMat, Material stripeMat, Material poleMat)
    {
        GameObject root = new GameObject(name);
        root.transform.SetParent(parent, false);
        root.transform.position = pos;
        root.transform.rotation = Quaternion.Euler(tiltX, 0f, tiltZ);

        GameObject pole = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        pole.name = "Pole";
        pole.transform.SetParent(root.transform, false);
        pole.transform.localPosition = new Vector3(0f, 1.35f, 0f);
        pole.transform.localScale = new Vector3(0.08f, 1.4f, 0.08f);
        if (poleMat != null) pole.GetComponent<MeshRenderer>().sharedMaterial = poleMat;

        GameObject canopy = new GameObject("Canopy");
        canopy.transform.SetParent(root.transform, false);
        canopy.transform.localPosition = new Vector3(0f, 2.65f, 0f);
        canopy.transform.localScale = new Vector3(1.85f, 0.65f, 1.85f);
        canopy.AddComponent<MeshFilter>().sharedMesh = canopyMesh;
        canopy.AddComponent<MeshRenderer>().sharedMaterial = colorMat;

        // Cream top finial knob for cute anime silhouette
        GameObject finial = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        finial.name = "Finial";
        finial.transform.SetParent(root.transform, false);
        finial.transform.localPosition = new Vector3(0f, 2.75f, 0f);
        finial.transform.localScale = Vector3.one * 0.16f;
        finial.GetComponent<MeshRenderer>().sharedMaterial = stripeMat;
        Object.DestroyImmediate(finial.GetComponent<Collider>());
    }

    private static void CreateBeachTowel(Transform parent, string name, Vector3 pos, float yaw, Material mat)
    {
        GameObject towel = GameObject.CreatePrimitive(PrimitiveType.Cube);
        towel.name = name;
        towel.transform.SetParent(parent, false);
        towel.transform.position = pos;
        towel.transform.rotation = Quaternion.Euler(4f, yaw, 0f);
        towel.transform.localScale = new Vector3(1.15f, 0.03f, 2.0f);
        towel.GetComponent<MeshRenderer>().sharedMaterial = mat;
        Object.DestroyImmediate(towel.GetComponent<Collider>());
    }

    private static void CreateStarfish(Transform parent, string name, Vector3 pos, float yaw, Material mat)
    {
        GameObject star = new GameObject(name);
        star.transform.SetParent(parent, false);
        star.transform.position = pos;
        star.transform.rotation = Quaternion.Euler(5f, yaw, 0f);

        for (int a = 0; a < 5; a++)
        {
            GameObject arm = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            arm.name = $"Arm_{a}";
            arm.transform.SetParent(star.transform, false);
            float ang = a * 72f * Mathf.Deg2Rad;
            arm.transform.localPosition = new Vector3(Mathf.Sin(ang) * 0.11f, 0.02f, Mathf.Cos(ang) * 0.11f);
            arm.transform.localRotation = Quaternion.Euler(90f, a * 72f, 0f);
            arm.transform.localScale = new Vector3(0.08f, 0.13f, 0.045f);
            arm.GetComponent<MeshRenderer>().sharedMaterial = mat;
            Object.DestroyImmediate(arm.GetComponent<Collider>());
        }
    }

    // ============================================================
    // Procedural Stylized Anime Meshes
    // ============================================================
    private static Mesh CreateOrUpdatePalmFrondMesh(string assetPath, string meshName, bool isTip)
    {
        Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(assetPath);
        bool isNew = mesh == null;
        if (isNew) mesh = new Mesh();

        mesh.Clear();
        mesh.name = meshName;

        int segZ = 8;
        int ringVerts = 3; // Left edge, Center spine ridge, Right edge (V-folded palm leaf!)
        Vector3[] verts = new Vector3[(segZ + 1) * ringVerts * 2]; // top + bottom for solid double-sided silhouette
        Vector2[] uvs = new Vector2[verts.Length];

        int halfCount = (segZ + 1) * ringVerts;
        for (int iz = 0; iz <= segZ; iz++)
        {
            float t = (float)iz / segZ; // 0 = base, 1 = tip
            // Overlap joint by ~10% so PalmFrondBase and PalmFrondTip weld into one seamless arched Ghibli frond!
            float z = isTip
                ? Mathf.Lerp(-0.62f, 0.52f, t)
                : Mathf.Lerp(-0.52f, 0.60f, t);

            // Graceful leaf width taper + natural anime arch along Z
            float width = isTip
                ? Mathf.Lerp(0.60f, 0.02f, Mathf.Pow(t, 1.12f))
                : Mathf.Lerp(0.32f, 0.58f, Mathf.Sin(t * Mathf.PI * 0.68f + 0.30f));
            float archY = isTip
                ? Mathf.Lerp(0.18f, -0.32f, t * t)
                : Mathf.Sin(t * Mathf.PI * 0.85f) * 0.24f;
            float vDrop = width * 0.52f;

            int row = iz * ringVerts;
            // Top surface (Left, Spine, Right)
            verts[row + 0] = new Vector3(-width, archY - vDrop, z);
            verts[row + 1] = new Vector3(0f, archY + 0.14f, z);
            verts[row + 2] = new Vector3(width, archY - vDrop, z);
            // Continuous UV.y along full frond (Base: 0.0 -> 0.5, Tip: 0.5 -> 1.0)
            // so wind vertex displacement stays 100% seamless across Base & Tip even in 3.5x storm gale!
            float uvY = isTip ? (0.5f + t * 0.5f) : (t * 0.5f);
            uvs[row + 0] = new Vector2(0f, uvY);
            uvs[row + 1] = new Vector2(0.5f, uvY);
            uvs[row + 2] = new Vector2(1f, uvY);

            // Bottom surface slightly below for clean shadow casting & underside lighting
            int bRow = halfCount + row;
            verts[bRow + 0] = verts[row + 0] + new Vector3(0f, -0.05f, 0f);
            verts[bRow + 1] = verts[row + 1] + new Vector3(0f, -0.08f, 0f);
            verts[bRow + 2] = verts[row + 2] + new Vector3(0f, -0.05f, 0f);
            uvs[bRow + 0] = uvs[row + 0];
            uvs[bRow + 1] = uvs[row + 1];
            uvs[bRow + 2] = uvs[row + 2];
        }

        int[] tris = new int[segZ * 2 * 6 * 2];
        int ti = 0;
        for (int iz = 0; iz < segZ; iz++)
        {
            int r0 = iz * ringVerts;
            int r1 = (iz + 1) * ringVerts;

            // Top side (2 quads per Z segment)
            for (int q = 0; q < 2; q++)
            {
                tris[ti++] = r0 + q;
                tris[ti++] = r1 + q;
                tris[ti++] = r1 + q + 1;

                tris[ti++] = r0 + q;
                tris[ti++] = r1 + q + 1;
                tris[ti++] = r0 + q + 1;
            }

            // Bottom side (flipped winding)
            int br0 = halfCount + r0;
            int br1 = halfCount + r1;
            for (int q = 0; q < 2; q++)
            {
                tris[ti++] = br0 + q;
                tris[ti++] = br1 + q + 1;
                tris[ti++] = br1 + q;

                tris[ti++] = br0 + q;
                tris[ti++] = br0 + q + 1;
                tris[ti++] = br1 + q + 1;
            }
        }

        mesh.vertices = verts;
        mesh.uv = uvs;
        mesh.triangles = tris;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();

        if (isNew) AssetDatabase.CreateAsset(mesh, assetPath);
        else EditorUtility.SetDirty(mesh);
        return mesh;
    }

    private static Mesh CreateOrUpdateUmbrellaCanopyMesh(string assetPath)
    {
        Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(assetPath);
        bool isNew = mesh == null;
        if (isNew) mesh = new Mesh();
        mesh.Clear();
        mesh.name = "Mesh_AnimeUmbrellaCanopy";

        int segs = 12;
        int rings = 4;
        Vector3[] verts = new Vector3[(rings + 1) * (segs + 1) * 2];
        Vector2[] uvs = new Vector2[verts.Length];
        int half = (rings + 1) * (segs + 1);

        for (int r = 0; r <= rings; r++)
        {
            float tr = (float)r / rings;
            float radius = tr;
            float y = -0.75f * Mathf.Pow(tr, 1.55f);
            for (int s = 0; s <= segs; s++)
            {
                float ang = ((float)s / segs) * Mathf.PI * 2f;
                float scallop = (r == rings) ? Mathf.Abs(Mathf.Sin(ang * 4f)) * 0.06f : 0f;
                int idx = r * (segs + 1) + s;
                verts[idx] = new Vector3(Mathf.Cos(ang) * radius, y + scallop, Mathf.Sin(ang) * radius);
                uvs[idx] = new Vector2((float)s / segs, tr);
                verts[half + idx] = verts[idx] + new Vector3(0f, -0.04f, 0f);
                uvs[half + idx] = uvs[idx];
            }
        }

        int[] tris = new int[rings * segs * 6 * 2];
        int ti = 0;
        for (int r = 0; r < rings; r++)
        {
            for (int s = 0; s < segs; s++)
            {
                int v00 = r * (segs + 1) + s;
                int v10 = v00 + 1;
                int v01 = v00 + (segs + 1);
                int v11 = v01 + 1;

                tris[ti++] = v00; tris[ti++] = v11; tris[ti++] = v01;
                tris[ti++] = v00; tris[ti++] = v10; tris[ti++] = v11;

                tris[ti++] = half + v00; tris[ti++] = half + v01; tris[ti++] = half + v11;
                tris[ti++] = half + v00; tris[ti++] = half + v11; tris[ti++] = half + v10;
            }
        }

        mesh.vertices = verts;
        mesh.uv = uvs;
        mesh.triangles = tris;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        if (isNew) AssetDatabase.CreateAsset(mesh, assetPath);
        else EditorUtility.SetDirty(mesh);
        return mesh;
    }

    private static Mesh CreateOrUpdateLifebuoyMesh(string assetPath)
    {
        Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(assetPath);
        bool isNew = mesh == null;
        if (isNew) mesh = new Mesh();
        mesh.Clear();
        mesh.name = "Mesh_AnimeLifebuoy";

        int mainSegs = 20;
        int tubeSegs = 10;
        float R = 0.72f;
        float r = 0.24f;

        Vector3[] verts = new Vector3[(mainSegs + 1) * (tubeSegs + 1)];
        Vector2[] uvs = new Vector2[verts.Length];
        for (int i = 0; i <= mainSegs; i++)
        {
            float u = (float)i / mainSegs * Mathf.PI * 2f;
            float cu = Mathf.Cos(u), su = Mathf.Sin(u);
            for (int j = 0; j <= tubeSegs; j++)
            {
                float v = (float)j / tubeSegs * Mathf.PI * 2f;
                float cv = Mathf.Cos(v), sv = Mathf.Sin(v);
                int idx = i * (tubeSegs + 1) + j;
                verts[idx] = new Vector3((R + r * cv) * cu, r * sv, (R + r * cv) * su);
                uvs[idx] = new Vector2((float)i / mainSegs, (float)j / tubeSegs);
            }
        }

        int[] tris = new int[mainSegs * tubeSegs * 6];
        int ti = 0;
        for (int i = 0; i < mainSegs; i++)
        {
            for (int j = 0; j < tubeSegs; j++)
            {
                int a = i * (tubeSegs + 1) + j;
                int b = a + (tubeSegs + 1);
                tris[ti++] = a; tris[ti++] = b + 1; tris[ti++] = b;
                tris[ti++] = a; tris[ti++] = a + 1; tris[ti++] = b + 1;
            }
        }

        mesh.vertices = verts;
        mesh.uv = uvs;
        mesh.triangles = tris;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        if (isNew) AssetDatabase.CreateAsset(mesh, assetPath);
        else EditorUtility.SetDirty(mesh);
        return mesh;
    }

    private static Material CreatePastelMat(string path, Shader shader, Color baseColor)
    {
        Material m = GetOrCreatePropMat(path, shader);
        m.SetColor("_BaseColor", baseColor);
        m.SetColor("_ShadowColor", new Color(0.46f, 0.54f, 0.78f, 1f));
        m.SetFloat("_CelThreshold", 0.14f);
        m.SetFloat("_CelSoftness", 0.10f);
        m.SetColor("_RimColor", new Color(1.0f, 0.97f, 0.84f, 1f));
        m.SetFloat("_RimStrength", 0.45f);
        m.SetFloat("_DetailStrength", 0.04f);
        m.SetFloat("_SnowReceiveScale", 0.75f);
        EditorUtility.SetDirty(m);
        return m;
    }

    private static Material GetOrCreatePropMat(string path, Shader shader)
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
