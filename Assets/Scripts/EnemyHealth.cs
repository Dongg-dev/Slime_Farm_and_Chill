using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

[System.Serializable]
public class LootDrop
{
    public ItemData itemData;
    [Min(1)]
    public int minAmount = 1;
    [Min(1)]
    public int maxAmount = 2;
    [Range(0f, 1f)]
    public float dropChance = 1f;
}

public class EnemyHealth : MonoBehaviour
{
    [Header("Chỉ số Máu")]
    [Min(1f)]
    public float maxHP = 30f;
    public float currentHP = 30f;

    [Header("Hiệu ứng trúng đòn & Đẩy lùi")]
    public Color hitFlashColor = new Color(1f, 0.2f, 0.2f, 1f);
    [Min(0.02f)]
    public float hitFlashDuration = 0.15f;
    [Min(0f)]
    public float knockbackResistance = 0f;
    [Min(0.05f)]
    public float knockbackDuration = 0.2f;

    [Header("Danh sách rớt đồ (LootDrop)")]
    public List<LootDrop> lootDrops = new List<LootDrop>();
    [Tooltip("Prefab PickupItem mặc định nếu ItemData không có pickupPrefab riêng")]
    public GameObject defaultPickupPrefab;
    public float lootSpawnHeight = 0.65f;
    public float lootScatterForce = 2.6f;

    public bool IsDead { get; private set; } = false;

    public static event Action<EnemyHealth> OnAnyEnemyDied;
    public event Action<float, float> OnHealthChanged;
    public event Action<Transform> OnDamaged;
    public event Action OnDied;

    private readonly List<HitFlashMaterialEntry> flashMaterials = new List<HitFlashMaterialEntry>();
    private readonly List<Material> ownedRuntimeMaterials = new List<Material>();
    private bool materialsCaptured = false;
    private Coroutine flashCoroutine;
    private Coroutine knockbackCoroutine;
    private NavMeshAgent cachedAgent;
    private SlimeWander slimeWander;
    private float originalAgentBaseOffset = 0f;
    private bool hasRecordedBaseOffset = false;
    private int bonusDropMultiplier = 1;

    public void GrantDoubleDropOnKill()
    {
        bonusDropMultiplier = Mathf.Max(bonusDropMultiplier, 2);
    }

    void Awake()
    {
        maxHP = Mathf.Max(1f, maxHP);
        currentHP = Mathf.Clamp(currentHP <= 0f ? maxHP : currentHP, 0f, maxHP);
        cachedAgent = GetComponent<NavMeshAgent>();
        if (cachedAgent != null)
        {
            originalAgentBaseOffset = cachedAgent.baseOffset;
            hasRecordedBaseOffset = true;
        }
        slimeWander = GetComponent<SlimeWander>();
    }

    void OnDestroy()
    {
        HitFlashHelper.DestroyOwnedMaterials(flashMaterials, ownedRuntimeMaterials);
    }

    public void TakeDamage(
        float damage,
        Vector3 attackerPosition = default,
        float knockbackForce = 0f,
        Transform attacker = null,
        Vector3 customKnockbackDirection = default)
    {
        if (IsDead || damage <= 0f) return;

        currentHP = Mathf.Max(0f, currentHP - damage);
        OnHealthChanged?.Invoke(currentHP, maxHP);

        Transform resolvedAttacker = attacker;
        if (resolvedAttacker == null && attackerPosition != default)
        {
            GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
            if (playerObj != null) resolvedAttacker = playerObj.transform;
        }
        OnDamaged?.Invoke(resolvedAttacker);

        Debug.Log($"{gameObject.name} nhận {damage:0.#} sát thương! (HP: {currentHP:0.#}/{maxHP:0.#})");

        if (currentHP <= 0f)
        {
            Die();
            return;
        }

        TriggerHitFlash();
        ApplyKnockback(attackerPosition, knockbackForce, customKnockbackDirection);
    }

