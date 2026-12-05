using UnityEngine;

public class PlayerWaterPhysics : MonoBehaviour
{
    [Header("Cài đặt Lội nước & Bơi")]
    [Tooltip("Độ sâu nước tính từ chân để bắt đầu bơi nổi (m)")]
    public float swimDepthThreshold = 0.55f;
    [Tooltip("Độ sâu chìm của chân khi thả phím nổi tự nhiên (m)")]
    public float swimSubmergeHeight = 0.85f;
    public float buoyancyResponsiveness = 5.5f;
    public float swimUpSpeed = 4.5f;
    public float diveDownSpeed = 5.5f;
    [Tooltip("Vùng đệm chống giật khi nổi tự nhiên (m)")]
    public float deadZone = 0.08f;
    [Tooltip("Độ mượt khi nổi tự nhiên (giây)")]
    [Range(0.03f, 0.5f)]
    public float smoothTime = 0.14f;

    public bool IsInWater { get; private set; }
    public bool IsSwimming { get; private set; }
    public bool IsDiving { get; private set; }
    public float CurrentWaterDepth { get; private set; }
    public float SwimVerticalVelocity { get; private set; }

    private CharacterController charController;
    private float smoothVelRef = 0f;

    void Awake()
    {
        charController = GetComponent<CharacterController>();
    }

    void Update()
    {
        Vector3 footPos = GetFootPosition();
        if (!TryGetWaterAt(footPos, out float depth, out float surfaceY))
        {
            ResetWaterState();
            return;
        }

        CurrentWaterDepth = depth;
        IsInWater = CurrentWaterDepth > 0.04f;

        bool holdingUp = Input.GetKey(KeyCode.Space);
        bool holdingDown = Input.GetKey(KeyCode.LeftControl);

        if (!IsSwimming)
        {
            if (CurrentWaterDepth >= swimDepthThreshold || (holdingUp && CurrentWaterDepth > 0.25f))
                IsSwimming = true;
        }
        else
        {
            // Chỉ thoát trạng thái bơi khi vùng nước rất nông và không giữ phím điều khiển
            if (CurrentWaterDepth < swimDepthThreshold - 0.18f && !holdingUp && !holdingDown)
                IsSwimming = false;
        }

        if (!IsSwimming)
        {
            IsDiving = false;
            SwimVerticalVelocity = 0f;
            smoothVelRef = 0f;
            return;
        }

        float desiredSpeed;
        float activeSmoothTime = smoothTime;

        if (holdingUp && !holdingDown)
        {
            IsDiving = false;
            desiredSpeed = swimUpSpeed;
            activeSmoothTime = Mathf.Min(smoothTime, 0.07f);
        }
        else if (holdingDown && !holdingUp)
        {
            IsDiving = true;
            desiredSpeed = -diveDownSpeed;
            activeSmoothTime = Mathf.Min(smoothTime, 0.07f);
        }
        else
        {
            IsDiving = false;
            float targetFootY = surfaceY - swimSubmergeHeight;
            float heightError = targetFootY - footPos.y;

            if (Mathf.Abs(heightError) <= deadZone)
                desiredSpeed = 0f;
            else
                desiredSpeed = Mathf.Clamp(heightError * buoyancyResponsiveness, -2.0f, 2.5f);
        }

        SwimVerticalVelocity = Mathf.SmoothDamp(
            SwimVerticalVelocity,
            desiredSpeed,
            ref smoothVelRef,
            activeSmoothTime
        );
    }

    private void ResetWaterState()
    {
        CurrentWaterDepth = 0f;
        IsInWater = false;
        IsSwimming = false;
        IsDiving = false;
        SwimVerticalVelocity = 0f;
        smoothVelRef = 0f;
    }

    private Vector3 GetFootPosition()
    {
        if (charController != null)
            return transform.position + charController.center - Vector3.up * (charController.height * 0.5f);
        return transform.position;
    }

    private bool TryGetWaterAt(Vector3 footPos, out float depth, out float surfaceY)
    {
        depth = 0f;
        surfaceY = 0f;
        bool found = false;

        if (WaterVolume.TryGetDeepestWaterAt(footPos, out float volDepth, out float volSurfaceY, out _))
        {
            depth = volDepth;
            surfaceY = volSurfaceY;
            found = true;
        }
        else if (WaterVolume.ActiveWater != null)
        {
            float d = WaterVolume.ActiveWater.GetSubmergedDepth(footPos);
            if (d > 0f)
            {
                depth = d;
                surfaceY = WaterVolume.ActiveWater.SurfaceY;
                found = true;
            }
        }

        if (CanalWaterSystem.Instance != null &&
            CanalWaterSystem.Instance.TryGetWaterSurfaceYAt(footPos, out float canalY))
        {
            float d = Mathf.Max(0f, canalY - footPos.y);
            if (d > depth)
            {
                depth = d;
                surfaceY = canalY;
                found = true;
            }
        }

        return found;
    }
}