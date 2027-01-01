using UnityEngine;

public class PlayerFarming : MonoBehaviour
{
    [Header("Tham chiếu hệ thống")]
    public HotbarManager hotbar; // Kéo HotbarPanel vào đây
    public PlayerStats playerStats;
    public GameObject soilPlotPrefab;
    public GameObject cropPrefab;

    [Header("Tiêu hao Thể lực khi dùng công cụ")]
    [Min(0f)]
    public float toolStaminaCost = 3f;

    [Header("Khung Highlight ô đất")]
    public Transform tileHighlight;
    public float highlightHeightOffset = 0.08f;

    [Header("Màu viền theo công cụ")]
    public Color colorValid = new Color(0.2f, 1f, 0.3f, 0.75f);    // Xanh lá: Dùng được
    public Color colorWater = new Color(0.2f, 0.6f, 1f, 0.75f);    // Xanh dương: Tưới được
    public Color colorHarvest = new Color(1f, 0.85f, 0.1f, 0.85f); // Vàng: Thu hoạch được
    public Color colorInvalid = new Color(1f, 1f, 1f, 0.2f);       // Trắng mờ: Không hợp lệ
    public float emissionIntensity = 1.8f;

    [Header("Cài đặt lưới & tầm với")]
    public float scytheRadius = 2.2f; // Vung liềm 1 nhát cắt hết các ô lúa trong bán kính 2.2m
    public float interactDistance = 1.8f;
    public float gridSize = 1.5f;
    public LayerMask groundLayer;

    private Vector3 highlightBaseScale;
    private Material highlightMatInstance;
    public TerrainInteraction terrainInteraction;
    [Header("Cài đặt Lúa nước & Mực nước")]
    public LayerMask waterLayer;            // Chọn Layer "Water" trong Inspector
    public float floodMargin = 0.15f;       // Độ cao thấm nước từ mặt nước lên bờ
    public float maxFloodDepth = 0.8f;      // Ngập sâu quá 0.8m sẽ không cho cuốc đất

    [Header("Chặt cây tự nhiên (FallingTree & Terrain)")]
    [Min(0.5f)]
    public float axeChopRange = 2.5f;
    [Min(1)]
    public int defaultTreeHits = 3;
    public bool respawnTerrainTrees = true;
    [Min(1f)]
    public float terrainTreeRespawnTime = 60f;
    public GameObject fallbackFallingTreePrefab;
    public GameObject woodLogPrefab;
    public ItemData woodItemData;
    public GameObject woodChipVFX;
    public GameObject leafFallVFX;

    [Header("Cây Giàn Leo (Trellis)")]
    public GameObject defaultTrellisPrefab;
    [Min(1)]
    public int woodCostForTrellis = 2;

    public int LastActionFrame { get; private set; } = -1;

    private TerrainData backedUpTerrainData;
    private TreeInstance[] originalTerrainTrees;
    private bool terrainTreesRestored = false;
    private readonly System.Collections.Generic.List<TerrainTreeRespawnEntry> pendingTerrainTreeRespawns =
        new System.Collections.Generic.List<TerrainTreeRespawnEntry>();

    void Awake()
    {
        if (playerStats == null)
            playerStats = GetComponent<PlayerStats>() ?? FindAnyObjectByType<PlayerStats>();
        if (terrainInteraction == null)
            terrainInteraction = FindAnyObjectByType<TerrainInteraction>();

        BackupTerrainTreesIfNeeded();
    }

    void OnApplicationQuit()
    {
        RestoreTerrainTrees();
    }

    void OnDestroy()
    {
        RestoreTerrainTrees();
    }

    private void BackupTerrainTreesIfNeeded()
    {
        if (backedUpTerrainData != null || terrainInteraction != null) return;
        Terrain active = Terrain.activeTerrain;
        if (active != null && active.terrainData != null)
        {
            backedUpTerrainData = active.terrainData;
            originalTerrainTrees = (TreeInstance[])backedUpTerrainData.treeInstances.Clone();
            terrainTreesRestored = false;
        }
    }

    private void RestoreTerrainTrees()
    {
        for (int i = pendingTerrainTreeRespawns.Count - 1; i >= 0; i--)
        {
            if (pendingTerrainTreeRespawns[i] != null && pendingTerrainTreeRespawns[i].stumpObject != null)
                Destroy(pendingTerrainTreeRespawns[i].stumpObject);
        }
        pendingTerrainTreeRespawns.Clear();

        if (terrainTreesRestored || backedUpTerrainData == null || originalTerrainTrees == null) return;
        terrainTreesRestored = true;
        backedUpTerrainData.treeInstances = originalTerrainTrees;
    }
    void Start()
    {
        if (tileHighlight != null)
        {
            highlightBaseScale = tileHighlight.localScale;
            Renderer[] renderers = tileHighlight.GetComponentsInChildren<Renderer>();
            if (renderers.Length > 0)
            {
                highlightMatInstance = new Material(renderers[0].sharedMaterial);
                highlightMatInstance.EnableKeyword("_EMISSION");
                foreach (Renderer r in renderers)
                    r.sharedMaterial = highlightMatInstance;
            }
        }

        if (waterLayer != null)
        {
            SoilPlot.GlobalWaterLayer = waterLayer;
            SoilPlot.GlobalFloodMargin = floodMargin;
        }
    }

