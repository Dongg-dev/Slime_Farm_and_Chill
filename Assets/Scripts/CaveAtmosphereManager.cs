using System;
using UnityEngine;

public class CaveAtmosphereManager : MonoBehaviour
{
    public static CaveAtmosphereManager Instance { get; private set; }

    [Header("Tham chiếu Ánh sáng")]
    [Tooltip("Directional Light (mặt trời) của Scene")]
    public Light directionalLight;

    [Tooltip("Point Light gắn trên người nhân vật (tắt mặc định)")]
    public Light playerMinerLight;

    [Header("Thông số Ánh sáng Hang Động")]
    [Range(0f, 2f)]
    public float caveAmbientIntensity = 0.48f;
    public Color caveAmbientLight = new Color(0.26f, 0.29f, 0.36f, 1f);
    [Range(0f, 1.5f)]
    public float caveReflectionIntensity = 0.45f;

    [Header("Sương mù Hang Động")]
    public bool enableCaveFog = true;
    public Color caveFogColor = new Color(0.10f, 0.12f, 0.16f, 1f);
    public FogMode caveFogMode = FogMode.ExponentialSquared;
    [Min(0f)]
    public float caveFogDensity = 0.011f;

    [Header("Cấu hình Đèn Thợ Mỏ mặc định (nếu tự tạo)")]
    public Vector3 minerLightLocalOffset = new Vector3(0f, 1.65f, 0.35f);
    public Color minerLightColor = new Color(1f, 0.84f, 0.58f, 1f);
    [Min(1f)]
    public float minerLightRange = 28f;
    [Min(0.1f)]
    public float minerLightIntensity = 8.5f;

    public bool IsInsideCave { get; private set; } = false;
    public bool IsInCave => IsInsideCave;
    public event Action<bool> OnCaveStateChanged;

    private bool hasCapturedOutdoorSettings = false;
    private bool originalSunEnabled = true;
    private float originalAmbientIntensity = 1f;
    private Color originalAmbientLight = Color.gray;
    private float originalReflectionIntensity = 1f;
    private bool originalFogEnabled = false;
    private Color originalFogColor = Color.gray;
    private FogMode originalFogMode = FogMode.ExponentialSquared;
    private float originalFogDensity = 0.01f;

