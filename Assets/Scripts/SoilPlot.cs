using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

[System.Serializable]
public class ActiveFertilizer
{
    public FertilizerType type;
    public float expMultiplier = 1f;
    public float mutationChanceBonus = 0f;
    public bool hasDuration;
    public float remainingHours;

    [HideInInspector] public GameObject visualObj;
}

public class SoilPlot : MonoBehaviour
{
    public static readonly List<SoilPlot> ActivePlots = new List<SoilPlot>();
    public static event System.Action<CropData> OnAnyCropPlanted;
    public static event System.Action<CropData, MutationInstance, int> OnAnyCropHarvested;

    // Mực nước chung của bản đồ (do PlayerFarming gán lúc Start)
    public static LayerMask GlobalWaterLayer;
    public static float GlobalFloodMargin = 0.15f;

    [Header("Hiển thị đất (URP Decal Projector)")]
    public DecalProjector soilDecal;
    public Material drySoilMat;
    public Material wetSoilMat;

    [Header("Cài đặt đất & cây")]
    public float cropYOffset = 0f;
    [Tooltip("Số giờ trong game đất giữ ẩm sau mỗi lần tưới")]
    public float waterDurationHours = 18f;

    [Header("Trạng thái sinh trưởng (EXP)")]
    public CropData currentCropData;
    public bool isPlanted = false;
    public bool isWatered = false;
    public float waterRemainingHours = 0f;
    public int currentStage = 0;
    public float currentExp = 0f;
    public bool isRegrowing = false;
    public bool isFlooded = false;

    [Header("Danh sách phân bón đang có hiệu lực")]
    public List<ActiveFertilizer> activeFertilizers = new List<ActiveFertilizer>();

    [Header("Đột biến hiện tại (theo cá thể)")]
    public CropMutationData currentMutation;
    public MutationInstance currentMutationInstance;

    [Header("Cây Giàn Leo (Trellis)")]
    public bool hasTrellis = false;
    public GameObject activeTrellisObj;
    public GameObject defaultTrellisPrefab;

    [Header("Thông tin hạt giống đang trồng")]
    public ItemData sourceSeedItem;

    private SeasonWeatherManager boundWeatherManager;

    private GameObject currentCropObject;
    private GameObject currentVisualPrefab;
    private bool appliedMutationVisual = false;
    private bool plotRequiresTrellis = false;
    private GameObject mutationVfxObject;
    private Material runtimeVfxMaterial;
    private readonly List<Material> runtimeMutationMaterials = new List<Material>();
    private BoxCollider blockingCollider;

    private bool IsCurrentCropTrellis => currentCropData != null && (currentCropData.requiresTrellis || plotRequiresTrellis);

    void Awake()
    {
        if (soilDecal == null)
            soilDecal = GetComponentInChildren<DecalProjector>();
    }

    void Start()
    {
        RefreshFloodState();
        BindWeatherEvents();
        if (IsOutdoorRainingOrStorming() && !isWatered)
            Water();

        if (isPlanted && currentCropData != null)
        {
            if (currentMutation != null && (currentMutationInstance == null || !currentMutationInstance.IsValid))
                currentMutationInstance = currentMutation.RollInstance(currentCropData.harvestItem);

            if (currentCropObject == null)
            {
                UpdateCropVisual();
                UpdateBlockingCollider();
            }
        }
    }

    void OnEnable()
    {
        if (!ActivePlots.Contains(this))
            ActivePlots.Add(this);
        BindWeatherEvents();
    }

    void OnDisable()
    {
        ActivePlots.Remove(this);
        UnbindWeatherEvents();
    }

    void OnDestroy()
    {
        if (currentCropObject != null) Destroy(currentCropObject);
        if (activeTrellisObj != null) Destroy(activeTrellisObj);
        ClearMutationVisuals();
        ClearAllFertilizers();
    }

    private void UpdateSoilVisual(bool wet)
    {
        if (soilDecal == null) return;
        Material targetMat = wet ? wetSoilMat : drySoilMat;
        if (targetMat != null)
            soilDecal.material = targetMat;
    }

    // Kiểm tra tại vị trí (x, z) có mặt nước ở phía trên không
    public static bool TryGetWaterDepthAt(Vector3 groundPoint, out float depth)
    {
        depth = 0f;
        if (GlobalWaterLayer.value == 0) return false;

        Vector3 rayOrigin = new Vector3(groundPoint.x, groundPoint.y + 20f, groundPoint.z);
        if (Physics.Raycast(rayOrigin, Vector3.down, out RaycastHit waterHit, 40f, GlobalWaterLayer, QueryTriggerInteraction.Collide))
        {
            depth = waterHit.point.y - groundPoint.y;
            return true;
        }
        return false;
    }

