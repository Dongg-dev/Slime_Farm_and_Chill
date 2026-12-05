using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class BeachForageEntry
{
    public ItemData item;
    [Tooltip("Prefab PickupItem 3D riêng (nếu trống sẽ dùng item.pickupPrefab hoặc defaultPickupPrefab)")]
    public GameObject customPickupPrefab;
    [Min(0.01f)]
    public float spawnWeight = 20f;
    [Tooltip("Đánh dấu đồ hiếm (Ngọc trai / Sao biển) để tăng thêm tỉ lệ sau ngày có Bão")]
    public bool isRare = false;
    [Min(1)]
    public int minAmount = 1;
    [Min(1)]
    public int maxAmount = 1;
}

public class BeachForageSpawner : MonoBehaviour
{
    [Header("Vùng Bờ Biển & Mặt Đất")]
    [Tooltip("Collider xác định dải bờ biển (nếu trống sẽ dùng Collider trên object này hoặc fallbackAreaSize)")]
    public Collider beachBoundsCollider;
    public Vector3 fallbackAreaSize = new Vector3(36f, 6f, 16f);
    public LayerMask groundLayer = ~0;
    [Tooltip("Tránh spawn ở vị trí ngập nước sâu quá mức này")]
    [Min(0f)]
    public float maxAllowedWaterDepth = 0.08f;

    [Header("Số Lượng & Chu Kỳ Sinh Đồ Dạt Bờ")]
    [Range(1, 30)]
    public int minSpawnCount = 8;
    [Range(1, 30)]
    public int maxSpawnCount = 14;
    [Tooltip("Số lượng đồ hiếm cộng thêm sau các ngày có Bão (Storm)")]
    [Min(0)]
    public int stormExtraRareMin = 1;
    [Min(0)]
    public int stormExtraRareMax = 3;
    [Min(1f)]
    public float stormRareWeightMultiplier = 2.4f;
    [Tooltip("Timer dự phòng (giây) tự làm mới nếu không dùng SeasonWeatherManager (0 = tắt)")]
    [Min(0f)]
    public float backupRefreshSeconds = 0f;

    [Header("Danh sách Đồ Dạt Bờ (Seashell, Starfish, Seaweed, Pearl ~5%, Wood)")]
    public List<BeachForageEntry> forageEntries = new List<BeachForageEntry>();
    public GameObject defaultPickupPrefab;

    private readonly List<GameObject> spawnedItems = new List<GameObject>();
    private SeasonWeatherManager boundWeatherManager;
    private bool hadStormBeforeNewDay = false;
    private float backupTimer = 0f;

    void Awake()
    {
        if (beachBoundsCollider == null)
            beachBoundsCollider = GetComponent<Collider>();
    }

    void OnEnable()
    {
        BindWeatherEvents();
    }

    void Start()
    {
        BindWeatherEvents();
        RefreshDailyBeachForage(false);
    }

    void OnDisable()
    {
        UnbindWeatherEvents();
    }

    void Update()
    {
        BindWeatherEvents();

        if (SeasonWeatherManager.Instance == null && backupRefreshSeconds > 0f)
        {
            backupTimer += Time.deltaTime;
            if (backupTimer >= backupRefreshSeconds)
            {
                backupTimer = 0f;
                RefreshDailyBeachForage(false);
            }
        }
    }

    public void RefreshDailyBeachForage(bool postStormBonus)
    {
        ClearSpawnedItems();

        if (forageEntries == null || forageEntries.Count == 0)
            return;

        Bounds bounds = ResolveBeachBounds();
        int count = UnityEngine.Random.Range(Mathf.Min(minSpawnCount, maxSpawnCount), Mathf.Max(minSpawnCount, maxSpawnCount) + 1);
        int extraRare = postStormBonus
            ? UnityEngine.Random.Range(Mathf.Min(stormExtraRareMin, stormExtraRareMax), Mathf.Max(stormExtraRareMin, stormExtraRareMax) + 1)
            : 0;

        float rareMult = postStormBonus ? Mathf.Max(1f, stormRareWeightMultiplier) : 1f;

        for (int i = 0; i < count; i++)
        {
            BeachForageEntry entry = PickWeightedEntry(false, rareMult);
            if (entry != null)
                TrySpawnEntryOnSand(entry, bounds);
        }

        for (int i = 0; i < extraRare; i++)
        {
            BeachForageEntry rareEntry = PickWeightedEntry(true, rareMult);
            if (rareEntry != null)
                TrySpawnEntryOnSand(rareEntry, bounds);
        }
    }

    public void ClearSpawnedItems()
    {
        for (int i = spawnedItems.Count - 1; i >= 0; i--)
        {
            if (spawnedItems[i] != null)
                Destroy(spawnedItems[i]);
        }
        spawnedItems.Clear();
    }

