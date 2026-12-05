using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public struct SeasonFoliagePalette
{
    public Color multiplyTint;
    public Color hueTarget;
    [Range(0f, 1f)]
    public float hueBlend;
    [Range(0.2f, 1.5f)]
    public float terrainGrassTintStrength;
}

public class SeasonalVisualController : MonoBehaviour
{
    [Header("Danh sách Material lá cây / cỏ ngoài trời cần đổi màu")]
    public List<Material> foliageMaterials = new List<Material>();
    public bool autoCollectSceneFoliageMaterials = true;
    public bool tintTerrainGrassLayers = true;

    [Header("Bảng màu 4 Mùa (Xuân / Hạ / Thu / Đông)")]
    public SeasonFoliagePalette springPalette = new SeasonFoliagePalette
    {
        multiplyTint = new Color(0.96f, 1.06f, 0.96f, 1f),
        hueTarget = new Color(0.30f, 0.88f, 0.40f, 1f),
        hueBlend = 0.22f,
        terrainGrassTintStrength = 0.25f
    };

    public SeasonFoliagePalette summerPalette = new SeasonFoliagePalette
    {
        multiplyTint = new Color(0.76f, 0.94f, 0.72f, 1f),
        hueTarget = new Color(0.16f, 0.56f, 0.18f, 1f),
        hueBlend = 0.28f,
        terrainGrassTintStrength = 0.30f
    };

    public SeasonFoliagePalette autumnPalette = new SeasonFoliagePalette
    {
        multiplyTint = new Color(1.06f, 0.74f, 0.34f, 1f),
        hueTarget = new Color(0.95f, 0.52f, 0.14f, 1f),
        hueBlend = 0.72f,
        terrainGrassTintStrength = 0.45f
    };

    public SeasonFoliagePalette winterPalette = new SeasonFoliagePalette
    {
        multiplyTint = new Color(0.88f, 0.94f, 1.04f, 1f),
        hueTarget = new Color(0.84f, 0.92f, 1.00f, 1f),
        hueBlend = 0.68f,
        terrainGrassTintStrength = 0.52f
    };

    [Header("Tuyết Đọng Tự Động Mùa Đông (Global Snow Shader)")]
    [Tooltip("Tự động phủ tuyết trên mái nhà, đất, đá khi sang mùa Đông hoặc có thời tiết Tuyết")]
    public bool enableWinterSnowShader = true;
    [Range(0f, 1f)]
    public float winterBaseSnowCoverage = 0.85f;
    [Range(0f, 1f)]
    public float snowWeatherBonus = 0.15f;
    [Min(0.05f)]
    public float snowTransitionSpeed = 0.45f;
    public bool manualSnowOverride = false;
    [Range(0f, 1f)]
    public float manualSnowCoverage = 0f;

    private static readonly int GlobalSnowCoverageId = Shader.PropertyToID("_GlobalSnowCoverage");
    private static readonly int GlobalSnowSparkleBoostId = Shader.PropertyToID("_GlobalSnowSparkleBoost");

    private float currentSnowCoverage = 0f;
    private float targetSnowCoverage = 0f;

    public static void PushGlobalSnowCoverage(float coverage, float sparkleBoost = 0f)
    {
        Shader.SetGlobalFloat(GlobalSnowCoverageId, Mathf.Clamp01(coverage));
        Shader.SetGlobalFloat(GlobalSnowSparkleBoostId, Mathf.Max(0f, sparkleBoost));
    }

    private struct OriginalMatColor
    {
        public Material mat;
        public string propName;
        public Color color;
    }

    private struct OriginalTerrainLayerColor
    {
        public TerrainLayer layer;
        public Color diffuseRemapMax;
    }

    private readonly List<OriginalMatColor> capturedMaterials = new List<OriginalMatColor>();
    private readonly List<OriginalTerrainLayerColor> capturedTerrainLayers = new List<OriginalTerrainLayerColor>();
    private SeasonWeatherManager boundManager;

    void Awake()
    {
        CaptureOriginalColors();
    }

    void OnEnable()
    {
        BindSeasonEvents();
    }

