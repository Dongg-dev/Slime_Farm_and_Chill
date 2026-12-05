using System;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public enum FurnaceState
{
    Idle,
    Smelting,
    Ready
}

[Serializable]
public class MoltenAlloyData
{
    public string alloyName;
    public float totalHardness;
    public float totalLightness;
    public float totalMagicPurity;
    public float averageHardness;
    public float averageLightness;
    public float averageMagicPurity;
    public int oreCount;
    public Color alloyColor = new Color(1f, 0.55f, 0.18f, 1f);
    public bool isSpecialAlloy;
    public WeaponTrait guaranteedTraitHint = WeaponTrait.None;
    [Range(0f, 1f)]
    public float blankScore;
    public MutationRarity blankRarity = MutationRarity.Common;
    public int safeEnhanceLimit = 2;
    [Range(0f, 0.5f)]
    public float successRateBonus = 0f;
    public List<ItemData> sourceOres = new List<ItemData>();
}

public class SmeltingFurnace : MonoBehaviour
{
    [Header("Tham chiếu hệ thống")]
    public HotbarManager hotbar;
    public CastingTable targetCastingTable;

    [Header("Cấu hình Lò Nung")]
    [Min(1)]
    public int minOres = 2;
    [Min(2)]
    public int maxOres = 4;
    [Min(0.5f)]
    public float smeltDuration = 6f;

    [Header("Tương tác")]
    [Min(0.5f)]
    public float interactRadius = 3.2f;
    [Min(1f)]
    public float statusVisibleRadius = 8f;
    public KeyCode addOreKey = KeyCode.F;
    public KeyCode startSmeltKey = KeyCode.R;

    [Header("Hiệu ứng lửa & Ánh sáng cam")]
    public Light furnaceFireLight;
    public ParticleSystem fireParticles;
    public Renderer moltenCoreRenderer;
    public Color fireLightColor = new Color(1f, 0.45f, 0.10f, 1f);
    public float fireLightIntensity = 3.2f;

    [Header("UI Trạng thái (tự tạo nếu trống)")]
    public GameObject statusCanvasRoot;
    public TMP_Text statusText;
    public Image progressFillImage;

    public FurnaceState CurrentState { get; private set; } = FurnaceState.Idle;
    public IReadOnlyList<ItemData> LoadedOres => loadedOres;
    public MoltenAlloyData CompletedAlloy { get; private set; }
    public float RemainingSmeltTime { get; private set; }

    public event Action<MoltenAlloyData> OnAlloySmelted;

    private readonly List<ItemData> loadedOres = new List<ItemData>();
    private Transform player;
    private Material runtimeCoreMat;
    private static Sprite cachedWhiteSprite;

    void Awake()
    {
        ResolveDependencies();
        EnsureFireEffects();
        EnsureStatusUI();
        SetFireEffectsActive(false, new Color(0.25f, 0.15f, 0.12f, 1f));
        RefreshStatusUI();
    }

    void OnDestroy()
    {
        if (runtimeCoreMat != null)
            Destroy(runtimeCoreMat);
    }

    void Update()
    {
        ResolveDependencies();

        if (CurrentState == FurnaceState.Smelting)
        {
            RemainingSmeltTime -= Time.deltaTime;
            UpdateFireFlicker();

            if (RemainingSmeltTime <= 0f)
            {
                RemainingSmeltTime = 0f;
                FinishSmelting();
            }
        }

        float dist = player != null ? Vector3.Distance(transform.position, player.position) : float.MaxValue;
        bool inRange = dist <= interactRadius;
        bool showUI = (player != null && dist <= statusVisibleRadius) || CurrentState != FurnaceState.Idle || loadedOres.Count > 0;

        if (statusCanvasRoot != null)
        {
            if (statusCanvasRoot.activeSelf != showUI)
                statusCanvasRoot.SetActive(showUI);
            if (showUI)
                RefreshStatusUI();
        }

        if (!inRange || IsInputBlocked())
            return;

        if (Input.GetKeyDown(addOreKey))
            HandlePrimaryInteract();
        else if (Input.GetKeyDown(startSmeltKey) && CurrentState == FurnaceState.Idle)
            TryStartSmelt();
    }