    // Kiểm tra trạng thái ngập nước & cập nhật màu Decal
    public void RefreshFloodState()
    {
        Vector3 topPos = transform.position + Vector3.up * 0.12f;
        isFlooded = TryGetWaterDepthAt(topPos, out float depth) && depth >= -GlobalFloodMargin;

        if (isFlooded)
        {
            isWatered = true;
            waterRemainingHours = Mathf.Max(1f, waterDurationHours);
        }

        UpdateSoilVisual(isWatered);
    }

    // Đồng bộ lại vị trí cây trồng & hạt phân bón khi Xẻng thay đổi độ cao đất
    public void SyncVisualsToPlot()
    {
        Vector3 topSurface = transform.position + transform.up * (transform.localScale.y * 0.5f);
        Vector3 cropPos = topSurface + Vector3.up * cropYOffset;

        if (currentCropObject != null)
            currentCropObject.transform.position = cropPos;

        if (activeTrellisObj != null)
        {
            activeTrellisObj.transform.position = cropPos;
            activeTrellisObj.transform.rotation = transform.rotation;
        }

        if (mutationVfxObject != null)
            mutationVfxObject.transform.position = cropPos;

        Vector3 fertSurface = topSurface + transform.up * 0.02f;
        for (int i = 0; i < activeFertilizers.Count; i++)
        {
            if (activeFertilizers[i].visualObj != null)
            {
                activeFertilizers[i].visualObj.transform.position = fertSurface;
                activeFertilizers[i].visualObj.transform.rotation = transform.rotation;
            }
        }
    }

    #region Giàn Leo (Trellis)
    public bool CanBuildTrellis() => !hasTrellis && !isFlooded;

    public bool BuildTrellis(GameObject trellisPrefab = null)
    {
        if (!CanBuildTrellis()) return false;

        Vector3 spawnPos = transform.position + transform.up * (transform.localScale.y * 0.5f) + Vector3.up * cropYOffset;
        GameObject prefabToUse = trellisPrefab != null ? trellisPrefab : defaultTrellisPrefab;

        if (activeTrellisObj != null)
            Destroy(activeTrellisObj);

        if (prefabToUse != null)
        {
            activeTrellisObj = Instantiate(prefabToUse, spawnPos, transform.rotation);
            int ignoreLayer = LayerMask.NameToLayer("Ignore Raycast");
            if (ignoreLayer >= 0)
                activeTrellisObj.layer = ignoreLayer;

            ModularTrellis modTrellis = activeTrellisObj.GetComponentInChildren<ModularTrellis>();
            if (modTrellis != null)
            {
                // Chỉ giữ BoxCollider riêng của 4 cột góc (trên layer Ignore Raycast), đảm bảo không cản người chơi đi dưới vòm
                Collider[] allCols = activeTrellisObj.GetComponentsInChildren<Collider>(true);
                for (int i = 0; i < allCols.Length; i++)
                {
                    if (allCols[i] == null) continue;
                    GameObject colGo = allCols[i].gameObject;
                    bool isCornerPost = colGo == modTrellis.postNW || colGo == modTrellis.postNE ||
                                        colGo == modTrellis.postSW || colGo == modTrellis.postSE;
                    allCols[i].enabled = isCornerPost;
                    if (isCornerPost && ignoreLayer >= 0)
                        colGo.layer = ignoreLayer;
                }

                modTrellis.SetVineGrowthState(false, 0, 2);
                modTrellis.RefreshConnections(true);
            }
            else
            {
                Collider rootCol = activeTrellisObj.GetComponent<Collider>();
                Collider[] cols = activeTrellisObj.GetComponentsInChildren<Collider>(true);
                for (int i = 0; i < cols.Length; i++)
                {
                    if (cols[i] == null) continue;
                    if (cols[i] != rootCol)
                        cols[i].enabled = false;
                    else if (ignoreLayer >= 0)
                        cols[i].gameObject.layer = ignoreLayer;
                }
            }
        }
        else
        {
            activeTrellisObj = CreateProceduralTrellisFrame(spawnPos, transform.rotation);
        }

        hasTrellis = true;
        UpdateBlockingCollider();
        Debug.Log("Đã dựng khung giàn gỗ trên ô đất!");
        return true;
    }

    public bool DestroyTrellisAndCrop(HotbarManager hotbar, ItemData woodReturnItem)
    {
        if (!hasTrellis) return false;

        if (activeTrellisObj != null)
        {
            Destroy(activeTrellisObj);
            activeTrellisObj = null;
        }

        hasTrellis = false;
        ClearPlot();

        if (hotbar != null && woodReturnItem != null)
        {
            if (hotbar.AddItem(woodReturnItem, 1))
                Debug.Log($"Đã tháo dỡ khung giàn trên ô đất (+1 {woodReturnItem.itemName}).");
            else
                Debug.LogWarning($"Đã tháo giàn nhưng túi đồ đầy, không thể nhận +1 {woodReturnItem.itemName}!");
        }
        else
        {
            Debug.Log("Đã phá bỏ khung giàn trên ô đất!");
        }

        return true;
    }

