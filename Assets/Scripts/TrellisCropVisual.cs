using System.Collections.Generic;
using UnityEngine;

public class TrellisCropVisual : MonoBehaviour
{
    [Header("Điểm neo quả trên giàn (3–5 điểm)")]
    public Transform[] fruitAnchors;

    [Header("Hiển thị Quả 3D")]
    public GameObject normalFruitPrefab;
    public Color normalFruitColor = new Color(0.92f, 0.22f, 0.16f, 1f);
    [Min(0.08f)]
    public float defaultFruitScale = 0.18f;

    [Header("Danh sách quả chín & Đột biến từng quả")]
    public List<MutationInstance> ripeFruits = new List<MutationInstance>();

    private readonly List<GameObject> spawnedFruitObjs = new List<GameObject>();
    private readonly List<GameObject> spawnedFruitVfx = new List<GameObject>();
    private readonly List<Material> runtimeMaterials = new List<Material>();

    public bool HasRipeFruits
    {
        get
        {
            for (int i = 0; i < spawnedFruitObjs.Count; i++)
            {
                if (spawnedFruitObjs[i] != null)
                    return true;
            }
            return false;
        }
    }

    public int RemainingFruitCount => spawnedFruitObjs.Count;

    void Awake()
    {
        EnsureFruitAnchors();
    }

    void OnDestroy()
    {
        ClearRipeFruits();
    }

    public void EnsureFruitAnchors()
    {
        if (fruitAnchors != null && fruitAnchors.Length >= 3)
            return;

        // Kiểm tra các FruitAnchor_1..5 đặt trực tiếp dưới mái vòm
        var directAnchors = new List<Transform>();
        for (int i = 1; i <= 5; i++)
        {
            Transform found = transform.Find($"FruitAnchor_{i}");
            if (found != null)
                directAnchors.Add(found);
        }
        if (directAnchors.Count >= 3)
        {
            fruitAnchors = directAnchors.ToArray();
            return;
        }

        Transform anchorGroup = transform.Find("FruitAnchors");
        if (anchorGroup != null && anchorGroup.childCount >= 3)
        {
            fruitAnchors = new Transform[anchorGroup.childCount];
            for (int i = 0; i < anchorGroup.childCount; i++)
                fruitAnchors[i] = anchorGroup.GetChild(i);
            return;
        }

        // Tạo mặc định 4 điểm treo quả dưới mái vòm
        if (anchorGroup == null)
        {
            GameObject groupGo = new GameObject("FruitAnchors");
            groupGo.transform.SetParent(transform, false);
            anchorGroup = groupGo.transform;
        }

        Vector3[] defaultPositions =
        {
            new Vector3(-0.34f, 2.14f,  0.32f),
            new Vector3( 0.34f, 2.14f,  0.32f),
            new Vector3( 0.00f, 2.20f,  0.00f),
            new Vector3(-0.34f, 2.14f, -0.32f),
            new Vector3( 0.34f, 2.14f, -0.32f)
        };

        fruitAnchors = new Transform[defaultPositions.Length];
        for (int i = 0; i < defaultPositions.Length; i++)
        {
            GameObject a = new GameObject($"FruitAnchor_{i + 1}");
            a.transform.SetParent(anchorGroup, false);
            a.transform.localPosition = defaultPositions[i];
            fruitAnchors[i] = a.transform;
        }
    }

    public void PopulateRipeFruits(CropData cropData, float additiveMutationBonus)
    {
        ClearRipeFruits();
        if (cropData == null) return;

        EnsureFruitAnchors();
        if (fruitAnchors == null || fruitAnchors.Length == 0) return;

        Color fallbackFruitColor = ResolveNormalFruitColor(cropData);

        for (int i = 0; i < fruitAnchors.Length; i++)
        {
            Transform anchor = fruitAnchors[i];
            if (anchor == null) continue;

            CropMutationData rolledMut = cropData.RollMutation(1f, additiveMutationBonus);
            MutationInstance instance = null;
            if (rolledMut != null)
            {
                instance = rolledMut.RollInstance(cropData.harvestItem);
                if (instance != null)
                {
                    instance.ApplyBaseItemStats(cropData.harvestItem);
                    instance.EvaluateQuality(rolledMut);
                }
            }

            ripeFruits.Add(instance);

            GameObject fruitGo = SpawnFruitVisualAtAnchor(anchor, rolledMut, instance, fallbackFruitColor, i);
            spawnedFruitObjs.Add(fruitGo);
        }
    }