    void LateUpdate()
    {
        if (statusCanvasRoot != null && statusCanvasRoot.activeSelf && Camera.main != null)
            statusCanvasRoot.transform.forward = Camera.main.transform.forward;
    }

    private void HandlePrimaryInteract()
    {
        if (BlacksmithUIController.Instance != null)
        {
            BlacksmithUIController.Instance.OpenFurnacePanel(this);
            return;
        }

        if (CurrentState == FurnaceState.Smelting)
        {
            NotifyPlayer($"Lò đang nung hợp kim, còn {Mathf.CeilToInt(RemainingSmeltTime)}s!");
            return;
        }

        if (CurrentState == FurnaceState.Ready)
        {
            if (!TryTransferToCastingTable())
                NotifyPlayer("Bàn Khuôn Đúc đang bận hoặc chưa được nối vào Lò Nung!");
            return;
        }

        ItemData heldItem = hotbar != null ? hotbar.CurrentItem : null;
        if (heldItem != null && heldItem.IsOre)
        {
            TryAddHeldOre();
            return;
        }

        if (loadedOres.Count >= minOres)
            TryStartSmelt();
        else
            NotifyPlayer($"Hãy cầm Quặng (Ore) trên tay và nhấn [{addOreKey}] để bỏ vào lò ({loadedOres.Count}/{minOres} tối thiểu).");
    }

    public bool TryAddHeldOre()
    {
        if (CurrentState != FurnaceState.Idle || hotbar == null) return false;
        ItemData held = hotbar.CurrentItem;
        if (held == null || !held.IsOre) return false;

        if (loadedOres.Count >= maxOres)
        {
            NotifyPlayer($"Lò đã đầy ({maxOres}/{maxOres} quặng)! Nhấn [{startSmeltKey}] để nung.");
            return false;
        }

        if (!hotbar.ConsumeSlotAt(hotbar.selectedIndex, 1))
            return false;

        return AddOre(held);
    }

    public bool AddOre(ItemData ore)
    {
        if (CurrentState != FurnaceState.Idle || ore == null || !ore.IsOre) return false;
        if (loadedOres.Count >= maxOres) return false;

        loadedOres.Add(ore);
        Debug.Log($"Đã bỏ {ore.itemName} vào Lò Nung ({loadedOres.Count}/{maxOres}).");

        if (loadedOres.Count >= maxOres)
            TryStartSmelt();
        else
            RefreshStatusUI();

        return true;
    }

    public bool TryStartSmelt()
    {
        if (CurrentState != FurnaceState.Idle) return false;
        if (loadedOres.Count < minOres)
        {
            NotifyPlayer($"Cần tối thiểu {minOres} cục quặng để nung (hiện có {loadedOres.Count}).");
            return false;
        }

        CompletedAlloy = null;
        CurrentState = FurnaceState.Smelting;
        RemainingSmeltTime = Mathf.Max(0.5f, smeltDuration);
        SetFireEffectsActive(true, fireLightColor);
        RefreshStatusUI();

        Debug.Log($"Lò Nung bắt đầu nung {loadedOres.Count} cục quặng trong {smeltDuration:0.#}s!");
        return true;
    }

    private void FinishSmelting()
    {
        CompletedAlloy = ComputeMoltenAlloy(loadedOres);
        loadedOres.Clear();
        CurrentState = FurnaceState.Ready;
        SetFireEffectsActive(false, CompletedAlloy.alloyColor);
        RefreshStatusUI();

        Debug.Log($"Lò Nung hoàn tất: [{CompletedAlloy.alloyName}] (Hard={CompletedAlloy.averageHardness:0.#}, Light={CompletedAlloy.averageLightness:0.#}, Magic={CompletedAlloy.averageMagicPurity:0.#})");
        OnAlloySmelted?.Invoke(CompletedAlloy);
    }

    public MoltenAlloyData TakeCompletedAlloy()
    {
        if (CurrentState != FurnaceState.Ready || CompletedAlloy == null)
            return null;

        MoltenAlloyData alloy = CompletedAlloy;
        CompletedAlloy = null;
        CurrentState = FurnaceState.Idle;
        SetFireEffectsActive(false, new Color(0.25f, 0.15f, 0.12f, 1f));
        RefreshStatusUI();
        return alloy;
    }