    void Start()
    {
        CaptureOriginalColors();
        BindSeasonEvents();

        Season activeSeason = SeasonWeatherManager.Instance != null
            ? SeasonWeatherManager.Instance.currentSeason
            : Season.Spring;
        ApplySeasonVisuals(activeSeason);
        UpdateTargetSnowCoverage(immediate: true);
    }

    void Update()
    {
        if (!enableWinterSnowShader) return;

        UpdateTargetSnowCoverage(immediate: false);
        if (Mathf.Abs(currentSnowCoverage - targetSnowCoverage) > 0.0005f)
        {
            currentSnowCoverage = Mathf.MoveTowards(currentSnowCoverage, targetSnowCoverage, snowTransitionSpeed * Time.deltaTime);
            PushGlobalSnowCoverage(currentSnowCoverage, currentSnowCoverage * 0.25f);
        }
    }

    void OnDisable()
    {
        UnbindSeasonEvents();
    }

    void OnDestroy()
    {
        UnbindSeasonEvents();
        RestoreOriginalColors();
    }

    void OnApplicationQuit()
    {
        RestoreOriginalColors();
    }

    public void ApplySeasonVisuals(Season season)
    {
        CaptureOriginalColors();
        SeasonFoliagePalette palette = GetPaletteForSeason(season);

        for (int i = 0; i < capturedMaterials.Count; i++)
        {
            OriginalMatColor entry = capturedMaterials[i];
            if (entry.mat == null) continue;

            float lum = Mathf.Clamp(entry.color.r * 0.3f + entry.color.g * 0.59f + entry.color.b * 0.11f, 0.25f, 1.15f);
            Color multiplied = entry.color * palette.multiplyTint;
            Color targetHue = palette.hueTarget * Mathf.Lerp(lum, 1f, 0.45f);
            Color finalColor = Color.Lerp(multiplied, targetHue, palette.hueBlend);
            finalColor.a = entry.color.a;

            entry.mat.SetColor(entry.propName, finalColor);
        }

        if (tintTerrainGrassLayers)
        {
            Color terrainTint = season == Season.Spring
                ? Color.Lerp(Color.white, new Color(0.95f, 1.06f, 0.80f, 1f), palette.terrainGrassTintStrength)
                : Color.Lerp(Color.white, palette.hueTarget, palette.terrainGrassTintStrength);

            for (int i = 0; i < capturedTerrainLayers.Count; i++)
            {
                OriginalTerrainLayerColor entry = capturedTerrainLayers[i];
                if (entry.layer == null) continue;
                entry.layer.diffuseRemapMax = entry.diffuseRemapMax * terrainTint;
            }
        }
    }

    private void CaptureOriginalColors()
    {
        if (autoCollectSceneFoliageMaterials)
        {
            Renderer[] renderers = FindObjectsByType<Renderer>(FindObjectsInactive.Include);
            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer r = renderers[i];
                if (r == null) continue;

                Material[] mats = r.sharedMaterials;
                for (int m = 0; m < mats.Length; m++)
                {
                    Material mat = mats[m];
                    if (mat == null || foliageMaterials.Contains(mat)) continue;

                    string tag = $"{mat.name} {r.gameObject.name}".ToLowerInvariant();
                    if (tag.Contains("palm") || tag.Contains("coconut") || tag.Contains("evergreen"))
                        continue;

                    if (tag.Contains("leaf") || tag.Contains("leaves") || tag.Contains("trellisleaf") ||
                        tag.Contains("grass") || tag.Contains("foliage") || tag.Contains("canopy") || tag.Contains("appleleaves"))
                    {
                        foliageMaterials.Add(mat);
                    }
                }
            }
        }

        for (int i = 0; i < foliageMaterials.Count; i++)
        {
            Material mat = foliageMaterials[i];
            if (mat == null || HasCapturedMaterial(mat)) continue;

            string prop = ResolveColorProperty(mat);
            if (!string.IsNullOrEmpty(prop))
            {
                capturedMaterials.Add(new OriginalMatColor
                {
                    mat = mat,
                    propName = prop,
                    color = mat.GetColor(prop)
                });
            }
        }

