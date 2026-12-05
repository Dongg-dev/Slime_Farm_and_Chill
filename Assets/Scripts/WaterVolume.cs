using UnityEngine;

[RequireComponent(typeof(BoxCollider))]
public class WaterVolume : MonoBehaviour
{
    public static WaterVolume ActiveWater { get; private set; }
    public static readonly System.Collections.Generic.List<WaterVolume> AllVolumes = new System.Collections.Generic.List<WaterVolume>();

    [Header("Cài đặt Thể tích nước")]
    [Tooltip("Độ cao mặt nước thực tế (tự lấy theo đỉnh của BoxCollider)")]
    public float surfaceOffsetY = 0f;
    public float waterDensity = 1.0f;
    public float waterDrag = 2.5f;
    public float waterAngularDrag = 2.0f;

    [Header("Hiệu ứng khi Camera chìm dưới nước")]
    public bool enableUnderwaterFog = true;
    public Color underwaterFogColor = new Color(0.08f, 0.35f, 0.42f, 1f);
    public float underwaterFogDensity = 0.08f;

    [Header("Hiệu ứng bắn nước (Tùy chọn)")]
    public GameObject splashVFXPrefab;

    private BoxCollider volumeCollider;
    private Camera mainCam;
    private bool defaultFog;
    private Color defaultFogColor;
    private float defaultFogDensity;
    private FogMode defaultFogMode;
    private bool isCameraUnderwater = false;

    public float SurfaceY
    {
        get
        {
            if (volumeCollider == null) volumeCollider = GetComponent<BoxCollider>();
            return transform.TransformPoint(volumeCollider.center + Vector3.up * (volumeCollider.size.y * 0.5f)).y + surfaceOffsetY;
        }
    }

    public float BottomY
    {
        get
        {
            if (volumeCollider == null) volumeCollider = GetComponent<BoxCollider>();
            return transform.TransformPoint(volumeCollider.center - Vector3.up * (volumeCollider.size.y * 0.5f)).y;
        }
    }

    void Awake()
    {
        ActiveWater = this;
        if (!AllVolumes.Contains(this))
            AllVolumes.Add(this);
        volumeCollider = GetComponent<BoxCollider>();
        volumeCollider.isTrigger = true;
        int waterLayer = LayerMask.NameToLayer("Water");
        if (waterLayer >= 0)
            gameObject.layer = waterLayer;
    }

    public static bool TryGetDeepestWaterAt(Vector3 worldPos, out float maxDepth, out float surfaceY, out WaterVolume hitVolume)
    {
        maxDepth = 0f;
        surfaceY = 0f;
        hitVolume = null;

        for (int i = AllVolumes.Count - 1; i >= 0; i--)
        {
            WaterVolume vol = AllVolumes[i];
            if (vol == null || !vol.isActiveAndEnabled) continue;

            float d = vol.GetSubmergedDepth(worldPos);
            if (d > maxDepth)
            {
                maxDepth = d;
                surfaceY = vol.SurfaceY;
                hitVolume = vol;
            }
        }

        return hitVolume != null && maxDepth > 0f;
    }

    void Start()
    {
        mainCam = Camera.main;
        defaultFog = RenderSettings.fog;
        defaultFogColor = RenderSettings.fogColor;
        defaultFogDensity = RenderSettings.fogDensity;
        defaultFogMode = RenderSettings.fogMode;
    }

    void LateUpdate()
    {
        if (!enableUnderwaterFog || mainCam == null) return;

        bool camUnder = IsPointUnderwater(mainCam.transform.position);
        if (camUnder != isCameraUnderwater)
        {
            isCameraUnderwater = camUnder;
            if (isCameraUnderwater)
            {
                RenderSettings.fog = true;
                RenderSettings.fogMode = FogMode.ExponentialSquared;
                RenderSettings.fogColor = underwaterFogColor;
                RenderSettings.fogDensity = underwaterFogDensity;
            }
            else
            {
                RenderSettings.fog = defaultFog;
                RenderSettings.fogMode = defaultFogMode;
                RenderSettings.fogColor = defaultFogColor;
                RenderSettings.fogDensity = defaultFogDensity;
            }
        }
    }

    public bool IsPointUnderwater(Vector3 worldPos)
    {
        if (volumeCollider == null) volumeCollider = GetComponent<BoxCollider>();

        Vector3 local = transform.InverseTransformPoint(worldPos);
        Vector3 half = volumeCollider.size * 0.5f;
        Vector3 min = volumeCollider.center - half;
        Vector3 max = volumeCollider.center + half;

        bool insideBox = local.x >= min.x && local.x <= max.x &&
                         local.z >= min.z && local.z <= max.z &&
                         worldPos.y <= SurfaceY &&
                         worldPos.y >= BottomY - 0.1f;

        if (insideBox) return true;

        // Hỗ trợ thêm vùng nước mương động từ CanalWaterSystem
        if (CanalWaterSystem.Instance != null &&
            CanalWaterSystem.Instance.TryGetWaterSurfaceYAt(worldPos, out float canalY))
        {
            return worldPos.y <= canalY;
        }

        return false;
    }

    public float GetSubmergedDepth(Vector3 worldPos)
    {
        float bestDepth = 0f;

        if (volumeCollider == null) volumeCollider = GetComponent<BoxCollider>();
        Vector3 local = transform.InverseTransformPoint(worldPos);
        Vector3 half = volumeCollider.size * 0.5f;
        Vector3 min = volumeCollider.center - half;
        Vector3 max = volumeCollider.center + half;

        bool insideXZ = local.x >= min.x && local.x <= max.x &&
                        local.z >= min.z && local.z <= max.z;

        if (insideXZ && worldPos.y <= SurfaceY && worldPos.y >= BottomY - 0.1f)
        {
            bestDepth = Mathf.Max(bestDepth, SurfaceY - worldPos.y);
        }

        if (CanalWaterSystem.Instance != null &&
            CanalWaterSystem.Instance.TryGetWaterSurfaceYAt(worldPos, out float canalY) &&
            worldPos.y <= canalY)
        {
            bestDepth = Mathf.Max(bestDepth, canalY - worldPos.y);
        }

        return bestDepth;
    }

    public void SpawnSplash(Vector3 worldPos)
    {
        if (splashVFXPrefab == null) return;
        Vector3 spawnPos = new Vector3(worldPos.x, SurfaceY + 0.03f, worldPos.z);
        GameObject fx = Instantiate(splashVFXPrefab, spawnPos, Quaternion.identity);
        Destroy(fx, 2f);
    }

    void OnDestroy()
    {
        AllVolumes.Remove(this);
        if (ActiveWater == this)
            ActiveWater = AllVolumes.Count > 0 ? AllVolumes[AllVolumes.Count - 1] : null;

        if (isCameraUnderwater)
        {
            RenderSettings.fog = defaultFog;
            RenderSettings.fogColor = defaultFogColor;
            RenderSettings.fogDensity = defaultFogDensity;
        }
    }
}