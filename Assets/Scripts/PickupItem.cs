using System.Collections.Generic;
using UnityEngine;

public class PickupItem : MonoBehaviour
{
    [Header("Dữ liệu vật phẩm sẽ cộng vào Hotbar")]
    public ItemData itemData;
    public int amount = 1;

    [Header("Thông tin đột biến (nếu là quả đột biến)")]
    public CropMutationData mutationData;
    public MutationInstance mutationInstance;
    [Header("Dữ liệu trang bị đã rèn (nếu là vũ khí/công cụ rèn)")]
    public ForgedEquipmentInstance forgedData;
    [Header("Dữ liệu cá câu được (nếu là Cá)")]
    public CaughtFishInstance caughtFish;

    [Header("Cài đặt hút vật phẩm")]
    public float pickupDelay = 0.8f;   // Đếm ngược sau khi sinh ra để tránh nhặt lại ngay
    public float magnetRadius = 3.5f;  // Khoảng cách bắt đầu hút
    public float collectRadius = 0.8f; // Khoảng cách ăn vào túi
    public float flySpeed = 12f;

    private Transform player;
    private HotbarManager hotbar;
    private Rigidbody rb;
    private Collider[] cachedColliders;
    private bool isMagnetPulling = false;
    private float nextCollectRetryTime = 0f;
    private float remainingPickupDelay = 0f;
    private bool delayInitialized = false;
    private bool skipDefaultPopForce = false;
    private Vector3 baseLocalScale;
    private bool hasCapturedBaseScale = false;
    private readonly List<Material> runtimeMutationMaterials = new List<Material>();
    private GameObject mutationVfxObject;
    private Material runtimeVfxMaterial;

    void Awake()
    {
        CaptureBaseScaleIfNeeded();
        cachedColliders = GetComponentsInChildren<Collider>(true);
    }

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        if (cachedColliders == null || cachedColliders.Length == 0)
            cachedColliders = GetComponentsInChildren<Collider>(true);
        CaptureBaseScaleIfNeeded();
        if (!delayInitialized)
            ResetPickupDelay();