    private static GameObject CreateProceduralTrellisFrame(Vector3 pos, Quaternion rot)
    {
        GameObject frame = new GameObject("WoodenTrellisFrame");
        frame.transform.position = pos;
        frame.transform.rotation = rot;

        Shader s = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        Material woodMat = s != null ? new Material(s) : null;
        if (woodMat != null)
        {
            Color wc = new Color(0.48f, 0.30f, 0.14f, 1f);
            if (woodMat.HasProperty("_BaseColor")) woodMat.SetColor("_BaseColor", wc);
            if (woodMat.HasProperty("_Color")) woodMat.SetColor("_Color", wc);
        }

        System.Action<Vector3, Vector3, string> addBeam = (lPos, lScale, bName) =>
        {
            GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.name = bName;
            Destroy(cube.GetComponent<Collider>());
            cube.transform.SetParent(frame.transform, false);
            cube.transform.localPosition = lPos;
            cube.transform.localScale = lScale;
            if (woodMat != null) cube.GetComponent<Renderer>().sharedMaterial = woodMat;
        };

        addBeam(new Vector3(-0.36f, 0.65f, 0f), new Vector3(0.08f, 1.30f, 0.08f), "PostLeft");
        addBeam(new Vector3(0.36f, 0.65f, 0f), new Vector3(0.08f, 1.30f, 0.08f), "PostRight");
        addBeam(new Vector3(0f, 0.55f, 0f), new Vector3(0.82f, 0.06f, 0.06f), "CrossbarLower");
        addBeam(new Vector3(0f, 1.15f, 0f), new Vector3(0.82f, 0.06f, 0.06f), "CrossbarUpper");
        return frame;
    }
    #endregion

    #region Trồng cây & Tưới nước
    public bool CanPlant(CropData data)
    {
        return CanPlant(data, false, out _);
    }

    public bool CanPlant(CropData data, bool itemRequiresTrellis, out string failReason)
    {
        failReason = string.Empty;
        if (isPlanted || data == null) return false;

        if ((data.requiresTrellis || itemRequiresTrellis) && !hasTrellis)
        {
            failReason = "Cần dựng khung giàn trước khi trồng!";
            return false;
        }

        return data.isWaterCrop ? (!data.requireFloodedSoil || isFlooded) : !isFlooded;
    }

    public void Plant(CropData data, bool itemRequiresTrellis = false, ItemData seedItem = null)
    {
        if (!CanPlant(data, itemRequiresTrellis, out _)) return;

        currentCropData = data;
        sourceSeedItem = seedItem;
        plotRequiresTrellis = data.requiresTrellis || itemRequiresTrellis;
        isPlanted = true;
        currentStage = 0;
        currentExp = 0f;
        isRegrowing = false;

        if (IsCurrentCropTrellis)
        {
            currentMutation = null;
            currentMutationInstance = null;
        }
        else
        {
            RollNewMutationForPlot(data);
        }

        UpdateCropVisual();
        UpdateBlockingCollider();
        OnAnyCropPlanted?.Invoke(data);
        AudioManager.Play(SoundId.PlantSeed, 0.7f, 0.06f);

        if (currentMutationInstance != null && currentMutationInstance.IsValid)
            Debug.Log($"Đã trồng: {data.cropName} -> {currentMutationInstance.GetMutationSummary()}");
        else
            Debug.Log($"Đã trồng: {data.cropName}");
    }

    private void RollNewMutationForPlot(CropData data)
    {
        float bonus = GetTotalMutationChanceBonus();
        currentMutation = data != null ? data.RollMutation(1f, bonus) : null;
        currentMutationInstance = currentMutation != null ? currentMutation.RollInstance(data.harvestItem) : null;
    }

    public void Water()
    {
        if (isWatered) return;

        isWatered = true;
        waterRemainingHours = Mathf.Max(1f, waterDurationHours);
        UpdateSoilVisual(true);
    }

    public void DryOut()
    {
        if (isFlooded || IsOutdoorRainingOrStorming()) return;
        isWatered = false;
        waterRemainingHours = 0f;
        UpdateSoilVisual(false);
    }

    private void BindWeatherEvents()
    {
        SeasonWeatherManager swm = SeasonWeatherManager.Instance;
        if (swm == null || swm == boundWeatherManager) return;

        UnbindWeatherEvents();
        boundWeatherManager = swm;
        boundWeatherManager.OnWeatherChanged += HandleWeatherChanged;

        if (IsOutdoorRainingOrStorming() && !isWatered)
            Water();
    }

    private void UnbindWeatherEvents()
    {
        if (boundWeatherManager != null)
        {
            boundWeatherManager.OnWeatherChanged -= HandleWeatherChanged;
            boundWeatherManager = null;
        }
    }

    private void HandleWeatherChanged(WeatherType weather)
    {
        if ((weather == WeatherType.Rain || weather == WeatherType.Storm) && IsOutdoors())
        {
            Water();
        }
    }

