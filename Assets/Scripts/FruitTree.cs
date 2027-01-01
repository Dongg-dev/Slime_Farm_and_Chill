using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class FruitSlotState
{
    public bool hasFruit;
    public CropMutationData mutationData;
    public MutationInstance mutationInstance;

    public void Clear()
    {
        hasFruit = false;
        mutationData = null;
        mutationInstance = null;
    }
}

public class FruitTree : MonoBehaviour
{
    public static readonly List<FruitTree> ActiveTrees = new List<FruitTree>();

    public FruitTreeData data;
    public int currentStage = 0;
    public float currentExp = 0f;
    public int currentFruits = 0;
    public float fruitTimerHours = 0f;
    public List<FruitSlotState> fruitSlots = new List<FruitSlotState>();

    public bool IsMature => data != null && currentStage >= data.MaxStage;
    public bool HasRipeFruits => IsMature && currentFruits > 0;

    private GameObject visualRoot;
    private readonly List<GameObject> hangingFruits = new List<GameObject>();
    private readonly List<GameObject> hangingFruitVfxs = new List<GameObject>();
    private readonly List<Material> runtimeFruitMaterials = new List<Material>();
    private bool isShaking = false;
    private int currentAxeHits = 0;
    private bool isFalling = false;

    void Start()
    {
        SyncFruitSlotsFromLegacyCount();
        if (visualRoot == null && data != null)
            UpdateTreeVisual();
    }

    // Tạo cây ăn quả trực tiếp lên Terrain (không cần tạo Prefab gốc)
    public static FruitTree Spawn(FruitTreeData treeData, Vector3 worldPos)
    {
        GameObject obj = new GameObject($"FruitTree_{treeData.treeName}");
        obj.layer = LayerMask.NameToLayer("Ignore Raycast");
        obj.transform.position = worldPos;
        obj.transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);

        // Collider thân cây để nhân vật không đi xuyên qua
        CapsuleCollider col = obj.AddComponent<CapsuleCollider>();
        col.center = new Vector3(0f, 1.5f, 0f);
        col.radius = 0.35f;
        col.height = 3f;