    void Update()
    {
        FallingTree.TickTerrainTreeRespawns(pendingTerrainTreeRespawns);

        if (hotbar != null && hotbar.IsInventoryOpen) return;
        if (CraftingUIController.Instance != null && CraftingUIController.Instance.IsOpen) return;
        if (ChestUIController.Instance != null && ChestUIController.Instance.IsOpen) return;
        if (BlacksmithAnvil.AnyMinigameActive || (BlacksmithUIController.Instance != null && BlacksmithUIController.Instance.IsOpen)) return;
        if (PlayerFishing.IsAnyFishingActive) return;
        if (TimeManager.Instance != null && TimeManager.Instance.IsSleeping) return; // <-- THÊM DÒNG NÀY

        if (BuildPlacementController.IsAnyBuildModeActive)
        {
            if (tileHighlight != null && tileHighlight.gameObject.activeSelf)
                tileHighlight.gameObject.SetActive(false);
            return;
        }

        // Khi đang kéo cung ngắm bắn: nhường ô TileHighlight hoàn toàn cho PlayerBowCombat kéo lên làm tâm ngắm!
        if (!PlayerBowCombat.IsTileHighlightClaimed)
            UpdateHighlight();

        if (hotbar != null && hotbar.CurrentTool == ToolType.Bow)
            return;

        // Dùng công cụ bằng Chuột trái (khi chuột đang khóa) hoặc đứng dưới giàn chín bấm F để hái
        bool usePressed = Input.GetMouseButtonDown(0) && Cursor.lockState == CursorLockMode.Locked;
        if (usePressed)
        {
            UseCurrentTool();
            return;
        }

        if (Input.GetKeyDown(KeyCode.F) && !IsAnyInteractableNearForF())
        {
            SoilPlot underTrellis = ResolveHarvestablePlot(null, ToolType.Hand);
            if (underTrellis != null && underTrellis.hasTrellis && underTrellis.Harvest(hotbar))
                LastActionFrame = Time.frameCount;
        }
    }

    bool TryGetTargetTile(out Vector3 groundPoint, out Vector3 groundNormal)
    {
        Vector3 targetPos = transform.position + transform.forward * interactDistance;
        float snappedX = Mathf.Round(targetPos.x / gridSize) * gridSize;
        float snappedZ = Mathf.Round(targetPos.z / gridSize) * gridSize;

        Vector3 rayOrigin = new Vector3(snappedX, transform.position.y + 3f, snappedZ);
        if (Physics.Raycast(rayOrigin, Vector3.down, out RaycastHit hit, 10f, groundLayer))
        {
            groundPoint = hit.point;
            groundNormal = hit.normal;
            return true;
        }

        groundPoint = Vector3.zero;
        groundNormal = Vector3.up;
        return false;
    }

    SoilPlot GetSoilPlotAt(Vector3 position)
    {
        Collider[] hits = Physics.OverlapSphere(position, 0.4f);
        foreach (Collider col in hits)
        {
            SoilPlot plot = col.GetComponent<SoilPlot>();
            if (plot != null) return plot;
        }
        return null;
    }

    void UpdateHighlight()
    {
        if (tileHighlight == null) return;

        if (TryGetTargetTile(out Vector3 point, out Vector3 normal))
        {
            if (!tileHighlight.gameObject.activeSelf)
                tileHighlight.gameObject.SetActive(true);

            tileHighlight.position = point + Vector3.up * highlightHeightOffset;
            tileHighlight.rotation = Quaternion.FromToRotation(Vector3.up, normal);

            float pulse = 1f + Mathf.Sin(Time.time * 4f) * 0.04f;
            tileHighlight.localScale = new Vector3(
                highlightBaseScale.x * pulse,
                highlightBaseScale.y,
                highlightBaseScale.z * pulse
            );

            SoilPlot plot = GetSoilPlotAt(point);
            ToolType tool = hotbar != null ? hotbar.CurrentTool : ToolType.Hand;
            bool tooDeep = SoilPlot.TryGetWaterDepthAt(point, out float waterDepth) && waterDepth > maxFloodDepth;

            // Đổi màu khung viền dựa theo công cụ đang cầm
            if (tool == ToolType.Hoe && plot == null && !tooDeep)
                SetHighlightColor(colorValid);
            else if (tool == ToolType.Trellis && plot != null && plot.CanBuildTrellis())
                SetHighlightColor(colorValid);
            else if (tool == ToolType.Hand && IsHoldingWood(out int woodCount) && woodCount >= woodCostForTrellis && plot != null && plot.CanBuildTrellis())
                SetHighlightColor(colorValid);
            else if (tool == ToolType.Seed && plot != null && hotbar != null && hotbar.CurrentItem != null &&
                     plot.CanPlant(hotbar.CurrentItem.cropData, hotbar.CurrentItem.requiresTrellis, out _))
                SetHighlightColor(colorValid);
            else if (tool == ToolType.WateringCan && plot != null && !plot.isWatered && !plot.isFlooded)
                SetHighlightColor(colorWater);
            else if (tool == ToolType.Shovel || tool == ToolType.Axe || tool == ToolType.Pickaxe)
                SetHighlightColor(colorValid);
            else if (tool == ToolType.Fertilizer && plot != null && hotbar != null && plot.CanApplyFertilizer(hotbar.CurrentItem))
                SetHighlightColor(colorValid);
            else if (tool == ToolType.Sapling && hotbar != null && hotbar.CurrentItem != null &&
                 CanPlantFruitTreeAt(point, normal, hotbar.CurrentItem.fruitTreeData))
                SetHighlightColor(colorValid);
            else if ((tool == ToolType.Hand || tool == ToolType.Scythe) && ResolveHarvestablePlot(plot, tool) != null)
                SetHighlightColor(colorHarvest);
            else if (tool == ToolType.Hand && GetFruitTreeNear(point, 1.8f) is FruitTree ripeTree && ripeTree.HasRipeFruits)
                SetHighlightColor(colorHarvest);
            else
                SetHighlightColor(colorInvalid);
        }
        else
        {
            tileHighlight.gameObject.SetActive(false);
        }
    }