    public bool IsOutdoorRainingOrStorming()
    {
        SeasonWeatherManager swm = SeasonWeatherManager.Instance;
        return swm != null && swm.IsRainingOrStorming && IsOutdoors();
    }

    public bool IsOutdoors()
    {
        // Ô đất đặt ngoài trời không có mái che đặc (bỏ qua Player, SoilPlot, giàn leo trên lớp Ignore Raycast)
        RaycastHit[] hits = Physics.RaycastAll(
            transform.position + Vector3.up * 0.45f,
            Vector3.up,
            25f,
            ~LayerMask.GetMask("Ignore Raycast"),
            QueryTriggerInteraction.Ignore);

        for (int i = 0; i < hits.Length; i++)
        {
            Collider c = hits[i].collider;
            if (c == null) continue;
            if (c.GetComponentInParent<ThirdPersonMovement>() != null || c.GetComponentInParent<PlayerStats>() != null)
                continue;
            if (c.GetComponentInParent<SoilPlot>() != null || c.GetComponentInParent<ModularTrellis>() != null)
                continue;

            return false;
        }

        return true;
    }

    private float GetSeasonGrowthMultiplier()
    {
        SeasonWeatherManager swm = SeasonWeatherManager.Instance;
        if (swm == null || swm.currentSeason != Season.Winter)
            return 1f;

        if (sourceSeedItem != null)
            return sourceSeedItem.CanGrowInSeason(Season.Winter) ? 1f : swm.winterUnsupportedCropGrowthMultiplier;

        // Cây thường không rõ ItemData mặc định chỉ trồng Xuân/Hạ/Thu -> làm chậm hoặc tạm dừng vào mùa Đông
        return swm.winterUnsupportedCropGrowthMultiplier;
    }
    #endregion

    #region Phân bón
    public bool HasFertilizer(FertilizerType type)
    {
        for (int i = 0; i < activeFertilizers.Count; i++)
            if (activeFertilizers[i].type == type) return true;
        return false;
    }

    public bool CanApplyFertilizer(ItemData fertItem)
    {
        if (fertItem == null || fertItem.fertilizerType == FertilizerType.None) return false;
        if (fertItem.fertilizerType == FertilizerType.InstantExp) return isPlanted && !CanHarvest();
        return !HasFertilizer(fertItem.fertilizerType);
    }

    public bool ApplyFertilizer(ItemData fertItem)
    {
        if (!CanApplyFertilizer(fertItem)) return false;

        if (fertItem.fertilizerType == FertilizerType.InstantExp)
        {
            float bonus = Mathf.Max(1f, fertItem.instantExpAmount);
            AddExp(bonus);
            Debug.Log($"Bón {fertItem.itemName}: +{bonus} EXP ngay lập tức!");
            return true;
        }

        float speedMult = 1f + Mathf.Max(0f, fertItem.growthSpeedBonus);
        if (fertItem.fertilizerType == FertilizerType.SpeedGrow)
            speedMult = Mathf.Max(speedMult, Mathf.Max(1f, fertItem.fertilizerExpMultiplier));

        ActiveFertilizer newFert = new ActiveFertilizer
        {
            type = fertItem.fertilizerType,
            expMultiplier = speedMult,
            mutationChanceBonus = Mathf.Max(0f, fertItem.mutationChanceBonus),
            hasDuration = fertItem.fertilizerDurationHours > 0f,
            remainingHours = Mathf.Max(0f, fertItem.fertilizerDurationHours),
            visualObj = CreateFertilizerVisual(fertItem.fertilizerType)
        };

        activeFertilizers.Add(newFert);

        // Nếu đất đang trồng cây thường chưa đột biến và vừa bón phân tăng tỉ lệ đột biến -> cho cơ hội roll ngay
        if (isPlanted && currentCropData != null && !IsCurrentCropTrellis && currentMutation == null && newFert.mutationChanceBonus > 0f)
        {
            RollNewMutationForPlot(currentCropData);
            if (currentMutation != null)
            {
                UpdateCropVisual();
                Debug.Log($"Phân bón kích hoạt đột biến trên {currentCropData.cropName}: {currentMutationInstance.GetMutationSummary()}");
            }
        }

        Debug.Log($"Đã bón {fertItem.itemName} (hiệu lực: {(newFert.hasDuration ? $"{newFert.remainingHours} giờ" : "đến hết vụ")})");
        return true;
    }

    public void ClearAllFertilizers()
    {
        for (int i = 0; i < activeFertilizers.Count; i++)
            if (activeFertilizers[i].visualObj != null) Destroy(activeFertilizers[i].visualObj);
        activeFertilizers.Clear();
    }

    private float GetTotalExpMultiplier()
    {
        float mult = 1f;
        for (int i = 0; i < activeFertilizers.Count; i++)
            if (activeFertilizers[i].expMultiplier > 1f)
                mult *= activeFertilizers[i].expMultiplier;
        return mult;
    }