    public bool HarvestRipeFruits(HotbarManager hotbar, CropData cropData, out bool allHarvested, out int harvestedCount)
    {
        allHarvested = false;
        harvestedCount = 0;
        if (hotbar == null || cropData == null || cropData.harvestItem == null)
            return false;

        int initialCount = Mathf.Min(ripeFruits.Count, spawnedFruitObjs.Count);
        if (initialCount == 0)
        {
            allHarvested = true;
            return false;
        }

        // Hái lần lượt từng quả từ danh sách quả đang treo trên giàn
        for (int i = ripeFruits.Count - 1; i >= 0; i--)
        {
            MutationInstance fruitMut = ripeFruits[i];
            bool hasValidMut = fruitMut != null && fruitMut.IsValid;
            CropMutationData srcMut = hasValidMut ? fruitMut.sourceData : null;

            bool yieldNormal = srcMut != null &&
                (srcMut.harvestAsNormalItem || srcMut.mutationType == CropMutationType.HighYield);

            int amount = 1;
            if (hasValidMut)
                amount = Mathf.Max(1, fruitMut.CalculateYield(1));

            MutationInstance toAdd = (hasValidMut && !yieldNormal) ? fruitMut.Clone() : null;

            if (!hotbar.AddItem(cropData.harvestItem, amount, toAdd))
            {
                if (harvestedCount == 0)
                    Debug.Log("Túi đồ đã đầy, hãy dọn bớt trước khi hái quả trên giàn!");
                break;
            }

            harvestedCount++;
            if (toAdd != null && toAdd.IsValid)
                Debug.Log($"Hái giàn +{amount} {cropData.harvestItem.itemName} | {toAdd.GetMutationSummary()}");
            else
                Debug.Log($"Hái giàn +{amount} {cropData.harvestItem.itemName}");

            if (i < spawnedFruitObjs.Count && spawnedFruitObjs[i] != null)
                Destroy(spawnedFruitObjs[i]);
            if (i < spawnedFruitVfx.Count && spawnedFruitVfx[i] != null)
                Destroy(spawnedFruitVfx[i]);

            if (i < spawnedFruitObjs.Count) spawnedFruitObjs.RemoveAt(i);
            if (i < spawnedFruitVfx.Count) spawnedFruitVfx.RemoveAt(i);
            ripeFruits.RemoveAt(i);
        }

        allHarvested = ripeFruits.Count == 0;
        if (allHarvested)
            ClearRipeFruits();

        return harvestedCount > 0;
    }

    public void ClearRipeFruits()
    {
        for (int i = 0; i < spawnedFruitObjs.Count; i++)
        {
            if (spawnedFruitObjs[i] != null)
                CropMutationVisualUtility.SafeDestroy(spawnedFruitObjs[i]);
        }
        spawnedFruitObjs.Clear();

        for (int i = 0; i < spawnedFruitVfx.Count; i++)
        {
            if (spawnedFruitVfx[i] != null)
                CropMutationVisualUtility.SafeDestroy(spawnedFruitVfx[i]);
        }
        spawnedFruitVfx.Clear();

        ripeFruits.Clear();
        CropMutationVisualUtility.DestroyMaterialList(runtimeMaterials);
    }

