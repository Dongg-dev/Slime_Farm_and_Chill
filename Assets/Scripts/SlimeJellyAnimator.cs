using UnityEngine;

/// <summary>
/// Drives soft spring-damper jelly inertia & hit-jiggle on Slime meshes using MaterialPropertyBlock
/// (zero runtime material allocations; works seamlessly with Custom/AnimeSlimeJellyURP).
/// </summary>
public class SlimeJellyAnimator : MonoBehaviour
{
    [Header("Phản hồi quán tính dẻo (Spring Jelly)")]
    [Range(0f, 1f)]
    public float inertiaTiltScale = 0.14f;
    [Range(1f, 25f)]
    public float springStiffness = 14f;
    [Range(0.5f, 12f)]
    public float springDamping = 4.2f;
    [Range(0.2f, 4f)]
    public float impactDecaySpeed = 2.1f;

    private static readonly int JiggleVelocityId = Shader.PropertyToID("_JiggleVelocity");
    private static readonly int ImpactAmountId = Shader.PropertyToID("_ImpactAmount");

    private Renderer[] slimeRenderers;
    private MaterialPropertyBlock propBlock;
    private EnemyHealth enemyHealth;

    private Vector3 lastPos;
    private Vector3 jiggleOffset;
    private Vector3 jiggleVel;
    private float impactAmount;

    void Awake()
    {
        propBlock = new MaterialPropertyBlock();
        slimeRenderers = GetComponentsInChildren<Renderer>(true);
        enemyHealth = GetComponent<EnemyHealth>();
        lastPos = transform.position;
    }

    void OnEnable()
    {
        lastPos = transform.position;
        if (enemyHealth == null) enemyHealth = GetComponent<EnemyHealth>();
        if (enemyHealth != null)
            enemyHealth.OnDamaged += HandleDamaged;
    }

    void OnDisable()
    {
        if (enemyHealth != null)
            enemyHealth.OnDamaged -= HandleDamaged;
    }

    public void TriggerImpact(float strength = 0.85f)
    {
        impactAmount = Mathf.Clamp01(Mathf.Max(impactAmount, strength));
    }

    private void HandleDamaged(Transform attacker)
    {
        TriggerImpact(1.0f);
        if (attacker != null)
        {
            Vector3 push = (transform.position - attacker.position);
            push.y = 0f;
            if (push.sqrMagnitude > 0.001f)
                jiggleVel += push.normalized * 1.4f;
        }
    }

    void LateUpdate()
    {
        float dt = Mathf.Clamp(Time.deltaTime, 0.0001f, 0.05f);
        Vector3 curPos = transform.position;
        Vector3 worldVel = (curPos - lastPos) / dt;
        lastPos = curPos;

        // Top of slime lags slightly behind movement direction for juicy anime squish
        Vector3 targetLag = Vector3.ClampMagnitude(-worldVel * inertiaTiltScale, 0.30f);
        targetLag.y = Mathf.Clamp(-worldVel.y * inertiaTiltScale * 0.6f, -0.18f, 0.18f);

        Vector3 force = (targetLag - jiggleOffset) * springStiffness - jiggleVel * springDamping;
        jiggleVel += force * dt;
        jiggleOffset += jiggleVel * dt;

        if (impactAmount > 0.001f)
            impactAmount = Mathf.MoveTowards(impactAmount, 0f, impactDecaySpeed * dt);

        if (slimeRenderers == null || slimeRenderers.Length == 0) return;

        Vector4 velVec = new Vector4(jiggleOffset.x, jiggleOffset.y, jiggleOffset.z, 0f);
        for (int i = 0; i < slimeRenderers.Length; i++)
        {
            Renderer r = slimeRenderers[i];
            if (r == null) continue;
            r.GetPropertyBlock(propBlock);
            propBlock.SetVector(JiggleVelocityId, velVec);
            propBlock.SetFloat(ImpactAmountId, impactAmount);
            r.SetPropertyBlock(propBlock);
        }
    }
}
