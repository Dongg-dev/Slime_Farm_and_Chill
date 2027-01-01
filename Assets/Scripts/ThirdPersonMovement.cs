using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class ThirdPersonMovement : MonoBehaviour
{
    [Header("Tham chiếu")]
    public Transform cam;

    [Header("Di chuyển")]
    public float walkSpeed = 6f;
    public float runSpeed = 10f;
    public float swimSpeed = 4.5f;
    public float turnSmoothTime = 0.1f;

    [Header("Nhảy & Trọng lực")]
    public float jumpHeight = 2f;
    public float gravity = -20f;

    [HideInInspector] public float speedMultiplier = 1f;
    [HideInInspector] public float jumpMultiplier = 1f;
    public bool IsMovementLocked { get; set; } = false;
    public bool IsAimingStrafe { get; set; } = false;
    public float aimStrafeSpeedMultiplier = 0.58f;
    [HideInInspector] public float aimDrawSlowdown = 0f;

    [Header("Hiệu ứng Đẩy lùi (Knockback)")]
    [Min(0.05f)]
    public float knockbackDuration = 0.25f;
    [Min(1f)]
    public float knockbackDrag = 10f;
    [Min(0f)]
    public float defaultKnockbackLift = 2.5f;

    private CharacterController controller;
    private Rigidbody rb;
    private PlayerWaterPhysics waterPhysics;
    private float turnSmoothVelocity;
    private Vector3 velocity;
    private Vector3 knockbackVelocity;
    private float knockbackTimer;

    void Start()
    {
        controller = GetComponent<CharacterController>();
        rb = GetComponent<Rigidbody>();
        waterPhysics = GetComponent<PlayerWaterPhysics>();
        if (cam == null && Camera.main != null)
            cam = Camera.main.transform;
    }

    public void ApplyKnockback(Vector3 direction, float force)
    {
        if (force <= 0f) return;

        Vector3 horizDir = new Vector3(direction.x, 0f, direction.z);
        if (horizDir.sqrMagnitude < 0.001f)
            horizDir = -transform.forward;
        horizDir.y = 0f;
        horizDir.Normalize();

        float lift = direction.y > 0.01f ? force * direction.y : defaultKnockbackLift;

        if (rb != null && !rb.isKinematic)
        {
            rb.AddForce(horizDir * force + Vector3.up * lift, ForceMode.Impulse);
            return;
        }

        knockbackVelocity = horizDir * force;
        knockbackTimer = knockbackDuration;

        if (controller != null && controller.isGrounded && velocity.y < lift)
            velocity.y = lift;
    }

    void Update()
    {
        bool isSwimming = waterPhysics != null && waterPhysics.IsSwimming;
        bool isGrounded = controller.isGrounded;

        if (!isSwimming && isGrounded && velocity.y < 0f)
            velocity.y = -2f;

        bool movementBlocked = IsMovementLocked
            || GameStateManager.MovementBlocked
            || (CraftingUIController.Instance != null && CraftingUIController.Instance.IsOpen)
            || (ChestUIController.Instance != null && ChestUIController.Instance.IsOpen);

        Vector3 horizontalMove = Vector3.zero;
        if (!movementBlocked)
        {
            float horizontal = Input.GetAxisRaw("Horizontal");
            float vertical = Input.GetAxisRaw("Vertical");
            Vector3 direction = new Vector3(horizontal, 0f, vertical).normalized;

            if (IsAimingStrafe && cam != null)
            {
                // Khi giương cung ngắm bắn: nhân vật luôn xoay mặt theo hướng ngắm camera và đi ngang mượt mà
                float camYaw = cam.eulerAngles.y;
                float smoothYaw = Mathf.SmoothDampAngle(transform.eulerAngles.y, camYaw, ref turnSmoothVelocity, 0.05f);
                transform.rotation = Quaternion.Euler(0f, smoothYaw, 0f);

                if (direction.magnitude >= 0.1f)
                {
                    Vector3 camFwd = Quaternion.Euler(0f, camYaw, 0f) * Vector3.forward;
                    Vector3 camRight = Quaternion.Euler(0f, camYaw, 0f) * Vector3.right;
                    Vector3 moveDir = (camFwd * vertical + camRight * horizontal).normalized;
                    float drawFactor = Mathf.Lerp(aimStrafeSpeedMultiplier, 0.26f, Mathf.Clamp01(aimDrawSlowdown));
                    float baseSpeed = isSwimming ? swimSpeed : walkSpeed * drawFactor;
                    horizontalMove = moveDir * (baseSpeed * Mathf.Max(0.1f, speedMultiplier));
                }
            }
            else if (direction.magnitude >= 0.1f && cam != null)
            {
                float targetAngle = Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg + cam.eulerAngles.y;
                float angle = Mathf.SmoothDampAngle(transform.eulerAngles.y, targetAngle, ref turnSmoothVelocity, turnSmoothTime);
                transform.rotation = Quaternion.Euler(0f, angle, 0f);

                Vector3 moveDir = Quaternion.Euler(0f, targetAngle, 0f) * Vector3.forward;
                float baseSpeed = isSwimming
                    ? swimSpeed
                    : (Input.GetKey(KeyCode.LeftShift) ? runSpeed : walkSpeed);
                float currentSpeed = baseSpeed * Mathf.Max(0.1f, speedMultiplier);

                horizontalMove = moveDir.normalized * currentSpeed;
            }
        }

        if (isSwimming)
        {
            velocity.y = waterPhysics.SwimVerticalVelocity;
        }
        else
        {
            if (!movementBlocked && Input.GetButtonDown("Jump") && isGrounded)
                velocity.y = Mathf.Sqrt(jumpHeight * Mathf.Max(0.25f, jumpMultiplier) * -2f * gravity);

            velocity.y += gravity * Time.deltaTime;
        }

        if (knockbackTimer > 0f)
        {
            knockbackTimer -= Time.deltaTime;
            knockbackVelocity = Vector3.Lerp(knockbackVelocity, Vector3.zero, Time.deltaTime * knockbackDrag);
            if (knockbackTimer <= 0f)
                knockbackVelocity = Vector3.zero;
        }

        // Chỉ gọi Move một lần duy nhất mỗi frame để tránh rung giật
        Vector3 totalMotion = horizontalMove + knockbackVelocity + new Vector3(0f, velocity.y, 0f);
        controller.Move(totalMotion * Time.deltaTime);
    }

    public void TeleportTo(Vector3 targetPosition, Quaternion? targetRotation = null)
    {
        if (controller == null)
            controller = GetComponent<CharacterController>();
        if (rb == null)
            rb = GetComponent<Rigidbody>();

        bool wasControllerEnabled = controller != null && controller.enabled;
        if (controller != null)
            controller.enabled = false;

        transform.position = targetPosition;
        if (targetRotation.HasValue)
            transform.rotation = targetRotation.Value;

        velocity = Vector3.zero;
        knockbackVelocity = Vector3.zero;
        knockbackTimer = 0f;

        if (rb != null && !rb.isKinematic)
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }

        Physics.SyncTransforms();

        if (controller != null)
            controller.enabled = wasControllerEnabled;
    }
}