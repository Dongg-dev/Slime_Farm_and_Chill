using System.Collections.Generic;
using UnityEngine;

[DefaultExecutionOrder(-10)]
public class BuildPlacementController : MonoBehaviour
{
    public static bool IsAnyBuildModeActive { get; private set; }

    [Header("Tham chiếu Hệ thống")]
    public HotbarManager hotbar;
    public PlayerStats playerStats;
    public Camera activeCamera;
    public LayerMask groundLayer = ~0;

    [Header("Thông số Đặt & Bắt dính")]
    [Min(2f)]
    public float maxPlaceDistance = 8f;
    [Min(0.25f)]
    public float socketSnapRadius = 1.5f;
    public KeyCode rotateKey = KeyCode.R;

    [Header("Phá dỡ Công trình (Giữ phím X)")]
    public KeyCode dismantleKey = KeyCode.X;
    [Min(2f)]
    public float dismantleRange = 5.5f;

    [Header("Màu Ghost Preview")]
    public Color validGhostColor = new Color(0.18f, 0.95f, 0.42f, 0.46f);
    public Color invalidGhostColor = new Color(0.95f, 0.22f, 0.22f, 0.50f);

    public bool IsBuildModeActive { get; private set; }
    public int LastBuildActionFrame { get; private set; } = -1;

    private ItemData currentGhostItem;
    private GameObject ghostInstance;
    private Material ghostMaterialInstance;
    private Vector3 ghostLocalBoxCenter = new Vector3(0f, 0.5f, 0f);
    private Vector3 ghostLocalBoxHalfExtents = new Vector3(0.45f, 0.45f, 0.45f);

    private int rotationSteps = 0;
    private Vector3 resolvedPlacePos;
    private Quaternion resolvedPlaceRot = Quaternion.identity;
    private bool isPlacementValid = false;
    private string invalidReason = string.Empty;

    private DestructibleBuilding currentDismantleTarget;
    private float dismantleHoldTimer = 0f;

    void Awake()
    {
        ResolveDependencies();
    }

    void OnDisable()
    {
        ClearGhost();
        IsBuildModeActive = false;
        IsAnyBuildModeActive = false;
    }

    void OnDestroy()
    {
        ClearGhost();
        if (ghostMaterialInstance != null)
            Destroy(ghostMaterialInstance);
        IsAnyBuildModeActive = false;
    }

    void Update()
    {
        ResolveDependencies();

        if (IsBlockedByOtherSystems())
        {
            SetGhostActive(false);
            IsBuildModeActive = false;
            IsAnyBuildModeActive = false;
            ResetDismantleProgress();
            return;
        }

        ItemData held = hotbar != null ? hotbar.CurrentItem : null;
        bool shouldBuild = held != null && held.IsPlaceable && held.placeablePrefab != null;

        if (!shouldBuild)
        {
            SetGhostActive(false);
            IsBuildModeActive = false;
            IsAnyBuildModeActive = false;
            UpdateHoldXDismantle();
            return;
        }

        ResetDismantleProgress();
        IsBuildModeActive = true;
        IsAnyBuildModeActive = true;

        if (Input.GetKeyDown(rotateKey))
            rotationSteps = (rotationSteps + 1) % 4;

        EnsureGhostForItem(held);
        if (ghostInstance == null)
            return;

        UpdatePreviewPlacement(held);

        ghostInstance.SetActive(true);
        ghostInstance.transform.SetPositionAndRotation(resolvedPlacePos, resolvedPlaceRot);
        ApplyGhostTint(isPlacementValid ? validGhostColor : invalidGhostColor);

        if (Input.GetMouseButtonDown(0) && Cursor.lockState == CursorLockMode.Locked)
        {
            if (isPlacementValid)
            {
                PlaceBuilding(held);
            }
            else if (!string.IsNullOrEmpty(invalidReason))
            {
                Debug.LogWarning(invalidReason);
                playerStats?.NotifyWarning(invalidReason);
            }
        }
    }

