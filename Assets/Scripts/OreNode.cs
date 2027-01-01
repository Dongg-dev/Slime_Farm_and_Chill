using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

[Serializable]
public class OreWeightedDrop
{
    public ItemData itemData;
    [Min(0.01f)] public float weight = 1f;
    [Min(1)] public int minMiningPower = 1;
    public bool isRare = false;
}

public class OreNode : MonoBehaviour
{
    public static readonly List<OreNode> ActiveNodes = new List<OreNode>();

    [Header("Chỉ số Mỏ Quặng")]
    [Min(1)]
    public int maxHP = 3;
    [SerializeField] private int currentHP = 3;
    [Tooltip("Cấp Cuốc Chim tối thiểu cần có để khai thác (1 = Đá/Đồng, 2 = Sắt...)")]
    [Min(1)]
    public int requiredMiningPower = 1;
    [Min(1)]
    public int defaultHitDamage = 1;

    [Header("Quặng rơi khi vỡ (hoặc theo từng nhát kiểu Petit Planet)")]
    public ItemData oreItemData;
    public GameObject orePickupPrefab;
    [Min(1)]
    public int minDropAmount = 2;
    [Min(1)]
    public int maxDropAmount = 4;
    [Tooltip("Bật kiểu Petit Planet: mỗi nhát đập rơi ngay 1 viên quặng theo bảng tỉ lệ + vỡ hoàn toàn rơi thưởng thêm!")]
    public bool dropOnEachHit = false;
    public List<OreWeightedDrop> weightedDropTable = new List<OreWeightedDrop>();

    [Header("Hiệu ứng đập & Tái sinh")]
    public GameObject hitSparkVFX;
    public Color sparkColor = new Color(1f, 0.78f, 0.32f, 1f);
    public bool canRespawn = true;
    [Min(1f)]
    public float respawnTime = 60f;
    [Min(0.2f)]
    public float regrowDuration = 1.2f;
    [Min(0.2f)]
    public float regrowCheckRadius = 1.0f;

    [Header("Mô hình & Bãi đá vụn")]
    public GameObject visualModelRoot;
    public GameObject rubbleVisualRoot;
    public Collider nodeCollider;

    public bool IsDepleted { get; private set; } = false;
    public bool IsRegrowing { get; private set; } = false;
    public int CurrentHP => currentHP;

    private Vector3 baseVisualScale = Vector3.one;
    private Quaternion baseVisualRotation = Quaternion.identity;
    private bool baseCaptured = false;
    private bool hpInitialized = false;
    private bool pendingDoubleDrop = false;
    private int lastMiningPower = 1;
    private Coroutine shakeCoroutine;
    private Coroutine respawnCoroutine;
    private static readonly Dictionary<Color32, Material> cachedSparkMats = new Dictionary<Color32, Material>();
    private static Material cachedRubbleMat;

    void Awake()
    {
        EnsureInitialized();
    }

    void Start()
    {
        EnsureInitialized();
    }

    void OnEnable()
    {
        if (!ActiveNodes.Contains(this))
            ActiveNodes.Add(this);
    }

    void OnDisable()
    {
        ActiveNodes.Remove(this);
    }

    private void EnsureInitialized()
    {
        maxHP = Mathf.Max(1, maxHP);
        if (!hpInitialized)
        {
            currentHP = maxHP;
            hpInitialized = true;
        }

        if (nodeCollider == null)
            nodeCollider = GetComponent<Collider>() ?? GetComponentInChildren<Collider>(true);

        if (visualModelRoot == null)
        {
            Transform v = transform.Find("VisualModel");
            if (v != null) visualModelRoot = v.gameObject;
        }

        if (rubbleVisualRoot == null)
        {
            Transform r = transform.Find("RubbleVisual");
            if (r != null) rubbleVisualRoot = r.gameObject;
        }

        if (!baseCaptured)
        {
            Transform target = visualModelRoot != null ? visualModelRoot.transform : transform;
            baseVisualScale = target.localScale;
            baseVisualRotation = target.localRotation;
            baseCaptured = true;
        }

        if (rubbleVisualRoot != null && !IsDepleted)
            rubbleVisualRoot.SetActive(false);
    }

