using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

[DefaultExecutionOrder(50)]
public class PlayerCombat : MonoBehaviour
{
    [Header("Tham chiếu hệ thống")]
    public HotbarManager hotbar;
    public PlayerStats playerStats;
    public PlayerFarming playerFarming;

    [Header("Thông số chiến đấu")]
    [Min(0f)]
    public float staminaCost = 3f;
    [Min(0f)]
    public float unarmedDamage = 5f;
    [Min(0.5f)]
    public float defaultAttackRange = 2.2f;
    [Min(0.3f)]
    public float hitSphereRadius = 1.25f;
    [Min(0.1f)]
    public float defaultAttackCooldown = 0.45f;
    [Min(0f)]
    public float defaultKnockbackForce = 6f;
    public bool allowUnarmedAttack = true;
    public float npcBlockRange = 2.5f;
    public LayerMask enemyLayerMask = ~0;

    private float nextAttackTime = 0f;
    private readonly HashSet<EnemyHealth> hitTargetsBuffer = new HashSet<EnemyHealth>();

    void Awake()
    {
        ResolveDependencies();
    }

    void Update()
    {
        if (TimeManager.Instance != null && TimeManager.Instance.IsSleeping)
            return;

        if (!Input.GetMouseButtonDown(0) || Cursor.lockState != CursorLockMode.Locked)
            return;

        if (IsAnyUIOpen() || PlayerFishing.IsAnyFishingActive || BuildPlacementController.IsAnyBuildModeActive || PlayerBowCombat.IsAnyBowAiming)
            return;

        ResolveDependencies();

        // Không đánh nếu đã thực hiện hành động làm nông/chặt cây trong cùng frame
        if (playerFarming != null && playerFarming.LastActionFrame == Time.frameCount)
            return;

        ItemData currentItem = hotbar != null ? hotbar.CurrentItem : null;

        // Cung được xử lý bởi PlayerBowCombat; đồ ăn được xử lý bởi HotbarManager
        if (currentItem != null && (currentItem.isConsumable || currentItem.IsBow))
            return;

        if (Time.time < nextAttackTime)
            return;

        if (!TryGetCombatParameters(currentItem, out float damage, out float range, out float cooldown, out float knockback, out bool requireTargetHit))
            return;

        Vector3 hitCenter = GetAttackCenter(range);
        float scanRadius = Mathf.Max(hitSphereRadius, range * 0.55f);

        CollectEnemiesInSphere(hitCenter, scanRadius, hitTargetsBuffer);

        if (IsBlockedByNPC(hitCenter, scanRadius, hitTargetsBuffer.Count > 0))
            return;

        // Với công cụ làm ruộng hoặc tay không, chỉ tiêu hao thể lực & ra đòn khi thật sự trúng quái
        if (requireTargetHit && hitTargetsBuffer.Count == 0)
            return;

        if (!TryConsumeAttackStamina())
            return;

        nextAttackTime = Time.time + cooldown;

        ForgedEquipmentInstance forged = hotbar != null ? hotbar.CurrentForgedData : null;
        WeaponTrait activeTrait = (forged != null && forged.IsValid) ? forged.specialTrait : WeaponTrait.None;

        int hitCount = 0;
        float totalActualDamageDealt = 0f;
        foreach (EnemyHealth enemy in hitTargetsBuffer)
        {
            if (enemy == null || enemy.IsDead) continue;
            Vector3 knockDir = enemy.transform.position - transform.position;
            knockDir.y = 0f;
            if (knockDir.sqrMagnitude < 0.001f)
                knockDir = transform.forward;
            knockDir = knockDir.normalized + Vector3.up * 0.25f;

            float finalDamage = damage;
            if (activeTrait == WeaponTrait.FireStrike)
            {
                finalDamage *= 1.3f;
            }
            else if (activeTrait == WeaponTrait.CriticalStrike && Random.value < 0.25f)
            {
                finalDamage *= 1.75f;
                Debug.Log("Đòn Chí Mạng (Critical Strike)!");
            }
            else if (activeTrait == WeaponTrait.DoubleDrop)
            {
                enemy.GrantDoubleDropOnKill();
            }

            enemy.TakeDamage(finalDamage, transform.position, knockback, transform, knockDir);
            totalActualDamageDealt += finalDamage;
            hitCount++;
        }

        if (activeTrait == WeaponTrait.Vampiric && totalActualDamageDealt > 0f && playerStats != null)
            playerStats.Heal(totalActualDamageDealt * 0.15f);

        string weaponLabel = currentItem != null ? currentItem.itemName : "Tay không";
        if (hitCount > 0)
            Debug.Log($"Tấn công bằng [{weaponLabel}] trúng {hitCount} mục tiêu ({totalActualDamageDealt:0.#} tổng sát thương)!");
    }

    private void ResolveDependencies()
    {
        if (hotbar == null)
            hotbar = FindAnyObjectByType<HotbarManager>();
        if (playerStats == null)
            playerStats = GetComponent<PlayerStats>() ?? PlayerStats.Instance ?? FindAnyObjectByType<PlayerStats>();
        if (playerFarming == null)
            playerFarming = GetComponent<PlayerFarming>();
    }