    public bool TryFindTargetBuilding(out DestructibleBuilding target, float maxDist)
    {
        target = null;
        Camera cam = ResolveCamera();
        if (cam != null)
        {
            Ray ray = cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
            float camRayLen = Vector3.Distance(cam.transform.position, transform.position) + maxDist;
            RaycastHit[] hits = Physics.RaycastAll(ray, camRayLen, ~0, QueryTriggerInteraction.Ignore);
            float bestDist = float.MaxValue;

            for (int i = 0; i < hits.Length; i++)
            {
                Collider c = hits[i].collider;
                if (c == null || IsSelfCollider(c)) continue;

                DestructibleBuilding db = c.GetComponentInParent<DestructibleBuilding>();
                if (db == null) continue;

                float distToPlayer = Vector3.Distance(transform.position, hits[i].point);
                if (distToPlayer <= maxDist && hits[i].distance < bestDist)
                {
                    bestDist = hits[i].distance;
                    target = db;
                }
            }
        }

        if (target != null)
            return true;

        // Fallback theo hướng nhìn trước mặt nhân vật
        Vector3 checkPos = transform.position + transform.forward * 1.2f + Vector3.up * 0.8f;
        Collider[] cols = Physics.OverlapSphere(checkPos, 1.4f, ~0, QueryTriggerInteraction.Ignore);
        float bestSq = float.MaxValue;
        for (int i = 0; i < cols.Length; i++)
        {
            DestructibleBuilding db = cols[i].GetComponentInParent<DestructibleBuilding>();
            if (db == null) continue;
            float dSq = (db.transform.position - transform.position).sqrMagnitude;
            if (dSq < bestSq)
            {
                bestSq = dSq;
                target = db;
            }
        }

        return target != null;
    }

    private void UpdateHoldXDismantle()
    {
        if (!Input.GetKey(dismantleKey) || Cursor.lockState != CursorLockMode.Locked)
        {
            ResetDismantleProgress();
            return;
        }

        if (!TryFindTargetBuilding(out DestructibleBuilding target, dismantleRange))
        {
            ResetDismantleProgress();
            return;
        }

        if (target != currentDismantleTarget)
        {
            currentDismantleTarget = target;
            dismantleHoldTimer = 0f;
        }

        if (!target.CanDismantle(out string failReason))
        {
            if (Input.GetKeyDown(dismantleKey))
            {
                Debug.LogWarning(failReason);
                playerStats?.NotifyWarning(failReason);
            }
            dismantleHoldTimer = 0f;
            return;
        }

        dismantleHoldTimer += Time.deltaTime;
        if (dismantleHoldTimer >= Mathf.Max(0.2f, target.holdXDismantleDuration))
        {
            target.DismantleImmediate(hotbar);
            LastBuildActionFrame = Time.frameCount;
            ResetDismantleProgress();
        }
    }

    private void ResetDismantleProgress()
    {
        currentDismantleTarget = null;
        dismantleHoldTimer = 0f;
    }

