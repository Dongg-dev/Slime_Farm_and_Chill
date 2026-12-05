using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class FishShadowSpawner : MonoBehaviour
{
    public static readonly List<FishShadowSpawner> AllSpawners = new List<FishShadowSpawner>();

    [Header("Nguồn Mặt Nước & Độ Sâu Bơi")]
    public WaterVolume waterVolume;
    [Min(0.1f)]
    public float edgePadding = 1.0f;
    [Min(0.05f)]
    public float swimDepthOffset = 0.25f;

    [Header("Số Lượng & Tái Sinh Bóng Cá")]
    [Range(6, 10)]
    public int minFishCount = 6;
    [Range(6, 10)]
    public int maxFishCount = 10;
    [Min(1f)]
    public float minRespawnDelay = 10f;
    [Min(1f)]
    public float maxRespawnDelay = 15f;

    [Header("Prefab Bóng Cá 3D")]
    public GameObject fishShadowPrefab;

    [Header("Danh Sách Loài Cá theo Vùng Nước (Hồ / Biển)")]
    [Tooltip("Danh sách cá riêng cho vùng nước này (đặt Cá Biển cho biển, Cá Hồ cho hồ). Nếu để trống sẽ dùng fishSpeciesPool hoặc danh sách mặc định.")]
    public List<ItemData> biomeFishList = new List<ItemData>();
    [HideInInspector]
    public List<ItemData> fishSpeciesPool = new List<ItemData>();
    [Tooltip("Hệ số phóng đại kích thước bóng cá (VD: 1.0 cho hồ, 1.35 cho vùng biển khơi)")]
    [Range(0.5f, 2.5f)]
    public float shadowSizeMultiplier = 1f;

    private Bounds swimBounds;
    private float waterSurfaceY = 0f;
    private bool hasInitializedBounds = false;
    private int desiredFishCount = 8;

    private readonly List<FishShadow> activeShadows = new List<FishShadow>();
    private readonly List<float> pendingRespawnTimers = new List<float>();

    public float WaterSurfaceY => waterSurfaceY;
    public Bounds SwimBounds => swimBounds;

    void OnEnable()
    {
        if (!AllSpawners.Contains(this))
            AllSpawners.Add(this);
    }

    void OnDisable()
    {
        AllSpawners.Remove(this);
    }

    void Start()
    {
        ResolveWaterBounds();
        ResolveSpeciesPool();
        desiredFishCount = Mathf.Clamp(UnityEngine.Random.Range(minFishCount, maxFishCount + 1), 6, 10);
        PopulateInitialFishShadows();
    }

    void Update()
    {
        if (!hasInitializedBounds) return;

        for (int i = activeShadows.Count - 1; i >= 0; i--)
        {
            if (activeShadows[i] == null)
                activeShadows.RemoveAt(i);
        }

        for (int i = pendingRespawnTimers.Count - 1; i >= 0; i--)
        {
            pendingRespawnTimers[i] -= Time.deltaTime;
            if (pendingRespawnTimers[i] <= 0f)
            {
                pendingRespawnTimers.RemoveAt(i);
                if (activeShadows.Count < maxFishCount)
                    SpawnRandomFishShadowInPool();
            }
        }

        int totalScheduled = activeShadows.Count + pendingRespawnTimers.Count;
        while (totalScheduled < minFishCount)
        {
            pendingRespawnTimers.Add(UnityEngine.Random.Range(minRespawnDelay, maxRespawnDelay));
            totalScheduled++;
        }
    }

    public static FishShadowSpawner FindSpawnerForPosition(Vector3 worldPos)
    {
        FishShadowSpawner best = null;
        float bestDist = float.MaxValue;

        for (int i = 0; i < AllSpawners.Count; i++)
        {
            FishShadowSpawner sp = AllSpawners[i];
            if (sp == null || !sp.isActiveAndEnabled) continue;
            sp.ResolveWaterBounds();

            Bounds b = sp.swimBounds;
            Vector3 flatPos = new Vector3(worldPos.x, b.center.y, worldPos.z);
            float distSq = b.SqrDistance(flatPos);
            if (distSq < bestDist)
            {
                bestDist = distSq;
                best = sp;
            }
        }

        if (best != null && bestDist <= 16f)
            return best;

        return best;
    }

    public bool ContainsHorizontalPoint(Vector3 worldPos, float margin = 2.0f)
    {
        ResolveWaterBounds();
        return worldPos.x >= swimBounds.min.x - margin && worldPos.x <= swimBounds.max.x + margin &&
               worldPos.z >= swimBounds.min.z - margin && worldPos.z <= swimBounds.max.z + margin;
    }

    public FishShadow HandleBobberLanded(
        FishingBobber bobber,
        float attractRadius,
        float spookRadius,
        Action<FishShadow> onNibble,
        Action<FishShadow> onBite)
    {
        if (bobber == null) return null;
        ResolveWaterBounds();
        ResolveSpeciesPool();

        Vector3 bobberPos = bobber.transform.position;
        float spookSq = spookRadius * spookRadius;
        float attractSq = attractRadius * attractRadius;

        // 1. Cá đứng quá sát điểm phao rơi (< 0.7f) -> giật mình phóng đi
        for (int i = activeShadows.Count - 1; i >= 0; i--)
        {
            FishShadow sh = activeShadows[i];
            if (sh == null || sh.CurrentState == FishShadowState.Hooked || sh.CurrentState == FishShadowState.Spooked)
                continue;

            Vector3 diff = sh.transform.position - bobberPos;
            diff.y = 0f;
            if (diff.sqrMagnitude < spookSq)
                sh.TriggerSpooked(bobberPos);
        }

        // 2. Chọn bóng cá gần nhất trong tầm thu hút (0.7f .. 7.0f)
        FishShadow closest = null;
        float bestDistSq = attractSq;

        for (int i = 0; i < activeShadows.Count; i++)
        {
            FishShadow sh = activeShadows[i];
            if (sh == null || sh.CurrentState != FishShadowState.Wandering)
                continue;

            Vector3 diff = sh.transform.position - bobberPos;
            diff.y = 0f;
            float dSq = diff.sqrMagnitude;
            if (dSq >= spookSq && dSq <= bestDistSq)
            {
                bestDistSq = dSq;
                closest = sh;
            }
        }

        if (closest != null)
        {
            WireShadowEvents(closest, onNibble, onBite);
            closest.StartApproaching(bobber);
        }

        return closest;
    }

    public FishShadow SpawnOrAttractFallbackShadow(
        FishingBobber bobber,
        Action<FishShadow> onNibble,
        Action<FishShadow> onBite)
    {
        if (bobber == null) return null;
        ResolveWaterBounds();
        ResolveSpeciesPool();

        Vector3 bobberPos = bobber.transform.position;

        // Ưu tiên gọi bóng cá ở xa trong hồ bơi tới nếu đang rảnh
        FishShadow distantClosest = null;
        float bestDistSq = float.MaxValue;
        for (int i = 0; i < activeShadows.Count; i++)
        {
            FishShadow sh = activeShadows[i];
            if (sh == null || sh.CurrentState != FishShadowState.Wandering)
                continue;

            Vector3 d = sh.transform.position - bobberPos;
            d.y = 0f;
            if (d.sqrMagnitude < bestDistSq)
            {
                bestDistSq = d.sqrMagnitude;
                distantClosest = sh;
            }
        }

        if (distantClosest != null && bestDistSq <= 100f)
        {
            WireShadowEvents(distantClosest, onNibble, onBite);
            distantClosest.StartApproaching(bobber);
            return distantClosest;
        }

        // Sinh mới 1 bóng cá từ xa (~7.5–9.5m bên trong mặt hồ) lờ mờ hiện ra và bơi lại gần phao
        float angle = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
        float spawnDist = UnityEngine.Random.Range(7.4f, 9.2f);
        Vector3 spawnPos = bobberPos + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * spawnDist;
        spawnPos.x = Mathf.Clamp(spawnPos.x, swimBounds.min.x + 0.3f, swimBounds.max.x - 0.3f);
        spawnPos.z = Mathf.Clamp(spawnPos.z, swimBounds.min.z + 0.3f, swimBounds.max.z - 0.3f);
        spawnPos.y = waterSurfaceY - swimDepthOffset;

        FishShadow spawned = CreateShadowAtPosition(spawnPos, 0f);
        if (spawned != null)
        {
            WireShadowEvents(spawned, onNibble, onBite);
            spawned.StartApproaching(bobber);
        }

        return spawned;
    }

    public void UnwireShadowEvents(FishShadow shadow, Action<FishShadow> onNibble, Action<FishShadow> onBite)
    {
        if (shadow == null) return;
        shadow.OnNibbleBobber -= onNibble;
        shadow.OnBiteBobber -= onBite;
    }

    private void WireShadowEvents(FishShadow shadow, Action<FishShadow> onNibble, Action<FishShadow> onBite)
    {
        if (shadow == null) return;
        shadow.OnNibbleBobber -= onNibble;
        shadow.OnBiteBobber -= onBite;
        shadow.OnNibbleBobber += onNibble;
        shadow.OnBiteBobber += onBite;
    }

    private void PopulateInitialFishShadows()
    {
        while (activeShadows.Count < desiredFishCount)
        {
            if (SpawnRandomFishShadowInPool() == null)
                break;
        }
    }

    private FishShadow SpawnRandomFishShadowInPool()
    {
        Vector3 pos = new Vector3(
            UnityEngine.Random.Range(swimBounds.min.x, swimBounds.max.x),
            waterSurfaceY - swimDepthOffset,
            UnityEngine.Random.Range(swimBounds.min.z, swimBounds.max.z));

        return CreateShadowAtPosition(pos, -1f);
    }

    private FishShadow CreateShadowAtPosition(Vector3 spawnPos, float initialAlpha)
    {
        ItemData species = PickWeightedSpecies();
        if (species == null) return null;

        CaughtFishInstance rolledInstance = RollInstanceForSpecies(species);
        Quaternion rot = Quaternion.Euler(0f, UnityEngine.Random.Range(0f, 360f), 0f);
        GameObject shadowGo = fishShadowPrefab != null
            ? Instantiate(fishShadowPrefab, spawnPos, rot)
            : new GameObject($"FishShadow_{species.name}");
        shadowGo.name = $"FishShadow_{species.name}";
        if (fishShadowPrefab == null)
        {
            shadowGo.transform.position = spawnPos;
            shadowGo.transform.rotation = rot;
        }

        FishShadow shadow = shadowGo.GetComponent<FishShadow>() ?? shadowGo.AddComponent<FishShadow>();
        shadow.Initialize(species, rolledInstance, swimBounds, waterSurfaceY, swimDepthOffset, initialAlpha);
        if (!Mathf.Approximately(shadowSizeMultiplier, 1f))
            shadow.SetBiomeSizeMultiplier(shadowSizeMultiplier);
        shadow.OnRemovedFromWater += HandleShadowRemoved;

        activeShadows.Add(shadow);
        return shadow;
    }

    private void HandleShadowRemoved(FishShadow shadow)
    {
        if (shadow != null)
            shadow.OnRemovedFromWater -= HandleShadowRemoved;
        activeShadows.Remove(shadow);

        if (activeShadows.Count + pendingRespawnTimers.Count < desiredFishCount)
            pendingRespawnTimers.Add(UnityEngine.Random.Range(minRespawnDelay, maxRespawnDelay));
    }

    private void ResolveWaterBounds()
    {
        if (hasInitializedBounds) return;

        if (waterVolume == null)
            waterVolume = GetComponent<WaterVolume>() ?? GetComponentInParent<WaterVolume>();

        if (waterVolume != null)
        {
            waterSurfaceY = waterVolume.SurfaceY;
            Collider ownCol = GetComponent<Collider>();
            if (ownCol != null && ownCol.gameObject != waterVolume.gameObject)
            {
                swimBounds = ownCol.bounds;
            }
            else
            {
                BoxCollider bc = waterVolume.GetComponent<BoxCollider>();
                if (bc != null)
                {
                    swimBounds = bc.bounds;
                }
            }
        }
        else
        {
            Collider col = GetComponent<Collider>();
            Renderer rend = GetComponent<Renderer>();
            if (col != null)
            {
                swimBounds = col.bounds;
                waterSurfaceY = col.bounds.max.y;
            }
            else if (rend != null)
            {
                swimBounds = rend.bounds;
                waterSurfaceY = rend.bounds.max.y;
            }
            else
            {
                swimBounds = new Bounds(transform.position, new Vector3(12f, 2f, 12f));
                waterSurfaceY = transform.position.y;
            }
        }

        Vector3 size = swimBounds.size;
        size.x = Mathf.Max(2f, size.x - edgePadding * 2f);
        size.z = Mathf.Max(2f, size.z - edgePadding * 2f);
        swimBounds.size = size;
        hasInitializedBounds = true;
    }

    public ItemData PickBiomeWeightedSpecies()
    {
        return PickWeightedSpecies();
    }

    private void ResolveSpeciesPool()
    {
        if (biomeFishList != null && biomeFishList.Count > 0)
        {
            if (fishSpeciesPool == null)
                fishSpeciesPool = new List<ItemData>();
            fishSpeciesPool.Clear();
            for (int i = 0; i < biomeFishList.Count; i++)
            {
                ItemData item = biomeFishList[i];
                if (item != null && item.IsFish && !fishSpeciesPool.Contains(item))
                    fishSpeciesPool.Add(item);
            }
            if (fishSpeciesPool.Count > 0)
                return;
        }

        if (fishSpeciesPool != null && fishSpeciesPool.Count > 0) return;

        if (fishSpeciesPool == null)
            fishSpeciesPool = new List<ItemData>();

        PlayerFishing pf = PlayerFishing.Instance ?? FindAnyObjectByType<PlayerFishing>();
        if (pf != null && pf.availableFishSpecies != null)
        {
            for (int i = 0; i < pf.availableFishSpecies.Count; i++)
            {
                ItemData item = pf.availableFishSpecies[i];
                if (item != null && item.IsFish && !fishSpeciesPool.Contains(item))
                    fishSpeciesPool.Add(item);
            }
        }
    }

    private ItemData PickWeightedSpecies()
    {
        ResolveSpeciesPool();
        SeasonWeatherManager swm = SeasonWeatherManager.Instance;
        float rareBoost = swm != null ? swm.GetRareFishSpawnWeightMultiplier() : 1f;

        float totalWeight = 0f;
        for (int i = 0; i < fishSpeciesPool.Count; i++)
        {
            ItemData item = fishSpeciesPool[i];
            if (item != null && item.IsFish && item.rarityWeight > 0f)
                totalWeight += GetWeatherAdjustedSpeciesWeight(item, rareBoost);
        }
        if (totalWeight <= 0f) return null;

        float roll = UnityEngine.Random.Range(0f, totalWeight);
        float acc = 0f;
        for (int i = 0; i < fishSpeciesPool.Count; i++)
        {
            ItemData item = fishSpeciesPool[i];
            if (item == null || !item.IsFish || item.rarityWeight <= 0f) continue;
            acc += GetWeatherAdjustedSpeciesWeight(item, rareBoost);
            if (roll <= acc)
                return item;
        }
        return null;
    }

    private static float GetWeatherAdjustedSpeciesWeight(ItemData item, float rareBoost)
    {
        if (rareBoost <= 1f) return item.rarityWeight;
        // Cá càng hiếm (rarityWeight nhỏ <= 25) càng tăng mạnh tỉ lệ xuất hiện khi trời Mưa/Bão
        if (item.rarityWeight <= 10f) return item.rarityWeight * rareBoost;
        if (item.rarityWeight <= 25f) return item.rarityWeight * Mathf.Lerp(1f, rareBoost, 0.65f);
        return item.rarityWeight;
    }

    private static CaughtFishInstance RollInstanceForSpecies(ItemData fishItem)
    {
        float minW = Mathf.Max(0.05f, fishItem.minWeight);
        float maxW = Mathf.Max(minW + 0.05f, fishItem.maxWeight);

        SeasonWeatherManager swm = SeasonWeatherManager.Instance;
        WeatherType weather = swm != null ? swm.currentWeather : WeatherType.Sunny;
        float sizeExponent = weather == WeatherType.Storm ? 0.45f : (weather == WeatherType.Rain ? 0.65f : 1.0f);
        float rollT = Mathf.Pow(UnityEngine.Random.value, sizeExponent);

        float rolledWeight = Mathf.Round(Mathf.Lerp(minW, maxW, rollT) * 100f) * 0.01f;
        float weightNorm = Mathf.InverseLerp(minW, maxW, rolledWeight);
        float rolledLength = Mathf.Round(Mathf.Lerp(18f, 92f, Mathf.Clamp01(weightNorm)) * (0.85f + fishItem.maxWeight * 0.05f) * 10f) * 0.1f;

        int tier = 0;
        if (fishItem.rarityWeight <= 8f) tier = 3;
        else if (fishItem.rarityWeight <= 18f) tier = 2;
        else if (fishItem.rarityWeight <= 35f) tier = 1;

        if (weightNorm >= 0.85f) tier++;
        else if (weightNorm >= 0.60f && UnityEngine.Random.value < 0.45f) tier++;

        if (weather == WeatherType.Storm && UnityEngine.Random.value < 0.55f) tier++;
        else if (weather == WeatherType.Rain && UnityEngine.Random.value < 0.25f) tier++;

        MutationRarity rarity = (MutationRarity)Mathf.Clamp(tier, (int)MutationRarity.Common, (int)MutationRarity.Legendary);
        return new CaughtFishInstance
        {
            isCaught = true,
            weightKg = rolledWeight,
            lengthCm = Mathf.Max(10f, rolledLength),
            rarity = rarity
        };
    }
}
