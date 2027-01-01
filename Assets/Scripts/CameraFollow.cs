using UnityEngine;
using UnityEngine.EventSystems;
public class CameraFollow : MonoBehaviour
{
    public Transform target; // Kéo Player vào đây
    public Vector3 offset = new Vector3(0f, 1.5f, 0f);
    public float distance = 5.5f;
    public float sensitivity = 3f;
    public float minPitch = -15f;
    public float maxPitch = 65f;

    [Header("Chống xuyên tường & mặt đất")]
    public LayerMask collisionLayers = ~0;
    public float cameraRadius = 0.25f;
    public float minDistance = 0.8f;

    [Header("Ngắm bắn cung (Over-the-shoulder Aim)")]
    public float aimDistance = 4.65f;
    public float aimDrawExtraZoom = 0.85f;
    public Vector3 aimShoulderOffset = new Vector3(1.45f, -0.52f, 0f);
    public float aimEnterSmoothTime = 0.12f;
    public float aimExitSmoothTime = 0.28f;
    public float aimMinPitch = -30f;
    public float aimMaxPitch = 55f;
    public float aimFOV = 58f;
    public float fullDrawFOV = 43f;
    public float drawLeanRollDegrees = -2.4f;
    public float fovSmoothSpeed = 8f;

    public bool IsCameraPaused { get; set; } = false;
    public bool IsExternalOverride { get; set; } = false;
    public float AimBlend { get; private set; } = 0f;

    private Camera cachedCam;
    private float defaultFOV = 60f;
    private float currentBaseFOV = 60f;
    private float targetAimBlend = 0f;
    private float aimBlendVel = 0f;
    private float bowDrawTension = 0f;
    private float smoothedDrawTension = 0f;
    private float recoilPitchOffset = 0f;
    private float recoilPitchVel = 0f;
    private float recoilBackOffset = 0f;
    private float recoilBackVel = 0f;
    private float recoilFovPunch = 0f;
    private float recoilFovVel = 0f;

    private float yaw;
    private float pitch = 15f;
    private float shakeTimer = 0f;
    private float shakeDuration = 0.15f;
    private float shakeIntensity = 0.18f;
    private readonly RaycastHit[] sphereCastHits = new RaycastHit[8];

    public void SetAimWeight(float weight, float drawCharge = 0f)
    {
        targetAimBlend = Mathf.Clamp01(weight);
        bowDrawTension = Mathf.Clamp01(drawCharge);
    }

    public void TriggerBowRecoil(float charge)
    {
        float c = Mathf.Clamp01(charge);
        float power = Mathf.Lerp(0.35f, 1.0f, c * c);
        // Strong physical kickback impulse so releasing an arrow feels truly powerful!
        recoilPitchOffset -= Mathf.Lerp(1.6f, 4.2f, power);
        recoilBackOffset = Mathf.Max(recoilBackOffset, Mathf.Lerp(0.28f, 0.85f, power));
        recoilBackVel += Mathf.Lerp(3.5f, 9.5f, power);
        recoilFovPunch = Mathf.Max(recoilFovPunch, Mathf.Lerp(2.8f, 8.2f, power));
        ShakeCamera(Mathf.Lerp(0.11f, 0.22f, power), Mathf.Lerp(0.06f, 0.18f, power));
    }

    public void ShakeCamera(float duration = 0.15f, float intensity = 0.18f)
    {
        if (duration <= 0f || intensity <= 0f) return;
        shakeDuration = duration;
        shakeTimer = duration;
        shakeIntensity = intensity;
    }

