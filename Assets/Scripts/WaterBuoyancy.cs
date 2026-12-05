using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class WaterBuoyancy : MonoBehaviour
{
    [Header("Thông số lực nổi")]
    [Tooltip("Chiều cao vật thể dùng để tính độ chìm")]
    public float objectHeight = 0.5f;
    [Tooltip("Lực đẩy nổi (> 1: nổi trên mặt nước, < 1: chìm từ từ)")]
    public float buoyancyMultiplier = 1.4f;
    public float waterDrag = 3.0f;
    public float waterAngularDrag = 2.5f;

    private Rigidbody rb;
    private float defaultDrag;
    private float defaultAngularDrag;
    private bool wasInWater = false;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
#if UNITY_6000_0_OR_NEWER
        defaultDrag = rb.linearDamping;
        defaultAngularDrag = rb.angularDamping;
#else
        defaultDrag = rb.drag;
        defaultAngularDrag = rb.angularDrag;
#endif
    }

    void FixedUpdate()
    {
        if (rb.isKinematic) return;

        float bottomY = transform.position.y - objectHeight * 0.5f;
        Vector3 samplePos = new Vector3(transform.position.x, bottomY, transform.position.z);
        WaterVolume water;
        float depth;
        if (!WaterVolume.TryGetDeepestWaterAt(samplePos, out depth, out _, out water))
        {
            water = WaterVolume.ActiveWater;
            if (water == null) return;
            depth = water.GetSubmergedDepth(samplePos);
        }

        if (depth > 0f)
        {
            if (!wasInWater)
            {
                wasInWater = true;
                if (rb.linearVelocity.y < -1.5f)
                    water.SpawnSplash(transform.position);
            }

            // Tỷ lệ thể tích chìm từ 0 -> 1
            float submergedRatio = Mathf.Clamp01(depth / Mathf.Max(0.05f, objectHeight));
            float upwardForce = Physics.gravity.magnitude * rb.mass * buoyancyMultiplier * submergedRatio;

            rb.AddForce(Vector3.up * upwardForce, ForceMode.Force);
            SetDamping(waterDrag, waterAngularDrag);
        }
        else if (wasInWater)
        {
            wasInWater = false;
            SetDamping(defaultDrag, defaultAngularDrag);
        }
    }

    private void SetDamping(float linear, float angular)
    {
#if UNITY_6000_0_OR_NEWER
        rb.linearDamping = linear;
        rb.angularDamping = angular;
#else
        rb.drag = linear;
        rb.angularDrag = angular;
#endif
    }
}