        // Tìm Player và HotbarManager trong Scene
        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null) player = playerObj.transform;
        hotbar = FindAnyObjectByType<HotbarManager>();

        if (mutationInstance != null && mutationInstance.IsValid)
            ApplyMutationVisuals();

        // Tạo lực nảy vòng cung (Loot Pop) lúc mới rơi ra (nếu không phải vứt có hướng sẵn)
        if (rb != null && !skipDefaultPopForce)
        {
            Vector3 popForce = new Vector3(Random.Range(-2f, 2f), Random.Range(3.5f, 5f), Random.Range(-2f, 2f));
            rb.AddForce(popForce, ForceMode.Impulse);
            rb.AddTorque(Random.insideUnitSphere * 3f, ForceMode.Impulse);
        }
    }

    public void ResetPickupDelay(float customDelay = -1f)
    {
        if (customDelay >= 0f)
            pickupDelay = customDelay;
        remainingPickupDelay = Mathf.Max(0f, pickupDelay);
        delayInitialized = true;
    }

    public void InitializeDropped(ItemData item, int dropAmount, MutationInstance mutation, Vector3 throwImpulse, float delaySeconds = 0.8f, ForgedEquipmentInstance forged = null, CaughtFishInstance fish = null)
    {
        itemData = item;
        amount = Mathf.Max(1, dropAmount);
        skipDefaultPopForce = true;
        ResetPickupDelay(delaySeconds);

        SetMutation(mutation, mutation != null ? mutation.sourceData : null);
        forgedData = (forged != null && forged.IsValid) ? forged.Clone() : null;
        caughtFish = (fish != null && fish.IsValid) ? fish.Clone() : null;

        if (rb == null) rb = GetComponent<Rigidbody>();
        if (rb != null)
        {
            if (rb.isKinematic) rb.isKinematic = false;
            rb.AddForce(throwImpulse, ForceMode.Impulse);
        }
    }

    public void InitializeGrounded(ItemData item, int dropAmount = 1, float delaySeconds = 0.25f)
    {
        itemData = item;
        amount = Mathf.Max(1, dropAmount);
        skipDefaultPopForce = true;
        ResetPickupDelay(delaySeconds);

        SetMutation(null, null);
        forgedData = null;
        caughtFish = null;

        if (rb == null) rb = GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.isKinematic = true;
            rb.useGravity = false;
        }
    }

    public void SetMutation(MutationInstance instance, CropMutationData sourceMutation = null)
    {
        if (instance != null && instance.IsValid)
        {
            mutationInstance = instance.Clone();
            mutationInstance.EnsureQualityEvaluated();
            mutationData = sourceMutation != null ? sourceMutation : mutationInstance.sourceData;
        }
        else
        {
            mutationInstance = null;
            mutationData = null;
        }

        ApplyMutationVisuals();
    }

    private void CaptureBaseScaleIfNeeded()
    {
        if (hasCapturedBaseScale) return;
        baseLocalScale = transform.localScale;
        hasCapturedBaseScale = true;
    }

    private void ClearMutationVisuals()
    {
        CropMutationVisualUtility.SafeDestroy(mutationVfxObject);
        mutationVfxObject = null;
        CropMutationVisualUtility.SafeDestroy(runtimeVfxMaterial);
        runtimeVfxMaterial = null;
        CropMutationVisualUtility.DestroyMaterialList(runtimeMutationMaterials);
    }

    private void ApplyMutationVisuals()
    {
        CaptureBaseScaleIfNeeded();
        ClearMutationVisuals();

        if (mutationInstance == null || !mutationInstance.IsValid)
        {
            transform.localScale = baseLocalScale;
            return;
        }

        mutationInstance.EnsureQualityEvaluated();
        float rolledScale = Mathf.Max(0.1f, mutationInstance.rolledScale);
        transform.localScale = baseLocalScale * rolledScale;

        CropMutationData cfg = mutationData != null ? mutationData : mutationInstance.sourceData;
        if (cfg == null) return;

        CropMutationVisualUtility.ApplyAppearance(gameObject, cfg, runtimeMutationMaterials);
        mutationVfxObject = CropMutationVisualUtility.CreateGlowVfx(
            cfg,
            transform,
            Vector3.zero,
            rolledScale,
            true,
            out runtimeVfxMaterial);

        if (mutationVfxObject != null)
        {
            Vector3 s = transform.lossyScale;
            mutationVfxObject.transform.localScale = new Vector3(
                s.x > 0.001f ? 1f / s.x : 1f,
                s.y > 0.001f ? 1f / s.y : 1f,
                s.z > 0.001f ? 1f / s.z : 1f);
        }
    }

    void OnDestroy()
    {
        ClearMutationVisuals();
    }

    void Update()
    {
        if (remainingPickupDelay > 0f)
        {
            remainingPickupDelay -= Time.deltaTime;
            if (remainingPickupDelay > 0f)
                return;
        }

        if (player == null)
        {
            GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
            if (playerObj != null) player = playerObj.transform;
            if (player == null) return;
        }
        if (hotbar == null) hotbar = FindAnyObjectByType<HotbarManager>();

        // Xoay nhẹ khúc gỗ/quả cho sinh động
        transform.Rotate(Vector3.up * 60f * Time.deltaTime, Space.World);

        Vector3 targetPos = player.position + Vector3.up * 0.8f;
        float visualRadius = Mathf.Max(transform.lossyScale.x, transform.lossyScale.y, transform.lossyScale.z) * 0.5f;
        float effectiveMagnetRadius = magnetRadius + visualRadius;
        float effectiveCollectRadius = Mathf.Max(collectRadius, collectRadius + visualRadius);

        float dist = Vector3.Distance(transform.position, targetPos);
        if (Time.time >= nextCollectRetryTime && dist <= effectiveMagnetRadius)
        {
            if (!isMagnetPulling)
            {
                isMagnetPulling = true;
                // Tắt vật lý & collider khi đang bay vào người chơi để quả to không đẩy/chặn nhân vật
                if (rb != null && !rb.isKinematic) rb.isKinematic = true;
                SetCollidersEnabled(false);
            }

            transform.position = Vector3.MoveTowards(transform.position, targetPos, flySpeed * Time.deltaTime);
            dist = Vector3.Distance(transform.position, targetPos);

            if (dist <= effectiveCollectRadius)
            {
                MutationInstance mutToAdd = (mutationInstance != null && mutationInstance.IsValid) ? mutationInstance : null;
                ForgedEquipmentInstance forgedToAdd = (forgedData != null && forgedData.IsValid) ? forgedData : null;
                CaughtFishInstance fishToAdd = (caughtFish != null && caughtFish.IsValid) ? caughtFish : null;
                if (hotbar != null && hotbar.AddItem(itemData, amount, mutToAdd, forgedToAdd, fishToAdd))
                {
                    if (mutToAdd != null)
                        Debug.Log($"Nhặt +{amount} {itemData.itemName}\n{mutToAdd.GetMutationSummary()}");
                    Destroy(gameObject);
                }
                else
                {
                    // Nếu túi đầy không nhặt được thì chờ một nhịp và bật lại vật lý
                    nextCollectRetryTime = Time.time + 0.75f;
                    isMagnetPulling = false;
                    SetCollidersEnabled(true);
                    if (rb != null && rb.isKinematic) rb.isKinematic = false;
                }
            }
        }
        else if (isMagnetPulling)
        {
            isMagnetPulling = false;
            SetCollidersEnabled(true);
            if (rb != null && rb.isKinematic) rb.isKinematic = false;
        }
    }

    private void SetCollidersEnabled(bool enabledState)
    {
        if (cachedColliders == null) return;
        for (int i = 0; i < cachedColliders.Length; i++)
        {
            if (cachedColliders[i] != null)
                cachedColliders[i].enabled = enabledState;
        }
    }
}