    public static CaveAtmosphereManager EnsureInstance()
    {
        if (Instance != null) return Instance;

        CaveAtmosphereManager existing = FindFirstObjectByType<CaveAtmosphereManager>(FindObjectsInactive.Include);
        if (existing != null)
        {
            if (!existing.gameObject.activeInHierarchy)
                existing.gameObject.SetActive(true);
            return existing;
        }

        GameObject go = new GameObject("CaveAtmosphereManager");
        return go.AddComponent<CaveAtmosphereManager>();
    }

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }
        Instance = this;

        ResolveReferences();
        CaptureOutdoorSettings(false);

        // Đảm bảo đèn thợ mỏ luôn tắt mặc định khi chưa ở trong hang
        if (playerMinerLight != null && !IsInCave)
            playerMinerLight.enabled = false;
    }

    void OnDestroy()
    {
        if (IsInCave)
            ExitCave();

        if (Instance == this)
            Instance = null;
    }

    public void EnterCave()
    {
        ResolveReferences();

        if (!IsInsideCave)
            CaptureOutdoorSettings(true);

        IsInsideCave = true;

        if (directionalLight != null)
            directionalLight.enabled = false;

        RenderSettings.ambientIntensity = caveAmbientIntensity;
        RenderSettings.ambientLight = caveAmbientLight;
        RenderSettings.reflectionIntensity = caveReflectionIntensity;

        if (enableCaveFog)
        {
            RenderSettings.fog = true;
            RenderSettings.fogColor = caveFogColor;
            RenderSettings.fogMode = caveFogMode;
            RenderSettings.fogDensity = caveFogDensity;
        }

        if (playerMinerLight != null)
        {
            if (!playerMinerLight.gameObject.activeSelf)
                playerMinerLight.gameObject.SetActive(true);
            playerMinerLight.enabled = true;
        }

        OnCaveStateChanged?.Invoke(true);
    }

    public void ExitCave()
    {
        ResolveReferences();

        IsInsideCave = false;

        if (directionalLight != null)
            directionalLight.enabled = hasCapturedOutdoorSettings ? originalSunEnabled : true;

        if (hasCapturedOutdoorSettings)
        {
            RenderSettings.ambientIntensity = originalAmbientIntensity;
            RenderSettings.ambientLight = originalAmbientLight;
            RenderSettings.reflectionIntensity = originalReflectionIntensity;
            RenderSettings.fog = originalFogEnabled;
            RenderSettings.fogColor = originalFogColor;
            RenderSettings.fogMode = originalFogMode;
            RenderSettings.fogDensity = originalFogDensity;
        }
        else
        {
            RenderSettings.ambientIntensity = 1f;
            RenderSettings.reflectionIntensity = 1f;
        }

        if (playerMinerLight != null)
            playerMinerLight.enabled = false;

        if (TimeManager.Instance != null)
            TimeManager.Instance.RefreshVisualsNow();

        if (SeasonWeatherManager.Instance != null)
            SeasonWeatherManager.Instance.RefreshAtmosphereNow();

        OnCaveStateChanged?.Invoke(false);
    }

    public void ResolveReferences()
    {
        if (directionalLight == null)
        {
            if (TimeManager.Instance != null && TimeManager.Instance.sunLight != null)
                directionalLight = TimeManager.Instance.sunLight;
            else if (RenderSettings.sun != null)
                directionalLight = RenderSettings.sun;
            else
            {
                Light[] allLights = FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                for (int i = 0; i < allLights.Length; i++)
                {
                    if (allLights[i] != null && allLights[i].type == LightType.Directional)
                    {
                        directionalLight = allLights[i];
                        break;
                    }
                }
            }
        }

        if (playerMinerLight == null)
        {
            Transform playerTransform = FindPlayerTransform();
            if (playerTransform != null)
            {
                Transform existingLightChild = playerTransform.Find("PlayerMinerLight");
                if (existingLightChild != null)
                    playerMinerLight = existingLightChild.GetComponent<Light>();

                if (playerMinerLight == null)
                {
                    Light[] childLights = playerTransform.GetComponentsInChildren<Light>(true);
                    for (int i = 0; i < childLights.Length; i++)
                    {
                        if (childLights[i] != null && childLights[i].type == LightType.Point)
                        {
                            playerMinerLight = childLights[i];
                            break;
                        }
                    }
                }

                if (playerMinerLight == null)
                {
                    GameObject lightGo = new GameObject("PlayerMinerLight");
                    lightGo.transform.SetParent(playerTransform, false);
                    lightGo.transform.localPosition = minerLightLocalOffset;

                    playerMinerLight = lightGo.AddComponent<Light>();
                    playerMinerLight.type = LightType.Point;
                    playerMinerLight.color = minerLightColor;
                    playerMinerLight.range = minerLightRange;
                    playerMinerLight.intensity = minerLightIntensity;
                    playerMinerLight.shadows = LightShadows.Soft;
                    playerMinerLight.enabled = false;
                }
            }
        }
    }

    private void CaptureOutdoorSettings(bool force)
    {
        if (hasCapturedOutdoorSettings && !force)
            return;

        originalSunEnabled = directionalLight != null ? directionalLight.enabled : true;
        originalAmbientIntensity = RenderSettings.ambientIntensity;
        originalAmbientLight = RenderSettings.ambientLight;
        originalReflectionIntensity = RenderSettings.reflectionIntensity;
        originalFogEnabled = RenderSettings.fog;
        originalFogColor = RenderSettings.fogColor;
        originalFogMode = RenderSettings.fogMode;
        originalFogDensity = RenderSettings.fogDensity;
        hasCapturedOutdoorSettings = true;
    }

    private Transform FindPlayerTransform()
    {
        if (PlayerStats.Instance != null)
            return PlayerStats.Instance.transform;

        ThirdPersonMovement movement = FindFirstObjectByType<ThirdPersonMovement>(FindObjectsInactive.Include);
        if (movement != null)
            return movement.transform;

        GameObject tagged = GameObject.FindGameObjectWithTag("Player");
        return tagged != null ? tagged.transform : null;
    }
}
