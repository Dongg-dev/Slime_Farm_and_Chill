using System.Collections.Generic;
using UnityEngine;

public class ModularTrellis : MonoBehaviour
{
    public static readonly List<ModularTrellis> ActiveTrellises = new List<ModularTrellis>();

    [Header("Cấu hình Lưới Giàn Liên Kết")]
    [Tooltip("Khoảng cách tâm giữa 2 ô SoilPlot kề nhau (để <= 0 sẽ tự lấy gridSize của PlayerFarming)")]
    public float plotSpacing = 1.5f;
    [Min(0.1f)]
    public float neighborSearchTolerance = 0.45f;

    [Header("4 Cột Góc (Mỗi cột có BoxCollider riêng)")]
    public GameObject postNW;
    public GameObject postNE;
    public GameObject postSW;
    public GameObject postSE;

    [Header("4 Cầu Nối Mái Vòm & Dây Leo Sang Ô Bên Cạnh")]
    public GameObject bridgeN;
    public GameObject bridgeS;
    public GameObject bridgeE;
    public GameObject bridgeW;

    [Header("4 Viền Gỗ Rìa Ngoài Trên Cao")]
    public GameObject edgeTrimN;
    public GameObject edgeTrimS;
    public GameObject edgeTrimE;
    public GameObject edgeTrimW;

    [Header("Lớp Dây Leo Bám Giàn Theo Giai Đoạn")]
    public GameObject vineStage0Root;
    public GameObject postVineNW;
    public GameObject postVineNE;
    public GameObject postVineSW;
    public GameObject postVineSE;
    public GameObject vineStage1RunnersRoot;
    public GameObject vineCanopyCenterRoot;
    public GameObject vineBridgeN;
    public GameObject vineBridgeS;
    public GameObject vineBridgeE;
    public GameObject vineBridgeW;

    private bool hasNorth;
    private bool hasSouth;
    private bool hasEast;
    private bool hasWest;

    private bool vineIsPlanted;
    private int vineStage;
    private int vineMaxStage = 2;

    void OnEnable()
    {
        if (!ActiveTrellises.Contains(this))
            ActiveTrellises.Add(this);
    }

    void Start()
    {
        RefreshConnections(true);
    }

    void OnDisable()
    {
        ActiveTrellises.Remove(this);
    }

    void OnDestroy()
    {
        Vector3 myPos = transform.position;
        float spacing = ResolvePlotSpacing();
        ActiveTrellises.Remove(this);

        // Cập nhật lại 4 hàng xóm ngay sau khi tháo/phá giàn này
        FindNeighborAt(myPos, myPos + Vector3.forward * spacing)?.RefreshConnections(false);
        FindNeighborAt(myPos, myPos - Vector3.forward * spacing)?.RefreshConnections(false);
        FindNeighborAt(myPos, myPos + Vector3.right * spacing)?.RefreshConnections(false);
        FindNeighborAt(myPos, myPos - Vector3.right * spacing)?.RefreshConnections(false);
    }

    public void RefreshConnections(bool propagateToNeighbors = true)
    {
        float spacing = ResolvePlotSpacing();
        Vector3 myPos = transform.position;

        ModularTrellis nNeighbor = FindNeighborAt(myPos, myPos + Vector3.forward * spacing);
        ModularTrellis sNeighbor = FindNeighborAt(myPos, myPos - Vector3.forward * spacing);
        ModularTrellis eNeighbor = FindNeighborAt(myPos, myPos + Vector3.right * spacing);
        ModularTrellis wNeighbor = FindNeighborAt(myPos, myPos - Vector3.right * spacing);

        hasNorth = nNeighbor != null;
        hasSouth = sNeighbor != null;
        hasEast = eNeighbor != null;
        hasWest = wNeighbor != null;

        // 1. Bật cầu nối hướng có giàn kề bên, tắt viền rìa ở hướng đã nối
        SetPartActive(bridgeN, hasNorth);
        SetPartActive(edgeTrimN, !hasNorth);

        SetPartActive(bridgeS, hasSouth);
        SetPartActive(edgeTrimS, !hasSouth);

        SetPartActive(bridgeE, hasEast);
        SetPartActive(edgeTrimE, !hasEast);

        SetPartActive(bridgeW, hasWest);
        SetPartActive(edgeTrimW, !hasWest);

        // 2. Tự động ẩn cột giữa để mở rộng không gian đi chui bên dưới
        bool showNW = !(hasNorth && hasWest);
        bool showNE = !(hasNorth && hasEast);
        bool showSW = !(hasSouth && hasWest);
        bool showSE = !(hasSouth && hasEast);

        SetPartActive(postNW, showNW);
        SetPartActive(postNE, showNE);
        SetPartActive(postSW, showSW);
        SetPartActive(postSE, showSE);

        ApplyVineVisuals();

        if (propagateToNeighbors)
        {
            if (nNeighbor != null) nNeighbor.RefreshConnections(false);
            if (sNeighbor != null) sNeighbor.RefreshConnections(false);
            if (eNeighbor != null) eNeighbor.RefreshConnections(false);
            if (wNeighbor != null) wNeighbor.RefreshConnections(false);
        }
    }

