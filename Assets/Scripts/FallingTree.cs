using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class TreeStumpRespawner : MonoBehaviour
{
    private FallingTree targetTree;
    private Vector3 targetPosition;
    private Quaternion targetRotation;
    private Vector3 targetScale;
    private float remainingTime;
    private float regrowDuration;
    private float checkRadius;
    private Func<bool> customRespawnHandler;

    public void BeginCountdown(
        FallingTree tree,
        Vector3 position,
        Quaternion rotation,
        Vector3 originalScale,
        float respawnDelay,
        float regrowTime,
        float blockCheckRadius)
    {
        targetTree = tree;
        targetPosition = position;
        targetRotation = rotation;
        targetScale = originalScale;
        remainingTime = Mathf.Max(0.1f, respawnDelay);
        regrowDuration = Mathf.Max(0.1f, regrowTime);
        checkRadius = Mathf.Max(0.2f, blockCheckRadius);
        customRespawnHandler = null;
    }

    public void BeginTerrainCountdown(
        Vector3 position,
        float respawnDelay,
        float blockCheckRadius,
        Func<bool> respawnCallback)
    {
        targetTree = null;
        targetPosition = position;
        remainingTime = Mathf.Max(0.1f, respawnDelay);
        checkRadius = Mathf.Max(0.2f, blockCheckRadius);
        customRespawnHandler = respawnCallback;
    }

    void Update()
    {
        if (remainingTime > 0f)
        {
            remainingTime -= Time.deltaTime;
            return;
        }

        if (FallingTree.IsSpaceBlockedByActor(targetPosition, checkRadius))
        {
            remainingTime = 0.5f; // Chờ 0.5s rồi kiểm tra lại nếu có người chơi hoặc quái đứng đè lên gốc
            return;
        }

        if (customRespawnHandler != null)
        {
            if (customRespawnHandler.Invoke())
                Destroy(gameObject);
            else
                remainingTime = 0.5f;
            return;
        }

        if (targetTree != null)
        {
            targetTree.gameObject.SetActive(true);
            targetTree.BeginRegrow(targetPosition, targetRotation, targetScale, regrowDuration);
        }

        Destroy(gameObject);
    }
}

[Serializable]
public class TerrainTreeRespawnEntry
{
    public Terrain terrain;
    public TreeInstance treeInstance;
    public Vector3 worldPosition;
    public float remainingTime;
    public float checkRadius;
    public GameObject stumpObject;
}

public class FallingTree : MonoBehaviour
{
    public static readonly List<FallingTree> ActiveTrees = new List<FallingTree>();

    [Header("Sức khỏe cây (Số lần chặt)")]
    [Min(1)]
    public int maxHealth = 3;
    [SerializeField] private int currentHealth = 3;

    [Header("Rơi khúc gỗ khi đổ")]
    public GameObject woodLogPrefab;
    public ItemData woodItemData;
    [Min(1)]
    public int minWoodDrop = 2;
    [Min(1)]
    public int maxWoodDrop = 3;

    [Header("Vật phẩm rơi thêm (VD: Trái Dừa từ Cây Dừa)")]
    public ItemData bonusDropItemData;
    public GameObject bonusDropPrefab;
    [Min(0)]
    public int minBonusDrop = 0;
    [Min(0)]
    public int maxBonusDrop = 0;

    [Header("Hiệu ứng khi chặt")]
    public GameObject woodChipVFX;
    public GameObject leafFallVFX;

    [Header("Tái sinh cây (Respawn)")]
    public bool canRespawn = true;
    [Min(1f)]
    public float respawnTime = 60f;
    [Tooltip("Prefab gốc cây sau khi chặt (nếu trống sẽ tự tạo khối trụ gỗ mặc định)")]
    public GameObject treeStumpPrefab;
    [Min(0.2f)]
    public float regrowDuration = 1.5f;
    [Min(0.2f)]
    public float regrowCheckRadius = 1.0f;

    public bool IsFalling { get; private set; } = false;
    public bool IsRegrowing { get; private set; } = false;
    public bool IsTerrainReplacement { get; set; } = false;
    public int CurrentHealth => currentHealth;

    public event Action<FallingTree> OnTreeFelled;

    private int overrideWoodDropAmount = 0;
    private bool healthInitialized = false;
    private Vector3 basePosition;
    private Quaternion baseRotation;
    private Vector3 baseScale;
    private bool baseTransformCaptured = false;
    private Coroutine shakeCoroutine;
    private Coroutine regrowCoroutine;
    private static Material defaultStumpMaterial;