    public void TakeHit(Vector3 playerPos, int miningPower, int damage = 0, bool doubleDrop = false)
    {
        if (IsDepleted || IsRegrowing) return;
        EnsureInitialized();

        if (doubleDrop)
            pendingDoubleDrop = true;

        SpawnHitSparks(playerPos);

        if (shakeCoroutine != null)
            StopCoroutine(shakeCoroutine);
        shakeCoroutine = StartCoroutine(ShakeRoutine(playerPos));

        if (miningPower < requiredMiningPower)
        {
            string msg = $"Mỏ {gameObject.name} quá cứng (cần Cuốc Chim cấp {requiredMiningPower})!";
            Debug.LogWarning(msg);
            PlayerStats stats = PlayerStats.Instance != null ? PlayerStats.Instance : FindAnyObjectByType<PlayerStats>();
            stats?.NotifyWarning(msg);
            AudioManager.Play(SoundId.ErrorWarning, 0.7f, 0.03f);
            return;
        }

        lastMiningPower = Mathf.Max(1, miningPower);
        AudioManager.Play(SoundId.HitImpact, 0.72f, 0.08f);

        int finalDmg = damage > 0 ? damage : defaultHitDamage;
        currentHP = Mathf.Max(0, currentHP - Mathf.Max(1, finalDmg));
        Debug.Log($"Đập {gameObject.name}: còn {currentHP}/{maxHP} HP.");

        // Kiểu Petit Planet / Animal Crossing: mỗi nhát gõ vào tảng đá bật ra ngay 1 khoáng sản theo tỉ lệ!
        if (dropOnEachHit && currentHP > 0)
        {
            SpawnOreDrops(playerPos, overrideCount: 1, grantSkillExp: 4f);
        }

        if (currentHP <= 0)
            Deplete(playerPos);
    }

    private void Deplete(Vector3 playerPos)
    {
        if (IsDepleted) return;
        IsDepleted = true;

        if (shakeCoroutine != null)
        {
            StopCoroutine(shakeCoroutine);
            shakeCoroutine = null;
        }

        Transform visualTarget = visualModelRoot != null ? visualModelRoot.transform : transform;
        visualTarget.localRotation = baseVisualRotation;

        if (nodeCollider != null)
            nodeCollider.enabled = false;
        else
        {
            foreach (Collider c in GetComponentsInChildren<Collider>(true))
                c.enabled = false;
        }

        if (visualModelRoot != null)
            visualModelRoot.SetActive(false);
        else
        {
            foreach (Renderer r in GetComponentsInChildren<Renderer>(true))
                r.enabled = false;
        }

        EnsureRubbleVisual();
        if (rubbleVisualRoot != null)
            rubbleVisualRoot.SetActive(true);

        SpawnOreDrops(playerPos);

        if (canRespawn)
        {
            if (respawnCoroutine != null)
                StopCoroutine(respawnCoroutine);
            respawnCoroutine = StartCoroutine(RespawnRoutine());
        }
    }

    private IEnumerator ShakeRoutine(Vector3 playerPos)
    {
        Transform target = visualModelRoot != null ? visualModelRoot.transform : transform;
        Vector3 hitDir = transform.position - playerPos;
        hitDir.y = 0f;
        if (hitDir.sqrMagnitude < 0.001f) hitDir = Vector3.forward;
        hitDir.Normalize();

        Vector3 shakeAxis = Vector3.Cross(Vector3.up, hitDir);
        float duration = 0.2f;
        float elapsed = 0f;

        while (elapsed < duration && !IsDepleted)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / duration;
            float angle = Mathf.Sin(elapsed * 55f) * (1f - t) * 7f;
            target.localRotation = Quaternion.AngleAxis(angle, shakeAxis) * baseVisualRotation;
            yield return null;
        }