        if (tintTerrainGrassLayers && capturedTerrainLayers.Count == 0 && Terrain.activeTerrain != null && Terrain.activeTerrain.terrainData != null)
        {
            TerrainLayer[] layers = Terrain.activeTerrain.terrainData.terrainLayers;
            for (int i = 0; i < layers.Length; i++)
            {
                TerrainLayer tl = layers[i];
                if (tl == null) continue;
                string lname = tl.name.ToLowerInvariant();
                if (lname.Contains("grass") || lname.Contains("forest") || i == 0)
                {
                    capturedTerrainLayers.Add(new OriginalTerrainLayerColor
                    {
                        layer = tl,
                        diffuseRemapMax = tl.diffuseRemapMax
                    });
                }
            }
        }
    }

    private bool HasCapturedMaterial(Material mat)
    {
        for (int i = 0; i < capturedMaterials.Count; i++)
        {
            if (capturedMaterials[i].mat == mat)
                return true;
        }
        return false;
    }

    private static string ResolveColorProperty(Material mat)
    {
        if (mat.HasProperty("_BaseColor")) return "_BaseColor";
        if (mat.HasProperty("_Color")) return "_Color";
        if (mat.HasProperty("_TintColor")) return "_TintColor";
        return string.Empty;
    }

    private void RestoreOriginalColors()
    {
        for (int i = 0; i < capturedMaterials.Count; i++)
        {
            OriginalMatColor entry = capturedMaterials[i];
            if (entry.mat != null)
                entry.mat.SetColor(entry.propName, entry.color);
        }

        for (int i = 0; i < capturedTerrainLayers.Count; i++)
        {
            OriginalTerrainLayerColor entry = capturedTerrainLayers[i];
            if (entry.layer != null)
                entry.layer.diffuseRemapMax = entry.diffuseRemapMax;
        }

        PushGlobalSnowCoverage(0f, 0f);
    }

    private void UpdateTargetSnowCoverage(bool immediate)
    {
        if (!enableWinterSnowShader)
        {
            targetSnowCoverage = 0f;
        }
        else if (manualSnowOverride)
        {
            targetSnowCoverage = Mathf.Clamp01(manualSnowCoverage);
        }
        else
        {
            Season season = SeasonWeatherManager.Instance != null ? SeasonWeatherManager.Instance.currentSeason : Season.Spring;
            WeatherType weather = SeasonWeatherManager.Instance != null ? SeasonWeatherManager.Instance.currentWeather : WeatherType.Sunny;

            float baseSnow = (season == Season.Winter) ? winterBaseSnowCoverage : 0f;
            if (weather == WeatherType.Snow)
                baseSnow = Mathf.Clamp01(Mathf.Max(baseSnow, winterBaseSnowCoverage * 0.72f) + snowWeatherBonus);

            targetSnowCoverage = baseSnow;
        }

        if (immediate)
        {
            currentSnowCoverage = targetSnowCoverage;
            PushGlobalSnowCoverage(currentSnowCoverage, currentSnowCoverage * 0.25f);
        }
    }

    private SeasonFoliagePalette GetPaletteForSeason(Season season)
    {
        switch (season)
        {
            case Season.Summer: return summerPalette;
            case Season.Autumn: return autumnPalette;
            case Season.Winter: return winterPalette;
            default: return springPalette;
        }
    }

    private void BindSeasonEvents()
    {
        SeasonWeatherManager swm = SeasonWeatherManager.Instance;
        if (swm == null || swm == boundManager) return;

        UnbindSeasonEvents();
        boundManager = swm;
        boundManager.OnSeasonChanged += HandleSeasonChanged;
        boundManager.OnWeatherChanged += HandleWeatherChanged;
    }

    private void UnbindSeasonEvents()
    {
        if (boundManager != null)
        {
            boundManager.OnSeasonChanged -= HandleSeasonChanged;
            boundManager.OnWeatherChanged -= HandleWeatherChanged;
            boundManager = null;
        }
    }

    private void HandleSeasonChanged(Season newSeason)
    {
        ApplySeasonVisuals(newSeason);
        UpdateTargetSnowCoverage(immediate: false);
    }

    private void HandleWeatherChanged(WeatherType newWeather)
    {
        UpdateTargetSnowCoverage(immediate: false);
    }
}
