using System.Collections.Generic;
using UnityEngine;

public enum BuildSocketType
{
    WallEdge,
    RoofTop,
    FloorEdge
}

public class BuildSocket : MonoBehaviour
{
    public static readonly List<BuildSocket> ActiveSockets = new List<BuildSocket>();

    [Header("Cấu hình Điểm Bắt Dính (BuildSocket)")]
    public BuildSocketType socketType = BuildSocketType.WallEdge;

    void OnEnable()
    {
        if (!ActiveSockets.Contains(this))
            ActiveSockets.Add(this);
    }

    void OnDisable()
    {
        ActiveSockets.Remove(this);
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = socketType == BuildSocketType.RoofTop ? Color.yellow : Color.cyan;
        Gizmos.DrawSphere(transform.position, 0.09f);
        Gizmos.DrawLine(transform.position, transform.position + transform.forward * 0.4f);
    }
}