    public void SetMaxHealth(float newMaxHP, bool resetCurrentHP = true)
    {
        maxHP = Mathf.Max(1f, newMaxHP);
        if (resetCurrentHP)
            currentHP = maxHP;
        else
            currentHP = Mathf.Clamp(currentHP, 0f, maxHP);
        OnHealthChanged?.Invoke(currentHP, maxHP);
    }

    private void TriggerHitFlash()
    {
        if (!Application.isPlaying) return;
        if (!materialsCaptured)
        {
            materialsCaptured = true;
            HitFlashHelper.CaptureMaterials(gameObject, flashMaterials, ownedRuntimeMaterials);
        }
        if (flashMaterials.Count == 0) return;

        if (flashCoroutine != null)
            StopCoroutine(flashCoroutine);
        flashCoroutine = StartCoroutine(HitFlashRoutine());
    }

    private IEnumerator HitFlashRoutine()
    {
        HitFlashHelper.SetColors(flashMaterials, true, hitFlashColor);
        yield return new WaitForSeconds(hitFlashDuration);
        HitFlashHelper.SetColors(flashMaterials, false, hitFlashColor);
        flashCoroutine = null;
    }

    private void ApplyKnockback(Vector3 attackerPosition, float knockbackForce, Vector3 customDirection = default)
    {
        float effectiveForce = Mathf.Max(0f, knockbackForce - knockbackResistance);
        if (effectiveForce <= 0.01f) return;

        Vector3 knockDir;
        if (customDirection.sqrMagnitude > 0.001f)
        {
            knockDir = customDirection;
        }
        else
        {
            knockDir = transform.position - attackerPosition;
            knockDir.y = 0f;
            if (knockDir.sqrMagnitude < 0.001f)
                knockDir = -transform.forward;
            knockDir = knockDir.normalized + Vector3.up * 0.25f;
        }

        Vector3 horizDir = new Vector3(knockDir.x, 0f, knockDir.z);
        if (horizDir.sqrMagnitude < 0.001f)
            horizDir = -transform.forward;
        horizDir.y = 0f;
        horizDir.Normalize();

        float upwardFactor = Mathf.Max(0f, knockDir.y);

        if (slimeWander != null)
            slimeWander.NotifyKnockback(knockbackDuration);

        if (knockbackCoroutine != null)
        {
            StopCoroutine(knockbackCoroutine);
            if (cachedAgent != null && hasRecordedBaseOffset)
                cachedAgent.baseOffset = originalAgentBaseOffset;
        }

        knockbackCoroutine = StartCoroutine(KnockbackRoutine(horizDir * effectiveForce, upwardFactor, effectiveForce, knockbackDuration));
    }

    private IEnumerator KnockbackRoutine(Vector3 initialHorizontalVel, float upwardFactor, float force, float duration)
    {
        float elapsed = 0f;
        bool useNavMesh = cachedAgent != null && cachedAgent.enabled && cachedAgent.isOnNavMesh;
        if (useNavMesh && !hasRecordedBaseOffset)
        {
            originalAgentBaseOffset = cachedAgent.baseOffset;
            hasRecordedBaseOffset = true;
        }

        float startY = transform.position.y;
        float hopHeight = Mathf.Clamp(force * upwardFactor * 0.28f, 0f, 0.75f);

        while (elapsed < duration && !IsDead)
        {
            float t = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, duration));
            Vector3 currentVel = Vector3.Lerp(initialHorizontalVel, Vector3.zero, t);
            Vector3 horizDelta = currentVel * Time.deltaTime;
            float hopOffset = 4f * t * (1f - t) * hopHeight;

            if (useNavMesh && cachedAgent != null && cachedAgent.enabled && cachedAgent.isOnNavMesh)
            {
                cachedAgent.Move(horizDelta);
                cachedAgent.baseOffset = originalAgentBaseOffset + hopOffset;
            }
            else
            {
                Vector3 pos = transform.position + horizDelta;
                pos.y = startY + hopOffset;
                transform.position = pos;
            }