    private float GetTotalMutationChanceBonus()
    {
        float bonus = SkillProgressionManager.GetFarmingMutationBonus() + FestivalManager.GetFestivalMutationBonus();
        for (int i = 0; i < activeFertilizers.Count; i++)
            bonus += Mathf.Max(0f, activeFertilizers[i].mutationChanceBonus);
        return bonus;
    }
    #endregion

    #region Sinh trưởng (EXP) & Thu hoạch
    public void AddGrowthTime(float gameHours)
    {
        if (gameHours <= 0f) return;

        BindWeatherEvents();
        bool outdoorRain = IsOutdoorRainingOrStorming();
        if (outdoorRain && !isWatered)
            Water();

        float seasonMult = GetSeasonGrowthMultiplier();
        float remaining = gameHours;
        while (remaining > 0.0001f)
        {
            float step = remaining;

            for (int i = 0; i < activeFertilizers.Count; i++)
            {
                ActiveFertilizer f = activeFertilizers[i];
                if (f.hasDuration && f.remainingHours > 0.0001f)
                    step = Mathf.Min(step, f.remainingHours);
            }

            bool waterProtected = isFlooded || outdoorRain || HasFertilizer(FertilizerType.RetainWater);
            bool waterTicking = isWatered && !waterProtected && waterRemainingHours > 0.0001f;
            if (waterTicking)
                step = Mathf.Min(step, waterRemainingHours);

            if (isPlanted && currentCropData != null && !CanHarvest())
            {
                float waterMult = (!currentCropData.needsWater || isWatered) ? 1f : currentCropData.dryGrowthMultiplier;
                if (waterMult > 0f && seasonMult > 0f)
                    AddExp(step * currentCropData.baseExpPerHour * waterMult * GetTotalExpMultiplier() * seasonMult);
            }

            for (int i = activeFertilizers.Count - 1; i >= 0; i--)
            {
                ActiveFertilizer f = activeFertilizers[i];
                if (f.hasDuration)
                {
                    f.remainingHours -= step;
                    if (f.remainingHours <= 0.0001f)
                    {
                        if (f.visualObj != null) Destroy(f.visualObj);
                        activeFertilizers.RemoveAt(i);
                    }
                }
            }

            if (waterTicking)
            {
                waterRemainingHours -= step;
                if (waterRemainingHours <= 0.0001f) DryOut();
            }

            remaining -= step;
        }
    }

    public void AddExp(float amount)
    {
        if (amount <= 0f || !isPlanted || currentCropData == null || CanHarvest()) return;

        currentExp += amount;

        if (isRegrowing)
        {
            if (currentExp >= currentCropData.EffectiveRegrowHours)
            {
                currentStage = currentCropData.MaxStage;
                currentExp = 0f;
                isRegrowing = false;
                UpdateCropVisual();
            }
            return;
        }

        while (currentStage < currentCropData.MaxStage)
        {
            float requiredExp = currentCropData.GetExpForStage(currentStage);
            if (currentExp >= requiredExp)
            {
                currentExp -= requiredExp;
                currentStage++;
                UpdateCropVisual();
            }
            else break;
        }

        if (currentStage >= currentCropData.MaxStage) currentExp = 0f;
    }

    public float GetCurrentStageProgress()
    {
        if (!isPlanted || currentCropData == null) return 0f;
        if (CanHarvest()) return 1f;

        float req = isRegrowing ? currentCropData.EffectiveRegrowHours : currentCropData.GetExpForStage(currentStage);
        return Mathf.Clamp01(currentExp / req);
    }

    public bool CanHarvest() => isPlanted && currentCropData != null && currentStage >= currentCropData.MaxStage;

    public bool CanHarvestWith(ToolType tool) => CanHarvest() && currentCropData.harvestTool == tool;

