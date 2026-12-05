using UnityEngine;

public class TorchLight : MonoBehaviour
{
    [Header("Thành phần Ánh sáng & Lửa")]
    public Light torchLight;
    public ParticleSystem flameParticles;
    public GameObject flameCoreVisual;

    [Header("Tự động Bật/Tắt theo Thời gian & Thời tiết")]
    [Range(0f, 24f)]
    public float duskTurnOnHour = 17.8f;
    [Range(0f, 24f)]
    public float dawnTurnOffHour = 6.2f;
    public bool turnOnDuringStorm = true;
    public bool alwaysLitFallback = false;

    [Header("Hiệu ứng Lửa Bập Bùng")]
    [Min(0.1f)]
    public float baseIntensity = 3.2f;
    [Range(0f, 1.5f)]
    public float flickerAmplitude = 0.35f;
    [Min(1f)]
    public float flickerSpeed = 9f;

    private SeasonWeatherManager boundWeatherManager;
    private float flickerSeed;
    private bool isLit = false;

    void Awake()
    {
        flickerSeed = UnityEngine.Random.Range(0f, 100f);
        if (torchLight == null)
            torchLight = GetComponentInChildren<Light>(true);
        if (flameParticles == null)
            flameParticles = GetComponentInChildren<ParticleSystem>(true);
    }

    void OnEnable()
    {
        BindSeasonWeatherEvents();
    }

    void Start()
    {
        BindSeasonWeatherEvents();
        RefreshLitState();
    }

    void OnDisable()
    {
        UnbindSeasonWeatherEvents();
    }

    void Update()
    {
        BindSeasonWeatherEvents();
        RefreshLitState();

        if (isLit && torchLight != null)
        {
            float noise = Mathf.PerlinNoise(flickerSeed, Time.time * flickerSpeed) * 2f - 1f;
            torchLight.intensity = Mathf.Max(0.2f, baseIntensity + noise * flickerAmplitude);
        }
    }

    public void RefreshLitState()
    {
        bool shouldBeLit = alwaysLitFallback;

        if (!shouldBeLit)
        {
            SeasonWeatherManager swm = SeasonWeatherManager.Instance;
            if (swm != null)
            {
                float h = swm.currentHour;
                bool isNight = h >= duskTurnOnHour || h < dawnTurnOffHour;
                bool isStorm = turnOnDuringStorm && swm.currentWeather == WeatherType.Storm;
                shouldBeLit = isNight || isStorm;
            }
            else if (TimeManager.Instance != null)
            {
                float h = TimeManager.Instance.currentTimeOfDay;
                shouldBeLit = h >= duskTurnOnHour || h < dawnTurnOffHour;
            }
            else
            {
                shouldBeLit = true;
            }
        }

        if (shouldBeLit == isLit && torchLight != null && torchLight.enabled == shouldBeLit)
            return;

        ApplyLit(shouldBeLit);
    }

    private void ApplyLit(bool lit)
    {
        isLit = lit;

        if (torchLight != null)
            torchLight.enabled = lit;

        if (flameCoreVisual != null && flameCoreVisual.activeSelf != lit)
            flameCoreVisual.SetActive(lit);

        if (flameParticles != null)
        {
            if (lit)
            {
                if (!flameParticles.gameObject.activeSelf)
                    flameParticles.gameObject.SetActive(true);
                if (!flameParticles.isPlaying)
                    flameParticles.Play();
            }
            else
            {
                flameParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
        }
    }

    private void BindSeasonWeatherEvents()
    {
        SeasonWeatherManager swm = SeasonWeatherManager.Instance;
        if (swm == null || swm == boundWeatherManager) return;

        UnbindSeasonWeatherEvents();
        boundWeatherManager = swm;
        boundWeatherManager.OnHourChanged += HandleHourChanged;
        boundWeatherManager.OnWeatherChanged += HandleWeatherChanged;
        boundWeatherManager.OnNewDay += HandleNewDay;
    }

    private void UnbindSeasonWeatherEvents()
    {
        if (boundWeatherManager == null) return;
        boundWeatherManager.OnHourChanged -= HandleHourChanged;
        boundWeatherManager.OnWeatherChanged -= HandleWeatherChanged;
        boundWeatherManager.OnNewDay -= HandleNewDay;
        boundWeatherManager = null;
    }

    private void HandleHourChanged(int _) => RefreshLitState();
    private void HandleWeatherChanged(WeatherType _) => RefreshLitState();
    private void HandleNewDay(int _) => RefreshLitState();
}