        FruitTree tree = obj.AddComponent<FruitTree>();
        tree.Initialize(treeData);
        return tree;
    }

    public void Initialize(FruitTreeData treeData)
    {
        data = treeData;
        currentStage = 0;
        currentExp = 0f;
        currentFruits = 0;
        fruitTimerHours = 0f;
        ResetFruitSlots();
        UpdateTreeVisual();
    }

    void OnEnable()
    {
        if (!ActiveTrees.Contains(this))
            ActiveTrees.Add(this);
    }

    void OnDisable() => ActiveTrees.Remove(this);

    void OnDestroy()
    {
        ClearFruitVisuals();
    }

    // Gọi tự động từ TimeManager giống SoilPlot
    public void AddGrowthTime(float gameHours)
    {
        if (data == null || gameHours <= 0f) return;

        // 1. Chưa trưởng thành -> tích EXP lớn dần
        if (!IsMature)
        {
            currentExp += gameHours * data.baseExpPerHour;
            while (currentStage < data.MaxStage)
            {
                float req = data.GetExpForStage(currentStage);
                if (currentExp >= req)
                {
                    currentExp -= req;
                    currentStage++;
                    UpdateTreeVisual();
                }
                else break;
            }

            if (IsMature)
            {
                currentExp = 0f;
                fruitTimerHours = 0f;
                ResetFruitSlots();
                // Vừa trưởng thành cho sẵn 1 quả và roll đột biến độc lập cho quả này
                if (data.maxFruits > 0)
                    GrowOneFruit();
                UpdateFruitVisuals();
            }
            return;
        }

        // 2. Đã trưởng thành -> tích giờ ra thêm quả trên tán (mỗi quả mới roll độc lập)
        SyncFruitSlotsFromLegacyCount();
        if (currentFruits < data.maxFruits)
        {
            fruitTimerHours += gameHours;
            float interval = Mathf.Max(1f, data.hoursPerFruit);

            while (fruitTimerHours >= interval && currentFruits < data.maxFruits)
            {
                fruitTimerHours -= interval;
                if (!GrowOneFruit())
                    break;
            }

            if (currentFruits >= data.maxFruits)
                fruitTimerHours = 0f;

            UpdateFruitVisuals();
        }
    }

    // Rung cây: nghiêng lắc thân cây và làm rụng toàn bộ quả chín
    public void Shake(Vector3 playerPos)
    {
        if (isShaking) return;
        StartCoroutine(ShakeRoutine(playerPos));

        if (!IsMature)
        {
            Debug.Log($"{data.treeName} vẫn đang lớn, chưa có quả!");
            return;
        }

        if (currentFruits <= 0)
        {
            Debug.Log($"{data.treeName} chưa có quả chín!");
            return;
        }

        DropAllFruits();
    }
    public void TakeAxeHit(Vector3 playerPos)
    {
        if (isFalling) return;

        // Nếu cây đang có quả chín thì rụng quả trước khi đổ
        if (HasRipeFruits) DropAllFruits();

        int maxHits = (data != null && data.hitsToChop > 0) ? data.hitsToChop : 3;
        currentAxeHits++;
        Debug.Log($"Chặt {data.treeName}! ({currentAxeHits}/{maxHits})");

        if (currentAxeHits >= maxHits)
        {
            isFalling = true;
            foreach (Collider c in GetComponentsInChildren<Collider>())
                c.enabled = false;
            StartCoroutine(FallRoutine(playerPos));
        }
        else if (!isShaking)
        {
            StartCoroutine(ShakeRoutine(playerPos));
        }
    }

    private IEnumerator FallRoutine(Vector3 playerPos)
    {
        Vector3 fallDir = transform.position - playerPos;
        fallDir.y = 0f;
        if (fallDir.sqrMagnitude < 0.01f) fallDir = Vector3.forward;
        fallDir.Normalize();

        Vector3 fallAxis = Vector3.Cross(Vector3.up, fallDir);
        Quaternion startRot = transform.rotation;
        Quaternion endRot = Quaternion.AngleAxis(88f, fallAxis) * startRot;

        float duration = 0.85f;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / duration;
            transform.rotation = Quaternion.Slerp(startRot, endRot, t * t);
            yield return null;
        }

        if (data != null && data.woodLogPrefab != null)
        {
            for (int i = 0; i < data.woodDropAmount; i++)
            {
                Vector3 dropPos = transform.position + fallDir * (1.0f + i * 0.7f) + Vector3.up * 0.6f;
                Instantiate(data.woodLogPrefab, dropPos, Random.rotation);
            }
        }

        Destroy(gameObject);
    }
    private void ResetFruitSlots()
    {
        EnsureFruitSlotCapacity();
        for (int i = 0; i < fruitSlots.Count; i++)
            fruitSlots[i].Clear();
        currentFruits = 0;
    }

    private void EnsureFruitSlotCapacity()
    {
        int capacity = data != null ? Mathf.Max(0, data.maxFruits) : 0;
        while (fruitSlots.Count < capacity)
            fruitSlots.Add(new FruitSlotState());

        for (int i = 0; i < fruitSlots.Count; i++)
        {
            if (fruitSlots[i] == null)
                fruitSlots[i] = new FruitSlotState();
        }
    }

    private void SyncFruitSlotsFromLegacyCount()
    {
        if (data == null) return;
        EnsureFruitSlotCapacity();

        int occupied = 0;
        for (int i = 0; i < fruitSlots.Count; i++)
        {
            if (fruitSlots[i].hasFruit)
                occupied++;
        }

        if (currentFruits > occupied)
        {
            int toFill = Mathf.Min(currentFruits - occupied, data.maxFruits - occupied);
            for (int i = 0; i < fruitSlots.Count && toFill > 0; i++)
            {
                if (!fruitSlots[i].hasFruit)
                {
                    fruitSlots[i].hasFruit = true;
                    RollMutationForSlot(fruitSlots[i], i);
                    toFill--;
                }
            }
        }

        SyncFruitCountFromSlots();
    }

    private void SyncFruitCountFromSlots()
    {
        int count = 0;
        for (int i = 0; i < fruitSlots.Count; i++)
        {
            if (fruitSlots[i] != null && fruitSlots[i].hasFruit)
                count++;
        }
        currentFruits = count;
    }

    private bool GrowOneFruit()
    {
        if (data == null || data.maxFruits <= 0) return false;
        EnsureFruitSlotCapacity();

        for (int i = 0; i < fruitSlots.Count && i < data.maxFruits; i++)
        {
            if (!fruitSlots[i].hasFruit)
            {
                fruitSlots[i].hasFruit = true;
                RollMutationForSlot(fruitSlots[i], i);
                SyncFruitCountFromSlots();
                return true;
            }
        }

        return false;
    }

    private void RollMutationForSlot(FruitSlotState slot, int slotIndex)
    {
        slot.mutationData = null;
        slot.mutationInstance = null;

        if (data == null) return;
        CropMutationData rolled = data.RollFruitMutation();
        if (rolled == null) return;

        ItemData baseItem = data.GetHarvestItem();
        MutationInstance instance = rolled.RollInstance(baseItem);
        if (instance == null || !instance.IsValid) return;

        instance.EnsureQualityEvaluated();
        slot.mutationData = rolled;
        slot.mutationInstance = instance;
        Debug.Log($"{data.treeName} mọc quả #{slotIndex + 1} đột biến: {instance.GetMutationSummary()}");
    }

    private static void ResolveHarvestPayload(
        FruitSlotState slot,
        out int amount,
        out MutationInstance mutToAdd,
        out CropMutationData mutDataForVisual)
    {
        amount = 1;
        mutToAdd = null;
        mutDataForVisual = null;

        if (slot == null || slot.mutationInstance == null || !slot.mutationInstance.IsValid)
            return;

        slot.mutationInstance.EnsureQualityEvaluated();
        amount = slot.mutationInstance.CalculateYield(1);

        bool yieldNormalItem = slot.mutationData != null &&
            (slot.mutationData.harvestAsNormalItem || slot.mutationData.mutationType == CropMutationType.HighYield);

        if (!yieldNormalItem)
        {
            mutToAdd = slot.mutationInstance.Clone();
            mutDataForVisual = slot.mutationData != null ? slot.mutationData : slot.mutationInstance.sourceData;
        }
    }

    public int HarvestAllFruitsDirect(HotbarManager hotbar)
    {
        if (!IsMature || hotbar == null || data == null) return 0;

        SyncFruitSlotsFromLegacyCount();
        ItemData harvestItem = data.GetHarvestItem();
        if (harvestItem == null)
        {
            Debug.LogWarning($"Chưa xác định được ItemData thu hoạch cho {data.name}!");
            return 0;
        }

        int harvestedFruitSlots = 0;
        for (int i = 0; i < fruitSlots.Count; i++)
        {
            FruitSlotState slot = fruitSlots[i];
            if (slot == null || !slot.hasFruit) continue;

            ResolveHarvestPayload(slot, out int amount, out MutationInstance mutToAdd, out _);
            if (!hotbar.AddItem(harvestItem, amount, mutToAdd))
            {
                Debug.Log("Túi đồ đã đầy, không thể hái thêm quả!");
                break;
            }

            if (mutToAdd != null && mutToAdd.IsValid)
                Debug.Log($"Hái trực tiếp +{amount} {harvestItem.itemName}\n{mutToAdd.GetMutationSummary()}");
            else
                Debug.Log($"Hái trực tiếp +{amount} {harvestItem.itemName}");

            slot.Clear();
            harvestedFruitSlots++;
        }

        if (harvestedFruitSlots > 0)
        {
            SyncFruitCountFromSlots();
            if (currentFruits <= 0)
                fruitTimerHours = 0f;
            UpdateFruitVisuals();
        }

        return harvestedFruitSlots;
    }

    public bool HarvestSingleFruitDirect(HotbarManager hotbar)
    {
        if (!IsMature || hotbar == null || data == null) return false;

        SyncFruitSlotsFromLegacyCount();
        ItemData harvestItem = data.GetHarvestItem();
        if (harvestItem == null) return false;

        for (int i = 0; i < fruitSlots.Count; i++)
        {
            FruitSlotState slot = fruitSlots[i];
            if (slot == null || !slot.hasFruit) continue;

            ResolveHarvestPayload(slot, out int amount, out MutationInstance mutToAdd, out _);
            if (!hotbar.AddItem(harvestItem, amount, mutToAdd))
                return false;

            slot.Clear();
            SyncFruitCountFromSlots();
            if (currentFruits <= 0)
                fruitTimerHours = 0f;
            UpdateFruitVisuals();
            return true;
        }

        return false;
    }

    private void DropAllFruits()
    {
        SyncFruitSlotsFromLegacyCount();

        List<(int slotIndex, int amount, MutationInstance mut, CropMutationData mutData)> pendingDrops =
            new List<(int, int, MutationInstance, CropMutationData)>();

        for (int i = 0; i < fruitSlots.Count; i++)
        {
            FruitSlotState slot = fruitSlots[i];
            if (slot == null || !slot.hasFruit) continue;

            ResolveHarvestPayload(slot, out int amount, out MutationInstance mutToAdd, out CropMutationData mutDataForVisual);
            // Giữ lại hiệu ứng thị giác nếu là HighYield khi quả mới rụng hay chuyển thẳng thành quả thường?
            // HighYield rụng số lượng thường theo đúng quy tắc đã đặt, các đột biến khác giữ nguyên ngoại hình & MutationInstance
            pendingDrops.Add((i, amount, mutToAdd, mutDataForVisual));
            slot.Clear();
        }

        int dropCount = pendingDrops.Count;
        // Reset hoàn toàn trạng thái lứa quả cũ để lứa tiếp theo roll mới từ đầu
        currentFruits = 0;
        fruitTimerHours = 0f;
        UpdateFruitVisuals();

        if (dropCount == 0) return;

        if (data.fruitPickupPrefab == null)
        {
            Debug.LogWarning($"Chưa gán Fruit Pickup Prefab trong {data.name}!");
            return;
        }

        ItemData fallbackItem = data.GetHarvestItem();

        for (int i = 0; i < dropCount; i++)
        {
            var drop = pendingDrops[i];
            float angle = (360f / Mathf.Max(1, data.maxFruits)) * drop.slotIndex + Random.Range(-25f, 25f);
            Vector3 dir = Quaternion.Euler(0f, angle, 0f) * Vector3.forward;
            Vector3 dropPos = transform.position + Vector3.up * data.canopyHeight + dir * data.canopyRadius;

            GameObject fruit = Instantiate(data.fruitPickupPrefab, dropPos, Random.rotation);
            if (fruit.TryGetComponent<PickupItem>(out PickupItem pickup))
            {
                if (pickup.itemData == null && fallbackItem != null)
                    pickup.itemData = fallbackItem;
                pickup.amount = drop.amount;
                pickup.SetMutation(drop.mut, drop.mutData);
            }

            if (fruit.TryGetComponent<Rigidbody>(out Rigidbody rb))
            {
                // Đẩy nhẹ quả văng ra khỏi thân cây rồi rơi xuống đất
                rb.AddForce(dir * Random.Range(1.2f, 2.2f) + Vector3.up * 1.2f, ForceMode.Impulse);
            }
        }

        Debug.Log($"Rung {data.treeName}: rụng {dropCount} quả!");
    }

    private IEnumerator ShakeRoutine(Vector3 playerPos)
    {
        isShaking = true;
        Transform target = visualRoot != null ? visualRoot.transform : transform;
        Quaternion baseRot = target.localRotation;

        Vector3 pushDir = (transform.position - playerPos);
        pushDir.y = 0f;
        Vector3 shakeAxis = pushDir.sqrMagnitude > 0.001f
            ? Vector3.Cross(Vector3.up, pushDir.normalized)
            : Vector3.right;
        shakeAxis = transform.InverseTransformDirection(shakeAxis);

        float duration = 0.45f;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / duration;
            float angle = Mathf.Sin(t * Mathf.PI * 5f) * (1f - t) * 7f;
            target.localRotation = baseRot * Quaternion.AngleAxis(angle, shakeAxis);
            yield return null;
        }

        target.localRotation = baseRot;
        isShaking = false;
    }

    private void UpdateTreeVisual()
    {
        if (data == null || data.stagePrefabs == null || data.stagePrefabs.Length == 0) return;

        if (data.stagePrefabs.Length > 1)
        {
            CropMutationVisualUtility.SafeDestroy(visualRoot);
            GameObject prefab = data.stagePrefabs[Mathf.Clamp(currentStage, 0, data.stagePrefabs.Length - 1)];
            if (prefab != null)
            {
                visualRoot = Instantiate(prefab, transform);
                visualRoot.transform.localPosition = Vector3.zero;
                visualRoot.transform.localRotation = Quaternion.identity;
            }
        }
        else
        {
            if (visualRoot == null)
            {
                visualRoot = Instantiate(data.stagePrefabs[0], transform);
                visualRoot.transform.localPosition = Vector3.zero;
                visualRoot.transform.localRotation = Quaternion.identity;
            }
            float scale = 0.35f + currentStage * 0.35f;
            visualRoot.transform.localScale = Vector3.one * scale;
        }

        UpdateFruitVisuals();
    }

    private void ClearFruitVisuals()
    {
        for (int i = 0; i < hangingFruits.Count; i++)
            CropMutationVisualUtility.SafeDestroy(hangingFruits[i]);
        hangingFruits.Clear();

        for (int i = 0; i < hangingFruitVfxs.Count; i++)
            CropMutationVisualUtility.SafeDestroy(hangingFruitVfxs[i]);
        hangingFruitVfxs.Clear();

        CropMutationVisualUtility.DestroyMaterialList(runtimeFruitMaterials);
    }

    private void UpdateFruitVisuals()
    {
        ClearFruitVisuals();

        if (!IsMature || visualRoot == null || data == null) return;

        SyncFruitSlotsFromLegacyCount();
        if (currentFruits <= 0) return;

        int slotCap = Mathf.Max(1, data.maxFruits);
        for (int i = 0; i < fruitSlots.Count; i++)
        {
            FruitSlotState slot = fruitSlots[i];
            if (slot == null || !slot.hasFruit) continue;

            float angle = (360f / slotCap) * i;
            Vector3 offset = Quaternion.Euler(0f, angle, 0f) * (Vector3.forward * data.canopyRadius);
            offset.y = data.canopyHeight;

            GameObject fruitObj;
            if (data.fruitVisualPrefab != null)
            {
                fruitObj = Instantiate(data.fruitVisualPrefab, visualRoot.transform);
            }
            else
            {
                fruitObj = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                CropMutationVisualUtility.SafeDestroy(fruitObj.GetComponent<Collider>());
                fruitObj.transform.SetParent(visualRoot.transform, false);
                fruitObj.transform.localScale = Vector3.one * 0.28f;
                Material mat = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
                mat.SetColor("_BaseColor", new Color(0.95f, 0.2f, 0.15f));
                fruitObj.GetComponent<Renderer>().sharedMaterial = mat;
                runtimeFruitMaterials.Add(mat);
            }

            fruitObj.transform.localPosition = offset;

            bool hasMutation = slot.mutationInstance != null && slot.mutationInstance.IsValid;
            if (hasMutation)
            {
                // Chỉ scale đúng GameObject của quả đó, giữ nguyên kích thước thân/tán cây
                fruitObj.transform.localScale *= Mathf.Max(0.1f, slot.mutationInstance.rolledScale);

                CropMutationData mutCfg = slot.mutationData != null ? slot.mutationData : slot.mutationInstance.sourceData;
                if (mutCfg != null)
                {
                    CropMutationVisualUtility.ApplyAppearance(fruitObj, mutCfg, runtimeFruitMaterials);
                    GameObject vfx = CropMutationVisualUtility.CreateGlowVfx(
                        mutCfg,
                        visualRoot.transform,
                        offset,
                        slot.mutationInstance.rolledScale,
                        true,
                        out Material vfxMat);
                    if (vfx != null) hangingFruitVfxs.Add(vfx);
                    if (vfxMat != null) runtimeFruitMaterials.Add(vfxMat);
                }
            }

            hangingFruits.Add(fruitObj);
        }
    }

    public void RestoreFromSave(
        FruitTreeData treeData,
        int stage,
        float exp,
        float fruitTimer,
        List<FruitSlotState> savedSlots)
    {
        data = treeData;
        if (data == null) return;

        currentStage = Mathf.Clamp(stage, 0, data.MaxStage);
        currentExp = Mathf.Max(0f, exp);
        fruitTimerHours = Mathf.Max(0f, fruitTimer);

        EnsureFruitSlotCapacity();
        for (int i = 0; i < fruitSlots.Count; i++)
        {
            fruitSlots[i].Clear();
            if (savedSlots != null && i < savedSlots.Count && savedSlots[i] != null && savedSlots[i].hasFruit)
            {
                fruitSlots[i].hasFruit = true;
                fruitSlots[i].mutationData = savedSlots[i].mutationData;
                fruitSlots[i].mutationInstance = savedSlots[i].mutationInstance;
                if (fruitSlots[i].mutationInstance != null && fruitSlots[i].mutationInstance.IsValid)
                {
                    fruitSlots[i].mutationInstance.sourceData = fruitSlots[i].mutationData;
                    fruitSlots[i].mutationInstance.EnsureQualityEvaluated();
                }
            }
        }

        SyncFruitCountFromSlots();
        UpdateTreeVisual();
    }
}