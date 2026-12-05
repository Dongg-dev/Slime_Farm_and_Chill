using UnityEngine;

public class WeatherRoofDetector : MonoBehaviour
{
    [Header("Cấu hình Kiểm tra Mái che")]
    [Tooltip("Layer của mái nhà / công trình (loại trừ Player và Ignore Raycast để giàn leo không bị nhận nhầm thành mái kín)")]
    public LayerMask roofLayerMask;
    [Min(1f)]
    public float roofCheckDistance = 15f;
    [Min(0.05f)]
    public float roofCheckRadius = 0.35f;
    [Min(0.02f)]
    public float checkInterval = 0.15f;
    public bool stopEmissionWhenUnderRoof = true;

    [Header("Mục tiêu theo dõi")]
    public Transform playerTransform;

    public bool IsUnderRoof { get; private set; }
    public bool IsSheltered => (CaveAtmosphereManager.Instance != null && CaveAtmosphereManager.Instance.IsInsideCave) || IsUnderRoof;

    private float nextCheckTime = 0f;
    private CharacterController playerController;

    void Awake()
    {
        EnsureDefaultLayerMask();
        ResolvePlayer();
    }

    void Start()
    {
        EnsureDefaultLayerMask();
        ResolvePlayer();
        EvaluateRoofNow();
    }

    void Update()
    {
        if (Time.time >= nextCheckTime)
        {
            nextCheckTime = Time.time + Mathf.Max(0.02f, checkInterval);
            EvaluateRoofNow();
        }
    }

    public void EnsureDefaultLayerMask()
    {
        if (roofLayerMask.value != 0)
            return;

        // Mặc định gồm Building + Default (loại trừ Player, Ignore Raycast, Water, UI, Pickup, TerrainDecal)
        int excluded = LayerMask.GetMask("Player", "Ignore Raycast", "Water", "UI", "Pickup", "TerrainDecal");
        roofLayerMask = ~excluded;
    }

    public bool EvaluateRoofNow()
    {
        ResolvePlayer();
        if (playerTransform == null)
        {
            IsUnderRoof = false;
            return false;
        }

        // Nếu playerTransform ở tâm Capsule (cc.center.y ~ 0, height = 2), giữ tâm đầu ở +0.75m; nếu ở chân, giữ +1.5m
        float headOffsetY = (playerController != null && playerController.center.y < 0.2f) ? 0.75f : 1.5f;
        Vector3 origin = playerTransform.position + Vector3.up * headOffsetY;

        RaycastHit[] hits = Physics.SphereCastAll(
            origin,
            roofCheckRadius,
            Vector3.up,
            roofCheckDistance,
            roofLayerMask,
            QueryTriggerInteraction.Ignore);

        bool foundRoof = false;
        for (int i = 0; i < hits.Length; i++)
        {
            Collider col = hits[i].collider;
            if (col == null) continue;
            if (col.transform == playerTransform || col.transform.IsChildOf(playerTransform)) continue;
            if (col.GetComponentInParent<ModularTrellis>() != null) continue;
            if (col.GetComponentInParent<FallingTree>() != null || col.GetComponentInParent<FruitTree>() != null) continue;
            if (col.GetComponentInParent<EnemyHealth>() != null || col.GetComponentInParent<SoilPlot>() != null) continue;

            foundRoof = true;
            break;
        }

        IsUnderRoof = foundRoof;
        return foundRoof;
    }

    private void ResolvePlayer()
    {
        if (playerTransform == null)
        {
            if (SeasonWeatherManager.Instance != null && SeasonWeatherManager.Instance.followTarget != null)
                playerTransform = SeasonWeatherManager.Instance.followTarget;
            else if (PlayerStats.Instance != null)
                playerTransform = PlayerStats.Instance.transform;
            else
            {
                ThirdPersonMovement mv = FindAnyObjectByType<ThirdPersonMovement>();
                if (mv != null) playerTransform = mv.transform;
            }
        }

        if (playerTransform != null && playerController == null)
            playerController = playerTransform.GetComponent<CharacterController>();
    }
}
