using TMPro;
using UnityEngine;

[RequireComponent(typeof(TMP_Text))]
public class ProximityBillboardLabel : MonoBehaviour
{
    [Header("Hiển thị theo khoảng cách")]
    [Tooltip("Khoảng cách tối đa từ Player để hiện chữ")]
    public float showDistance = 10f;
    [Tooltip("Chỉ hiện chữ khi Player đến gần")]
    public bool onlyShowWhenNear = true;
    [Tooltip("Giữ chữ thẳng đứng theo trục Y khi xoay về phía người chơi")]
    public bool keepUpright = true;

    private TMP_Text tmpText;
    private Renderer meshRenderer;
    private Transform playerTransform;
    private Camera mainCam;

    void Awake()
    {
        tmpText = GetComponent<TMP_Text>();
        meshRenderer = GetComponent<Renderer>();
    }

    void Start()
    {
        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null)
            playerTransform = playerObj.transform;

        mainCam = Camera.main;
        UpdateVisibilityAndFacing();
    }

    void LateUpdate()
    {
        if (mainCam == null)
            mainCam = Camera.main;

        if (playerTransform == null)
        {
            GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
            if (playerObj != null)
                playerTransform = playerObj.transform;
        }

        UpdateVisibilityAndFacing();
    }

    private void UpdateVisibilityAndFacing()
    {
        Transform refTarget = playerTransform != null
            ? playerTransform
            : (mainCam != null ? mainCam.transform : null);

        bool shouldShow = true;
        if (onlyShowWhenNear && refTarget != null)
        {
            float sqrDist = (transform.position - refTarget.position).sqrMagnitude;
            shouldShow = sqrDist <= showDistance * showDistance;
        }

        if (tmpText != null && tmpText.enabled != shouldShow)
            tmpText.enabled = shouldShow;
        if (meshRenderer != null && meshRenderer.enabled != shouldShow)
            meshRenderer.enabled = shouldShow;

        if (!shouldShow || mainCam == null)
            return;

        // Mặt trước của TextMeshPro hướng theo -forward, nên hướng +forward ra xa Camera để chữ quay đúng chiều về phía người chơi
        Vector3 lookDir = transform.position - mainCam.transform.position;
        if (keepUpright)
            lookDir.y = 0f;

        if (lookDir.sqrMagnitude > 0.0001f)
            transform.rotation = Quaternion.LookRotation(lookDir.normalized, Vector3.up);
    }
}
