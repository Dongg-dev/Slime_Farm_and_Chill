using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

[Serializable]
public class BiomeCreatureArchetype
{
    public string creatureName;
    public IslandBiome preferredBiome;
    public bool nightOnly;
    public bool coastalOnly;
    public Color bodyColor = Color.green;
    public float minScale = 0.85f;
    public float maxScale = 1.25f;
    public float baseHP = 30f;
    public float baseDamage = 8f;
    public string bonusLootItemId;
    [Range(0.05f, 1f)] public float spawnWeight = 0.5f;
}

/// <summary>
/// Hệ sinh thái Sinh Vật Spawn Ngẫu Nhiên theo Quần Xã Đảo, Địa hình (Bờ biển / Đồng cỏ / Đồi đá),
/// Khung giờ Ngày/Đêm và Độ Hiếm (Thường / Hiếm / Biến Thể Ánh Sao phát sáng).
/// Tự động tắt NavMeshAgent để SlimeWander di chuyển mượt trên mọi địa hình ngẫu nhiên sinh bằng Seed.
/// </summary>
public class IslandCreatureSpawner : MonoBehaviour
{
    public static IslandCreatureSpawner Instance { get; private set; }

    [Header("Cấu hình Spawn Sinh Vật trên Đảo")]
    public GameObject baseCreaturePrefab;
    [Min(2)] public int maxActiveCreatures = 22;
    [Min(3f)] public float spawnIntervalSeconds = 11f;
    [Range(0f, 0.5f)] public float rareVariantChance = 0.16f;
    [Range(0f, 0.2f)] public float mythicVariantChance = 0.05f;
    public float minDistanceFromPlayer = 12f;

    [Header("Bảng Sinh Vật theo Quần Xã (tự nạp mặc định nếu trống)")]
    public List<BiomeCreatureArchetype> archetypes = new List<BiomeCreatureArchetype>();