    void Start()
    {
        cachedCam = GetComponent<Camera>();
        if (cachedCam != null)
        {
            defaultFOV = cachedCam.fieldOfView;
            currentBaseFOV = defaultFOV;
        }

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void LateUpdate()
    {
        if (target == null || IsExternalOverride) return;

        bool cameraPaused = IsCameraPaused || GameStateManager.CameraPaused;
        if (!cameraPaused)
        {
            if (Input.GetKeyDown(KeyCode.Escape) && !GameStateManager.HasPauseController)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
            else if (Input.GetMouseButtonDown(0) && Cursor.lockState != CursorLockMode.Locked &&
                     (EventSystem.current == null || !EventSystem.current.IsPointerOverGameObject()))
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }

            if (Cursor.lockState == CursorLockMode.Locked)
            {
                float sensScale = Mathf.Lerp(1f, 0.72f, AimBlend);
                yaw += Input.GetAxis("Mouse X") * sensitivity * sensScale;
                pitch -= Input.GetAxis("Mouse Y") * sensitivity * sensScale;
                float effMinPitch = Mathf.Lerp(minPitch, aimMinPitch, AimBlend);
                float effMaxPitch = Mathf.Lerp(maxPitch, aimMaxPitch, AimBlend);
                pitch = Mathf.Clamp(pitch, effMinPitch, effMaxPitch);
            }
        }

        float dt = Time.deltaTime;
        // Snappy smooth entry into aim, silky-cushioned S-curve glide when returning to main camera (zero snap!)
        float blendSmoothTime = targetAimBlend > AimBlend ? aimEnterSmoothTime : aimExitSmoothTime;
        AimBlend = Mathf.SmoothDamp(AimBlend, targetAimBlend, ref aimBlendVel, Mathf.Max(0.02f, blendSmoothTime));
        if (targetAimBlend <= 0.0001f && AimBlend < 0.001f)
        {
            AimBlend = 0f;
            aimBlendVel = 0f;
        }
        smoothedDrawTension = Mathf.Lerp(smoothedDrawTension, bowDrawTension, dt * 8f);

        // Smooth spring recovery for bow release recoil kickback (snaps back hard, then settles smoothly!)
        recoilPitchOffset = Mathf.SmoothDamp(recoilPitchOffset, 0f, ref recoilPitchVel, 0.14f);
        recoilBackOffset = Mathf.SmoothDamp(recoilBackOffset, 0f, ref recoilBackVel, 0.14f);
        recoilFovPunch = Mathf.SmoothDamp(recoilFovPunch, 0f, ref recoilFovVel, 0.14f);

        // Progressive tactile draw feel: slow weighted pull-in + cheek-weld head tilt + rising tension sway!
        float drawCurve = smoothedDrawTension * smoothedDrawTension * (3f - 2f * smoothedDrawTension);
        float drawSwayStrength = smoothedDrawTension * AimBlend;
        float pullBreathingY = drawSwayStrength > 0.001f ? Mathf.Sin(Time.time * 3.8f) * 0.032f * drawSwayStrength : 0f;
        float pullBreathingX = drawSwayStrength > 0.001f ? Mathf.Cos(Time.time * 2.6f) * 0.025f * drawSwayStrength : 0f;

        // Tight muscular tension tremor past 70% draw
        float strain = Mathf.Clamp01((smoothedDrawTension - 0.68f) / 0.32f) * AimBlend;
        float tremorPitch = strain > 0.001f ? (Mathf.PerlinNoise(Time.time * 15f, 3.1f) - 0.5f) * 0.55f * strain : 0f;
        float tremorYaw = strain > 0.001f ? (Mathf.PerlinNoise(9.7f, Time.time * 15f) - 0.5f) * 0.55f * strain : 0f;

        float drawRoll = drawLeanRollDegrees * drawCurve * AimBlend;
        Quaternion rotation = Quaternion.Euler(pitch + recoilPitchOffset + tremorPitch, yaw + tremorYaw, 0f);

        // As string pulls back (0 -> 1), focus leans gently closer to the arrow sightline + lowers slightly!
        Vector3 drawPullShift = new Vector3(-0.20f * drawCurve + pullBreathingX, -0.09f * drawCurve + pullBreathingY, 0f);
        Vector3 rightOffset = (rotation * Vector3.right) * ((aimShoulderOffset.x + drawPullShift.x) * AimBlend)
                            + Vector3.up * ((aimShoulderOffset.y + drawPullShift.y) * AimBlend);
        Vector3 focusPoint = target.position + offset + rightOffset;
        Vector3 direction = -(rotation * Vector3.forward);

        // Kiểm tra vật cản giữa nhân vật và camera (bỏ qua collider của chính Player)
        float targetAimDist = Mathf.Max(minDistance + 0.3f, aimDistance - aimDrawExtraZoom * drawCurve);
        float desiredDistance = Mathf.Lerp(distance, targetAimDist, AimBlend) + recoilBackOffset;
        float currentDistance = desiredDistance;
        int hitCount = Physics.SphereCastNonAlloc(focusPoint, cameraRadius, direction, sphereCastHits, desiredDistance, collisionLayers, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < hitCount; i++)
        {
            RaycastHit hit = sphereCastHits[i];
            if (hit.collider == null || hit.collider.transform.IsChildOf(target))
                continue;

            float clamped = Mathf.Clamp(hit.distance - 0.1f, minDistance, desiredDistance);
            if (clamped < currentDistance)
                currentDistance = clamped;
        }

        Vector3 finalPos = focusPoint + direction * currentDistance;
        if (shakeTimer > 0f)
        {
            shakeTimer -= dt;
            float decay = Mathf.Clamp01(shakeTimer / Mathf.Max(0.01f, shakeDuration));
            finalPos += Random.insideUnitSphere * (shakeIntensity * decay);
        }

        transform.position = finalPos;
        transform.LookAt(focusPoint);
        if (Mathf.Abs(drawRoll) > 0.001f)
            transform.Rotate(0f, 0f, drawRoll, Space.Self);

        // Deep focal squeeze during draw (58 -> 43 deg) + explosive recoil FOV punch on release!
        if (cachedCam == null) cachedCam = GetComponent<Camera>();
        if (cachedCam != null)
        {
            float aimTargetFov = Mathf.Lerp(aimFOV, fullDrawFOV, drawCurve);
            float desiredBaseFov = Mathf.Lerp(defaultFOV, aimTargetFov, AimBlend);
            currentBaseFOV = Mathf.Lerp(currentBaseFOV, desiredBaseFov, dt * fovSmoothSpeed);
            cachedCam.fieldOfView = Mathf.Clamp(currentBaseFOV + recoilFovPunch, 30f, 82f);
        }
    }
}