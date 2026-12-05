using UnityEngine;

public class DestructibleBuilding : MonoBehaviour
{
    [Header("Thông tin Vật phẩm & Hoàn trả")]
    public ItemData sourceItem;
    [Min(1)]
    public int refundAmount = 1;

    [Header("Phân loại Kết cấu")]
    public bool isFoundation = false;
    public bool isWallOrSupport = false;

    [Header("Phá dỡ (Rìu hoặc giữ phím X)")]
    [Min(1)]
    public int maxHits = 3;
    [Min(0.2f)]
    public float holdXDismantleDuration = 0.75f;

    private int remainingHits;
    private Vector3 originalScale;
    private float hitShakeTimer = 0f;

    void Awake()
    {
        remainingHits = Mathf.Max(1, maxHits);
        originalScale = transform.localScale;
    }

    void Update()
    {
        if (hitShakeTimer > 0f)
        {
            hitShakeTimer -= Time.deltaTime;
            float s = 1f + Mathf.Sin(hitShakeTimer * 55f) * 0.04f;
            transform.localScale = originalScale * s;
            if (hitShakeTimer <= 0f)
                transform.localScale = originalScale;
        }
    }

    public bool CanDismantle(out string failReason)
    {
        failReason = string.Empty;
        StorageChest chest = GetComponentInChildren<StorageChest>();
        if (chest != null && chest.HasStoredItems())
        {
            failReason = "Không thể phá Rương khi bên trong vẫn còn đồ!";
            return false;
        }
        return true;
    }

    public bool ApplyAxeHit(HotbarManager hotbar, int axeDamage = 1)
    {
        if (!CanDismantle(out string failReason))
        {
            NotifyWarning(failReason);
            return false;
        }

        remainingHits -= Mathf.Max(1, axeDamage);
        hitShakeTimer = 0.16f;
        SpawnDustBurst(transform.position + Vector3.up * 0.4f, 10);

        if (remainingHits <= 0)
            return CompleteDismantle(hotbar);

        Debug.Log($"Đang phá {GetDisplayName()} (còn {remainingHits}/{maxHits} nhát rìu)...");
        return true;
    }

    public bool DismantleImmediate(HotbarManager hotbar)
    {
        if (!CanDismantle(out string failReason))
        {
            NotifyWarning(failReason);
            return false;
        }

        return CompleteDismantle(hotbar);
    }

    private bool CompleteDismantle(HotbarManager hotbar)
    {
        if (sourceItem != null && hotbar != null)
        {
            int amt = Mathf.Max(1, refundAmount);
            if (!hotbar.AddItem(sourceItem, amt))
            {
                NotifyWarning("Túi đồ đã đầy, không thể thu hồi công trình!");
                remainingHits = 1;
                return false;
            }
            Debug.Log($"Đã tháo dỡ {GetDisplayName()} (+{amt} {sourceItem.itemName}).");
        }
        else
        {
            Debug.Log($"Đã tháo dỡ {GetDisplayName()}!");
        }

        SpawnDustBurst(transform.position + Vector3.up * 0.45f, 18);
        Destroy(gameObject);
        return true;
    }

    public string GetDisplayName()
    {
        return sourceItem != null && !string.IsNullOrWhiteSpace(sourceItem.itemName)
            ? sourceItem.itemName
            : gameObject.name.Replace("(Clone)", string.Empty).Trim();
    }

    private static void NotifyWarning(string msg)
    {
        Debug.LogWarning(msg);
        PlayerStats stats = PlayerStats.Instance != null ? PlayerStats.Instance : FindAnyObjectByType<PlayerStats>();
        if (stats != null)
            stats.NotifyWarning(msg);
    }

    public static void SpawnDustBurst(Vector3 pos, int count = 14)
    {
        GameObject fxGo = new GameObject("BuildingDustBurstVFX");
        fxGo.transform.position = pos;

        ParticleSystem ps = fxGo.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.loop = false;
        main.duration = 0.8f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.75f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.8f, 2.4f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.14f, 0.30f);
        main.startColor = new Color(0.82f, 0.78f, 0.70f, 0.65f);
        main.gravityModifier = 0.25f;
        main.stopAction = ParticleSystemStopAction.Destroy;

        var emission = ps.emission;
        emission.rateOverTime = 0f;
        emission.SetBursts(new ParticleSystem.Burst[] { new ParticleSystem.Burst(0f, (short)count) });

        var shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.45f;

        ParticleSystemRenderer psr = fxGo.GetComponent<ParticleSystemRenderer>();
        if (psr != null)
        {
            Shader sh = Shader.Find("Universal Render Pipeline/Particles/Unlit")
                ?? Shader.Find("Particles/Standard Unlit")
                ?? Shader.Find("Sprites/Default");
            if (sh != null)
            {
                Material m = new Material(sh);
                if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", new Color(0.85f, 0.80f, 0.72f, 0.70f));
                if (m.HasProperty("_Color")) m.SetColor("_Color", new Color(0.85f, 0.80f, 0.72f, 0.70f));
                psr.sharedMaterial = m;
                Destroy(m, 1.5f);
            }
        }

        ps.Play();
        Destroy(fxGo, 2.0f);
    }
}