    private bool IsAnyUIOpen()
    {
        if (hotbar != null)
        {
            if (hotbar.IsInventoryOpen) return true;
            if (hotbar.inventoryController != null && hotbar.inventoryController.IsOpen) return true;
        }

        if (ShopUIController.Instance != null && ShopUIController.Instance.IsOpen)
            return true;

        if (ForgeUIController.Instance != null && ForgeUIController.Instance.IsOpen)
            return true;

        if (BlacksmithUIController.Instance != null && BlacksmithUIController.Instance.IsOpen)
            return true;

        if (CraftingUIController.Instance != null && CraftingUIController.Instance.IsOpen)
            return true;

        if (ChestUIController.Instance != null && ChestUIController.Instance.IsOpen)
            return true;

        if (BlacksmithAnvil.AnyMinigameActive)
            return true;

        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
            return true;

        return false;
    }

    private bool TryGetCombatParameters(
        ItemData item,
        out float damage,
        out float range,
        out float cooldown,
        out float knockback,
        out bool requireTargetHit)
    {
        if (item == null || item.toolType == ToolType.Hand)
        {
            damage = unarmedDamage;
            range = defaultAttackRange;
            cooldown = defaultAttackCooldown;
            knockback = defaultKnockbackForce * 0.75f;
            requireTargetHit = true;
            return allowUnarmedAttack && unarmedDamage > 0f;
        }

        float itemDmg = item.GetCombatDamage();
        if (itemDmg <= 0f)
        {
            damage = 0f;
            range = defaultAttackRange;
            cooldown = defaultAttackCooldown;
            knockback = defaultKnockbackForce;
            requireTargetHit = true;
            return false;
        }

        ForgedEquipmentInstance forged = hotbar != null ? hotbar.CurrentForgedData : null;
        bool hasForged = forged != null && forged.IsValid;
        float forgedDmg = hasForged ? forged.GetEffectiveDamage() : 0f;

        damage = (hasForged && forgedDmg > 0f) ? forgedDmg : itemDmg;
        range = item.GetCombatRange(defaultAttackRange);
        float baseCd = item.GetCombatCooldown(defaultAttackCooldown);
        cooldown = hasForged ? forged.GetEffectiveCooldown(baseCd) : baseCd;
        knockback = item.GetCombatKnockback(defaultKnockbackForce);

        // Vũ khí và Rìu có thể vung tự do; cuốc/xẻng/liềm/cuốc chim chỉ đánh khi có quái trong tầm để tránh hụt đất mất Stamina
        requireTargetHit = item.toolType != ToolType.Weapon && item.toolType != ToolType.Axe;
        return true;
    }

    private Vector3 GetAttackCenter(float range)
    {
        float forwardDist = Mathf.Clamp(range * 0.55f, 0.75f, 2.0f);
        return transform.position + transform.forward * forwardDist + Vector3.up * 0.6f;
    }

    private void CollectEnemiesInSphere(Vector3 center, float radius, HashSet<EnemyHealth> results)
    {
        results.Clear();
        Collider[] cols = Physics.OverlapSphere(center, radius, enemyLayerMask, QueryTriggerInteraction.Collide);
        for (int i = 0; i < cols.Length; i++)
        {
            if (cols[i] == null) continue;
            EnemyHealth enemy = cols[i].GetComponentInParent<EnemyHealth>();
            if (enemy != null && !enemy.IsDead)
                results.Add(enemy);
        }
    }

    private bool IsBlockedByNPC(Vector3 center, float radius, bool hasEnemyInRange)
    {
        if (ShopNPC.ActiveShop != null && ShopNPC.ActiveShop.IsShopOpen)
            return true;

        if (hasEnemyInRange)
            return false;

        Collider[] cols = Physics.OverlapSphere(center, Mathf.Min(radius, npcBlockRange), ~0, QueryTriggerInteraction.Collide);
        for (int i = 0; i < cols.Length; i++)
        {
            if (cols[i] == null) continue;
            ShopNPC npc = cols[i].GetComponentInParent<ShopNPC>();
            if (npc != null && Vector3.Distance(transform.position, npc.transform.position) <= npc.interactRadius)
                return true;
        }

        return false;
    }

    private bool TryConsumeAttackStamina()
    {
        if (staminaCost <= 0f) return true;
        if (playerStats == null) return true;

        if (!playerStats.UseStamina(staminaCost))
        {
            string msg = $"Không đủ Thể lực (cần {staminaCost:0.#} Stamina)!";
            Debug.LogWarning(msg);
            playerStats.NotifyWarning(msg);
            return false;
        }
        return true;
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.35f, 0.2f, 0.45f);
        Vector3 center = GetAttackCenter(defaultAttackRange);
        float radius = Mathf.Max(hitSphereRadius, defaultAttackRange * 0.55f);
        Gizmos.DrawWireSphere(center, radius);
    }
}
