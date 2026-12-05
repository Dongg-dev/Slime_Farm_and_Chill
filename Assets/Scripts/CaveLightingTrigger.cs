using UnityEngine;

[RequireComponent(typeof(BoxCollider))]
public class CaveLightingTrigger : MonoBehaviour
{
    [Header("Hướng vào Hang Sâu (Local Axis)")]
    [Tooltip("Trục cục bộ chỉ về phía đi sâu vào hang động (mặc định +Z)")]
    public Vector3 localDeepDirection = Vector3.forward;

    [Header("Chống lặp khi Player có nhiều Collider")]
    [Min(0.02f)]
    public float triggerCooldown = 0.15f;

    private float lastTriggerTime = -10f;

    void Reset()
    {
        BoxCollider box = GetComponent<BoxCollider>();
        if (box != null)
            box.isTrigger = true;
    }

    void Awake()
    {
        BoxCollider box = GetComponent<BoxCollider>();
        if (box != null && !box.isTrigger)
            box.isTrigger = true;
    }

    void OnTriggerExit(Collider other)
    {
        if (Time.unscaledTime - lastTriggerTime < triggerCooldown)
            return;

        Transform playerRoot = ExtractPlayerRoot(other);
        if (playerRoot == null)
            return;

        Vector3 worldDeepDir = transform.TransformDirection(localDeepDirection);
        if (worldDeepDir.sqrMagnitude < 0.0001f)
            worldDeepDir = transform.forward;
        worldDeepDir.Normalize();

        float side = Vector3.Dot(playerRoot.position - transform.position, worldDeepDir);
        CaveAtmosphereManager atmosphere = CaveAtmosphereManager.EnsureInstance();
        if (atmosphere == null)
            return;

        lastTriggerTime = Time.unscaledTime;

        if (side > 0f)
        {
            if (!atmosphere.IsInCave)
                atmosphere.EnterCave();
        }
        else
        {
            if (atmosphere.IsInCave)
                atmosphere.ExitCave();
        }
    }

    private Transform ExtractPlayerRoot(Collider other)
    {
        if (other == null)
            return null;

        ThirdPersonMovement movement = other.GetComponentInParent<ThirdPersonMovement>();
        if (movement != null)
            return movement.transform;

        PlayerStats stats = other.GetComponentInParent<PlayerStats>();
        if (stats != null)
            return stats.transform;

        if (other.CompareTag("Player"))
            return other.transform;

        return null;
    }

    void OnDrawGizmosSelected()
    {
        BoxCollider box = GetComponent<BoxCollider>();
        if (box != null)
        {
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.color = new Color(1f, 0.72f, 0.18f, 0.35f);
            Gizmos.DrawCube(box.center, box.size);
            Gizmos.color = new Color(1f, 0.8f, 0.2f, 0.95f);
            Gizmos.DrawWireCube(box.center, box.size);
        }

        Gizmos.matrix = Matrix4x4.identity;
        Vector3 dir = transform.TransformDirection(localDeepDirection).normalized;
        Gizmos.color = Color.cyan;
        Gizmos.DrawLine(transform.position, transform.position + dir * 2.5f);
        Gizmos.DrawSphere(transform.position + dir * 2.5f, 0.2f);
    }
}