    void Awake()
    {
        EnsureHealthInitialized();
        CaptureBaseTransformIfNeeded();
    }

    void Start()
    {
        EnsureHealthInitialized();
        CaptureBaseTransformIfNeeded();
    }

    void OnEnable()
    {
        if (!ActiveTrees.Contains(this))
            ActiveTrees.Add(this);
    }

    void OnDisable()
    {
        ActiveTrees.Remove(this);
    }

    private void CaptureBaseTransformIfNeeded()
    {
        if (baseTransformCaptured) return;
        basePosition = transform.position;
        baseRotation = transform.rotation;
        baseScale = transform.localScale;
        baseTransformCaptured = true;
    }

    private void EnsureHealthInitialized()
    {
        maxHealth = Mathf.Max(1, maxHealth);
        if (!healthInitialized)
        {
            currentHealth = maxHealth;
            healthInitialized = true;
        }
    }

    public void Initialize(int hitsToChop, GameObject logPrefab, int dropAmount, GameObject chipVFX = null, GameObject leafVFX = null, ItemData fallbackWoodItem = null)
    {
        maxHealth = hitsToChop > 0 ? hitsToChop : 3;
        currentHealth = maxHealth;
        healthInitialized = true;

        if (logPrefab != null)
            woodLogPrefab = logPrefab;
        if (fallbackWoodItem != null)
            woodItemData = fallbackWoodItem;

        overrideWoodDropAmount = dropAmount;
        if (chipVFX != null)
            woodChipVFX = chipVFX;
        if (leafVFX != null)
            leafFallVFX = leafVFX;

        basePosition = transform.position;
        baseRotation = transform.rotation;
        baseScale = transform.localScale;
        baseTransformCaptured = true;
    }

    public void TakeHit(Vector3 playerPos)
    {
        TakeHit(playerPos, 1);
    }

    public void TakeHit(Vector3 playerPos, int damage)
    {
        if (IsFalling || IsRegrowing) return;

        EnsureHealthInitialized();
        CaptureBaseTransformIfNeeded();

        if (woodChipVFX != null)
        {
            Vector3 toPlayer = playerPos - transform.position;
            toPlayer.y = 0f;
            if (toPlayer.sqrMagnitude < 0.001f) toPlayer = Vector3.forward;
            Vector3 hitPos = transform.position + Vector3.up * 1.2f + toPlayer.normalized * 0.8f;
            Instantiate(woodChipVFX, hitPos, Quaternion.identity);
        }

        if (leafFallVFX != null)
        {
            float canopyY = transform.position.y + 3.5f;

            Renderer[] renderers = GetComponentsInChildren<Renderer>();
            if (renderers.Length > 0)
            {
                Bounds totalBounds = renderers[0].bounds;
                for (int i = 1; i < renderers.Length; i++)
                    totalBounds.Encapsulate(renderers[i].bounds);

                canopyY = Mathf.Lerp(totalBounds.min.y, totalBounds.max.y, 0.75f);
            }

            Vector3 canopyPos = new Vector3(transform.position.x, canopyY, transform.position.z);
            Instantiate(leafFallVFX, canopyPos, Quaternion.identity);
        }

        currentHealth = Mathf.Max(0, currentHealth - Mathf.Max(1, damage));
        Debug.Log($"Chặt {gameObject.name}: còn {currentHealth}/{maxHealth} HP.");

        if (currentHealth <= 0)
        {
            IsFalling = true;
            if (shakeCoroutine != null) StopCoroutine(shakeCoroutine);
            transform.rotation = baseRotation;

            SetCollidersEnabled(false);

            Vector3 fallDir = transform.position - playerPos;
            fallDir.y = 0f;
            if (fallDir.sqrMagnitude < 0.01f) fallDir = Vector3.forward;
            fallDir.Normalize();

            StartCoroutine(FallRoutine(fallDir, 0.9f));
        }
        else
        {
            if (shakeCoroutine != null) StopCoroutine(shakeCoroutine);
            shakeCoroutine = StartCoroutine(ShakeRoutine(playerPos));
        }
    }

    private void SetCollidersEnabled(bool enabledState)
    {
        Collider[] cols = GetComponentsInChildren<Collider>(true);
        for (int i = 0; i < cols.Length; i++)
        {
            if (cols[i] != null)
                cols[i].enabled = enabledState;
        }
    }