    private GameObject SpawnFruitVisualAtAnchor(
        Transform anchor,
        CropMutationData mutation,
        MutationInstance instance,
        Color baseColor,
        int index)
    {
        GameObject fruitGo;
        if (normalFruitPrefab != null)
        {
            fruitGo = Instantiate(normalFruitPrefab, anchor, false);
            fruitGo.transform.localPosition = Vector3.zero;
        }
        else
        {
            fruitGo = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            fruitGo.transform.SetParent(anchor, false);
            fruitGo.transform.localPosition = Vector3.zero;
            fruitGo.transform.localScale = Vector3.one * defaultFruitScale;
        }

        // Tắt/xóa toàn bộ Collider trên quả treo để không cản đầu nhân vật đi qua bên dưới
        Collider[] fruitCols = fruitGo.GetComponentsInChildren<Collider>(true);
        for (int c = 0; c < fruitCols.Length; c++)
        {
            if (fruitCols[c] != null)
                CropMutationVisualUtility.SafeDestroy(fruitCols[c]);
        }

        fruitGo.name = $"TrellisFruit_{index}";

        bool isMutated = instance != null && instance.IsValid;
        MutationRarity rarity = isMutated ? instance.GetEffectiveRarity() : MutationRarity.Common;

        // Áp phóng đại theo đột biến + độ hiếm để người chơi dễ phân biệt quả đột biến trên giàn
        if (isMutated)
        {
            float scaleMult = Mathf.Max(1.05f, instance.rolledScale);
            if (rarity >= MutationRarity.Legendary) scaleMult *= 1.25f;
            else if (rarity == MutationRarity.Epic) scaleMult *= 1.15f;
            else if (rarity == MutationRarity.Rare) scaleMult *= 1.08f;
            fruitGo.transform.localScale *= scaleMult;
        }

        // Màu sắc & Emission theo phẩm chất (đặc biệt Rare / Epic / Legendary)
        Renderer[] rends = fruitGo.GetComponentsInChildren<Renderer>(true);
        Color targetCol = baseColor;
        bool enableGlow = false;
        Color glowEmission = Color.black;

        if (isMutated)
        {
            Color rarityCol = MutationRarityUtility.GetColor(rarity);
            if (mutation != null && mutation.overrideColor)
                targetCol = Color.Lerp(mutation.mutationColor, rarityCol, rarity >= MutationRarity.Rare ? 0.35f : 0f);
            else if (rarity >= MutationRarity.Rare)
                targetCol = Color.Lerp(baseColor, rarityCol, 0.65f);

            if ((mutation != null && mutation.enableEmission) || rarity >= MutationRarity.Rare)
            {
                enableGlow = true;
                float emissionStrength = rarity switch
                {
                    MutationRarity.Legendary => 2.8f,
                    MutationRarity.Epic => 2.0f,
                    MutationRarity.Rare => 1.35f,
                    _ => 1.0f
                };
                Color baseGlow = (mutation != null && mutation.enableEmission) ? mutation.emissionColor : rarityCol;
                glowEmission = baseGlow * emissionStrength;
            }
        }

        Shader litShader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        if (litShader != null && rends.Length > 0)
        {
            Material fruitMat = new Material(litShader);
            if (fruitMat.HasProperty("_BaseColor")) fruitMat.SetColor("_BaseColor", targetCol);
            if (fruitMat.HasProperty("_Color")) fruitMat.SetColor("_Color", targetCol);
            if (fruitMat.HasProperty("_Smoothness")) fruitMat.SetFloat("_Smoothness", isMutated ? 0.68f : 0.45f);
            if (enableGlow && fruitMat.HasProperty("_EmissionColor"))
            {
                fruitMat.EnableKeyword("_EMISSION");
                fruitMat.SetColor("_EmissionColor", glowEmission);
            }

            runtimeMaterials.Add(fruitMat);
            for (int r = 0; r < rends.Length; r++)
            {
                if (rends[r] != null)
                    rends[r].sharedMaterial = fruitMat;
            }
        }

        // Gắn hiệu ứng hạt phát sáng nhẹ cho quả đạt phẩm chất Rare / Epic / Legendary
        GameObject vfxObj = null;
        if (isMutated && rarity >= MutationRarity.Rare)
        {
            vfxObj = CreateFruitRarityGlowVfx(anchor, rarity, mutation);
        }
        else if (mutation != null)
        {
            vfxObj = CropMutationVisualUtility.CreateGlowVfx(mutation, anchor, Vector3.zero, fruitGo.transform.localScale.x * 2f, true, out Material vfxMat);
            if (vfxMat != null) runtimeMaterials.Add(vfxMat);
        }
        spawnedFruitVfx.Add(vfxObj);

        return fruitGo;
    }

    private GameObject CreateFruitRarityGlowVfx(Transform anchor, MutationRarity rarity, CropMutationData mutation)
    {
        Color pColor = mutation != null && mutation.enableEmission
            ? mutation.glowParticleColor
            : MutationRarityUtility.GetColor(rarity);

        GameObject vfxObj = new GameObject($"FruitRarityGlow_{rarity}");
        vfxObj.transform.SetParent(anchor, false);
        vfxObj.transform.localPosition = Vector3.zero;

        ParticleSystem ps = vfxObj.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.loop = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.65f, 1.15f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.12f, 0.35f);
        main.startSize = rarity == MutationRarity.Legendary
            ? new ParticleSystem.MinMaxCurve(0.055f, 0.10f)
            : new ParticleSystem.MinMaxCurve(0.035f, 0.075f);
        main.startColor = pColor;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 24;

        var emission = ps.emission;
        emission.rateOverTime = rarity switch
        {
            MutationRarity.Legendary => 16f,
            MutationRarity.Epic => 10f,
            _ => 6f
        };

        var shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.14f;

        ParticleSystemRenderer psr = vfxObj.GetComponent<ParticleSystemRenderer>();
        Shader pShader = Shader.Find("Universal Render Pipeline/Particles/Unlit")
            ?? Shader.Find("Particles/Standard Unlit")
            ?? Shader.Find("Sprites/Default");
        if (psr != null && pShader != null)
        {
            Material pMat = new Material(pShader);
            if (pMat.HasProperty("_BaseColor")) pMat.SetColor("_BaseColor", pColor);
            if (pMat.HasProperty("_Color")) pMat.SetColor("_Color", pColor);
            psr.sharedMaterial = pMat;
            runtimeMaterials.Add(pMat);
        }

        return vfxObj;
    }

    private Color ResolveNormalFruitColor(CropData cropData)
    {
        if (cropData == null) return normalFruitColor;
        string n = $"{cropData.name} {cropData.cropName} {cropData.harvestItem?.itemName}".ToLowerInvariant();
        if (n.Contains("nho") || n.Contains("grape")) return new Color(0.45f, 0.16f, 0.62f, 1f);
        if (n.Contains("đậu") || n.Contains("bean")) return new Color(0.32f, 0.72f, 0.22f, 1f);
        if (n.Contains("crystal") || n.Contains("melon")) return new Color(0.28f, 0.78f, 0.94f, 1f);
        return normalFruitColor;
    }
}
