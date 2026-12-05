using TMPro;
using UnityEngine;

public class CavePortal : MonoBehaviour
{
    private static float lastGlobalTeleportTime = -10f;

    [Header("Liên kết Cặp Cổng Hang Động")]
    [Tooltip("Cổng đích mà người chơi sẽ được dịch chuyển tới")]
    public CavePortal destinationPortal;

    [Tooltip("True = Cửa vào hang (gọi EnterCave); False = Cửa ra khỏi hang (gọi ExitCave)")]
    public bool isEntrance = true;

    [Tooltip("Điểm đáp tùy chọn tại cổng đích (nếu trống sẽ tự đặt phía trước cổng đích)")]
    public Transform arrivalPoint;

    [Min(0f)]
    public float arrivalForwardOffset = 1.6f;

    public bool alignRotationToDestination = true;

    [Header("Cấu hình Tương tác")]
    [Min(0.5f)]
    public float interactRadius = 2.5f;
    public KeyCode interactKey = KeyCode.F;
    [Tooltip("Cho phép tự dịch chuyển khi nhân vật bước vào Trigger Collider")]
    public bool teleportOnTriggerEnter = true;
    [Min(0.1f)]
    public float teleportCooldown = 0.6f;

    [Header("Hiển thị Nhắc nhở")]
    public bool showWorldPrompt = true;
    public string customPromptText = "";
    public Vector3 promptOffset = new Vector3(0f, 2.3f, 0f);

    private Transform playerTransform;
    private TMP_Text worldPromptLabel;

    void Awake()
    {
        EnsureWorldPrompt();
    }

    void Start()
    {
        ResolvePlayer();
        RefreshPromptText();
    }

    void Update()
    {
        if (destinationPortal == null)
            return;

        if (playerTransform == null)
            ResolvePlayer();

        if (playerTransform == null)
            return;

        float distance = Vector3.Distance(transform.position, playerTransform.position);
        if (distance > interactRadius)
            return;

        if (IsBlockingUIOpen())
            return;

        if (Time.unscaledTime - lastGlobalTeleportTime < teleportCooldown)
            return;

        if (Input.GetKeyDown(interactKey))
            TeleportPlayer(playerTransform.gameObject);
    }

    void OnTriggerEnter(Collider other)
    {
        if (!teleportOnTriggerEnter || destinationPortal == null)
            return;

        if (Time.unscaledTime - lastGlobalTeleportTime < teleportCooldown)
            return;

        GameObject playerObj = ExtractPlayerRoot(other);
        if (playerObj == null)
            return;

        TeleportPlayer(playerObj);
    }

    public void TeleportPlayer(GameObject playerObj)
    {
        if (playerObj == null || destinationPortal == null)
            return;

        lastGlobalTeleportTime = Time.unscaledTime;

        destinationPortal.GetArrivalPose(out Vector3 targetPosition, out Quaternion targetRotation);

        ThirdPersonMovement movement = playerObj.GetComponent<ThirdPersonMovement>();
        if (movement != null)
        {
            movement.TeleportTo(targetPosition, alignRotationToDestination ? (Quaternion?)targetRotation : null);
        }
        else
        {
            CharacterController charController = playerObj.GetComponent<CharacterController>();
            bool wasEnabled = charController != null && charController.enabled;
            if (charController != null)
                charController.enabled = false;

            playerObj.transform.position = targetPosition;
            if (alignRotationToDestination)
                playerObj.transform.rotation = targetRotation;

            Rigidbody rb = playerObj.GetComponent<Rigidbody>();
            if (rb != null && !rb.isKinematic)
            {
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
            }

            Physics.SyncTransforms();

            if (charController != null)
                charController.enabled = wasEnabled;
        }

        CaveAtmosphereManager atmosphere = CaveAtmosphereManager.EnsureInstance();
        if (atmosphere != null)
        {
            if (isEntrance)
                atmosphere.EnterCave();
            else
                atmosphere.ExitCave();
        }
    }