    public bool TryTransferToCastingTable()
    {
        if (CurrentState != FurnaceState.Ready || CompletedAlloy == null)
            return false;

        if (targetCastingTable == null)
            targetCastingTable = FindAnyObjectByType<CastingTable>();

        if (targetCastingTable == null || !targetCastingTable.CanAcceptMoltenAlloy)
            return false;

        MoltenAlloyData alloy = TakeCompletedAlloy();
        return targetCastingTable.ReceiveMoltenAlloy(alloy);
    }

    public static MoltenAlloyData ComputeMoltenAlloy(List<ItemData> ores)
    {
        MoltenAlloyData data = new MoltenAlloyData();
        if (ores == null || ores.Count == 0)
        {
            data.alloyName = "Hợp Kim Thô";
            return data;
        }

        float totalHard = 0f;
        float totalLight = 0f;
        float totalMagic = 0f;
        Color blendedColor = Color.black;

        bool hasCopper = false;
        bool hasTin = false;
        bool hasIron = false;
        bool hasSilver = false;
        bool hasMythril = false;

        ItemData dominantOre = ores[0];
        int maxCount = 0;
        Dictionary<ItemData, int> counts = new Dictionary<ItemData, int>();

        for (int i = 0; i < ores.Count; i++)
        {
            ItemData ore = ores[i];
            if (ore == null) continue;

            data.sourceOres.Add(ore);
            totalHard += ore.hardness;
            totalLight += ore.lightness;
            totalMagic += ore.magicPurity;
            blendedColor += ore.oreColor;

            if (!counts.ContainsKey(ore)) counts[ore] = 0;
            counts[ore]++;
            if (counts[ore] > maxCount)
            {
                maxCount = counts[ore];
                dominantOre = ore;
            }

            string id = $"{ore.name} {ore.itemName}".ToLowerInvariant();
            if (id.Contains("mythril") || id.Contains("tinh thể")) hasMythril = true;
            else if (id.Contains("copper") || id.Contains("đồng")) hasCopper = true;
            else if (id.Contains("tinore") || id.Contains("thiếc")) hasTin = true;
            else if (id.Contains("iron") || id.Contains("sắt")) hasIron = true;
            else if (id.Contains("silver") || id.Contains("bạc")) hasSilver = true;
        }

        int count = Mathf.Max(1, data.sourceOres.Count);
        float avgHard = totalHard / count;
        float avgLight = totalLight / count;
        float avgMagic = totalMagic / count;
        blendedColor /= count;
        blendedColor.a = 1f;

        // Nhận diện công thức hợp kim đặc biệt
        string alloyName;
        bool isSpecial = false;
        WeaponTrait traitHint = WeaponTrait.None;

        if (hasIron && hasMythril)
        {
            alloyName = "Thép Ma Thuật";
            isSpecial = true;
            avgHard *= 1.20f;
            avgMagic = Mathf.Min(100f, avgMagic * 1.25f + 10f);
            blendedColor = Color.Lerp(blendedColor, new Color(0.28f, 0.85f, 1f, 1f), 0.45f);
            traitHint = WeaponTrait.CriticalStrike;
        }
        else if (hasSilver && hasMythril)
        {
            alloyName = "Bạc Tinh Tú";
            isSpecial = true;
            avgLight = Mathf.Min(100f, avgLight * 1.20f);
            avgMagic = Mathf.Min(100f, avgMagic * 1.25f + 12f);
            blendedColor = Color.Lerp(blendedColor, new Color(0.65f, 0.92f, 1f, 1f), 0.45f);
            traitHint = WeaponTrait.Vampiric;
        }
        else if (hasCopper && hasTin)
        {
            alloyName = "Đồng Thau";
            isSpecial = true;
            avgHard *= 1.18f;
            avgLight *= 1.15f;
            blendedColor = new Color(0.88f, 0.66f, 0.24f, 1f);
            traitHint = WeaponTrait.DoubleDrop;
        }
        else if (hasCopper && hasIron)
        {
            alloyName = "Thép Đồng Đỏ";
            isSpecial = true;
            avgHard *= 1.12f;
            blendedColor = Color.Lerp(new Color(0.85f, 0.48f, 0.22f, 1f), blendedColor, 0.4f);
            traitHint = WeaponTrait.FireStrike;
        }
        else if (counts.Count == 1 && dominantOre != null)
        {
            alloyName = $"{dominantOre.itemName} Nguyên Chất";
        }
        else
        {
            alloyName = dominantOre != null ? $"Hợp Kim {dominantOre.itemName}" : "Hợp Kim Hỗn Hợp";
        }

        data.alloyName = alloyName;
        data.oreCount = count;
        data.totalHardness = totalHard;
        data.totalLightness = totalLight;
        data.totalMagicPurity = totalMagic;
        data.averageHardness = Mathf.Clamp(avgHard, 0f, 120f);
        data.averageLightness = Mathf.Clamp(avgLight, 0f, 120f);
        data.averageMagicPurity = Mathf.Clamp(avgMagic, 0f, 100f);
        data.alloyColor = blendedColor;
        data.isSpecialAlloy = isSpecial;
        data.guaranteedTraitHint = traitHint;

        float hardNorm = Mathf.Clamp01(data.averageHardness / 100f);
        float magicNorm = Mathf.Clamp01(data.averageMagicPurity / 100f);
        float lightNorm = Mathf.Clamp01(data.averageLightness / 100f);
        float countBonus = count >= 4 ? 0.07f : (count == 3 ? 0.03f : 0f);
        float specialBonus = isSpecial ? 0.08f : 0f;

        data.blankScore = Mathf.Clamp01(hardNorm * 0.42f + magicNorm * 0.42f + lightNorm * 0.10f + countBonus + specialBonus);
        data.blankRarity = EvaluateBlankRarity(data.blankScore);
        data.safeEnhanceLimit = ForgedEquipmentInstance.GetDefaultSafeEnhanceLimit(data.blankRarity);
        data.successRateBonus = ForgedEquipmentInstance.GetDefaultSuccessRateBonus(data.blankRarity);
        return data;
    }