            elapsed += Time.deltaTime;
            yield return null;
        }

        if (cachedAgent != null && hasRecordedBaseOffset)
            cachedAgent.baseOffset = originalAgentBaseOffset;

        knockbackCoroutine = null;
    }

    private void Die()
    {
        if (IsDead) return;
        IsDead = true;

        if (flashCoroutine != null) StopCoroutine(flashCoroutine);
        if (knockbackCoroutine != null) StopCoroutine(knockbackCoroutine);
        HitFlashHelper.SetColors(flashMaterials, false, hitFlashColor);

        OnDied?.Invoke();
        OnAnyEnemyDied?.Invoke(this);
        SpawnLootDrops();

        Debug.Log($"{gameObject.name} đã bị tiêu diệt!");
        Destroy(gameObject);
    }

    private void SpawnLootDrops()
    {
        if (lootDrops == null || lootDrops.Count == 0) return;

        HotbarManager hotbar = FindAnyObjectByType<HotbarManager>();
        GameObject fallbackPrefab = defaultPickupPrefab != null
            ? defaultPickupPrefab
            : (hotbar != null ? hotbar.pickupPrefab : null);

        for (int i = 0; i < lootDrops.Count; i++)
        {
            LootDrop drop = lootDrops[i];
            if (drop == null || drop.itemData == null) continue;
            if (UnityEngine.Random.value > drop.dropChance) continue;

            int minAmt = Mathf.Max(1, drop.minAmount);
            int maxAmt = Mathf.Max(minAmt, drop.maxAmount);
            int totalAmount = UnityEngine.Random.Range(minAmt, maxAmt + 1) * Mathf.Max(1, bonusDropMultiplier);
            if (totalAmount <= 0) continue;

            // Tách thành các mảnh rơi văng ra xung quanh nếu số lượng nhỏ, gom chồng nếu nhiều
            int spawnChunks = totalAmount <= 5 ? totalAmount : 1;
            int amountPerChunk = totalAmount <= 5 ? 1 : totalAmount;

            for (int c = 0; c < spawnChunks; c++)
            {
                SpawnSingleLootPickup(drop.itemData, amountPerChunk, fallbackPrefab);
            }
        }
    }

    private void SpawnSingleLootPickup(ItemData item, int amount, GameObject fallbackPrefab)
    {
        GameObject prefabToUse = item.pickupPrefab != null ? item.pickupPrefab : fallbackPrefab;
        Vector2 offsetXZ = UnityEngine.Random.insideUnitCircle * 0.45f;
        Vector3 spawnPos = transform.position + new Vector3(offsetXZ.x, lootSpawnHeight, offsetXZ.y);

        GameObject dropObj;
        if (prefabToUse != null)
        {
            dropObj = Instantiate(prefabToUse, spawnPos, Quaternion.identity);
        }
        else
        {
            dropObj = GameObject.CreatePrimitive(PrimitiveType.Cube);
            dropObj.name = $"Pickup_{item.itemName}";
            dropObj.transform.position = spawnPos;
            dropObj.transform.localScale = Vector3.one * 0.35f;
        }

        if (dropObj.GetComponent<Rigidbody>() == null)
        {
            Rigidbody rb = dropObj.AddComponent<Rigidbody>();
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        }

        PickupItem pickup = dropObj.GetComponent<PickupItem>() ?? dropObj.AddComponent<PickupItem>();
        Vector2 radialDir = UnityEngine.Random.insideUnitCircle.normalized;
        if (radialDir.sqrMagnitude < 0.01f) radialDir = Vector2.right;

        Vector3 scatterImpulse = new Vector3(
            radialDir.x * lootScatterForce,
            UnityEngine.Random.Range(2.4f, 3.6f),
            radialDir.y * lootScatterForce);

        pickup.InitializeDropped(item, amount, null, scatterImpulse, 0.25f);
    }
}