    public bool Harvest(HotbarManager hotbar)
    {
        if (!CanHarvest()) return false;

        // Cơ chế thu hoạch cây giàn leo: chuyển từng quả với MutationInstance riêng vào Hotbar, giữ khung giàn & dây leo
        if (IsCurrentCropTrellis)
        {
            TrellisCropVisual trellisVis = (activeTrellisObj != null ? activeTrellisObj.GetComponentInChildren<TrellisCropVisual>() : null)
                ?? (currentCropObject != null ? currentCropObject.GetComponentInChildren<TrellisCropVisual>() : null);
            if (trellisVis != null)
            {
                if (!trellisVis.HasRipeFruits)
                    trellisVis.PopulateRipeFruits(currentCropData, GetTotalMutationChanceBonus());

                if (!trellisVis.HarvestRipeFruits(hotbar, currentCropData, out bool allHarvested, out _))
                    return false;

                if (allHarvested)
                {
                    if (currentCropData.IsMultiHarvestEnabled)
                    {
                        currentStage = Mathf.Clamp(currentCropData.regrowStageIndex, 0, Mathf.Max(0, currentCropData.MaxStage - 1));
                        currentExp = 0f;
                        isRegrowing = true;
                        UpdateCropVisual();
                    }
                    else
                    {
                        ClearPlot();
                    }
                }
                return true;
            }
        }

        if (hotbar != null && currentCropData.harvestItem != null)
        {
            int amount = Random.Range(currentCropData.minYield, currentCropData.maxYield + 1);
            MutationInstance harvestInstance = null;

            if (currentMutation != null && (currentMutationInstance == null || !currentMutationInstance.IsValid))
                currentMutationInstance = currentMutation.RollInstance(currentCropData.harvestItem);

            if (currentMutationInstance != null && currentMutationInstance.IsValid)
            {
                harvestInstance = currentMutationInstance.Clone();
                harvestInstance.ApplyBaseItemStats(currentCropData.harvestItem);
                amount = harvestInstance.CalculateYield(amount);
            }

            bool yieldNormalItem = currentMutation != null &&
                (currentMutation.harvestAsNormalItem || currentMutation.mutationType == CropMutationType.HighYield);
            MutationInstance itemMutationToAdd = yieldNormalItem ? null : harvestInstance;

            if (!hotbar.AddItem(currentCropData.harvestItem, amount, itemMutationToAdd))
            {
                Debug.Log("Túi đồ đã đầy, hãy dọn bớt trước khi thu hoạch!");
                return false;
            }

            if (itemMutationToAdd != null && itemMutationToAdd.IsValid)
            {
                Debug.Log($"Thu hoạch +{amount} {currentCropData.harvestItem.itemName}\n{itemMutationToAdd.GetMutationSummary()}");
            }
            else if (yieldNormalItem && currentMutation != null)
            {
                Debug.Log($"Thu hoạch [{currentMutation.mutationName} -> trái thường]: +{amount} {currentCropData.harvestItem.itemName}");
            }
            else
            {
                Debug.Log($"Thu hoạch thành công: +{amount} {currentCropData.harvestItem.itemName}");
            }

            OnAnyCropHarvested?.Invoke(currentCropData, itemMutationToAdd, amount);
            AudioManager.Play(itemMutationToAdd != null ? SoundId.MutationSparkle : SoundId.HarvestPop, 0.75f, 0.05f);
        }

        if (currentCropData.IsMultiHarvestEnabled)
        {
            currentStage = Mathf.Clamp(currentCropData.regrowStageIndex, 0, Mathf.Max(0, currentCropData.MaxStage - 1));
            currentExp = 0f;
            isRegrowing = true;
            if (!IsCurrentCropTrellis)
                RollNewMutationForPlot(currentCropData);
            UpdateCropVisual();
        }
        else
        {
            ClearPlot();
        }

        return true;
    }

    private void ClearPlot()
    {
        if (currentCropObject != null) Destroy(currentCropObject);
        currentVisualPrefab = null;
        appliedMutationVisual = false;
        ClearMutationVisuals();
        ClearAllFertilizers();

        currentCropData = null;
        sourceSeedItem = null;
        currentMutation = null;
        currentMutationInstance = null;
        plotRequiresTrellis = false;
        isPlanted = false;
        currentStage = 0;
        currentExp = 0f;
        isRegrowing = false;

        if (activeTrellisObj != null)
        {
            ModularTrellis modTrellis = activeTrellisObj.GetComponentInChildren<ModularTrellis>();
            if (modTrellis != null)
                modTrellis.SetVineGrowthState(false, 0, 2);

            TrellisCropVisual trellisVis = activeTrellisObj.GetComponentInChildren<TrellisCropVisual>();
            if (trellisVis != null)
                trellisVis.ClearRipeFruits();
        }

        UpdateBlockingCollider();
    }
    #endregion

    #region Hiển thị Cây, Phân bón & Giàn leo
    private GameObject CreateFertilizerVisual(FertilizerType type)
    {
        GameObject visual = new GameObject($"FertilizerVisual_{type}");
        visual.transform.position = transform.position + transform.up * (transform.localScale.y * 0.5f + 0.02f);
        visual.transform.rotation = transform.rotation;

        Color dotColor = type switch
        {
            FertilizerType.SpeedGrow => new Color(1f, 0.78f, 0.15f),
            FertilizerType.Organic => new Color(0.32f, 0.78f, 0.28f),
            FertilizerType.Mutation => new Color(0.76f, 0.30f, 0.96f),
            _ => new Color(0.25f, 0.75f, 1f)
        };
        Vector3[] offsets = type == FertilizerType.SpeedGrow || type == FertilizerType.Mutation
            ? new[] { new Vector3(-0.32f, 0f, -0.25f), new Vector3(0.30f, 0f, -0.20f), new Vector3(-0.22f, 0f, 0.30f) }
            : new[] { new Vector3(0.26f, 0f, 0.28f), new Vector3(-0.30f, 0f, 0.08f), new Vector3(0.05f, 0f, -0.32f) };

        Material mat = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
        mat.SetColor("_BaseColor", dotColor);

        foreach (Vector3 offset in offsets)
        {
            GameObject dot = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(dot.GetComponent<Collider>());
            dot.transform.SetParent(visual.transform, false);
            dot.transform.localPosition = offset;
            dot.transform.localScale = new Vector3(0.1f, 0.04f, 0.1f);
            dot.GetComponent<Renderer>().sharedMaterial = mat;
        }

        return visual;
    }