    public static MutationRarity EvaluateBlankRarity(float score)
    {
        float clamped = Mathf.Clamp01(score);
        if (clamped >= 0.85f) return MutationRarity.Legendary;
        if (clamped >= 0.68f) return MutationRarity.Epic;
        if (clamped >= 0.48f) return MutationRarity.Rare;
        if (clamped >= 0.30f) return MutationRarity.Uncommon;
        return MutationRarity.Common;
    }

    private void EnsureFireEffects()
    {
        if (furnaceFireLight == null)
            furnaceFireLight = GetComponentInChildren<Light>(true);

        if (furnaceFireLight == null)
        {
            GameObject lightObj = new GameObject("FurnaceFireLight");
            lightObj.transform.SetParent(transform, false);
            lightObj.transform.localPosition = new Vector3(0f, 0.85f, 0.55f);
            furnaceFireLight = lightObj.AddComponent<Light>();
            furnaceFireLight.type = LightType.Point;
            furnaceFireLight.range = 6.5f;
            furnaceFireLight.color = fireLightColor;
            furnaceFireLight.intensity = 0f;
        }
    }

    private void SetFireEffectsActive(bool active, Color coreColor)
    {
        if (furnaceFireLight != null)
        {
            furnaceFireLight.enabled = active;
            furnaceFireLight.color = fireLightColor;
            furnaceFireLight.intensity = active ? fireLightIntensity : 0f;
        }

        if (fireParticles != null)
        {
            if (active && !fireParticles.isPlaying) fireParticles.Play();
            else if (!active && fireParticles.isPlaying) fireParticles.Stop();
        }

        if (moltenCoreRenderer != null)
        {
            if (runtimeCoreMat == null)
            {
                Shader s = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                if (s != null)
                {
                    runtimeCoreMat = new Material(s);
                    moltenCoreRenderer.sharedMaterial = runtimeCoreMat;
                }
            }
            if (runtimeCoreMat != null)
            {
                if (runtimeCoreMat.HasProperty("_BaseColor")) runtimeCoreMat.SetColor("_BaseColor", coreColor);
                if (runtimeCoreMat.HasProperty("_Color")) runtimeCoreMat.SetColor("_Color", coreColor);
                if (runtimeCoreMat.HasProperty("_EmissionColor"))
                {
                    runtimeCoreMat.EnableKeyword("_EMISSION");
                    runtimeCoreMat.SetColor("_EmissionColor", active ? coreColor * 2.4f : coreColor * 0.4f);
                }
            }
        }
    }