        target.localRotation = baseVisualRotation;
        shakeCoroutine = null;
    }

    private IEnumerator RespawnRoutine()
    {
        yield return new WaitForSeconds(Mathf.Max(1f, respawnTime));

        while (FallingTree.IsSpaceBlockedByActor(transform.position, regrowCheckRadius))
            yield return new WaitForSeconds(0.5f);

        if (rubbleVisualRoot != null)
            rubbleVisualRoot.SetActive(false);

        IsDepleted = false;
        IsRegrowing = true;
        currentHP = maxHP;
        hpInitialized = true;

        Transform target = visualModelRoot != null ? visualModelRoot.transform : transform;
        target.localRotation = baseVisualRotation;
        target.localScale = baseVisualScale * 0.1f;

        if (visualModelRoot != null)
            visualModelRoot.SetActive(true);
        else
        {
            foreach (Renderer r in GetComponentsInChildren<Renderer>(true))
                r.enabled = true;
        }

        if (nodeCollider != null)
            nodeCollider.enabled = true;
        else
        {
            foreach (Collider c in GetComponentsInChildren<Collider>(true))
                c.enabled = true;
        }

        float safeDuration = Mathf.Max(0.2f, regrowDuration);
        float elapsed = 0f;
        Vector3 startScale = baseVisualScale * 0.1f;

        while (elapsed < safeDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / safeDuration);
            target.localScale = Vector3.Lerp(startScale, baseVisualScale, Mathf.SmoothStep(0f, 1f, t));
            yield return null;
        }

        target.localScale = baseVisualScale;
        IsRegrowing = false;
        respawnCoroutine = null;
        Debug.Log($"Mỏ quặng '{gameObject.name}' đã mọc lại!");
    }

    private void SpawnOreDrops(Vector3 playerPos, int overrideCount = -1, float grantSkillExp = 12f)
    {
        bool useWeighted = weightedDropTable != null && weightedDropTable.Count > 0;
        if (!useWeighted && oreItemData == null)
        {
            Debug.LogWarning($"OreNode '{gameObject.name}' chưa gán oreItemData!");
            return;
        }

        HotbarManager hotbar = FindAnyObjectByType<HotbarManager>();

        int count;
        if (overrideCount > 0)
        {
            count = overrideCount;
        }
        else
        {
            int minAmt = Mathf.Min(Mathf.Max(1, minDropAmount), Mathf.Max(1, maxDropAmount));
            int maxAmt = Mathf.Max(Mathf.Max(1, minDropAmount), Mathf.Max(1, maxDropAmount));
            count = UnityEngine.Random.Range(minAmt, maxAmt + 1) * (pendingDoubleDrop ? 2 : 1);
            pendingDoubleDrop = false;

            // Kỹ năng Thu Lượm cao có tỉ lệ thưởng thêm 1 khoáng sản!
            if (SkillProgressionManager.Instance != null)
            {
                float bonusChance = SkillProgressionManager.Instance.GetLevel(SkillType.Foraging) * 0.04f;
                if (Random.value < bonusChance)
                    count++;
            }
        }

        Vector3 awayDir = transform.position - playerPos;
        awayDir.y = 0f;
        if (awayDir.sqrMagnitude < 0.001f) awayDir = Vector3.forward;
        awayDir.Normalize();

        bool droppedAnyRare = false;

        for (int i = 0; i < count; i++)
        {
            bool isRare = false;
            ItemData chosenItem = useWeighted ? RollWeightedItem(out isRare) : oreItemData;
            if (chosenItem == null) chosenItem = oreItemData;
            if (chosenItem == null) continue;
            if (isRare) droppedAnyRare = true;

            GameObject prefabToUse = orePickupPrefab != null
                ? orePickupPrefab
                : (chosenItem.pickupPrefab != null ? chosenItem.pickupPrefab : (hotbar != null ? hotbar.pickupPrefab : null));

            float angle = (360f / Mathf.Max(1, count)) * i + Random.Range(-25f, 25f);
            Vector3 dir = Quaternion.Euler(0f, angle, 0f) * awayDir;
            Vector3 dropPos = transform.position + dir * 0.45f + Vector3.up * 0.65f;

            GameObject dropObj = prefabToUse != null
                ? Instantiate(prefabToUse, dropPos, Random.rotation)
                : GameObject.CreatePrimitive(PrimitiveType.Cube);

            if (prefabToUse == null)
            {
                dropObj.transform.position = dropPos;
                dropObj.transform.localScale = Vector3.one * 0.35f;
            }

            if (dropObj.GetComponent<Rigidbody>() == null)
                dropObj.AddComponent<Rigidbody>();

            PickupItem pickup = dropObj.GetComponent<PickupItem>() ?? dropObj.AddComponent<PickupItem>();
            Vector3 popImpulse = dir * Random.Range(1.8f, 2.8f) + Vector3.up * Random.Range(2.2f, 3.2f);
            pickup.InitializeDropped(chosenItem, 1, null, popImpulse, 0.25f);
        }

        if (SkillProgressionManager.Instance != null && grantSkillExp > 0f)
            SkillProgressionManager.Instance.AddExp(SkillType.Foraging, grantSkillExp);

        if (droppedAnyRare)
            AudioManager.Play(SoundId.MutationSparkle, 0.72f, 0.05f);
        else if (overrideCount <= 0)
            AudioManager.Play(SoundId.HarvestPop, 0.7f, 0.05f);
    }

    private ItemData RollWeightedItem(out bool isRare)
    {
        isRare = false;
        int forageLv = SkillProgressionManager.Instance != null
            ? SkillProgressionManager.Instance.GetLevel(SkillType.Foraging)
            : 1;
        // Cuốc xịn & cấp Thu Lượm cao tăng tỉ lệ rơi quặng hiếm giống Petit Planet!
        float rareBoost = 1f + Mathf.Max(0, lastMiningPower - 1) * 0.35f + Mathf.Max(0, forageLv - 1) * 0.08f;

        float totalW = 0f;
        for (int i = 0; i < weightedDropTable.Count; i++)
        {
            OreWeightedDrop entry = weightedDropTable[i];
            if (entry == null || entry.itemData == null) continue;
            if (lastMiningPower < entry.minMiningPower) continue;
            totalW += entry.weight * (entry.isRare ? rareBoost : 1f);
        }

        if (totalW <= 0f) return oreItemData;

        float roll = UnityEngine.Random.Range(0f, totalW);
        float acc = 0f;
        for (int i = 0; i < weightedDropTable.Count; i++)
        {
            OreWeightedDrop entry = weightedDropTable[i];
            if (entry == null || entry.itemData == null) continue;
            if (lastMiningPower < entry.minMiningPower) continue;
            acc += entry.weight * (entry.isRare ? rareBoost : 1f);
            if (roll <= acc)
            {
                isRare = entry.isRare;
                return entry.itemData;
            }
        }

        return oreItemData;
    }

    private void SpawnHitSparks(Vector3 playerPos)
    {
        Vector3 toPlayer = playerPos - transform.position;
        toPlayer.y = 0f;
        if (toPlayer.sqrMagnitude < 0.001f) toPlayer = Vector3.forward;
        Vector3 impactPos = transform.position + Vector3.up * 0.7f + toPlayer.normalized * 0.55f;

        if (hitSparkVFX != null)
        {
            Instantiate(hitSparkVFX, impactPos, Quaternion.identity);
            return;
        }

        Material sparkMat = GetSparkMaterial(sparkColor);

        for (int i = 0; i < 6; i++)
        {
            GameObject chip = GameObject.CreatePrimitive(PrimitiveType.Cube);
            chip.name = "OreSparkChip";
            Destroy(chip.GetComponent<Collider>());
            chip.transform.position = impactPos;
            chip.transform.rotation = Random.rotation;
            chip.transform.localScale = Vector3.one * Random.Range(0.06f, 0.12f);
            if (sparkMat != null)
                chip.GetComponent<Renderer>().sharedMaterial = sparkMat;

            Vector3 vel = (toPlayer.normalized + Random.insideUnitSphere * 0.85f + Vector3.up * 1.1f).normalized * Random.Range(2.5f, 4.5f);
            StartCoroutine(AnimateSparkChip(chip, vel, 0.35f));
        }
    }

    private static Material GetSparkMaterial(Color col)
    {
        Color32 key = col;
        if (cachedSparkMats.TryGetValue(key, out Material existing) && existing != null)
            return existing;

        Shader s = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        if (s == null) return null;

        Material mat = new Material(s);
        mat.enableInstancing = true;
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", col);
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", col);
        cachedSparkMats[key] = mat;
        return mat;
    }

    private static IEnumerator AnimateSparkChip(GameObject chip, Vector3 velocity, float life)
    {
        float elapsed = 0f;
        while (elapsed < life && chip != null)
        {
            float dt = Time.deltaTime;
            elapsed += dt;
            velocity.y -= 14f * dt;
            chip.transform.position += velocity * dt;
            chip.transform.Rotate(360f * dt, 240f * dt, 0f);
            yield return null;
        }
        if (chip != null) Destroy(chip);
    }

    private void EnsureRubbleVisual()
    {
        if (rubbleVisualRoot != null) return;

        rubbleVisualRoot = new GameObject("RubbleVisual");
        rubbleVisualRoot.transform.SetParent(transform, false);

        if (cachedRubbleMat == null)
        {
            Shader s = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            if (s != null)
            {
                cachedRubbleMat = new Material(s);
                Color rubbleCol = new Color(0.36f, 0.38f, 0.40f, 1f);
                if (cachedRubbleMat.HasProperty("_BaseColor")) cachedRubbleMat.SetColor("_BaseColor", rubbleCol);
                if (cachedRubbleMat.HasProperty("_Color")) cachedRubbleMat.SetColor("_Color", rubbleCol);
            }
        }

        Vector3[] offsets =
        {
            new Vector3(-0.35f, 0.08f, -0.25f),
            new Vector3(0.30f, 0.07f, -0.30f),
            new Vector3(-0.18f, 0.09f, 0.35f),
            new Vector3(0.28f, 0.08f, 0.26f),
            new Vector3(0.02f, 0.06f, -0.04f)
        };

        for (int i = 0; i < offsets.Length; i++)
        {
            GameObject pebble = GameObject.CreatePrimitive(PrimitiveType.Cube);
            pebble.name = $"Rubble_{i}";
            Destroy(pebble.GetComponent<Collider>());
            pebble.transform.SetParent(rubbleVisualRoot.transform, false);
            pebble.transform.localPosition = offsets[i];
            pebble.transform.localRotation = Quaternion.Euler(Random.Range(-15f, 15f), i * 58f, Random.Range(-15f, 15f));
            pebble.transform.localScale = new Vector3(0.36f, 0.16f, 0.32f);
            if (cachedRubbleMat != null)
                pebble.GetComponent<Renderer>().sharedMaterial = cachedRubbleMat;
        }
    }
}