    private void UpdateCropVisual()
    {
        if (currentCropData == null)
            return;

        bool isTrellis = IsCurrentCropTrellis;

        // Nếu giàn đang dùng ModularTrellis -> tự bật các lớp dây leo bám cột & phủ kín mái vòm/cầu nối
        if (isTrellis && activeTrellisObj != null)
        {
            ModularTrellis modTrellis = activeTrellisObj.GetComponentInChildren<ModularTrellis>();
            if (modTrellis != null)
            {
                if (currentCropObject != null)
                {
                    Destroy(currentCropObject);
                    currentCropObject = null;
                    currentVisualPrefab = null;
                }

                modTrellis.SetVineGrowthState(isPlanted, currentStage, currentCropData.MaxStage);
                TrellisCropVisual modTrellisVis = activeTrellisObj.GetComponentInChildren<TrellisCropVisual>();
                if (modTrellisVis != null)
                {
                    if (CanHarvest())
                    {
                        if (!modTrellisVis.HasRipeFruits)
                            modTrellisVis.PopulateRipeFruits(currentCropData, GetTotalMutationChanceBonus());
                    }
                    else
                    {
                        modTrellisVis.ClearRipeFruits();
                    }
                }
                UpdateMutationVfx(false, transform.position);
                return;
            }
        }

        bool hasStagePrefabs = currentCropData.stagePrefabs != null && currentCropData.stagePrefabs.Length > 0;
        bool showMutation = !isTrellis && currentMutation != null && currentStage >= currentMutation.minVisibleStage;
        bool useReplacementPrefab = showMutation && currentMutation.replacementPrefab != null &&
                                    (!currentMutation.replaceOnlyAtMatureStage || CanHarvest());

        if (!hasStagePrefabs && !useReplacementPrefab)
            return;

        Vector3 spawnPos = transform.position + transform.up * (transform.localScale.y * 0.5f) + Vector3.up * cropYOffset;

        GameObject targetPrefab = null;
        bool multiStage = hasStagePrefabs && currentCropData.stagePrefabs.Length > 1;
        if (useReplacementPrefab)
        {
            targetPrefab = currentMutation.replacementPrefab;
        }
        else if (multiStage)
        {
            targetPrefab = currentCropData.stagePrefabs[Mathf.Clamp(currentStage, 0, currentCropData.stagePrefabs.Length - 1)];
        }
        else if (hasStagePrefabs)
        {
            targetPrefab = currentCropData.stagePrefabs[0];
        }

        bool needRecreate = multiStage || currentCropObject == null ||
                            targetPrefab != currentVisualPrefab || appliedMutationVisual != showMutation;

        if (needRecreate)
        {
            if (currentCropObject != null) Destroy(currentCropObject);
            ClearRuntimeMutationMaterials();
            currentCropObject = targetPrefab != null ? Instantiate(targetPrefab, spawnPos, transform.rotation) : null;
            currentVisualPrefab = targetPrefab;
            appliedMutationVisual = showMutation;
        }
        else
        {
            currentCropObject.transform.position = spawnPos;
        }

        if (currentCropObject != null)
        {
            if (!multiStage && !useReplacementPrefab)
                currentCropObject.transform.localScale = Vector3.one * (0.4f + currentStage * 0.4f);
            else if (targetPrefab != null)
                currentCropObject.transform.localScale = targetPrefab.transform.localScale;

            if (showMutation)
            {
                float rolledScale = (currentMutationInstance != null && currentMutationInstance.IsValid)
                    ? currentMutationInstance.rolledScale
                    : Mathf.Lerp(currentMutation.minScale, currentMutation.maxScale, 0.5f);
                currentCropObject.transform.localScale *= Mathf.Max(0.1f, rolledScale);
                if (needRecreate)
                    ApplyMutationAppearance();
            }

            if (isTrellis)
            {
                TrellisCropVisual trellisVis = currentCropObject.GetComponentInChildren<TrellisCropVisual>();
                if (CanHarvest())
                {
                    if (trellisVis == null)
                        trellisVis = currentCropObject.AddComponent<TrellisCropVisual>();
                    if (!trellisVis.HasRipeFruits)
                        trellisVis.PopulateRipeFruits(currentCropData, GetTotalMutationChanceBonus());
                }
                else if (trellisVis != null)
                {
                    trellisVis.ClearRipeFruits();
                }
            }
        }

        UpdateMutationVfx(showMutation, spawnPos);
    }