    private bool TrySpawnEntryOnSand(BeachForageEntry entry, Bounds bounds)
    {
        if (entry == null || entry.item == null) return false;

        for (int attempt = 0; attempt < 8; attempt++)
        {
            float rx = UnityEngine.Random.Range(bounds.min.x, bounds.max.x);
            float rz = UnityEngine.Random.Range(bounds.min.z, bounds.max.z);
            float startY = bounds.max.y + 6f;

            int excludeMask = LayerMask.GetMask("Water", "Pickup", "Player", "UI", "Ignore Raycast");
            int castMask = groundLayer.value & ~excludeMask;
            if (castMask == 0) castMask = ~excludeMask;

            if (!Physics.Raycast(new Vector3(rx, startY, rz), Vector3.down, out RaycastHit hit, bounds.size.y + 16f, castMask, QueryTriggerInteraction.Ignore))
                continue;

            // Tránh spawn chìm dưới mực nước sâu
            if (SoilPlot.TryGetWaterDepthAt(hit.point, out float waterDepth) && waterDepth > maxAllowedWaterDepth)
                continue;

            GameObject prefabToUse = entry.customPickupPrefab != null
                ? entry.customPickupPrefab
                : (entry.item.pickupPrefab != null ? entry.item.pickupPrefab : defaultPickupPrefab);

            Vector3 spawnPos = hit.point + Vector3.up * 0.14f;
            Quaternion rot = Quaternion.Euler(0f, UnityEngine.Random.Range(0f, 360f), 0f);

            GameObject obj;
            if (prefabToUse != null)
            {
                obj = Instantiate(prefabToUse, spawnPos, rot);
            }
            else
            {
                obj = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                obj.transform.position = spawnPos;
                obj.transform.rotation = rot;
                obj.transform.localScale = Vector3.one * 0.35f;
            }

            obj.name = $"BeachForage_{entry.item.name}";
            int pickupLayer = LayerMask.NameToLayer("Pickup");
            if (pickupLayer >= 0)
                obj.layer = pickupLayer;

            PickupItem pickup = obj.GetComponent<PickupItem>() ?? obj.AddComponent<PickupItem>();
            int amt = UnityEngine.Random.Range(Mathf.Max(1, entry.minAmount), Mathf.Max(entry.minAmount, entry.maxAmount) + 1);
            pickup.InitializeGrounded(entry.item, amt, 0.25f);

            spawnedItems.Add(obj);
            return true;
        }

        return false;
    }

    private BeachForageEntry PickWeightedEntry(bool rareOnly, float rareMultiplier)
    {
        float total = 0f;
        for (int i = 0; i < forageEntries.Count; i++)
        {
            BeachForageEntry e = forageEntries[i];
            if (e == null || e.item == null || e.spawnWeight <= 0f) continue;
            if (rareOnly && !e.isRare) continue;
            float w = e.isRare ? e.spawnWeight * rareMultiplier : e.spawnWeight;
            total += w;
        }

        if (total <= 0f)
        {
            if (rareOnly) return PickWeightedEntry(false, rareMultiplier);
            return null;
        }

        float roll = UnityEngine.Random.Range(0f, total);
        float acc = 0f;
        for (int i = 0; i < forageEntries.Count; i++)
        {
            BeachForageEntry e = forageEntries[i];
            if (e == null || e.item == null || e.spawnWeight <= 0f) continue;
            if (rareOnly && !e.isRare) continue;
            float w = e.isRare ? e.spawnWeight * rareMultiplier : e.spawnWeight;
            acc += w;
            if (roll <= acc)
                return e;
        }

        return null;
    }

    private Bounds ResolveBeachBounds()
    {
        if (beachBoundsCollider != null)
            return beachBoundsCollider.bounds;

        Renderer rend = GetComponent<Renderer>();
        if (rend != null)
            return rend.bounds;

        return new Bounds(transform.position, fallbackAreaSize);
    }

    private void BindWeatherEvents()
    {
        SeasonWeatherManager swm = SeasonWeatherManager.Instance;
        if (swm == null || swm == boundWeatherManager) return;

        UnbindWeatherEvents();
        boundWeatherManager = swm;
        boundWeatherManager.OnWeatherChanged += HandleWeatherChanged;
        boundWeatherManager.OnNewDay += HandleNewDay;

        if (boundWeatherManager.currentWeather == WeatherType.Storm)
            hadStormBeforeNewDay = true;
    }

    private void UnbindWeatherEvents()
    {
        if (boundWeatherManager == null) return;
        boundWeatherManager.OnWeatherChanged -= HandleWeatherChanged;
        boundWeatherManager.OnNewDay -= HandleNewDay;
        boundWeatherManager = null;
    }

    private void HandleWeatherChanged(WeatherType weather)
    {
        if (weather == WeatherType.Storm)
            hadStormBeforeNewDay = true;
    }

    private void HandleNewDay(int _)
    {
        bool stormBonus = hadStormBeforeNewDay;
        hadStormBeforeNewDay = boundWeatherManager != null && boundWeatherManager.currentWeather == WeatherType.Storm;
        RefreshDailyBeachForage(stormBonus);
    }

    void OnDrawGizmosSelected()
    {
        Bounds b = ResolveBeachBounds();
        Gizmos.color = new Color(1f, 0.88f, 0.45f, 0.35f);
        Gizmos.DrawCube(b.center, b.size);
        Gizmos.color = new Color(1f, 0.85f, 0.25f, 0.9f);
        Gizmos.DrawWireCube(b.center, b.size);
    }
}