    void SetHighlightColor(Color targetColor)
    {
        if (highlightMatInstance == null) return;

        highlightMatInstance.SetColor("_BaseColor", targetColor);
        Color emissionColor = new Color(targetColor.r, targetColor.g, targetColor.b) * emissionIntensity;
        highlightMatInstance.SetColor("_EmissionColor", emissionColor);

        // Đảm bảo các thanh viền trở lại material mặt đất sau khi nhả cung
        if (tileHighlight != null)
        {
            Renderer[] renderers = tileHighlight.GetComponentsInChildren<Renderer>(false);
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] != null && renderers[i].sharedMaterial != highlightMatInstance)
                    renderers[i].sharedMaterial = highlightMatInstance;
            }
        }
    }

    void UseCurrentTool()
    {
        if (hotbar == null) return;
        if (hotbar.CurrentItem != null && hotbar.CurrentItem.isConsumable) return;
        if (!TryGetTargetTile(out Vector3 spawnPos, out Vector3 groundNormal)) return;

        SoilPlot plot = GetSoilPlotAt(spawnPos);

        switch (hotbar.CurrentTool)
        {
            case ToolType.Hoe:
                if (TillAreaAt(spawnPos, groundNormal))
                {
                    LastActionFrame = Time.frameCount;
                    AudioManager.Play(SoundId.HoeTill, 0.75f, 0.07f);
                }
                break;

            case ToolType.Trellis:
                if (plot != null && hotbar.CurrentItem != null)
                {
                    if (plot.CanBuildTrellis())
                    {
                        if (plot.BuildTrellis(hotbar.CurrentItem.trellisPrefab ?? defaultTrellisPrefab))
                        {
                            hotbar.ConsumeSelectedItem(1);
                            LastActionFrame = Time.frameCount;
                        }
                    }
                    else
                    {
                        string reason = plot.hasTrellis ? "Ô đất này đã có khung giàn rồi!" : "Không thể dựng giàn trên ô đất đang ngập nước!";
                        Debug.LogWarning(reason);
                        ResolvePlayerStats()?.NotifyWarning(reason);
                        LastActionFrame = Time.frameCount;
                    }
                }
                break;

            case ToolType.Seed:
                if (plot != null && hotbar.CurrentItem != null)
                {
                    if (plot.CanPlant(hotbar.CurrentItem.cropData, hotbar.CurrentItem.requiresTrellis, out string failReason))
                    {
                        plot.Plant(hotbar.CurrentItem.cropData, hotbar.CurrentItem.requiresTrellis, hotbar.CurrentItem);
                        hotbar.ConsumeSelectedItem(1);
                        LastActionFrame = Time.frameCount;
                    }
                    else if (!string.IsNullOrEmpty(failReason))
                    {
                        Debug.LogWarning(failReason);
                        ResolvePlayerStats()?.NotifyWarning(failReason);
                        LastActionFrame = Time.frameCount;
                    }
                }
                break;

            case ToolType.WateringCan:
                if (WaterAreaAt(spawnPos))
                {
                    LastActionFrame = Time.frameCount;
                    AudioManager.Play(SoundId.WaterSplash, 0.75f, 0.07f);
                }
                break;

            case ToolType.Hand:
                if (IsHoldingWood(out int woodInHand) && plot != null)
                {
                    if (plot.CanBuildTrellis())
                    {
                        if (woodInHand >= woodCostForTrellis)
                        {
                            if (plot.BuildTrellis(defaultTrellisPrefab))
                            {
                                hotbar.ConsumeSelectedItem(woodCostForTrellis);
                                LastActionFrame = Time.frameCount;
                            }
                        }
                        else
                        {
                            string msg = $"Cần đủ {woodCostForTrellis} Gỗ để dựng khung giàn!";
                            Debug.LogWarning(msg);
                            ResolvePlayerStats()?.NotifyWarning(msg);
                            LastActionFrame = Time.frameCount;
                        }
                        break;
                    }
                }

                SoilPlot harvestTarget = ResolveHarvestablePlot(plot, ToolType.Hand);
                if (harvestTarget != null)
                {
                    harvestTarget.Harvest(hotbar);
                    LastActionFrame = Time.frameCount;
                }
                else
                {
                    FruitTree tree = GetFruitTreeNear(spawnPos, 1.8f);
                    if (tree != null)
                    {
                        tree.Shake(transform.position);
                        LastActionFrame = Time.frameCount;
                    }
                }
                break;

            case ToolType.Sapling:
                if (hotbar.CurrentItem != null && CanPlantFruitTreeAt(spawnPos, groundNormal, hotbar.CurrentItem.fruitTreeData))
                {
                    FruitTree.Spawn(hotbar.CurrentItem.fruitTreeData, spawnPos);
                    hotbar.ConsumeSelectedItem(1);
                    LastActionFrame = Time.frameCount;
                    Debug.Log($"Đã trồng {hotbar.CurrentItem.fruitTreeData.treeName}!");
                }
                break;

            case ToolType.Scythe:
                // Quét hình chữ nhật ngang 3 ô (rộng 3.2m, cao 1m, sâu 0.8m) theo hướng mặt nhân vật
                Vector3 boxHalfExtents = new Vector3(gridSize * 1.1f, 0.5f, gridSize * 0.35f);
                Collider[] hits = Physics.OverlapBox(spawnPos, boxHalfExtents, transform.rotation);
                int harvestedCount = 0;
                foreach (Collider col in hits)
                {
                    SoilPlot nearbyPlot = col.GetComponent<SoilPlot>();
                    if (nearbyPlot != null && nearbyPlot.CanHarvestWith(ToolType.Scythe))
                    {
                        if (nearbyPlot.Harvest(hotbar))
                            harvestedCount++;
                    }
                }
                if (harvestedCount > 0)
                {
                    LastActionFrame = Time.frameCount;
                    Debug.Log($"Đã cắt sạch {harvestedCount} ô bằng Liềm!");
                }
                break;

            case ToolType.Fertilizer:
                if (plot != null && hotbar.CurrentItem != null)
                {
                    if (plot.ApplyFertilizer(hotbar.CurrentItem))
                    {
                        hotbar.ConsumeSelectedItem(1);
                        LastActionFrame = Time.frameCount;
                    }
                }
                break;

            case ToolType.Shovel:
                if (plot != null && plot.hasTrellis)
                {
                    LastActionFrame = Time.frameCount;
                    if (!TryConsumeToolStamina())
                        break;
                    plot.DestroyTrellisAndCrop(hotbar, ResolveWoodItemData());
                    break;
                }

                if (terrainInteraction != null)
                {
                    bool holdingCtrl = Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl);

                    if (holdingCtrl)
                        terrainInteraction.DigDownAt(spawnPos, 0.5f);      // Ctrl + Chuột trái: Đào xuống
                    else if (Input.GetKey(KeyCode.LeftShift))
                        terrainInteraction.FlattenToPlayerGround(spawnPos, transform.position); // Shift + Chuột trái: San phẳng
                    else
                        terrainInteraction.RaiseUpAt(spawnPos, 0.5f);      // Chuột trái: Lấp đất lên

                    // Phá sạch các ô đất nằm trong vùng Xẻng đào/lấp
                    DestroyPlotsInRadius(spawnPos, terrainInteraction.flattenRadius);

                    // Đồng bộ lại các ô đất còn nằm ở rìa ngoài (nếu có)
                    RefreshNearbyPlots(spawnPos);
                    LastActionFrame = Time.frameCount;
                }
                break;

            case ToolType.Axe:
                Vector3 chopPoint = transform.position + transform.forward * 1.0f;
                SoilPlot trellisPlot = (plot != null && plot.hasTrellis) ? plot : GetSoilPlotAt(chopPoint);
                if (trellisPlot != null && trellisPlot.hasTrellis)
                {
                    LastActionFrame = Time.frameCount;
                    if (!TryConsumeToolStamina())
                        break;
                    trellisPlot.DestroyTrellisAndCrop(hotbar, ResolveWoodItemData());
                    break;
                }

                int baseAxeDmg = hotbar.CurrentItem != null ? Mathf.Max(1, hotbar.CurrentItem.axeDamage) : 1;
                ForgedEquipmentInstance forgedAxe = hotbar.CurrentForgedData;
                int forgedAxePow = (forgedAxe != null && forgedAxe.IsValid) ? forgedAxe.GetEffectiveToolPower() : 0;
                int axeDmg = forgedAxePow > 0 ? forgedAxePow : baseAxeDmg;

                BuildPlacementController buildCtrl = GetComponent<BuildPlacementController>();
                if (buildCtrl != null && buildCtrl.TryFindTargetBuilding(out DestructibleBuilding targetBuilding, axeChopRange + 1.5f))
                {
                    LastActionFrame = Time.frameCount;
                    if (!TryConsumeToolStamina())
                        break;
                    targetBuilding.ApplyAxeHit(hotbar, axeDmg);
                    break;
                }

                FruitTree fruitTree = GetFruitTreeNear(chopPoint, 1.8f);
                if (fruitTree != null)
                {
                    LastActionFrame = Time.frameCount;
                    if (!TryConsumeToolStamina())
                        break;
                    fruitTree.TakeAxeHit(transform.position);
                    break;
                }

                FallingTree standaloneTree = GetFallingTreeNear(chopPoint, axeChopRange);
                if (standaloneTree != null)
                {
                    LastActionFrame = Time.frameCount;
                    if (!TryConsumeToolStamina())
                        break;
                    standaloneTree.TakeHit(transform.position, axeDmg);
                    break;
                }

                bool choppedViaTerrain = false;
                if (HasEnoughToolStamina())
                {
                    choppedViaTerrain = (terrainInteraction != null && terrainInteraction.TryChopTreeNear(chopPoint, transform.position))
                        || TryChopTerrainTreeFallback(chopPoint, axeDmg);
                    if (choppedViaTerrain)
                    {
                        LastActionFrame = Time.frameCount;
                        TryConsumeToolStamina();
                    }
                }
                break;

            case ToolType.Pickaxe:
                Vector3 minePoint = transform.position + transform.forward * 1.15f;
                OreNode oreNode = GetOreNodeNear(minePoint, axeChopRange);
                if (oreNode != null)
                {
                    LastActionFrame = Time.frameCount;
                    if (!TryConsumeToolStamina())
                        break;

                    int basePower = hotbar.CurrentItem != null ? hotbar.CurrentItem.GetMiningPower() : 1;
                    ForgedEquipmentInstance forgedPick = hotbar.CurrentForgedData;
                    int forgedPickPow = (forgedPick != null && forgedPick.IsValid) ? forgedPick.GetEffectiveToolPower() : 0;
                    int pickaxePower = forgedPickPow > 0 ? forgedPickPow : basePower;
                    int pickaxeDmg = forgedPickPow > 0 ? Mathf.Max(1, forgedPickPow) : 1;
                    bool doubleDrop = forgedPick != null && forgedPick.IsValid && forgedPick.specialTrait == WeaponTrait.DoubleDrop;

                    oreNode.TakeHit(transform.position, pickaxePower, pickaxeDmg, doubleDrop);
                }
                break;
        }
    }

    OreNode GetOreNodeNear(Vector3 minePoint, float radius)
    {
        OreNode closest = null;
        float bestDist = radius;

        Collider[] cols = Physics.OverlapSphere(minePoint, radius);
        for (int i = 0; i < cols.Length; i++)
        {
            if (cols[i] == null) continue;
            OreNode node = cols[i].GetComponentInParent<OreNode>();
            if (node == null || node.IsDepleted) continue;

            float d = Vector2.Distance(
                new Vector2(minePoint.x, minePoint.z),
                new Vector2(node.transform.position.x, node.transform.position.z));
            if (d <= bestDist)
            {
                bestDist = d;
                closest = node;
            }
        }

        if (closest != null)
            return closest;

        for (int i = 0; i < OreNode.ActiveNodes.Count; i++)
        {
            OreNode node = OreNode.ActiveNodes[i];
            if (node == null || node.IsDepleted) continue;

            float dMine = Vector2.Distance(
                new Vector2(minePoint.x, minePoint.z),
                new Vector2(node.transform.position.x, node.transform.position.z));
            float dPlayer = Vector2.Distance(
                new Vector2(transform.position.x, transform.position.z),
                new Vector2(node.transform.position.x, node.transform.position.z));
            float d = Mathf.Min(dMine, dPlayer);

            if (d <= bestDist)
            {
                bestDist = d;
                closest = node;
            }
        }

        return closest;
    }
    void RefreshNearbyPlots(Vector3 center)
    {
        Terrain terrain = Terrain.activeTerrain;
        if (terrain == null) return;

        Vector3 tPos = terrain.transform.position;
        Vector3 tSize = terrain.terrainData.size;
        Vector2 cXZ = new Vector2(center.x, center.z);

        // Phạm vi kiểm tra rộng hơn bán kính Xẻng + 1 ô đất để bắt hết các ô ở rìa ụ đất
        float checkRadius = (terrainInteraction != null ? terrainInteraction.flattenRadius : 2.5f) + gridSize;

        for (int i = SoilPlot.ActivePlots.Count - 1; i >= 0; i--)
        {
            SoilPlot p = SoilPlot.ActivePlots[i];
            if (p == null) continue;

            Vector2 pXZ = new Vector2(p.transform.position.x, p.transform.position.z);
            if (Vector2.Distance(pXZ, cXZ) <= checkRadius)
            {
                float groundY = terrain.SampleHeight(p.transform.position) + tPos.y;
                float normX = Mathf.Clamp01((p.transform.position.x - tPos.x) / tSize.x);
                float normZ = Mathf.Clamp01((p.transform.position.z - tPos.z) / tSize.z);
                Vector3 normal = terrain.terrainData.GetInterpolatedNormal(normX, normZ);

                // Tính độ cao cũ của mặt đất dưới ô này
                float oldGroundY = p.transform.position.y + p.transform.up.y * 0.12f;
                float heightDiff = Mathf.Abs(groundY - oldGroundY);
                float slopeAngle = Vector3.Angle(Vector3.up, normal);

                // Nếu mặt đất dưới ô này bị Xẻng kéo lệch quá 8cm hoặc dốc quá 30° -> phá luôn
                if (heightDiff > 0.08f || slopeAngle > 30f)
                {
                    p.gameObject.SetActive(false);
                    Destroy(p.gameObject);
                    continue;
                }

                Vector3 groundPoint = new Vector3(p.transform.position.x, groundY, p.transform.position.z);
                p.transform.position = groundPoint - normal * 0.12f;
                p.transform.rotation = Quaternion.FromToRotation(Vector3.up, normal);

                p.SyncVisualsToPlot();
                p.RefreshFloodState();
            }
        }
    }
    void DestroyPlotsInRadius(Vector3 center, float radius)
    {
        int destroyedCount = 0;
        Vector2 cXZ = new Vector2(center.x, center.z);

        // Duyệt ngược từ cuối danh sách để tránh lỗi lệch chỉ số khi xóa phần tử
        for (int i = SoilPlot.ActivePlots.Count - 1; i >= 0; i--)
        {
            SoilPlot p = SoilPlot.ActivePlots[i];
            if (p == null) continue;

            Vector2 pXZ = new Vector2(p.transform.position.x, p.transform.position.z);
            if (Vector2.Distance(pXZ, cXZ) <= radius)
            {
                if (p.hasTrellis)
                    p.DestroyTrellisAndCrop(hotbar, ResolveWoodItemData());
                p.gameObject.SetActive(false); // Gỡ ngay khỏi ActivePlots để RefreshNearbyPlots không xử lý lại
                Destroy(p.gameObject);         // Tự động gọi OnDestroy() xóa sạch Decal, cây và hạt phân bón
                destroyedCount++;
            }
        }

        if (destroyedCount > 0)
            Debug.Log($"Đã phá {destroyedCount} ô đất bằng Xẻng!");
    }
    FruitTree GetFruitTreeNear(Vector3 pos, float radius)
    {
        Vector2 pXZ = new Vector2(pos.x, pos.z);
        FruitTree closest = null;
        float bestDist = radius;

        for (int i = 0; i < FruitTree.ActiveTrees.Count; i++)
        {
            FruitTree t = FruitTree.ActiveTrees[i];
            if (t == null) continue;
            float d = Vector2.Distance(pXZ, new Vector2(t.transform.position.x, t.transform.position.z));
            if (d < bestDist)
            {
                bestDist = d;
                closest = t;
            }
        }
        return closest;
    }

    bool CanPlantFruitTreeAt(Vector3 point, Vector3 normal, FruitTreeData treeData)
    {
        if (treeData == null) return false;
        if (GetSoilPlotAt(point) != null) return false;
        if (Vector3.Angle(Vector3.up, normal) > 25f) return false;
        if (SoilPlot.TryGetWaterDepthAt(point, out float depth) && depth >= -floodMargin) return false;
        return GetFruitTreeNear(point, treeData.minTreeSpacing) == null;
    }

    FallingTree GetFallingTreeNear(Vector3 chopPoint, float radius)
    {
        FallingTree closest = null;
        float bestDist = radius;

        Collider[] cols = Physics.OverlapSphere(chopPoint, radius);
        for (int i = 0; i < cols.Length; i++)
        {
            if (cols[i] == null) continue;
            FallingTree ft = cols[i].GetComponentInParent<FallingTree>();
            if (ft == null || ft.IsFalling) continue;

            float d = Vector2.Distance(
                new Vector2(chopPoint.x, chopPoint.z),
                new Vector2(ft.transform.position.x, ft.transform.position.z));
            if (d <= bestDist)
            {
                bestDist = d;
                closest = ft;
            }
        }

        if (closest != null)
            return closest;

        for (int i = 0; i < FallingTree.ActiveTrees.Count; i++)
        {
            FallingTree ft = FallingTree.ActiveTrees[i];
            if (ft == null || ft.IsFalling) continue;

            float dChop = Vector2.Distance(
                new Vector2(chopPoint.x, chopPoint.z),
                new Vector2(ft.transform.position.x, ft.transform.position.z));
            float dPlayer = Vector2.Distance(
                new Vector2(transform.position.x, transform.position.z),
                new Vector2(ft.transform.position.x, ft.transform.position.z));
            float d = Mathf.Min(dChop, dPlayer);

            if (d <= bestDist)
            {
                bestDist = d;
                closest = ft;
            }
        }

        return closest;
    }

    bool TryChopTerrainTreeFallback(Vector3 chopPoint, int axeDamage)
    {
        Terrain activeTerrain = Terrain.activeTerrain;
        if (activeTerrain == null || activeTerrain.terrainData == null)
            return false;

        BackupTerrainTreesIfNeeded();

        TerrainData tData = activeTerrain.terrainData;
        TreeInstance[] trees = tData.treeInstances;
        if (trees == null || trees.Length == 0)
            return false;

        int closestIndex = -1;
        float closestDist = axeChopRange;
        Vector3 closestWorldPos = Vector3.zero;
        Vector3 terrainPos = activeTerrain.transform.position;

        for (int i = 0; i < trees.Length; i++)
        {
            Vector3 treeWorldPos = Vector3.Scale(trees[i].position, tData.size) + terrainPos;
            float dist = Vector2.Distance(
                new Vector2(chopPoint.x, chopPoint.z),
                new Vector2(treeWorldPos.x, treeWorldPos.z));
            if (dist <= closestDist)
            {
                closestDist = dist;
                closestIndex = i;
                closestWorldPos = treeWorldPos;
            }
        }

        if (closestIndex < 0)
            return false;

        TreeInstance targetTree = trees[closestIndex];
        GameObject prefabToSpawn = null;
        if (targetTree.prototypeIndex >= 0 && targetTree.prototypeIndex < tData.treePrototypes.Length)
            prefabToSpawn = tData.treePrototypes[targetTree.prototypeIndex].prefab;
        if (prefabToSpawn == null)
            prefabToSpawn = fallbackFallingTreePrefab;
        if (prefabToSpawn == null)
            return false;

        // Xóa TreeInstance khỏi TerrainData và làm mới TerrainCollider
        var treeList = new System.Collections.Generic.List<TreeInstance>(trees);
        treeList.RemoveAt(closestIndex);
        tData.treeInstances = treeList.ToArray();

        TerrainCollider tc = activeTerrain.GetComponent<TerrainCollider>();
        if (tc != null)
        {
            tc.enabled = false;
            tc.enabled = true;
        }

        Quaternion rot = Quaternion.Euler(0f, targetTree.rotation * Mathf.Rad2Deg, 0f);
        Vector3 treeScale = new Vector3(targetTree.widthScale, targetTree.heightScale, targetTree.widthScale);
        GameObject spawnedTree = Instantiate(prefabToSpawn, closestWorldPos, rot);
        spawnedTree.transform.localScale = Vector3.Scale(prefabToSpawn.transform.localScale, treeScale);

        FallingTree fallingTree = spawnedTree.GetComponent<FallingTree>() ?? spawnedTree.AddComponent<FallingTree>();
        fallingTree.Initialize(defaultTreeHits, woodLogPrefab, 0, woodChipVFX, leafFallVFX, woodItemData);
        fallingTree.canRespawn = false;
        fallingTree.IsTerrainReplacement = true;

        if (respawnTerrainTrees)
            FallingTree.ScheduleTerrainTreeRespawn(fallingTree, activeTerrain, targetTree, closestWorldPos, rot, terrainTreeRespawnTime, pendingTerrainTreeRespawns);

        fallingTree.TakeHit(transform.position, axeDamage);
        return true;
    }

    private SoilPlot ResolveHarvestablePlot(SoilPlot forwardPlot, ToolType tool)
    {
        if (forwardPlot != null && forwardPlot.CanHarvestWith(tool))
            return forwardPlot;

        SoilPlot underPlayer = GetSoilPlotAt(transform.position);
        if (underPlayer != null && underPlayer.CanHarvestWith(tool))
            return underPlayer;

        SoilPlot slightAhead = GetSoilPlotAt(transform.position + transform.forward * 0.65f);
        if (slightAhead != null && slightAhead.CanHarvestWith(tool))
            return slightAhead;

        SoilPlot closest = null;
        float bestDistSq = 1.35f * 1.35f;
        Vector3 pPos = transform.position;
        for (int i = 0; i < SoilPlot.ActivePlots.Count; i++)
        {
            SoilPlot candidate = SoilPlot.ActivePlots[i];
            if (candidate == null || !candidate.hasTrellis || !candidate.CanHarvestWith(tool))
                continue;

            float dx = candidate.transform.position.x - pPos.x;
            float dz = candidate.transform.position.z - pPos.z;
            float dSq = dx * dx + dz * dz;
            if (dSq <= bestDistSq)
            {
                bestDistSq = dSq;
                closest = candidate;
            }
        }
        return closest;
    }

    private bool IsAnyInteractableNearForF()
    {
        if (ShopNPC.ActiveShop != null || (ShopUIController.Instance != null && ShopUIController.Instance.IsOpen)) return true;
        if (ForgeUIController.Instance != null && ForgeUIController.Instance.IsOpen) return true;
        if (BlacksmithUIController.Instance != null && BlacksmithUIController.Instance.IsOpen) return true;
        if (BlacksmithAnvil.ActiveAnvil != null || BlacksmithAnvil.AnyMinigameActive) return true;
        if (CraftingBench.ActiveBench != null || (CraftingUIController.Instance != null && CraftingUIController.Instance.IsOpen)) return true;
        if (StorageChest.ActiveChest != null || (ChestUIController.Instance != null && ChestUIController.Instance.IsOpen)) return true;

        ShopNPC[] shops = FindObjectsByType<ShopNPC>(FindObjectsSortMode.None);
        for (int i = 0; i < shops.Length; i++)
        {
            if (shops[i] != null && shops[i].IsPlayerInRange)
                return true;
        }

        CraftingBench[] benches = FindObjectsByType<CraftingBench>();
        for (int i = 0; i < benches.Length; i++)
        {
            if (benches[i] != null && benches[i].IsPlayerInRange)
                return true;
        }

        StorageChest[] chests = FindObjectsByType<StorageChest>();
        for (int i = 0; i < chests.Length; i++)
        {
            if (chests[i] != null && Vector3.Distance(transform.position, chests[i].transform.position) <= chests[i].interactRadius)
                return true;
        }

        InteractableDoor[] doors = FindObjectsByType<InteractableDoor>();
        for (int i = 0; i < doors.Length; i++)
        {
            if (doors[i] != null && Vector3.Distance(transform.position, doors[i].transform.position) <= doors[i].interactRadius)
                return true;
        }

        CompostBin[] composts = FindObjectsByType<CompostBin>();
        for (int i = 0; i < composts.Length; i++)
        {
            if (composts[i] != null && Vector3.Distance(transform.position, composts[i].transform.position) <= composts[i].interactRadius)
                return true;
        }

        CavePortal[] portals = FindObjectsByType<CavePortal>();
        for (int i = 0; i < portals.Length; i++)
        {
            if (portals[i] != null && Vector3.Distance(transform.position, portals[i].transform.position) <= portals[i].interactRadius)
                return true;
        }

        BedInteract[] beds = FindObjectsByType<BedInteract>();
        for (int i = 0; i < beds.Length; i++)
        {
            if (beds[i] != null && Vector3.Distance(transform.position, beds[i].transform.position) <= beds[i].interactRange)
                return true;
        }

        return false;
    }

    private bool IsHoldingWood(out int amount)
    {
        amount = 0;
        if (hotbar == null || hotbar.CurrentSlot == null || hotbar.CurrentSlot.IsEmpty)
            return false;

        ItemData item = hotbar.CurrentSlot.item;
        if (item == null) return false;
        bool isWood = (woodItemData != null && item == woodItemData) || item.IsWoodResource;
        if (!isWood) return false;

        amount = hotbar.CurrentSlot.amount;
        return true;
    }

    private ItemData ResolveWoodItemData()
    {
        if (woodItemData != null)
            return woodItemData;

        if (hotbar != null && hotbar.slots != null)
        {
            for (int i = 0; i < hotbar.slots.Count; i++)
            {
                InventorySlot s = hotbar.slots[i];
                if (s != null && !s.IsEmpty && s.item != null && s.item.IsWoodResource)
                {
                    woodItemData = s.item;
                    return woodItemData;
                }
            }
        }
        return null;
    }

    private PlayerStats ResolvePlayerStats()
    {
        if (playerStats == null)
            playerStats = GetComponent<PlayerStats>() ?? PlayerStats.Instance ?? FindAnyObjectByType<PlayerStats>();
        return playerStats;
    }

    private float GetEffectiveToolStaminaCost()
    {
        ForgedEquipmentInstance forged = hotbar != null ? hotbar.CurrentForgedData : null;
        return Mathf.Max(0f, toolStaminaCost * SkillProgressionManager.GetToolStaminaMultiplier(forged));
    }

    private bool HasEnoughToolStamina()
    {
        float cost = GetEffectiveToolStaminaCost();
        if (cost <= 0f) return true;
        PlayerStats stats = ResolvePlayerStats();
        return stats == null || stats.HasEnoughStamina(cost);
    }

    private bool TryConsumeToolStamina()
    {
        float cost = GetEffectiveToolStaminaCost();
        if (cost <= 0f) return true;
        PlayerStats stats = ResolvePlayerStats();
        if (stats == null) return true;

        if (!stats.UseStamina(cost))
        {
            ShowLowStaminaWarning();
            return false;
        }
        return true;
    }

    private void ShowLowStaminaWarning()
    {
        string msg = $"Không đủ Thể lực (cần {GetEffectiveToolStaminaCost():0.#} Stamina)!";
        Debug.LogWarning(msg);
        ResolvePlayerStats()?.NotifyWarning(msg);
    }

    private System.Collections.Generic.List<Vector3> GetUpgradeOffsets(int toolLevel)
    {
        var list = new System.Collections.Generic.List<Vector3> { Vector3.zero };
        if (toolLevel <= 1) return list;

        // Xác định trục ngang theo hướng nhìn nhân vật (snap về trục X hoặc Z của lưới)
        Vector3 fwd = transform.forward;
        Vector3 rightAxis = Mathf.Abs(fwd.x) > Mathf.Abs(fwd.z) ? Vector3.forward : Vector3.right;
        Vector3 fwdAxis = Mathf.Abs(fwd.x) > Mathf.Abs(fwd.z) ? Vector3.right : Vector3.forward;

        if (toolLevel == 2)
        {
            list.Add(rightAxis * gridSize);
            list.Add(-rightAxis * gridSize);
        }
        else
        {
            for (int x = -1; x <= 1; x++)
            {
                for (int z = -1; z <= 1; z++)
                {
                    if (x == 0 && z == 0) continue;
                    list.Add(rightAxis * (x * gridSize) + fwdAxis * (z * gridSize));
                }
            }
        }
        return list;
    }

    private bool TillAreaAt(Vector3 centerPos, Vector3 centerNormal)
    {
        ForgedEquipmentInstance forged = hotbar != null ? hotbar.CurrentForgedData : null;
        int hoeTier = SkillProgressionManager.GetHybridToolAreaTier(forged);
        var offsets = GetUpgradeOffsets(hoeTier);
        int tilledCount = 0;
        bool staminaSpent = false;

        for (int i = 0; i < offsets.Count; i++)
        {
            Vector3 probe = centerPos + offsets[i];
            Vector3 tilePos = probe;
            Vector3 normal = centerNormal;

            if (i > 0)
            {
                if (Physics.Raycast(probe + Vector3.up * 4f, Vector3.down, out RaycastHit hit, 10f, groundLayer))
                {
                    tilePos = hit.point;
                    normal = hit.normal;
                }
                else continue;
            }

            if (GetSoilPlotAt(tilePos) != null) continue;
            if (Vector3.Angle(Vector3.up, normal) > 30f) continue;
            if (SoilPlot.TryGetWaterDepthAt(tilePos, out float waterDepth) && waterDepth > maxFloodDepth) continue;

            if (!staminaSpent)
            {
                if (!TryConsumeToolStamina())
                    return false;
                staminaSpent = true;
            }

            Quaternion slopeRotation = Quaternion.FromToRotation(Vector3.up, normal);
            Vector3 buriedPos = tilePos - normal * 0.12f;
            Instantiate(soilPlotPrefab, buriedPos, slopeRotation);
            tilledCount++;
        }

        if (tilledCount > 0)
        {
            if (SkillProgressionManager.Instance != null)
                SkillProgressionManager.Instance.AddExp(SkillType.Farming, 4f + (tilledCount - 1) * 1.5f);
            Debug.Log(tilledCount == 1
                ? "Đã cuốc đất!"
                : $"Đã cuốc diện rộng {tilledCount} ô đất (Phạm vi {SkillProgressionManager.FormatAreaTierLabel(hoeTier)})!");
        }
        return tilledCount > 0;
    }

    private bool WaterAreaAt(Vector3 centerPos)
    {
        ForgedEquipmentInstance forged = hotbar != null ? hotbar.CurrentForgedData : null;
        int canTier = SkillProgressionManager.GetHybridToolAreaTier(forged);
        var offsets = GetUpgradeOffsets(canTier);
        int wateredCount = 0;
        bool staminaSpent = false;

        for (int i = 0; i < offsets.Count; i++)
        {
            SoilPlot target = GetSoilPlotAt(centerPos + offsets[i]);
            if (target == null || target.isWatered || target.isFlooded) continue;

            if (!staminaSpent)
            {
                if (!TryConsumeToolStamina())
                    return false;
                staminaSpent = true;
            }

            target.Water();
            wateredCount++;
        }

        if (wateredCount > 0 && SkillProgressionManager.Instance != null)
            SkillProgressionManager.Instance.AddExp(SkillType.Farming, 3f + (wateredCount - 1) * 1.2f);

        return wateredCount > 0;
    }
}