    private void ApplyMutationAppearance()
    {
        CropMutationVisualUtility.ApplyAppearance(currentCropObject, currentMutation, runtimeMutationMaterials);
    }

    private void UpdateMutationVfx(bool showMutation, Vector3 spawnPos)
    {
        if (mutationVfxObject != null)
        {
            Destroy(mutationVfxObject);
            mutationVfxObject = null;
        }
        if (runtimeVfxMaterial != null)
        {
            Destroy(runtimeVfxMaterial);
            runtimeVfxMaterial = null;
        }

        if (!showMutation || currentMutation == null) return;

        float vfxScale = (currentMutationInstance != null && currentMutationInstance.IsValid)
            ? currentMutationInstance.rolledScale
            : Mathf.Max(currentMutation.minScale, currentMutation.maxScale);

        mutationVfxObject = CropMutationVisualUtility.CreateGlowVfx(
            currentMutation,
            null,
            spawnPos,
            vfxScale,
            false,
            out runtimeVfxMaterial);
    }

    private void ClearRuntimeMutationMaterials()
    {
        CropMutationVisualUtility.DestroyMaterialList(runtimeMutationMaterials);
    }

    private void ClearMutationVisuals()
    {
        if (mutationVfxObject != null)
        {
            Destroy(mutationVfxObject);
            mutationVfxObject = null;
        }
        if (runtimeVfxMaterial != null)
        {
            Destroy(runtimeVfxMaterial);
            runtimeVfxMaterial = null;
        }
        ClearRuntimeMutationMaterials();
    }

    private void UpdateBlockingCollider()
    {
        bool usesModularTrellis = hasTrellis && activeTrellisObj != null && activeTrellisObj.GetComponentInChildren<ModularTrellis>() != null;
        if (usesModularTrellis)
        {
            if (blockingCollider != null)
                blockingCollider.enabled = false;
            return;
        }

        bool trellisHasOwnCollider = hasTrellis && activeTrellisObj != null && activeTrellisObj.GetComponent<Collider>() != null;
        bool shouldBlock = (hasTrellis && !trellisHasOwnCollider) || (isPlanted && currentCropData != null && currentCropData.blocksPlayer && !trellisHasOwnCollider);

        if (shouldBlock)
        {
            if (blockingCollider == null)
            {
                GameObject blocker = new GameObject("TrellisBlocker");
                blocker.layer = LayerMask.NameToLayer("Ignore Raycast");
                blocker.transform.SetParent(transform, false);
                blockingCollider = blocker.AddComponent<BoxCollider>();
                blockingCollider.center = new Vector3(0f, 1.5f, 0f);
                blockingCollider.size = new Vector3(0.8f, 3f, 0.8f);
            }
            blockingCollider.enabled = true;
        }
        else if (blockingCollider != null)
        {
            blockingCollider.enabled = false;
        }
    }

    public void RestoreFromSave(
        bool watered,
        float waterHours,
        bool trellis,
        GameObject trellisPrefab,
        CropData crop,
        ItemData seedItem,
        int stage,
        float exp,
        bool regrowing,
        List<ActiveFertilizer> fertilizers,
        CropMutationData mutationData,
        MutationInstance mutationInst)
    {
        ClearPlot();
        RefreshFloodState();

        if (trellis && !hasTrellis)
            BuildTrellis(trellisPrefab);

        isWatered = watered || isFlooded;
        waterRemainingHours = isWatered ? Mathf.Max(0f, waterHours) : 0f;
        UpdateSoilVisual(isWatered);

        if (fertilizers != null)
        {
            for (int i = 0; i < fertilizers.Count; i++)
            {
                ActiveFertilizer f = fertilizers[i];
                if (f == null || f.type == FertilizerType.None) continue;
                ActiveFertilizer copy = new ActiveFertilizer
                {
                    type = f.type,
                    expMultiplier = f.expMultiplier,
                    mutationChanceBonus = f.mutationChanceBonus,
                    hasDuration = f.hasDuration,
                    remainingHours = f.remainingHours,
                    visualObj = CreateFertilizerVisual(f.type)
                };
                activeFertilizers.Add(copy);
            }
        }

        if (crop != null)
        {
            currentCropData = crop;
            sourceSeedItem = seedItem;
            plotRequiresTrellis = crop.requiresTrellis || (seedItem != null && seedItem.requiresTrellis);
            isPlanted = true;
            currentStage = Mathf.Clamp(stage, 0, crop.MaxStage);
            currentExp = Mathf.Max(0f, exp);
            isRegrowing = regrowing;
            currentMutation = mutationData;
            currentMutationInstance = mutationInst;
            if (currentMutationInstance != null && currentMutationInstance.IsValid)
            {
                currentMutationInstance.sourceData = mutationData;
                currentMutationInstance.EnsureQualityEvaluated();
            }

            UpdateCropVisual();
        }

        UpdateBlockingCollider();
    }
    #endregion
}