    private void UpdatePreviewPlacement(ItemData item)
    {
        isPlacementValid = false;
        invalidReason = string.Empty;

        Camera cam = ResolveCamera();
        Ray ray = cam != null
            ? cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f))
            : new Ray(transform.position + Vector3.up * 1.5f, transform.forward);

        float camToPlayer = cam != null ? Vector3.Distance(cam.transform.position, transform.position) : 0f;
        float maxRayDist = camToPlayer + maxPlaceDistance;

        RaycastHit[] hits = Physics.RaycastAll(ray, maxRayDist, ~0, QueryTriggerInteraction.Ignore);
        bool hasRayHit = false;
        RaycastHit bestHit = default;
        float bestRayDist = float.MaxValue;

        for (int i = 0; i < hits.Length; i++)
        {
            Collider c = hits[i].collider;
            if (c == null || IsSelfCollider(c)) continue;
            if (ghostInstance != null && c.transform.IsChildOf(ghostInstance.transform)) continue;

            float dPlayer = Vector3.Distance(transform.position, hits[i].point);
            if (dPlayer > maxPlaceDistance) continue;

            if (hits[i].distance < bestRayDist)
            {
                bestRayDist = hits[i].distance;
                bestHit = hits[i];
                hasRayHit = true;
            }
        }

        Vector3 rawPoint;
        Collider hitCollider = null;
        if (hasRayHit)
        {
            rawPoint = bestHit.point;
            hitCollider = bestHit.collider;
        }
        else
        {
            Vector3 fwd = cam != null ? cam.transform.forward : transform.forward;
            fwd.y = 0f;
            if (fwd.sqrMagnitude < 0.001f) fwd = transform.forward;
            rawPoint = transform.position + fwd.normalized * Mathf.Min(4.5f, maxPlaceDistance);
            if (TrySampleGroundY(rawPoint.x, rawPoint.z, rawPoint.y + 4f, out float gY, out _))
                rawPoint.y = gY;
        }

        Transform supportRoot = null;
        bool conditionOk = true;
        float gSize = Mathf.Max(0.25f, item.gridSize);
        Quaternion userYaw = Quaternion.Euler(0f, rotationSteps * 90f, 0f);

        if (item.requiresFoundation)
        {
            // Tường / Cửa / Mái: bắt dính BuildSocket phù hợp hoặc mép Sàn/Tường gần nhất trong bán kính 1.5m
            string itemTag = $"{item.name} {item.itemName}".ToLowerInvariant();
            bool prefersRoofSocket = itemTag.Contains("roof") || itemTag.Contains("mái");
            BuildSocket bestSocket = FindNearestSocket(rawPoint, socketSnapRadius, prefersRoofSocket ? BuildSocketType.RoofTop : BuildSocketType.WallEdge);
            if (bestSocket != null)
            {
                resolvedPlacePos = bestSocket.transform.position;
                resolvedPlaceRot = bestSocket.transform.rotation * userYaw;
                supportRoot = bestSocket.transform.root;
                conditionOk = true;
            }
            else if (TryFindFallbackFoundationEdge(rawPoint, gSize, socketSnapRadius, out Vector3 edgePos, out Quaternion edgeRot, out Transform foundRoot))
            {
                resolvedPlacePos = edgePos;
                resolvedPlaceRot = edgeRot * userYaw;
                supportRoot = foundRoot;
                conditionOk = true;
            }
            else
            {
                resolvedPlacePos = rawPoint;
                if (item.snapToGrid)
                {
                    resolvedPlacePos.x = Mathf.Round(rawPoint.x / gSize) * gSize;
                    resolvedPlacePos.z = Mathf.Round(rawPoint.z / gSize) * gSize;
                }
                resolvedPlaceRot = userYaw;
                conditionOk = false;
                invalidReason = "Cần đặt sát mép Sàn / Nền móng hoặc Tường đỡ!";
            }
        }
        else
        {
            // Sàn (Foundation) hoặc đồ tự do (Rương, Đèn, Bàn chế tạo)
            Vector3 targetPos = rawPoint;
            if (item.snapToGrid)
            {
                targetPos.x = Mathf.Round(rawPoint.x / gSize) * gSize;
                targetPos.z = Mathf.Round(rawPoint.z / gSize) * gSize;
            }

            DestructibleBuilding hitBuilding = hitCollider != null ? hitCollider.GetComponentInParent<DestructibleBuilding>() : null;
            if (hitBuilding != null && hitBuilding.isFoundation)
            {
                // Nếu là Sàn đặt cạnh Sàn khác -> giữ phẳng cùng cao độ Y nếu bấm ra rìa, hoặc bám mặt trên nếu đặt Rương/Đèn
                if (item.IsBuildingPiece)
                {
                    targetPos.y = hitBuilding.transform.position.y;
                }
                else
                {
                    targetPos.y = hitCollider.bounds.max.y;
                    supportRoot = hitBuilding.transform.root;
                }
            }
            else if (TrySampleGroundY(targetPos.x, targetPos.z, rawPoint.y + 4f, out float snappedGroundY, out Collider groundCol))
            {
                targetPos.y = snappedGroundY;
                if (groundCol != null)
                {
                    DestructibleBuilding underB = groundCol.GetComponentInParent<DestructibleBuilding>();
                    if (underB != null && underB.isFoundation && !item.IsBuildingPiece)
                        supportRoot = underB.transform.root;
                }
            }

            resolvedPlacePos = targetPos;
            resolvedPlaceRot = userYaw;
            conditionOk = hasRayHit || Vector3.Distance(transform.position, resolvedPlacePos) <= maxPlaceDistance;
        }

        if (!conditionOk)
        {
            isPlacementValid = false;
            return;
        }

        bool overlapped = CheckOverlapConflict(resolvedPlacePos, resolvedPlaceRot, supportRoot, item.requiresFoundation);
        isPlacementValid = !overlapped;
        if (overlapped && string.IsNullOrEmpty(invalidReason))
            invalidReason = "Vị trí đang vướng vật cản!";
    }

    private bool CheckOverlapConflict(Vector3 pos, Quaternion rot, Transform supportRoot, bool allowTouchSupport)
    {
        Vector3 worldCenter = pos + rot * ghostLocalBoxCenter;
        worldCenter.y += 0.06f;

        Vector3 shrunkHalf = new Vector3(
            Mathf.Max(0.04f, ghostLocalBoxHalfExtents.x - 0.08f),
            Mathf.Max(0.04f, ghostLocalBoxHalfExtents.y - 0.06f),
            Mathf.Max(0.04f, ghostLocalBoxHalfExtents.z - 0.08f));

        if (!Physics.CheckBox(worldCenter, shrunkHalf, rot, ~0, QueryTriggerInteraction.Ignore))
            return false;

        Collider[] hits = Physics.OverlapBox(worldCenter, shrunkHalf, rot, ~0, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < hits.Length; i++)
        {
            Collider c = hits[i];
            if (c == null) continue;
            if (ghostInstance != null && c.transform.IsChildOf(ghostInstance.transform)) continue;
            if (c is TerrainCollider) continue;

            // Bỏ qua mặt đất bên dưới khi chạm nhẹ đế công trình
            if (((1 << c.gameObject.layer) & groundLayer) != 0 && c.bounds.max.y <= pos.y + 0.09f)
                continue;

            // Bỏ qua Sàn đỡ trực tiếp bên dưới (miễn không trùng khít vị trí như đặt 2 công trình cùng chỗ)
            DestructibleBuilding hitDb = c.GetComponentInParent<DestructibleBuilding>();
            if (allowTouchSupport && supportRoot != null && c.transform.root == supportRoot)
            {
                bool sameSpot = Vector3.Distance(c.transform.position, pos) < 0.25f;
                if (!sameSpot && hitDb != null && (hitDb.isFoundation || hitDb.isWallOrSupport))
                    continue;
            }

            if (!allowTouchSupport && hitDb != null && hitDb.isFoundation && c.bounds.max.y <= pos.y + 0.06f)
                continue;

            return true;
        }

        return false;
    }

    private BuildSocket FindNearestSocket(Vector3 nearPoint, float radius, BuildSocketType preferredType)
    {
        BuildSocket bestPreferred = null;
        BuildSocket bestFallback = null;
        float maxDistSq = radius * radius;
        float bestPrefSq = maxDistSq;
        float bestFallSq = maxDistSq;

        for (int i = 0; i < BuildSocket.ActiveSockets.Count; i++)
        {
            BuildSocket s = BuildSocket.ActiveSockets[i];
            if (s == null || !s.isActiveAndEnabled) continue;
            if (ghostInstance != null && s.transform.IsChildOf(ghostInstance.transform)) continue;

            float dSq = (s.transform.position - nearPoint).sqrMagnitude;
            if (dSq > maxDistSq) continue;

            if (s.socketType == preferredType)
            {
                if (dSq <= bestPrefSq)
                {
                    bestPrefSq = dSq;
                    bestPreferred = s;
                }
            }
            else if (dSq <= bestFallSq)
            {
                bestFallSq = dSq;
                bestFallback = s;
            }
        }

        return bestPreferred != null ? bestPreferred : bestFallback;
    }

    private bool TryFindFallbackFoundationEdge(
        Vector3 nearPoint,
        float gridSize,
        float radius,
        out Vector3 edgePos,
        out Quaternion edgeRot,
        out Transform rootTransform)
    {
        edgePos = Vector3.zero;
        edgeRot = Quaternion.identity;
        rootTransform = null;

        Collider[] cols = Physics.OverlapSphere(nearPoint, radius, ~0, QueryTriggerInteraction.Ignore);
        float bestDist = float.MaxValue;
        float half = gridSize * 0.5f;

        for (int i = 0; i < cols.Length; i++)
        {
            DestructibleBuilding db = cols[i].GetComponentInParent<DestructibleBuilding>();
            if (db == null || (!db.isFoundation && !db.isWallOrSupport)) continue;

            Vector3 basePos = db.transform.position;
            float topY = cols[i].bounds.max.y;

            Vector3[] offsets = new Vector3[]
            {
                new Vector3(0f, 0f, half),
                new Vector3(0f, 0f, -half),
                new Vector3(half, 0f, 0f),
                new Vector3(-half, 0f, 0f)
            };
            float[] yaws = new float[] { 0f, 180f, 90f, 270f };

            for (int k = 0; k < offsets.Length; k++)
            {
                Vector3 candidate = new Vector3(basePos.x + offsets[k].x, topY, basePos.z + offsets[k].z);
                float d = Vector3.Distance(candidate, nearPoint);
                if (d < bestDist && d <= radius)
                {
                    bestDist = d;
                    edgePos = candidate;
                    edgeRot = db.transform.rotation * Quaternion.Euler(0f, yaws[k], 0f);
                    rootTransform = db.transform.root;
                }
            }
        }

        return rootTransform != null;
    }

    private bool TrySampleGroundY(float x, float z, float startY, out float groundY, out Collider groundCollider)
    {
        groundY = transform.position.y;
        groundCollider = null;

        RaycastHit[] hits = Physics.RaycastAll(new Vector3(x, startY, z), Vector3.down, 16f, ~0, QueryTriggerInteraction.Ignore);
        float highestY = float.MinValue;
        for (int i = 0; i < hits.Length; i++)
        {
            Collider c = hits[i].collider;
            if (c == null || IsSelfCollider(c)) continue;
            if (ghostInstance != null && c.transform.IsChildOf(ghostInstance.transform)) continue;

            if (hits[i].point.y > highestY)
            {
                highestY = hits[i].point.y;
                groundY = hits[i].point.y;
                groundCollider = c;
            }
        }

        return highestY > float.MinValue;
    }

    private void PlaceBuilding(ItemData item)
    {
        GameObject placed = Instantiate(item.placeablePrefab, resolvedPlacePos, resolvedPlaceRot);
        DestructibleBuilding db = placed.GetComponent<DestructibleBuilding>() ?? placed.AddComponent<DestructibleBuilding>();
        db.sourceItem = item;
        db.refundAmount = 1;

        DestructibleBuilding.SpawnDustBurst(resolvedPlacePos + Vector3.up * 0.25f, 16);

        hotbar.ConsumeSelectedItem(1);
        LastBuildActionFrame = Time.frameCount;
        Debug.Log($"Đã xây đặt: {item.itemName}!");
    }

    private void EnsureGhostForItem(ItemData item)
    {
        if (ghostInstance != null && currentGhostItem == item)
            return;

        ClearGhost();
        currentGhostItem = item;
        if (item == null || item.placeablePrefab == null) return;

        // Đo kích thước Collider của Prefab trước khi xóa Collider trên Ghost
        MeasurePrefabBounds(item.placeablePrefab, out ghostLocalBoxCenter, out ghostLocalBoxHalfExtents);

        ghostInstance = Instantiate(item.placeablePrefab);
        ghostInstance.name = $"BuildGhost_{item.name}";

        // Tắt/xóa mọi Collider, Script chức năng, Light, Canvas trên bản sao Ghost
        Collider[] cols = ghostInstance.GetComponentsInChildren<Collider>(true);
        for (int i = 0; i < cols.Length; i++) Destroy(cols[i]);

        Rigidbody[] rbs = ghostInstance.GetComponentsInChildren<Rigidbody>(true);
        for (int i = 0; i < rbs.Length; i++) Destroy(rbs[i]);

        Light[] lights = ghostInstance.GetComponentsInChildren<Light>(true);
        for (int i = 0; i < lights.Length; i++) lights[i].enabled = false;

        Canvas[] canvases = ghostInstance.GetComponentsInChildren<Canvas>(true);
        for (int i = 0; i < canvases.Length; i++) canvases[i].enabled = false;

        MonoBehaviour[] behaviours = ghostInstance.GetComponentsInChildren<MonoBehaviour>(true);
        for (int i = 0; i < behaviours.Length; i++)
        {
            if (behaviours[i] != null)
                behaviours[i].enabled = false;
        }

        EnsureGhostMaterial();
        Renderer[] renderers = ghostInstance.GetComponentsInChildren<Renderer>(true);
        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i] == null) continue;
            Material[] mats = new Material[renderers[i].sharedMaterials.Length];
            for (int m = 0; m < mats.Length; m++)
                mats[m] = ghostMaterialInstance;
            renderers[i].sharedMaterials = mats;
            renderers[i].shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderers[i].receiveShadows = false;
        }
    }

    private static void MeasurePrefabBounds(GameObject prefab, out Vector3 localCenter, out Vector3 localHalfExtents)
    {
        localCenter = new Vector3(0f, 0.5f, 0f);
        localHalfExtents = new Vector3(0.45f, 0.45f, 0.45f);
        if (prefab == null) return;

        BoxCollider[] boxCols = prefab.GetComponentsInChildren<BoxCollider>(true);
        if (boxCols != null && boxCols.Length > 0)
        {
            Bounds combined = new Bounds();
            bool hasBounds = false;
            Matrix4x4 rootInv = prefab.transform.worldToLocalMatrix;

            for (int i = 0; i < boxCols.Length; i++)
            {
                BoxCollider bc = boxCols[i];
                if (bc == null) continue;
                Vector3 c = rootInv.MultiplyPoint3x4(bc.transform.TransformPoint(bc.center));
                Vector3 s = Vector3.Scale(bc.size, bc.transform.lossyScale);
                Bounds b = new Bounds(c, new Vector3(Mathf.Abs(s.x), Mathf.Abs(s.y), Mathf.Abs(s.z)));
                if (!hasBounds)
                {
                    combined = b;
                    hasBounds = true;
                }
                else
                {
                    combined.Encapsulate(b);
                }
            }

            if (hasBounds)
            {
                localCenter = combined.center;
                localHalfExtents = combined.extents;
                return;
            }
        }

        Renderer[] rends = prefab.GetComponentsInChildren<Renderer>(true);
        if (rends != null && rends.Length > 0)
        {
            Bounds combined = new Bounds(Vector3.zero, Vector3.zero);
            bool hasB = false;
            for (int i = 0; i < rends.Length; i++)
            {
                if (rends[i] == null) continue;
                if (!hasB) { combined = rends[i].bounds; hasB = true; }
                else combined.Encapsulate(rends[i].bounds);
            }
            if (hasB)
            {
                localCenter = prefab.transform.InverseTransformPoint(combined.center);
                localHalfExtents = combined.extents;
            }
        }
    }

    private void EnsureGhostMaterial()
    {
        if (ghostMaterialInstance != null) return;

        Shader sh = Shader.Find("Universal Render Pipeline/Unlit")
            ?? Shader.Find("Universal Render Pipeline/Lit")
            ?? Shader.Find("Standard");
        ghostMaterialInstance = new Material(sh);

        if (ghostMaterialInstance.HasProperty("_Surface")) ghostMaterialInstance.SetFloat("_Surface", 1f);
        if (ghostMaterialInstance.HasProperty("_Blend")) ghostMaterialInstance.SetFloat("_Blend", 0f);
        if (ghostMaterialInstance.HasProperty("_SrcBlend")) ghostMaterialInstance.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
        if (ghostMaterialInstance.HasProperty("_DstBlend")) ghostMaterialInstance.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        if (ghostMaterialInstance.HasProperty("_ZWrite")) ghostMaterialInstance.SetFloat("_ZWrite", 0f);
        ghostMaterialInstance.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        ghostMaterialInstance.renderQueue = 3000;
    }

    private void ApplyGhostTint(Color c)
    {
        if (ghostMaterialInstance == null) return;
        if (ghostMaterialInstance.HasProperty("_BaseColor")) ghostMaterialInstance.SetColor("_BaseColor", c);
        if (ghostMaterialInstance.HasProperty("_Color")) ghostMaterialInstance.SetColor("_Color", c);
    }

    private void SetGhostActive(bool active)
    {
        if (ghostInstance != null && ghostInstance.activeSelf != active)
            ghostInstance.SetActive(active);
    }

    private void ClearGhost()
    {
        if (ghostInstance != null)
        {
            Destroy(ghostInstance);
            ghostInstance = null;
        }
        currentGhostItem = null;
    }

    private bool IsSelfCollider(Collider col)
    {
        return col.transform == transform || col.transform.IsChildOf(transform);
    }

    private bool IsBlockedByOtherSystems()
    {
        if (TimeManager.Instance != null && TimeManager.Instance.IsSleeping) return true;
        if (PlayerFishing.IsAnyFishingActive) return true;
        if (CraftingUIController.Instance != null && CraftingUIController.Instance.IsOpen) return true;
        if (ChestUIController.Instance != null && ChestUIController.Instance.IsOpen) return true;
        if (ForgeUIController.Instance != null && ForgeUIController.Instance.IsOpen) return true;
        if (ShopUIController.Instance != null && ShopUIController.Instance.IsOpen) return true;
        if (BlacksmithAnvil.AnyMinigameActive || (BlacksmithUIController.Instance != null && BlacksmithUIController.Instance.IsOpen)) return true;
        if (hotbar != null && (hotbar.IsInventoryOpen || (hotbar.inventoryController != null && hotbar.inventoryController.IsOpen))) return true;
        return false;
    }

    private Camera ResolveCamera()
    {
        if (activeCamera != null && activeCamera.isActiveAndEnabled)
            return activeCamera;
        activeCamera = Camera.main;
        return activeCamera;
    }

    private void ResolveDependencies()
    {
        if (hotbar == null)
            hotbar = FindAnyObjectByType<HotbarManager>();
        if (playerStats == null)
            playerStats = GetComponent<PlayerStats>() ?? PlayerStats.Instance ?? FindAnyObjectByType<PlayerStats>();
        if (activeCamera == null)
            activeCamera = Camera.main;
    }
}
