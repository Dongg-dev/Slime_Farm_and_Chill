using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public class SlimeSpawner : MonoBehaviour
{
    [Header("Cấu hình Hồi sinh Slime")]
    public string campLabel;
    public GameObject slimePrefab;
    [Min(1)]
    public int maxSlimes = 4;
    [Min(0.5f)]
    public float spawnRadius = 8f;
    [Min(1f)]
    public float respawnDelay = 45f;
    [Min(0f)]
    public float spawnHeightOffset = 0.45f;
    public bool spawnInitialBatchOnStart = true;

    [Header("Cấp độ Quái theo khu vực (Tùy chọn)")]
    public bool overrideEnemyStats = false;
    [Min(1f)]
    public float enemyMaxHP = 30f;
    [Min(0f)]
    public float enemyAttackDamage = 10f;
    [Min(0.5f)]
    public float enemyScaleMultiplier = 1f;
    [Min(0)]
    public int bonusLootMaxAmount = 0;

    private readonly List<GameObject> activeSlimes = new List<GameObject>();
    private readonly List<float> pendingRespawnTimers = new List<float>();

    public int ActiveSlimeCount => activeSlimes.Count;
    public int PendingRespawnCount => pendingRespawnTimers.Count;

    void Start()
    {
        if (spawnInitialBatchOnStart && slimePrefab != null)
        {
            for (int i = 0; i < maxSlimes; i++)
                SpawnSingleSlime();
        }
    }

    void Update()
    {
        if (slimePrefab == null) return;

        // Dọn dẹp các Slime đã bị tiêu diệt
        for (int i = activeSlimes.Count - 1; i >= 0; i--)
        {
            if (activeSlimes[i] == null)
                activeSlimes.RemoveAt(i);
        }

        // Thêm bộ đếm hồi sinh cho mỗi slot bị thiếu
        while (activeSlimes.Count + pendingRespawnTimers.Count < maxSlimes)
        {
            pendingRespawnTimers.Add(respawnDelay);
        }

        // Đếm ngược và hồi sinh khi hết thời gian respawnDelay
        for (int i = pendingRespawnTimers.Count - 1; i >= 0; i--)
        {
            pendingRespawnTimers[i] -= Time.deltaTime;
            if (pendingRespawnTimers[i] <= 0f)
            {
                pendingRespawnTimers.RemoveAt(i);
                if (activeSlimes.Count < maxSlimes)
                    SpawnSingleSlime();
            }
        }
    }

    public GameObject SpawnSingleSlime()
    {
        if (slimePrefab == null) return null;

        Vector3 spawnPos = FindValidSpawnPosition();
        Quaternion rot = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
        GameObject spawned = Instantiate(slimePrefab, spawnPos, rot, transform);
        string prefix = string.IsNullOrWhiteSpace(campLabel) ? slimePrefab.name : campLabel;
        spawned.name = $"{prefix}_{activeSlimes.Count + 1}";

        ApplyCampOverrides(spawned);

        activeSlimes.Add(spawned);
        return spawned;
    }

    private void ApplyCampOverrides(GameObject spawned)
    {
        if (spawned == null || !overrideEnemyStats) return;

        if (!Mathf.Approximately(enemyScaleMultiplier, 1f))
            spawned.transform.localScale *= Mathf.Max(0.5f, enemyScaleMultiplier);

        EnemyHealth eh = spawned.GetComponent<EnemyHealth>();
        if (eh != null)
        {
            eh.SetMaxHealth(enemyMaxHP, true);
            if (bonusLootMaxAmount > 0 && eh.lootDrops != null)
            {
                for (int i = 0; i < eh.lootDrops.Count; i++)
                {
                    if (eh.lootDrops[i] != null)
                        eh.lootDrops[i].maxAmount += bonusLootMaxAmount;
                }
            }
        }

        SlimeWander wander = spawned.GetComponent<SlimeWander>();
        if (wander != null)
            wander.attackDamage = Mathf.Max(0f, enemyAttackDamage);
    }

    private Vector3 FindValidSpawnPosition()
    {
        for (int attempt = 0; attempt < 15; attempt++)
        {
            Vector2 randOffset = Random.insideUnitCircle * spawnRadius;
            Vector3 candidate = transform.position + new Vector3(randOffset.x, 0f, randOffset.y);

            if (SoilPlot.TryGetWaterDepthAt(candidate, out float depth) && depth > 0.05f)
                continue;

            if (NavMesh.SamplePosition(candidate, out NavMeshHit navHit, 3f, NavMesh.AllAreas))
            {
                Vector3 pos = navHit.position;
                pos.y += spawnHeightOffset;
                return pos;
            }

            if (Physics.Raycast(candidate + Vector3.up * 5f, Vector3.down, out RaycastHit hit, 12f, ~0, QueryTriggerInteraction.Ignore))
            {
                Vector3 pos = hit.point;
                pos.y += spawnHeightOffset;
                return pos;
            }
        }

        Vector3 fallback = transform.position;
        fallback.y += spawnHeightOffset;
        return fallback;
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(0.25f, 0.95f, 0.45f, 0.55f);
        Gizmos.DrawWireSphere(transform.position, spawnRadius);
    }
}