    public void SetVineGrowthState(bool isPlanted, int currentStage, int maxStage)
    {
        vineIsPlanted = isPlanted;
        vineStage = currentStage;
        vineMaxStage = Mathf.Max(1, maxStage);
        ApplyVineVisuals();
    }

    private void ApplyVineVisuals()
    {
        bool showStage0 = vineIsPlanted && vineStage == 0;
        bool showClimbingStems = vineIsPlanted && vineStage >= 1;
        bool showFullCanopy = vineIsPlanted && vineStage >= vineMaxStage;

        SetPartActive(vineStage0Root, showStage0);
        SetPartActive(vineStage1RunnersRoot, showClimbingStems);

        bool postNwOn = postNW == null || postNW.activeSelf;
        bool postNeOn = postNE == null || postNE.activeSelf;
        bool postSwOn = postSW == null || postSW.activeSelf;
        bool postSeOn = postSE == null || postSE.activeSelf;

        SetPartActive(postVineNW, showClimbingStems && postNwOn);
        SetPartActive(postVineNE, showClimbingStems && postNeOn);
        SetPartActive(postVineSW, showClimbingStems && postSwOn);
        SetPartActive(postVineSE, showClimbingStems && postSeOn);

        // Phủ kín mái vòm trung tâm và nối liền tán lá trên các bridge đang kích hoạt
        SetPartActive(vineCanopyCenterRoot, showFullCanopy);
        SetPartActive(vineBridgeN, showFullCanopy && hasNorth);
        SetPartActive(vineBridgeS, showFullCanopy && hasSouth);
        SetPartActive(vineBridgeE, showFullCanopy && hasEast);
        SetPartActive(vineBridgeW, showFullCanopy && hasWest);
    }

    private float ResolvePlotSpacing()
    {
        if (plotSpacing > 0.5f)
            return plotSpacing;

        PlayerFarming pf = FindAnyObjectByType<PlayerFarming>();
        if (pf != null && pf.gridSize > 0.5f)
        {
            plotSpacing = pf.gridSize;
            return plotSpacing;
        }

        return 1.5f;
    }

    private ModularTrellis FindNeighborAt(Vector3 originPos, Vector3 expectedPos)
    {
        ModularTrellis best = null;
        float maxDistSq = neighborSearchTolerance * neighborSearchTolerance;
        float bestDistSq = maxDistSq;

        for (int i = 0; i < ActiveTrellises.Count; i++)
        {
            ModularTrellis candidate = ActiveTrellises[i];
            if (candidate == null || candidate == this || !candidate.isActiveAndEnabled)
                continue;

            Vector3 cPos = candidate.transform.position;
            float dx = cPos.x - expectedPos.x;
            float dz = cPos.z - expectedPos.z;
            float distSqXZ = dx * dx + dz * dz;
            if (distSqXZ <= bestDistSq && Mathf.Abs(cPos.y - originPos.y) <= 1.2f)
            {
                bestDistSq = distSqXZ;
                best = candidate;
            }
        }

        return best;
    }

    private static void SetPartActive(GameObject go, bool active)
    {
        if (go != null && go.activeSelf != active)
            go.SetActive(active);
    }
}