    private void UpdateFireFlicker()
    {
        if (furnaceFireLight == null || !furnaceFireLight.enabled) return;
        float flicker = 0.82f + Mathf.PerlinNoise(Time.time * 12f, 0f) * 0.36f;
        furnaceFireLight.intensity = fireLightIntensity * flicker;
    }

    public void EnsureStatusUI()
    {
        Transform existing = transform.Find("FurnaceStatusCanvas");
        if (existing != null) statusCanvasRoot = existing.gameObject;

        if (statusCanvasRoot == null)
        {
            statusCanvasRoot = new GameObject("FurnaceStatusCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            statusCanvasRoot.transform.SetParent(transform, false);
            statusCanvasRoot.transform.localPosition = new Vector3(0f, 2.25f, 0f);
            statusCanvasRoot.transform.localScale = Vector3.one * 0.01f;
        }

        statusCanvasRoot.GetComponent<RectTransform>().sizeDelta = new Vector2(400f, 96f);
        Canvas c = statusCanvasRoot.GetComponent<Canvas>();
        c.renderMode = RenderMode.WorldSpace;

        statusText = statusCanvasRoot.GetComponentInChildren<TMP_Text>(true);
        if (statusText == null || progressFillImage == null)
            BuildWorldStatusChildren(statusCanvasRoot.transform, out statusText, out progressFillImage);
    }

    private void RefreshStatusUI()
    {
        if (statusText == null && progressFillImage == null) return;

        if (CurrentState == FurnaceState.Idle)
        {
            if (progressFillImage != null)
            {
                progressFillImage.fillAmount = Mathf.Clamp01((float)loadedOres.Count / Mathf.Max(1, maxOres));
                progressFillImage.color = new Color(0.95f, 0.56f, 0.18f, 1f);
            }

            if (statusText != null)
            {
                StringBuilder sb = new StringBuilder();
                sb.Append($"Lò Nung ({loadedOres.Count}/{maxOres} quặng)");
                if (loadedOres.Count > 0)
                {
                    sb.Append("\n");
                    for (int i = 0; i < loadedOres.Count; i++)
                    {
                        if (i > 0) sb.Append(" + ");
                        sb.Append(loadedOres[i].itemName);
                    }
                    if (loadedOres.Count >= minOres)
                        sb.Append($" | [{startSmeltKey}] Nung");
                }
                else
                {
                    sb.Append($"\nCầm Quặng [{addOreKey}] để bỏ vào ({minOres}-{maxOres})");
                }
                statusText.text = sb.ToString();
            }
        }
        else if (CurrentState == FurnaceState.Smelting)
        {
            float ratio = 1f - Mathf.Clamp01(RemainingSmeltTime / Mathf.Max(0.1f, smeltDuration));
            if (progressFillImage != null)
            {
                progressFillImage.fillAmount = ratio;
                progressFillImage.color = fireLightColor;
            }
            if (statusText != null)
                statusText.text = $"Đang nung hợp kim...\nCòn {Mathf.CeilToInt(RemainingSmeltTime)}s ({Mathf.RoundToInt(ratio * 100f)}%)";
        }
        else
        {
            if (progressFillImage != null)
            {
                progressFillImage.fillAmount = 1f;
                progressFillImage.color = CompletedAlloy != null ? CompletedAlloy.alloyColor : Color.yellow;
            }
            if (statusText != null)
            {
                string alloyTitle = CompletedAlloy != null ? CompletedAlloy.alloyName : "Hợp kim";
                statusText.text = $"Nung xong: {alloyTitle}!\n[{addOreKey}] Rót sang Bàn Khuôn Đúc";
            }
        }
    }

    public static void BuildWorldStatusChildren(Transform canvasRoot, out TMP_Text outText, out Image outFill)
    {
        Sprite white = GetWhiteSprite();

        GameObject panel = new GameObject("Panel", typeof(RectTransform), typeof(Image));
        panel.transform.SetParent(canvasRoot, false);
        RectTransform pr = panel.GetComponent<RectTransform>();
        pr.anchorMin = Vector2.zero; pr.anchorMax = Vector2.one;
        pr.offsetMin = Vector2.zero; pr.offsetMax = Vector2.zero;
        Image bg = panel.GetComponent<Image>();
        bg.sprite = white;
        bg.color = new Color(0.08f, 0.09f, 0.12f, 0.88f);
        bg.raycastTarget = false;

        GameObject txtObj = new GameObject("StatusText", typeof(RectTransform), typeof(TextMeshProUGUI));
        txtObj.transform.SetParent(panel.transform, false);
        RectTransform tr = txtObj.GetComponent<RectTransform>();
        tr.anchorMin = new Vector2(0f, 0.30f); tr.anchorMax = Vector2.one;
        tr.offsetMin = new Vector2(12f, 2f); tr.offsetMax = new Vector2(-12f, -6f);
        TextMeshProUGUI tmp = txtObj.GetComponent<TextMeshProUGUI>();
        tmp.fontSize = 19f;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = Color.white;
        tmp.raycastTarget = false;
        outText = tmp;

        GameObject barBg = new GameObject("ProgressBg", typeof(RectTransform), typeof(Image));
        barBg.transform.SetParent(panel.transform, false);
        RectTransform bbr = barBg.GetComponent<RectTransform>();
        bbr.anchorMin = new Vector2(0.06f, 0.09f); bbr.anchorMax = new Vector2(0.94f, 0.25f);
        bbr.offsetMin = Vector2.zero; bbr.offsetMax = Vector2.zero;
        Image bbg = barBg.GetComponent<Image>();
        bbg.sprite = white;
        bbg.color = new Color(0.20f, 0.22f, 0.26f, 1f);
        bbg.raycastTarget = false;

        GameObject fillObj = new GameObject("Fill", typeof(RectTransform), typeof(Image));
        fillObj.transform.SetParent(barBg.transform, false);
        RectTransform fr = fillObj.GetComponent<RectTransform>();
        fr.anchorMin = Vector2.zero; fr.anchorMax = Vector2.one;
        fr.offsetMin = new Vector2(2f, 2f); fr.offsetMax = new Vector2(-2f, -2f);
        Image fi = fillObj.GetComponent<Image>();
        fi.sprite = white;
        fi.type = Image.Type.Filled;
        fi.fillMethod = Image.FillMethod.Horizontal;
        fi.fillOrigin = (int)Image.OriginHorizontal.Left;
        fi.fillAmount = 0f;
        fi.color = new Color(1f, 0.55f, 0.18f, 1f);
        fi.raycastTarget = false;
        outFill = fi;
    }

    private bool IsInputBlocked()
    {
        if (BlacksmithAnvil.AnyMinigameActive) return true;
        if (TimeManager.Instance != null && TimeManager.Instance.IsSleeping) return true;
        if (hotbar != null && (hotbar.IsInventoryOpen || (hotbar.inventoryController != null && hotbar.inventoryController.IsOpen))) return true;
        if (ShopUIController.Instance != null && ShopUIController.Instance.IsOpen) return true;
        if (ForgeUIController.Instance != null && ForgeUIController.Instance.IsOpen) return true;
        if (BlacksmithUIController.Instance != null && BlacksmithUIController.Instance.IsOpen) return true;
        return false;
    }

    private void ResolveDependencies()
    {
        if (player == null)
        {
            GameObject p = GameObject.FindGameObjectWithTag("Player");
            if (p != null) player = p.transform;
        }
        if (hotbar == null)
            hotbar = FindAnyObjectByType<HotbarManager>();
    }

    private void NotifyPlayer(string msg)
    {
        Debug.Log(msg);
        PlayerStats stats = PlayerStats.Instance != null ? PlayerStats.Instance : FindAnyObjectByType<PlayerStats>();
        stats?.NotifyWarning(msg);
    }

    private static Sprite GetWhiteSprite()
    {
        if (cachedWhiteSprite == null)
        {
            Texture2D tex = Texture2D.whiteTexture;
            cachedWhiteSprite = Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height), new Vector2(0.5f, 0.5f));
        }
        return cachedWhiteSprite;
    }
}