    private readonly List<GameObject> activeCreatures = new List<GameObject>();
    private float spawnTimer = 2f;
    private Transform player;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        EnsureDefaultArchetypes();
    }

    void OnEnable()
    {
        if (ProceduralIslandGenerator.Instance != null)
            ProceduralIslandGenerator.Instance.OnIslandGenerated += HandleIslandGenerated;
    }

    void Start()
    {
        EnsureDefaultArchetypes();
        FindPlayer();
        if (ProceduralIslandGenerator.Instance != null)
        {
            ProceduralIslandGenerator.Instance.OnIslandGenerated -= HandleIslandGenerated;
            ProceduralIslandGenerator.Instance.OnIslandGenerated += HandleIslandGenerated;
            if (ProceduralIslandGenerator.Instance.IsGenerated && activeCreatures.Count == 0)
                SpawnInitialEcosystem();
        }
    }

    void OnDisable()
    {
        if (ProceduralIslandGenerator.Instance != null)
            ProceduralIslandGenerator.Instance.OnIslandGenerated -= HandleIslandGenerated;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    void Update()
    {
        if (GameStateManager.Instance != null && GameStateManager.Instance.IsPaused) return;
        if (ProceduralIslandGenerator.Instance == null || !ProceduralIslandGenerator.Instance.IsGenerated) return;

        for (int i = activeCreatures.Count - 1; i >= 0; i--)
        {
            if (activeCreatures[i] == null)
                activeCreatures.RemoveAt(i);
        }

        if (activeCreatures.Count >= maxActiveCreatures) return;

        spawnTimer -= Time.deltaTime;
        if (spawnTimer <= 0f)
        {
            spawnTimer = spawnIntervalSeconds;
            TrySpawnRandomCreature();
        }
    }

    public void ClearAllCreatures()
    {
        for (int i = activeCreatures.Count - 1; i >= 0; i--)
        {
            if (activeCreatures[i] != null)
                Destroy(activeCreatures[i]);
        }
        activeCreatures.Clear();
    }

    public void SpawnInitialEcosystem()
    {
        ClearAllCreatures();
        int initialCount = Mathf.Min(maxActiveCreatures, 16);
        for (int i = 0; i < initialCount; i++)
            TrySpawnRandomCreature();
    }

    private void HandleIslandGenerated(IslandProfile _)
    {
        SpawnInitialEcosystem();
    }

    private void TrySpawnRandomCreature()
    {
        if (baseCreaturePrefab == null || ProceduralIslandGenerator.Instance == null) return;
        if (player == null) FindPlayer();

        ProceduralIslandGenerator gen = ProceduralIslandGenerator.Instance;
        IslandBiome biome = gen.activeProfile.biome;
        bool isNight = SeasonWeatherManager.Instance != null &&
                       (SeasonWeatherManager.Instance.currentHour >= 19.5f || SeasonWeatherManager.Instance.currentHour < 5.5f);

        BiomeCreatureArchetype chosen = PickArchetype(biome, isNight);
        if (chosen == null) return;

        if (!TryFindSpawnSpot(gen, chosen.coastalOnly, out Vector3 spawnPos))
            return;

        // Bám đúng mặt NavMesh đã bake runtime để KHÔNG BAO GIỜ bị lỗi "Failed to create agent"!
        bool onNavMesh = NavMesh.SamplePosition(spawnPos, out NavMeshHit navHit, 4.5f, NavMesh.AllAreas);
        Vector3 finalPos = onNavMesh ? navHit.position : spawnPos;

        GameObject go = Instantiate(baseCreaturePrefab, finalPos, Quaternion.Euler(0f, UnityEngine.Random.Range(0f, 360f), 0f), transform);

        NavMeshAgent nav = go.GetComponent<NavMeshAgent>();
        if (nav != null && !onNavMesh)
            nav.enabled = false;

        // Roll biến thể Hiếm / Ánh Sao (Mythic)
        float rRoll = UnityEngine.Random.value;
        bool isMythic = rRoll < mythicVariantChance;
        bool isRare = !isMythic && rRoll < (mythicVariantChance + rareVariantChance);

        string prefix = isMythic ? "★ [Ánh Sao] " : (isRare ? "◆ [Hiếm] " : string.Empty);
        go.name = $"{prefix}{chosen.creatureName}";

        float scale = UnityEngine.Random.Range(chosen.minScale, chosen.maxScale);
        if (isRare) scale *= 1.18f;
        if (isMythic) scale *= 1.38f;
        go.transform.localScale *= scale;

        Color tint = chosen.bodyColor;
        if (isMythic) tint = Color.Lerp(tint, new Color(1f, 0.88f, 0.35f), 0.55f);
        ApplyCreatureColor(go, tint, isRare || isMythic);

        EnemyHealth eh = go.GetComponent<EnemyHealth>();
        if (eh != null)
        {
            float hpMult = isMythic ? 2.1f : (isRare ? 1.45f : 1f);
            eh.SetMaxHealth(chosen.baseHP * hpMult, true);
            AddBonusBiomeLoot(eh, chosen.bonusLootItemId, isRare || isMythic ? 2 : 1);
        }

        SlimeWander wander = go.GetComponent<SlimeWander>();
        if (wander != null)
        {
            wander.attackDamage = chosen.baseDamage * (isMythic ? 1.4f : (isRare ? 1.2f : 1f));
            wander.wanderRadius = 9.5f;
        }

        activeCreatures.Add(go);
    }

    private bool TryFindSpawnSpot(ProceduralIslandGenerator gen, bool coastalOnly, out Vector3 result)
    {
        result = Vector3.zero;
        float maxR = gen.islandSize * 0.42f;

        for (int attempt = 0; attempt < 28; attempt++)
        {
            float angle = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
            float r = Mathf.Lerp(26f, maxR, Mathf.Sqrt(UnityEngine.Random.value));
            Vector3 candidate = new Vector3(Mathf.Cos(angle) * r, 0f, Mathf.Sin(angle) * r);

            if (gen.IsInsideSafePlaza(candidate, 2f)) continue;

            float h = gen.SampleHeightAt(candidate);
            if (h < gen.waterLevel + 0.65f) continue;
            if (coastalOnly && h > gen.waterLevel + 2.8f) continue;

            candidate.y = h + 0.1f;
            if (player != null && Vector3.Distance(candidate, player.position) < minDistanceFromPlayer)
                continue;

            result = candidate;
            return true;
        }

        return false;
    }

    private BiomeCreatureArchetype PickArchetype(IslandBiome biome, bool isNight)
    {
        List<BiomeCreatureArchetype> pool = new List<BiomeCreatureArchetype>();
        float totalWeight = 0f;

        for (int i = 0; i < archetypes.Count; i++)
        {
            BiomeCreatureArchetype a = archetypes[i];
            if (a == null) continue;
            if (a.nightOnly && !isNight) continue;

            float w = a.spawnWeight * (a.preferredBiome == biome ? 3.2f : 0.35f);
            if (a.nightOnly && isNight) w *= 2.2f;

            pool.Add(a);
            totalWeight += w;
        }

        if (pool.Count == 0 || totalWeight <= 0f) return null;

        float pick = UnityEngine.Random.Range(0f, totalWeight);
        float acc = 0f;
        for (int i = 0; i < pool.Count; i++)
        {
            BiomeCreatureArchetype a = pool[i];
            float w = a.spawnWeight * (a.preferredBiome == biome ? 3.2f : 0.35f);
            if (a.nightOnly && isNight) w *= 2.2f;
            acc += w;
            if (pick <= acc) return a;
        }
        return pool[pool.Count - 1];
    }

    private static void ApplyCreatureColor(GameObject go, Color tint, bool glowing)
    {
        Renderer[] rends = go.GetComponentsInChildren<Renderer>(true);
        for (int i = 0; i < rends.Length; i++)
        {
            if (rends[i] == null || rends[i].sharedMaterial == null) continue;
            Material m = new Material(rends[i].sharedMaterial);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", tint);
            if (m.HasProperty("_Color")) m.SetColor("_Color", tint);
            if (m.HasProperty("_InnerColor")) m.SetColor("_InnerColor", tint * (glowing ? 1.45f : 1.15f));
            if (m.HasProperty("_OuterColor")) m.SetColor("_OuterColor", new Color(tint.r, tint.g, tint.b, 0.78f));
            rends[i].sharedMaterial = m;
        }
    }

    private static void AddBonusBiomeLoot(EnemyHealth eh, string itemId, int maxAmt)
    {
        if (string.IsNullOrEmpty(itemId)) return;
        GameAssetRegistry reg = GameAssetRegistry.GetOrLoad();
        ItemData item = reg != null ? reg.FindItem(itemId) : null;
        if (item == null) return;

        if (eh.lootDrops == null) eh.lootDrops = new List<LootDrop>();
        eh.lootDrops.Add(new LootDrop
        {
            itemData = item,
            minAmount = 1,
            maxAmount = Mathf.Max(1, maxAmt),
            dropChance = 0.65f
        });
    }

    private void EnsureDefaultArchetypes()
    {
        if (archetypes != null && archetypes.Count > 0) return;

        archetypes = new List<BiomeCreatureArchetype>
        {
            // Thảo Nguyên
            new BiomeCreatureArchetype { creatureName = "Slime Lá Non", preferredBiome = IslandBiome.Meadow, bodyColor = new Color(0.32f, 0.88f, 0.42f), baseHP = 28f, baseDamage = 7f, bonusLootItemId = "Item_SlimeGel", spawnWeight = 1.0f },
            new BiomeCreatureArchetype { creatureName = "Slime Mật Ong", preferredBiome = IslandBiome.Meadow, bodyColor = new Color(1.00f, 0.80f, 0.22f), baseHP = 34f, baseDamage = 8f, bonusLootItemId = "Item_Apple", spawnWeight = 0.7f },
            new BiomeCreatureArchetype { creatureName = "Slime Đom Đóm Đêm", preferredBiome = IslandBiome.Meadow, nightOnly = true, bodyColor = new Color(0.65f, 1.00f, 0.45f), baseHP = 42f, baseDamage = 10f, bonusLootItemId = "Item_MutationFertilizer", spawnWeight = 0.75f },

            // Nhiệt Đới
            new BiomeCreatureArchetype { creatureName = "Slime Sóng Biển", preferredBiome = IslandBiome.Tropical, coastalOnly = true, bodyColor = new Color(0.20f, 0.80f, 0.96f), baseHP = 32f, baseDamage = 8f, bonusLootItemId = "Seashell", spawnWeight = 1.0f },
            new BiomeCreatureArchetype { creatureName = "Slime San Hô", preferredBiome = IslandBiome.Tropical, bodyColor = new Color(1.00f, 0.46f, 0.48f), baseHP = 38f, baseDamage = 9f, bonusLootItemId = "Pearl", spawnWeight = 0.65f },
            new BiomeCreatureArchetype { creatureName = "Slime Dừa Vàng", preferredBiome = IslandBiome.Tropical, bodyColor = new Color(0.92f, 0.74f, 0.34f), baseHP = 36f, baseDamage = 8f, bonusLootItemId = "Coconut", spawnWeight = 0.8f },

            // Pha Lê
            new BiomeCreatureArchetype { creatureName = "Slime Thạch Anh", preferredBiome = IslandBiome.Crystal, bodyColor = new Color(0.72f, 0.38f, 1.00f), baseHP = 46f, baseDamage = 11f, bonusLootItemId = "Item_IronOre", spawnWeight = 1.0f },
            new BiomeCreatureArchetype { creatureName = "Slime Quặng Đồng", preferredBiome = IslandBiome.Crystal, bodyColor = new Color(0.90f, 0.54f, 0.28f), baseHP = 44f, baseDamage = 10f, bonusLootItemId = "Item_CopperOre", spawnWeight = 0.85f },
            new BiomeCreatureArchetype { creatureName = "Slime Tinh Tú Đêm", preferredBiome = IslandBiome.Crystal, nightOnly = true, bodyColor = new Color(0.95f, 0.55f, 1.00f), baseHP = 58f, baseDamage = 13f, bonusLootItemId = "Item_MythrilOre", spawnWeight = 0.65f },

            // Băng Tuyết
            new BiomeCreatureArchetype { creatureName = "Slime Băng Tinh", preferredBiome = IslandBiome.Frost, bodyColor = new Color(0.55f, 0.90f, 1.00f), baseHP = 38f, baseDamage = 9f, bonusLootItemId = "Item_SilverOre", spawnWeight = 1.0f },
            new BiomeCreatureArchetype { creatureName = "Slime Bông Tuyết", preferredBiome = IslandBiome.Frost, bodyColor = new Color(0.88f, 0.95f, 1.00f), baseHP = 34f, baseDamage = 8f, bonusLootItemId = "Item_SlimeGel", spawnWeight = 0.85f },
            new BiomeCreatureArchetype { creatureName = "Slime Cực Quang", preferredBiome = IslandBiome.Frost, nightOnly = true, bodyColor = new Color(0.32f, 1.00f, 0.82f), baseHP = 54f, baseDamage = 12f, bonusLootItemId = "Item_StarBerry", spawnWeight = 0.7f }
        };
    }

    private void FindPlayer()
    {
        GameObject p = GameObject.FindGameObjectWithTag("Player");
        if (p != null) player = p.transform;
        else
        {
            ThirdPersonMovement mv = FindAnyObjectByType<ThirdPersonMovement>();
            if (mv != null) player = mv.transform;
        }
    }
}
