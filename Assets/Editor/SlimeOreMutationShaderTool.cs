using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class SlimeOreMutationShaderTool
{
    private const string SlimeShaderName = "Custom/AnimeSlimeJellyURP";
    private const string CrystalOreShaderName = "Custom/AnimeCrystalOreMutationURP";
    private const string SlimeMatFolder = "Assets/Materials/Slime";

    [MenuItem("Tools/Anime Shaders/Setup Slime, Glowing Ores & Mutated Crops")]
    public static void SetupAll()
    {
        Shader slimeShader = Shader.Find(SlimeShaderName);
        Shader oreShader = Shader.Find(CrystalOreShaderName);

        if (slimeShader == null || oreShader == null)
        {
            Debug.LogError($"[SlimeOreMutationShaderTool] Missing shaders. Slime={slimeShader != null}, Ore/Mutation={oreShader != null}");
            return;
        }

        EnsureFolder(SlimeMatFolder);

        // 1. Setup multi-layer translucent Anime Slime Jelly materials + Prefab + Scene Slimes
        SetupSlimeMaterialsAndPrefab(slimeShader);

        // 2. Setup Glowing Ores & Cave Crystals
        SetupOresAndCrystals(oreShader);

        // 3. Setup Sparkling Mutated Crop materials
        SetupMutationMaterials(oreShader);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        EditorSceneManager.SaveOpenScenes();

        Debug.Log("[SlimeOreMutationShaderTool] Upgraded Slimes (Translucent Fresnel Jelly + Wobble), Glowing Ores/Crystals, and Sparkling Mutated Crops!");
    }

    private static void SetupSlimeMaterialsAndPrefab(Shader slimeShader)
    {
        // Outer glassy translucent jelly membrane (Queue 3000)
        Material outerJelly = GetOrCreateMat(SlimeMatFolder + "/Mat_AnimeSlime_OuterJelly.mat", slimeShader);
        outerJelly.SetColor("_BaseColor", new Color(0.18f, 0.84f, 1.0f, 0.50f));
        outerJelly.SetColor("_CoreColor", new Color(0.08f, 0.56f, 0.96f, 1.0f));
        outerJelly.SetColor("_ShadowColor", new Color(0.22f, 0.52f, 0.90f, 1.0f));
        outerJelly.SetFloat("_AlphaMin", 0.28f);
        outerJelly.SetFloat("_AlphaMax", 0.88f);
        outerJelly.SetFloat("_IsCoreLayer", 0f);
        outerJelly.SetColor("_FresnelColor", new Color(0.76f, 0.98f, 1.0f, 1.0f));
        outerJelly.SetFloat("_FresnelPower", 2.4f);
        outerJelly.SetFloat("_FresnelIntensity", 1.55f);
        outerJelly.SetColor("_SpecColor", Color.white);
        outerJelly.SetFloat("_SpecSharpness", 90f);
        outerJelly.SetFloat("_SpecThreshold", 0.60f);
        outerJelly.SetFloat("_SpecStrength", 1.45f);
        outerJelly.SetColor("_SubsurfaceColor", new Color(0.38f, 0.95f, 1.0f, 1.0f));
        outerJelly.SetFloat("_SubsurfaceStrength", 0.78f);
        outerJelly.SetFloat("_CausticStrength", 0.34f);
        outerJelly.SetFloat("_CausticScale", 5.2f);
        outerJelly.SetColor("_EmissionColor", new Color(0.05f, 0.24f, 0.38f, 1.0f));
        ApplySharedSlimeWobble(outerJelly);
        outerJelly.renderQueue = 3000;
        EditorUtility.SetDirty(outerJelly);

        // Middle translucent jelly layer (Queue 2995)
        Material midJelly = GetOrCreateMat(SlimeMatFolder + "/Mat_AnimeSlime_MidJelly.mat", slimeShader);
        midJelly.SetColor("_BaseColor", new Color(0.12f, 0.74f, 0.98f, 0.45f));
        midJelly.SetColor("_CoreColor", new Color(0.06f, 0.44f, 0.92f, 1.0f));
        midJelly.SetColor("_ShadowColor", new Color(0.16f, 0.44f, 0.86f, 1.0f));
        midJelly.SetFloat("_AlphaMin", 0.22f);
        midJelly.SetFloat("_AlphaMax", 0.65f);
        midJelly.SetFloat("_IsCoreLayer", 0f);
        midJelly.SetColor("_FresnelColor", new Color(0.55f, 0.92f, 1.0f, 1.0f));
        midJelly.SetFloat("_FresnelPower", 2.8f);
        midJelly.SetFloat("_FresnelIntensity", 0.95f);
        midJelly.SetFloat("_SpecStrength", 0.55f);
        midJelly.SetColor("_SubsurfaceColor", new Color(0.30f, 0.90f, 1.0f, 1.0f));
        midJelly.SetFloat("_SubsurfaceStrength", 0.55f);
        midJelly.SetFloat("_CausticStrength", 0.42f);
        midJelly.SetFloat("_CausticScale", 6.0f);
        midJelly.SetColor("_EmissionColor", new Color(0.06f, 0.26f, 0.44f, 1.0f));
        ApplySharedSlimeWobble(midJelly);
        midJelly.renderQueue = 2995;
        EditorUtility.SetDirty(midJelly);

        // Inner luminous jelly core heart (Queue 2990)
        Material innerCore = GetOrCreateMat(SlimeMatFolder + "/Mat_AnimeSlime_InnerCore.mat", slimeShader);
        innerCore.SetColor("_BaseColor", new Color(0.12f, 0.66f, 1.0f, 1.0f));
        innerCore.SetColor("_CoreColor", new Color(0.06f, 0.36f, 0.84f, 1.0f));
        innerCore.SetColor("_ShadowColor", new Color(0.14f, 0.38f, 0.80f, 1.0f));
        innerCore.SetFloat("_AlphaMin", 0.82f);
        innerCore.SetFloat("_AlphaMax", 0.96f);
        innerCore.SetFloat("_IsCoreLayer", 1f);
        innerCore.SetColor("_FresnelColor", new Color(0.52f, 0.94f, 1.0f, 1.0f));
        innerCore.SetFloat("_FresnelPower", 2.2f);
        innerCore.SetFloat("_FresnelIntensity", 0.85f);
        innerCore.SetFloat("_SpecStrength", 0.40f);
        innerCore.SetColor("_SubsurfaceColor", new Color(0.42f, 0.95f, 1.0f, 1.0f));
        innerCore.SetFloat("_SubsurfaceStrength", 0.72f);
        innerCore.SetFloat("_CausticStrength", 0.28f);
        innerCore.SetColor("_EmissionColor", new Color(0.10f, 0.36f, 0.58f, 1.0f));
        ApplySharedSlimeWobble(innerCore);
        innerCore.renderQueue = 2990;
        EditorUtility.SetDirty(innerCore);

        // Apply to Slime.prefab
        string slimePrefabPath = "Assets/Prefabs/Slime.prefab";
        if (File.Exists(slimePrefabPath))
        {
            GameObject prefabRoot = PrefabUtility.LoadPrefabContents(slimePrefabPath);
            ApplyJellyToSlimeHierarchy(prefabRoot, outerJelly, midJelly, innerCore);
            PrefabUtility.SaveAsPrefabAsset(prefabRoot, slimePrefabPath);
            PrefabUtility.UnloadPrefabContents(prefabRoot);
        }

        // Also apply to all Slime instances currently in the active scene
        SlimeWander[] sceneSlimes = Object.FindObjectsByType<SlimeWander>(FindObjectsInactive.Include);
        foreach (SlimeWander sw in sceneSlimes)
        {
            if (sw == null) continue;
            ApplyJellyToSlimeHierarchy(sw.gameObject, outerJelly, midJelly, innerCore);
            EditorUtility.SetDirty(sw.gameObject);
        }

        // Upgrade Slime Jar & Slime Lantern glow materials too!
        UpgradeSlimePropMat("Assets/Prefabs/Building/Mat_BuildSlimeJar.mat", slimeShader,
            baseCol: new Color(0.22f, 0.88f, 1.0f, 0.65f),
            coreCol: new Color(0.08f, 0.54f, 0.92f, 1f),
            emissive: new Color(0.10f, 0.36f, 0.52f, 1f),
            wobbleSquash: 0.03f, wobbleRipple: 0.02f);

        UpgradeSlimePropMat("Assets/Prefabs/Crafting/Mat_CraftSlimeGlow.mat", slimeShader,
            baseCol: new Color(0.28f, 0.95f, 0.88f, 0.78f),
            coreCol: new Color(0.12f, 0.72f, 0.88f, 1f),
            emissive: new Color(0.28f, 0.85f, 0.95f, 1f),
            wobbleSquash: 0.035f, wobbleRipple: 0.02f);
    }

    private static void ApplySharedSlimeWobble(Material mat)
    {
        mat.SetFloat("_WobbleSpeed", 3.3f);
        mat.SetFloat("_SquashAmount", 0.075f);
        mat.SetFloat("_RippleAmount", 0.042f);
        mat.SetFloat("_RippleFreq", 4.4f);
        mat.SetFloat("_WobblePivotY", -0.25f);
        mat.SetFloat("_WobbleHeight", 1.15f);
    }

    private static void ApplyJellyToSlimeHierarchy(GameObject root, Material outerJelly, Material midJelly, Material innerCore)
    {
        if (root == null) return;

        if (root.GetComponent<SlimeJellyAnimator>() == null)
            root.AddComponent<SlimeJellyAnimator>();

        Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
        foreach (Renderer r in renderers)
        {
            if (r == null) continue;
            string n = r.gameObject.name;

            // Keep eyes/mouth/blush (Sphere.003, Plane, Plane.001) crisp & opaque!
            if (n == "Sphere.004")
            {
                r.sharedMaterial = outerJelly;
                EditorUtility.SetDirty(r);
            }
            else if (n == "Sphere" || n == "Sphere.001")
            {
                r.sharedMaterial = midJelly;
                EditorUtility.SetDirty(r);
            }
            else if (n == "Sphere.005")
            {
                r.sharedMaterial = innerCore;
                EditorUtility.SetDirty(r);
            }
        }
    }

    private static void UpgradeSlimePropMat(string path, Shader slimeShader, Color baseCol, Color coreCol, Color emissive, float wobbleSquash, float wobbleRipple)
    {
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null) return;
        mat.shader = slimeShader;
        mat.SetColor("_BaseColor", baseCol);
        mat.SetColor("_CoreColor", coreCol);
        mat.SetColor("_ShadowColor", new Color(0.18f, 0.46f, 0.80f, 1f));
        mat.SetFloat("_AlphaMin", 0.48f);
        mat.SetFloat("_AlphaMax", 0.92f);
        mat.SetFloat("_IsCoreLayer", 0f);
        mat.SetColor("_FresnelColor", new Color(0.75f, 0.98f, 1.0f, 1f));
        mat.SetFloat("_FresnelPower", 2.3f);
        mat.SetFloat("_FresnelIntensity", 1.35f);
        mat.SetFloat("_SpecStrength", 1.25f);
        mat.SetColor("_EmissionColor", emissive);
        mat.SetFloat("_WobbleSpeed", 2.4f);
        mat.SetFloat("_SquashAmount", wobbleSquash);
        mat.SetFloat("_RippleAmount", wobbleRipple);
        mat.SetFloat("_WobbleHeight", 0.8f);
        mat.renderQueue = 3000;
        EditorUtility.SetDirty(mat);
    }

    private static void SetupOresAndCrystals(Shader oreShader)
    {
        // Copper Ore — warm burnished orange-gold metallic shimmer
        ConfigureOreMat("Assets/Materials/Mat_CaveOre_CopperOre.mat", oreShader,
            baseCol: new Color(0.82f, 0.42f, 0.20f, 1f),
            topCol: new Color(1.0f, 0.72f, 0.42f, 1f),
            shadowCol: new Color(0.42f, 0.24f, 0.26f, 1f),
            auraCol: new Color(1.45f, 0.72f, 0.26f, 1f), auraInt: 0.75f,
            emissiveCol: new Color(0.42f, 0.16f, 0.04f, 1f), emissiveStr: 0.65f,
            veinStr: 0.35f, sparkleCol: new Color(1.8f, 1.3f, 0.7f, 1f), sparkleInt: 1.45f, sparkleThresh: 0.955f,
            shimmerInt: 0.45f, iridescence: 0.08f, metallic: 1.05f, pulseSpeed: 1.8f);
        ConfigureOreMat("Assets/Materials/Blockout/Mat_Ore_Copper.mat", oreShader,
            baseCol: new Color(0.82f, 0.42f, 0.20f, 1f),
            topCol: new Color(1.0f, 0.72f, 0.42f, 1f),
            shadowCol: new Color(0.42f, 0.24f, 0.26f, 1f),
            auraCol: new Color(1.45f, 0.72f, 0.26f, 1f), auraInt: 0.75f,
            emissiveCol: new Color(0.42f, 0.16f, 0.04f, 1f), emissiveStr: 0.65f,
            veinStr: 0.35f, sparkleCol: new Color(1.8f, 1.3f, 0.7f, 1f), sparkleInt: 1.45f, sparkleThresh: 0.955f,
            shimmerInt: 0.45f, iridescence: 0.08f, metallic: 1.05f, pulseSpeed: 1.8f);

        // Iron Ore — crisp cool steel-slate glint
        ConfigureOreMat("Assets/Materials/Mat_CaveOre_IronOre.mat", oreShader,
            baseCol: new Color(0.56f, 0.62f, 0.70f, 1f),
            topCol: new Color(0.86f, 0.92f, 1.0f, 1f),
            shadowCol: new Color(0.28f, 0.34f, 0.48f, 1f),
            auraCol: new Color(0.76f, 0.94f, 1.30f, 1f), auraInt: 0.68f,
            emissiveCol: new Color(0.16f, 0.22f, 0.34f, 1f), emissiveStr: 0.55f,
            veinStr: 0.25f, sparkleCol: new Color(1.5f, 1.75f, 2.0f, 1f), sparkleInt: 1.45f, sparkleThresh: 0.955f,
            shimmerInt: 0.50f, iridescence: 0.06f, metallic: 1.15f, pulseSpeed: 1.6f);
        ConfigureOreMat("Assets/Materials/Blockout/Mat_Ore_Iron.mat", oreShader,
            baseCol: new Color(0.56f, 0.62f, 0.70f, 1f),
            topCol: new Color(0.86f, 0.92f, 1.0f, 1f),
            shadowCol: new Color(0.28f, 0.34f, 0.48f, 1f),
            auraCol: new Color(0.76f, 0.94f, 1.30f, 1f), auraInt: 0.68f,
            emissiveCol: new Color(0.16f, 0.22f, 0.34f, 1f), emissiveStr: 0.55f,
            veinStr: 0.25f, sparkleCol: new Color(1.5f, 1.75f, 2.0f, 1f), sparkleInt: 1.45f, sparkleThresh: 0.955f,
            shimmerInt: 0.50f, iridescence: 0.06f, metallic: 1.15f, pulseSpeed: 1.6f);

        // Tin Ore — luminous pale frost-mint silver
        ConfigureOreMat("Assets/Materials/Mat_CaveOre_TinOre.mat", oreShader,
            baseCol: new Color(0.68f, 0.78f, 0.76f, 1f),
            topCol: new Color(0.92f, 0.98f, 0.96f, 1f),
            shadowCol: new Color(0.32f, 0.44f, 0.52f, 1f),
            auraCol: new Color(0.72f, 1.25f, 1.18f, 1f), auraInt: 0.78f,
            emissiveCol: new Color(0.18f, 0.34f, 0.34f, 1f), emissiveStr: 0.58f,
            veinStr: 0.30f, sparkleCol: new Color(1.5f, 1.95f, 1.85f, 1f), sparkleInt: 1.6f, sparkleThresh: 0.95f,
            shimmerInt: 0.52f, iridescence: 0.12f, metallic: 1.1f, pulseSpeed: 1.9f);
        ConfigureOreMat("Assets/Materials/Blockout/Mat_Ore_Tin.mat", oreShader,
            baseCol: new Color(0.68f, 0.78f, 0.76f, 1f),
            topCol: new Color(0.92f, 0.98f, 0.96f, 1f),
            shadowCol: new Color(0.32f, 0.44f, 0.52f, 1f),
            auraCol: new Color(0.72f, 1.25f, 1.18f, 1f), auraInt: 0.78f,
            emissiveCol: new Color(0.18f, 0.34f, 0.34f, 1f), emissiveStr: 0.58f,
            veinStr: 0.30f, sparkleCol: new Color(1.5f, 1.95f, 1.85f, 1f), sparkleInt: 1.6f, sparkleThresh: 0.95f,
            shimmerInt: 0.52f, iridescence: 0.12f, metallic: 1.1f, pulseSpeed: 1.9f);

        // Silver Ore — bright radiant moon-silver glow + crisp diamond sparkles
        ConfigureOreMat("Assets/Materials/Mat_CaveOre_SilverOre.mat", oreShader,
            baseCol: new Color(0.80f, 0.88f, 0.96f, 1f),
            topCol: new Color(1.0f, 1.0f, 1.0f, 1f),
            shadowCol: new Color(0.42f, 0.54f, 0.76f, 1f),
            auraCol: new Color(1.15f, 1.55f, 2.0f, 1f), auraInt: 1.25f,
            emissiveCol: new Color(0.30f, 0.46f, 0.68f, 1f), emissiveStr: 0.88f,
            veinStr: 0.55f, sparkleCol: new Color(2.0f, 2.2f, 2.4f, 1f), sparkleInt: 2.35f, sparkleThresh: 0.935f,
            shimmerInt: 0.85f, iridescence: 0.24f, metallic: 1.4f, pulseSpeed: 2.3f);
        ConfigureOreMat("Assets/Materials/Blockout/Mat_Ore_Silver.mat", oreShader,
            baseCol: new Color(0.80f, 0.88f, 0.96f, 1f),
            topCol: new Color(1.0f, 1.0f, 1.0f, 1f),
            shadowCol: new Color(0.42f, 0.54f, 0.76f, 1f),
            auraCol: new Color(1.15f, 1.55f, 2.0f, 1f), auraInt: 1.25f,
            emissiveCol: new Color(0.30f, 0.46f, 0.68f, 1f), emissiveStr: 0.88f,
            veinStr: 0.55f, sparkleCol: new Color(2.0f, 2.2f, 2.4f, 1f), sparkleInt: 2.35f, sparkleThresh: 0.935f,
            shimmerInt: 0.85f, iridescence: 0.24f, metallic: 1.4f, pulseSpeed: 2.3f);

        // Mythril Ore — LEGENDARY RARE ORE! Deep electric azure-cyan crystal veins + iridescent sparkles!
        ConfigureOreMat("Assets/Materials/Mat_CaveOre_MythrilOre.mat", oreShader,
            baseCol: new Color(0.14f, 0.56f, 0.98f, 1f),
            topCol: new Color(0.54f, 0.92f, 1.0f, 1f),
            shadowCol: new Color(0.10f, 0.24f, 0.68f, 1f),
            auraCol: new Color(0.35f, 1.15f, 1.85f, 1f), auraInt: 1.35f,
            emissiveCol: new Color(0.12f, 0.52f, 0.95f, 1f), emissiveStr: 0.85f,
            veinStr: 0.72f, sparkleCol: new Color(1.5f, 2.2f, 2.5f, 1f), sparkleInt: 2.8f, sparkleThresh: 0.925f,
            shimmerInt: 0.85f, iridescence: 0.42f, metallic: 1.35f, pulseSpeed: 2.8f);
        ConfigureOreMat("Assets/Materials/Blockout/Mat_Ore_Mythril.mat", oreShader,
            baseCol: new Color(0.14f, 0.56f, 0.98f, 1f),
            topCol: new Color(0.54f, 0.92f, 1.0f, 1f),
            shadowCol: new Color(0.10f, 0.24f, 0.68f, 1f),
            auraCol: new Color(0.35f, 1.15f, 1.85f, 1f), auraInt: 1.35f,
            emissiveCol: new Color(0.12f, 0.52f, 0.95f, 1f), emissiveStr: 0.85f,
            veinStr: 0.72f, sparkleCol: new Color(1.5f, 2.2f, 2.5f, 1f), sparkleInt: 2.8f, sparkleThresh: 0.925f,
            shimmerInt: 0.85f, iridescence: 0.42f, metallic: 1.35f, pulseSpeed: 2.8f);

        // Cave Crystals (Cyan & Amethyst Purple) — deep jewel-toned glowing crystal clusters with crisp veins & rim aura
        ConfigureOreMat("Assets/Materials/Mat_CrystalCyan.mat", oreShader,
            baseCol: new Color(0.08f, 0.62f, 0.96f, 1f),
            topCol: new Color(0.52f, 0.94f, 1.0f, 1f),
            shadowCol: new Color(0.06f, 0.26f, 0.64f, 1f),
            auraCol: new Color(0.28f, 1.25f, 1.75f, 1f), auraInt: 1.35f,
            emissiveCol: new Color(0.08f, 0.52f, 0.82f, 1f), emissiveStr: 0.85f,
            veinStr: 0.68f, sparkleCol: new Color(1.5f, 2.2f, 2.5f, 1f), sparkleInt: 2.4f, sparkleThresh: 0.93f,
            shimmerInt: 0.65f, iridescence: 0.36f, metallic: 1.25f, pulseSpeed: 2.1f);

        ConfigureOreMat("Assets/Materials/Mat_CrystalPurple.mat", oreShader,
            baseCol: new Color(0.52f, 0.16f, 0.92f, 1f),
            topCol: new Color(0.88f, 0.56f, 1.0f, 1f),
            shadowCol: new Color(0.20f, 0.08f, 0.52f, 1f),
            auraCol: new Color(1.20f, 0.42f, 1.85f, 1f), auraInt: 1.35f,
            emissiveCol: new Color(0.42f, 0.12f, 0.84f, 1f), emissiveStr: 0.85f,
            veinStr: 0.68f, sparkleCol: new Color(2.1f, 1.4f, 2.5f, 1f), sparkleInt: 2.4f, sparkleThresh: 0.93f,
            shimmerInt: 0.65f, iridescence: 0.38f, metallic: 1.25f, pulseSpeed: 2.4f);
    }

    private static void SetupMutationMaterials(Shader oreShader)
    {
        // Golden Mutated Crop — radiant shimmering gold + twinkling star sparkles + subtle magical breath
        ConfigureOreMat("Assets/Materials/Mutations/Mat_MutationGold.mat", oreShader,
            baseCol: new Color(1.0f, 0.78f, 0.18f, 1f),
            topCol: new Color(1.0f, 0.96f, 0.58f, 1f),
            shadowCol: new Color(0.76f, 0.42f, 0.14f, 1f),
            auraCol: new Color(2.15f, 1.55f, 0.35f, 1f), auraInt: 1.75f,
            emissiveCol: new Color(0.75f, 0.46f, 0.06f, 1f), emissiveStr: 0.95f,
            veinStr: 0.45f, sparkleCol: new Color(2.5f, 2.25f, 1.2f, 1f), sparkleInt: 3.0f, sparkleThresh: 0.92f,
            shimmerInt: 1.25f, iridescence: 0.22f, metallic: 1.45f, pulseSpeed: 2.6f, vertexPulse: 0.015f);

        // Crystal / Prismatic Mutated Crop — luminous diamond-cyan rainbow aura & dense sparkles
        ConfigureOreMat("Assets/Materials/Mutations/Mat_MutationCrystal.mat", oreShader,
            baseCol: new Color(0.28f, 0.88f, 1.0f, 1f),
            topCol: new Color(0.86f, 0.98f, 1.0f, 1f),
            shadowCol: new Color(0.28f, 0.42f, 0.92f, 1f),
            auraCol: new Color(0.75f, 1.85f, 2.45f, 1f), auraInt: 2.05f,
            emissiveCol: new Color(0.24f, 0.72f, 1.12f, 1f), emissiveStr: 1.15f,
            veinStr: 0.75f, sparkleCol: new Color(2.1f, 2.4f, 2.6f, 1f), sparkleInt: 3.2f, sparkleThresh: 0.915f,
            shimmerInt: 1.15f, iridescence: 0.72f, metallic: 1.5f, pulseSpeed: 3.0f, vertexPulse: 0.018f);

        // Crystal Mutation Stem — lush glowing emerald-aqua crystal stem
        ConfigureOreMat("Assets/Materials/Mutations/Mat_MutationCrystalStem.mat", oreShader,
            baseCol: new Color(0.18f, 0.84f, 0.56f, 1f),
            topCol: new Color(0.62f, 1.0f, 0.82f, 1f),
            shadowCol: new Color(0.12f, 0.48f, 0.56f, 1f),
            auraCol: new Color(0.45f, 1.65f, 1.35f, 1f), auraInt: 1.25f,
            emissiveCol: new Color(0.12f, 0.52f, 0.38f, 1f), emissiveStr: 0.72f,
            veinStr: 0.35f, sparkleCol: new Color(1.5f, 2.2f, 1.9f, 1f), sparkleInt: 1.8f, sparkleThresh: 0.945f,
            shimmerInt: 0.65f, iridescence: 0.32f, metallic: 1.0f, pulseSpeed: 2.5f, vertexPulse: 0.01f);
    }

    private static void ConfigureOreMat(
        string path, Shader shader,
        Color baseCol, Color topCol, Color shadowCol,
        Color auraCol, float auraInt,
        Color emissiveCol, float emissiveStr,
        float veinStr, Color sparkleCol, float sparkleInt, float sparkleThresh,
        float shimmerInt, float iridescence, float metallic, float pulseSpeed,
        float vertexPulse = 0f)
    {
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null) return;

        mat.shader = shader;
        mat.enableInstancing = true;
        mat.SetColor("_BaseColor", baseCol);
        mat.SetColor("_TopColor", topCol);
        mat.SetColor("_ShadowColor", shadowCol);
        mat.SetFloat("_CelThreshold", 0.08f);
        mat.SetFloat("_CelSoftness", 0.16f);
        mat.SetFloat("_FacetStrength", 0.42f);
        mat.SetFloat("_MetallicSheen", metallic);
        mat.SetFloat("_GlossPower", 58f);

        mat.SetColor("_AuraColor", auraCol);
        mat.SetFloat("_AuraPower", 2.2f);
        mat.SetFloat("_AuraIntensity", auraInt);
        mat.SetFloat("_PulseSpeed", pulseSpeed);
        mat.SetFloat("_PulseMin", 0.64f);

        mat.SetColor("_EmissionColor", emissiveCol);
        mat.SetFloat("_EmissionStrength", emissiveStr);
        mat.SetFloat("_VeinScale", 3.6f);
        mat.SetFloat("_VeinStrength", veinStr);

        mat.SetColor("_SparkleColor", sparkleCol);
        mat.SetFloat("_SparkleDensity", 22f);
        mat.SetFloat("_SparkleThreshold", sparkleThresh);
        mat.SetFloat("_SparkleSpeed", 2.8f);
        mat.SetFloat("_SparkleIntensity", sparkleInt);

        mat.SetFloat("_ShimmerSpeed", 1.5f);
        mat.SetFloat("_ShimmerWidth", 0.24f);
        mat.SetFloat("_ShimmerIntensity", shimmerInt);

        mat.SetFloat("_IridescenceStrength", iridescence);
        mat.SetFloat("_VertexPulse", vertexPulse);

        EditorUtility.SetDirty(mat);
    }

    private static Material GetOrCreateMat(string assetPath, Shader shader)
    {
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
        if (mat == null)
        {
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, assetPath);
        }
        else
        {
            mat.shader = shader;
        }
        mat.enableInstancing = true;
        return mat;
    }

    private static void EnsureFolder(string assetFolder)
    {
        if (AssetDatabase.IsValidFolder(assetFolder)) return;
        string[] parts = assetFolder.Split('/');
        string current = parts[0];
        for (int i = 1; i < parts.Length; i++)
        {
            string next = current + "/" + parts[i];
            if (!AssetDatabase.IsValidFolder(next))
                AssetDatabase.CreateFolder(current, parts[i]);
            current = next;
        }
    }
}
