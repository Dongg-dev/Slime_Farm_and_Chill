using UnityEngine;

/// <summary>
/// Tạo hiệu ứng "Tiểu Hành Tinh Cong" (Curved Horizon kiểu Petit Planet / Animal Crossing)
/// + Hạt ánh sao Biển Sao (Starsea Motes) lơ lửng quanh chân trời mà không làm hỏng vật lý/trồng trọt.
/// Nhấn [F10] để chuyển nhanh 3 mức độ cong (Vừa phải / Tiểu Hành Tinh Mạnh / Phẳng).
/// </summary>
public class PetitPlanetCurvatureController : MonoBehaviour
{
    public static PetitPlanetCurvatureController Instance { get; private set; }

    private static readonly int GlobalCurvatureId = Shader.PropertyToID("_GlobalPlanetCurvature");
    private static readonly int GlobalPivotId = Shader.PropertyToID("_GlobalPlanetPivot");

    [Header("Độ cong Đường Chân Trời Tiểu Hành Tinh")]
    [Range(0f, 0.006f)] public float curvatureStrength = 0f;
    public bool enableCurvature = false;
    public KeyCode cycleCurvatureKey = KeyCode.F10;

    [Header("Hạt Ánh Sao Biển Sao (Starsea Atmosphere)")]
    public bool spawnCosmicStarMotes = true;

    private Transform pivotTarget;
    private GameObject starMotesObj;
    private int presetIndex = 1; // 0 = Flat, 1 = Cozy Petit Planet, 2 = Strong Little Prince
    private static readonly float[] CurvaturePresets = { 0f, 0.0018f, 0.0036f };
    private static readonly string[] PresetNames = { "Phẳng (0)", "Petit Planet (Nhẹ nhàng)", "Tiểu Hành Tinh (Cong mạnh)" };

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    void Start()
    {
        ResolvePivot();
        if (spawnCosmicStarMotes)
            CreateCosmicStarMotes();
        PushGlobals();
    }

    void OnDisable()
    {
        ResetGlobals();
    }

    void OnDestroy()
    {
        ResetGlobals();
        if (Instance == this) Instance = null;
    }

    void OnApplicationQuit()
    {
        ResetGlobals();
    }

    void LateUpdate()
    {
        if (pivotTarget == null) ResolvePivot();

        if (!GameStateManager.GameplayBlocked && Input.GetKeyDown(cycleCurvatureKey))
        {
            presetIndex = (presetIndex + 1) % CurvaturePresets.Length;
            curvatureStrength = CurvaturePresets[presetIndex];
            enableCurvature = curvatureStrength > 0.00001f;
            AudioManager.Play(SoundId.UIClick, 0.65f, 0.03f);
            if (PauseSettingsUI.Instance != null)
                PauseSettingsUI.Instance.ShowToast($"Độ cong Tiểu Hành Tinh [F10]: {PresetNames[presetIndex]}");
        }

        PushGlobals();

        if (starMotesObj != null && pivotTarget != null)
            starMotesObj.transform.position = pivotTarget.position + Vector3.up * 6f;
    }

    private void PushGlobals()
    {
        float activeStrength = enableCurvature ? Mathf.Max(0f, curvatureStrength) : 0f;
        Vector3 pivot = pivotTarget != null ? pivotTarget.position : Vector3.zero;
        Shader.SetGlobalFloat(GlobalCurvatureId, activeStrength);
        Shader.SetGlobalVector(GlobalPivotId, new Vector4(pivot.x, pivot.y, pivot.z, 1f));
    }

    public static void ResetGlobals()
    {
        Shader.SetGlobalFloat(GlobalCurvatureId, 0f);
        Shader.SetGlobalVector(GlobalPivotId, Vector4.zero);
    }

    private void ResolvePivot()
    {
        ThirdPersonMovement mv = FindAnyObjectByType<ThirdPersonMovement>();
        if (mv != null) pivotTarget = mv.transform;
        else if (Camera.main != null) pivotTarget = Camera.main.transform;
    }

    private void CreateCosmicStarMotes()
    {
        starMotesObj = new GameObject("StarseaCosmicMotes");
        starMotesObj.transform.SetParent(transform, false);

        ParticleSystem ps = starMotesObj.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.loop = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(6f, 11f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.15f, 0.55f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.14f, 0.34f);
        main.startColor = new ParticleSystem.MinMaxGradient(
            new Color(1f, 0.94f, 0.68f, 0.65f),
            new Color(0.65f, 0.92f, 1f, 0.72f));
        main.maxParticles = 90;
        main.simulationSpace = ParticleSystemSimulationSpace.World;

        var em = ps.emission;
        em.rateOverTime = 10f;

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 48f;

        ParticleSystemRenderer psr = starMotesObj.GetComponent<ParticleSystemRenderer>();
        Shader sh = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Sprites/Default");
        if (psr != null && sh != null)
        {
            Material m = new Material(sh);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", new Color(1f, 0.96f, 0.80f, 0.80f));
            if (m.HasProperty("_Color")) m.SetColor("_Color", new Color(1f, 0.96f, 0.80f, 0.80f));
            psr.sharedMaterial = m;
        }
    }
}