    public void GetArrivalPose(out Vector3 pos, out Quaternion rot)
    {
        if (arrivalPoint != null)
        {
            pos = arrivalPoint.position;
            rot = arrivalPoint.rotation;
            return;
        }

        pos = transform.position + transform.forward * arrivalForwardOffset;
        rot = transform.rotation;
    }

    private void ResolvePlayer()
    {
        if (PlayerStats.Instance != null)
        {
            playerTransform = PlayerStats.Instance.transform;
            return;
        }

        ThirdPersonMovement movement = FindFirstObjectByType<ThirdPersonMovement>(FindObjectsInactive.Include);
        if (movement != null)
        {
            playerTransform = movement.transform;
            return;
        }

        GameObject tagged = GameObject.FindGameObjectWithTag("Player");
        if (tagged != null)
            playerTransform = tagged.transform;
    }

    private GameObject ExtractPlayerRoot(Collider other)
    {
        if (other == null)
            return null;

        ThirdPersonMovement movement = other.GetComponentInParent<ThirdPersonMovement>();
        if (movement != null)
            return movement.gameObject;

        PlayerStats stats = other.GetComponentInParent<PlayerStats>();
        if (stats != null)
            return stats.gameObject;

        if (other.CompareTag("Player"))
            return other.gameObject;

        return null;
    }

    private bool IsBlockingUIOpen()
    {
        if (BlacksmithAnvil.AnyMinigameActive) return true;
        if (BlacksmithUIController.Instance != null && BlacksmithUIController.Instance.IsOpen) return true;
        if (ShopUIController.Instance != null && ShopUIController.Instance.IsOpen) return true;
        if (ForgeUIController.Instance != null && ForgeUIController.Instance.IsOpen) return true;
        if (CraftingUIController.Instance != null && CraftingUIController.Instance.IsOpen) return true;
        if (ChestUIController.Instance != null && ChestUIController.Instance.IsOpen) return true;
        return false;
    }

    private void EnsureWorldPrompt()
    {
        if (!showWorldPrompt)
            return;

        Transform existing = transform.Find("PortalPrompt");
        if (existing != null)
        {
            worldPromptLabel = existing.GetComponent<TMP_Text>();
            RefreshPromptText();
            return;
        }

        GameObject promptGo = new GameObject("PortalPrompt");
        promptGo.transform.SetParent(transform, false);
        promptGo.transform.localPosition = promptOffset;

        TextMeshPro tmp = promptGo.AddComponent<TextMeshPro>();
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.fontSize = 3.6f;
        tmp.color = isEntrance ? new Color(1f, 0.85f, 0.45f, 1f) : new Color(0.65f, 0.95f, 1f, 1f);
        tmp.textWrappingMode = TextWrappingModes.NoWrap;

        ProximityBillboardLabel billboard = promptGo.AddComponent<ProximityBillboardLabel>();
        billboard.showDistance = Mathf.Max(interactRadius + 2f, 4.5f);
        billboard.onlyShowWhenNear = true;
        billboard.keepUpright = true;

        worldPromptLabel = tmp;
        RefreshPromptText();
    }

    private void RefreshPromptText()
    {
        if (worldPromptLabel == null)
            return;

        if (!string.IsNullOrWhiteSpace(customPromptText))
            worldPromptLabel.text = customPromptText;
        else
            worldPromptLabel.text = isEntrance ? "[F] Vào Hang Động" : "[F] Ra Khỏi Hang";
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = isEntrance ? new Color(1f, 0.55f, 0.15f, 0.8f) : new Color(0.25f, 0.85f, 1f, 0.8f);
        Gizmos.DrawWireSphere(transform.position, interactRadius);

        if (destinationPortal != null)
        {
            destinationPortal.GetArrivalPose(out Vector3 destPos, out _);
            Gizmos.color = Color.green;
            Gizmos.DrawLine(transform.position + Vector3.up * 0.5f, destPos + Vector3.up * 0.5f);
            Gizmos.DrawWireSphere(destPos, 0.4f);
        }
    }
}