    IEnumerator ShakeRoutine(Vector3 playerPos)
    {
        Vector3 hitDir = transform.position - playerPos;
        hitDir.y = 0f;
        if (hitDir.sqrMagnitude < 0.01f) hitDir = Vector3.forward;
        hitDir.Normalize();

        Vector3 shakeAxis = Vector3.Cross(Vector3.up, hitDir);

        float duration = 0.25f;
        float maxAngle = 6f;
        float frequency = 45f;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / duration;
            float angle = Mathf.Sin(elapsed * frequency) * (1f - t) * maxAngle;
            transform.rotation = Quaternion.AngleAxis(angle, shakeAxis) * baseRotation;
            yield return null;
        }

        transform.rotation = baseRotation;
        shakeCoroutine = null;
    }

    IEnumerator FallRoutine(Vector3 fallDirection, float duration)
    {
        fallDirection.y = 0f;
        if (fallDirection.sqrMagnitude < 0.01f) fallDirection = Vector3.forward;
        fallDirection.Normalize();

        Vector3 fallAxis = Vector3.Cross(Vector3.up, fallDirection);
        Quaternion startRot = transform.rotation;
        Quaternion endRot = Quaternion.AngleAxis(88f, fallAxis) * startRot;

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / duration;
            transform.rotation = Quaternion.Slerp(startRot, endRot, t * t);
            yield return null;
        }

        SpawnWoodLogs(fallDirection);
        OnTreeFelled?.Invoke(this);

        if (canRespawn && !IsTerrainReplacement)
        {
            GameObject stumpObj = CreateTreeStump(treeStumpPrefab, basePosition, baseRotation, transform.parent);
            TreeStumpRespawner respawner = stumpObj.GetComponent<TreeStumpRespawner>() ?? stumpObj.AddComponent<TreeStumpRespawner>();
            respawner.BeginCountdown(this, basePosition, baseRotation, baseScale, respawnTime, regrowDuration, regrowCheckRadius);

            transform.SetPositionAndRotation(basePosition, baseRotation);
            transform.localScale = baseScale;
            IsFalling = false;
            gameObject.SetActive(false);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    public void BeginRegrow(Vector3 position, Quaternion rotation, Vector3 targetScale, float duration)
    {
        if (regrowCoroutine != null)
            StopCoroutine(regrowCoroutine);

        IsFalling = false;
        currentHealth = maxHealth;
        healthInitialized = true;

        basePosition = position;
        baseRotation = rotation;
        baseScale = targetScale;
        baseTransformCaptured = true;

        transform.SetPositionAndRotation(position, rotation);
        transform.localScale = targetScale * 0.1f;

        SetCollidersEnabled(true);
        regrowCoroutine = StartCoroutine(RegrowRoutine(targetScale, duration));
    }

    private IEnumerator RegrowRoutine(Vector3 targetScale, float duration)
    {
        IsRegrowing = true;
        float safeDuration = Mathf.Max(0.1f, duration);
        Vector3 startScale = targetScale * 0.1f;
        float elapsed = 0f;

        while (elapsed < safeDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / safeDuration);
            float smooth = Mathf.SmoothStep(0f, 1f, t);
            transform.localScale = Vector3.Lerp(startScale, targetScale, smooth);
            yield return null;
        }

        transform.localScale = targetScale;
        IsRegrowing = false;
        regrowCoroutine = null;
        Debug.Log($"Cây '{gameObject.name}' đã mọc lại hoàn chỉnh!");
    }

    public static GameObject CreateTreeStump(GameObject stumpPrefab, Vector3 position, Quaternion rotation, Transform parent = null)
    {
        GameObject stump;
        if (stumpPrefab != null)
        {
            stump = Instantiate(stumpPrefab, position, rotation, parent);
            stump.name = "TreeStump";
        }
        else
        {
            stump = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            stump.name = "TreeStump";
            if (parent != null)
                stump.transform.SetParent(parent, true);
            stump.transform.position = position + Vector3.up * 0.25f;
            stump.transform.rotation = rotation;
            stump.transform.localScale = new Vector3(0.55f, 0.28f, 0.55f);

            Renderer r = stump.GetComponent<Renderer>();
            if (r != null)
            {
                if (defaultStumpMaterial == null)
                {
                    Shader s = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                    if (s != null)
                    {
                        defaultStumpMaterial = new Material(s);
                        Color woodColor = new Color(0.38f, 0.23f, 0.12f, 1f);
                        if (defaultStumpMaterial.HasProperty("_BaseColor")) defaultStumpMaterial.SetColor("_BaseColor", woodColor);
                        if (defaultStumpMaterial.HasProperty("_Color")) defaultStumpMaterial.SetColor("_Color", woodColor);
                    }
                }
                if (defaultStumpMaterial != null)
                    r.sharedMaterial = defaultStumpMaterial;
            }
        }

        // Đặt layer Ignore Raycast (2) để Physics.CheckSphere không nhận nhầm chính gốc cây
        int ignoreRaycastLayer = LayerMask.NameToLayer("Ignore Raycast");
        if (ignoreRaycastLayer >= 0)
            SetLayerRecursively(stump, ignoreRaycastLayer);

        return stump;
    }

    private static void SetLayerRecursively(GameObject obj, int layer)
    {
        obj.layer = layer;
        for (int i = 0; i < obj.transform.childCount; i++)
            SetLayerRecursively(obj.transform.GetChild(i).gameObject, layer);
    }

    public static bool IsSpaceBlockedByActor(Vector3 basePos, float radius)
    {
        Vector3 checkCenter = basePos + Vector3.up * 1.0f;
        int playerMask = LayerMask.GetMask("Player");
        if (playerMask != 0 && Physics.CheckSphere(checkCenter, radius, playerMask, QueryTriggerInteraction.Ignore))
            return true;

        int ignoreMask = ~LayerMask.GetMask("Ignore Raycast", "Water", "Pickup");
        Collider[] overlaps = Physics.OverlapSphere(checkCenter, radius, ignoreMask, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < overlaps.Length; i++)
        {
            Collider col = overlaps[i];
            if (col == null) continue;
            if (col.GetComponentInParent<PlayerStats>() != null ||
                col.GetComponentInParent<CharacterController>() != null ||
                col.GetComponentInParent<EnemyHealth>() != null ||
                col.GetComponentInParent<SlimeWander>() != null)
            {
                return true;
            }
        }

        return false;
    }

    public static void ScheduleTerrainTreeRespawn(
        FallingTree tree,
        Terrain terrain,
        TreeInstance treeInstance,
        Vector3 worldPosition,
        Quaternion rotation,
        float respawnDelay,
        List<TerrainTreeRespawnEntry> queue)
    {
        if (tree == null || terrain == null || queue == null) return;

        float delay = Mathf.Max(1f, respawnDelay);
        float checkRadius = tree.regrowCheckRadius;
        GameObject stumpPrefab = tree.treeStumpPrefab;

        tree.OnTreeFelled += (_) =>
        {
            GameObject stumpObj = CreateTreeStump(stumpPrefab, worldPosition, rotation, null);
            queue.Add(new TerrainTreeRespawnEntry
            {
                terrain = terrain,
                treeInstance = treeInstance,
                worldPosition = worldPosition,
                remainingTime = delay,
                checkRadius = checkRadius,
                stumpObject = stumpObj
            });
        };
    }

    public static void TickTerrainTreeRespawns(List<TerrainTreeRespawnEntry> queue)
    {
        if (queue == null || queue.Count == 0) return;

        for (int i = queue.Count - 1; i >= 0; i--)
        {
            TerrainTreeRespawnEntry entry = queue[i];
            if (entry == null || entry.terrain == null || entry.terrain.terrainData == null)
            {
                if (entry != null && entry.stumpObject != null)
                    Destroy(entry.stumpObject);
                queue.RemoveAt(i);
                continue;
            }

            if (entry.remainingTime > 0f)
            {
                entry.remainingTime -= Time.deltaTime;
                continue;
            }

            if (IsSpaceBlockedByActor(entry.worldPosition, Mathf.Max(0.4f, entry.checkRadius)))
            {
                entry.remainingTime = 0.5f;
                continue;
            }

            TerrainData tData = entry.terrain.terrainData;
            List<TreeInstance> list = new List<TreeInstance>(tData.treeInstances);
            list.Add(entry.treeInstance);
            tData.treeInstances = list.ToArray();

            TerrainCollider tc = entry.terrain.GetComponent<TerrainCollider>();
            if (tc != null)
            {
                tc.enabled = false;
                tc.enabled = true;
            }

            if (entry.stumpObject != null)
                Destroy(entry.stumpObject);

            queue.RemoveAt(i);
            Debug.Log($"Cây Terrain đã mọc lại tại {entry.worldPosition}!");
        }
    }

    private void SpawnWoodLogs(Vector3 fallDirection)
    {
        int low = Mathf.Min(Mathf.Max(1, minWoodDrop), Mathf.Max(1, maxWoodDrop));
        int high = Mathf.Max(Mathf.Max(1, minWoodDrop), Mathf.Max(1, maxWoodDrop));
        int count = overrideWoodDropAmount > 0 ? overrideWoodDropAmount : UnityEngine.Random.Range(low, high + 1);

        if (woodLogPrefab == null && woodItemData == null)
        {
            Debug.LogWarning($"FallingTree '{gameObject.name}' chưa được gán woodLogPrefab hoặc woodItemData!");
            return;
        }

        for (int i = 0; i < count; i++)
        {
            float spreadAngle = (360f / Mathf.Max(1, count)) * i + UnityEngine.Random.Range(-30f, 30f);
            Vector3 scatterDir = Quaternion.Euler(0f, spreadAngle, 0f) * fallDirection;
            Vector3 dropPos = transform.position + fallDirection * (0.9f + i * 0.55f) + scatterDir * 0.45f + Vector3.up * 0.7f;

            GameObject logObj = woodLogPrefab != null
                ? Instantiate(woodLogPrefab, dropPos, UnityEngine.Random.rotation)
                : CreateFallbackWoodLog(dropPos);

            if (logObj.TryGetComponent<PickupItem>(out PickupItem pickup))
            {
                if (pickup.itemData == null && woodItemData != null)
                    pickup.itemData = woodItemData;
                if (pickup.amount <= 0)
                    pickup.amount = 1;
            }

            if (logObj.TryGetComponent<Rigidbody>(out Rigidbody rb))
            {
                Vector3 outwardImpulse = scatterDir * UnityEngine.Random.Range(1.2f, 2.4f) + Vector3.up * 1.1f;
                rb.AddForce(outwardImpulse, ForceMode.Impulse);
            }
        }

        SpawnBonusDrops(fallDirection);
    }

    private void SpawnBonusDrops(Vector3 fallDirection)
    {
        if (bonusDropItemData == null || maxBonusDrop <= 0) return;

        int low = Mathf.Min(Mathf.Max(0, minBonusDrop), Mathf.Max(0, maxBonusDrop));
        int high = Mathf.Max(Mathf.Max(0, minBonusDrop), Mathf.Max(0, maxBonusDrop));
        int count = UnityEngine.Random.Range(low, high + 1);
        if (count <= 0) return;

        GameObject prefabToUse = bonusDropPrefab != null ? bonusDropPrefab : bonusDropItemData.pickupPrefab;
        for (int i = 0; i < count; i++)
        {
            float spreadAngle = (360f / Mathf.Max(1, count)) * i + UnityEngine.Random.Range(-35f, 35f);
            Vector3 scatterDir = Quaternion.Euler(0f, spreadAngle, 0f) * fallDirection;
            Vector3 dropPos = transform.position + fallDirection * (1.2f + i * 0.45f) + scatterDir * 0.65f + Vector3.up * 1.4f;

            GameObject obj = prefabToUse != null
                ? Instantiate(prefabToUse, dropPos, UnityEngine.Random.rotation)
                : GameObject.CreatePrimitive(PrimitiveType.Sphere);

            if (prefabToUse == null)
            {
                obj.name = "BonusDrop_" + bonusDropItemData.itemName;
                obj.transform.position = dropPos;
                obj.transform.localScale = Vector3.one * 0.35f;
            }

            PickupItem pickup = obj.GetComponent<PickupItem>();
            if (pickup == null) pickup = obj.AddComponent<PickupItem>();
            pickup.itemData = bonusDropItemData;
            pickup.amount = 1;

            if (obj.TryGetComponent<Rigidbody>(out Rigidbody rb))
            {
                Vector3 outwardImpulse = scatterDir * UnityEngine.Random.Range(1.4f, 2.6f) + Vector3.up * 1.6f;
                rb.AddForce(outwardImpulse, ForceMode.Impulse);
            }
        }
    }

    private GameObject CreateFallbackWoodLog(Vector3 pos)
    {
        GameObject log = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        log.name = "WoodLog_Fallback";
        log.transform.position = pos;
        log.transform.localScale = new Vector3(0.25f, 0.5f, 0.25f);
        log.transform.rotation = UnityEngine.Random.rotation;

        Renderer r = log.GetComponent<Renderer>();
        if (r != null)
        {
            Shader s = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            if (s != null)
            {
                Material mat = new Material(s);
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", new Color(0.42f, 0.26f, 0.14f, 1f));
                if (mat.HasProperty("_Color")) mat.SetColor("_Color", new Color(0.42f, 0.26f, 0.14f, 1f));
                r.sharedMaterial = mat;
            }
        }

        log.AddComponent<Rigidbody>();
        PickupItem p = log.AddComponent<PickupItem>();
        p.itemData = woodItemData;
        p.amount = 1;
        return log;
    }
}
