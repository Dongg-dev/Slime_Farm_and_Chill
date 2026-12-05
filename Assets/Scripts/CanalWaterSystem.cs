using System.Collections.Generic;
using UnityEngine;

public class CanalWaterSystem : MonoBehaviour
{
    public static CanalWaterSystem Instance { get; private set; }

    [Header("Tham chiếu hệ thống")]
    public Terrain terrain;
    [Tooltip("Kéo đúng Plane của AO TRÊN ĐỒI vào đây")]
    public Transform pondWaterPlane;
    [Tooltip("Kéo Material Mat_WaterShader vào đây")]
    public Material waterMaterial;

    [Header("Cài đặt Lưới & Vùng mô phỏng")]
    [Tooltip("Kích thước mỗi ô lưới chất lỏng (0.45 - 0.75m)")]
    public float cellSize = 0.5f;
    [Tooltip("Bán kính vùng mô phỏng chất lỏng quanh khu vực ao & mương (m)")]
    public float simulationRadius = 26f;
    [Tooltip("Tỉ lệ lặp UV vân sóng nước (0.15 - 0.25)")]
    public float uvScale = 0.2f;

    [Header("Thông số vật lý Fluid & Tự rút cạn")]
    [Tooltip("Tốc độ dòng chảy (càng cao nước tràn càng nhanh)")]
    [Range(0.2f, 3.0f)]
    public float flowSpeed = 1.4f;
    [Tooltip("Độ giảm chấn (giúp mặt nước êm, không bị dao động giật)")]
    [Range(0.85f, 0.99f)]
    public float damping = 0.94f;
    [Tooltip("Độ sâu tối thiểu phải đào để nước chảy vào (m)")]
    public float minDigDepth = 0.08f;
    [Tooltip("Độ sâu nước tiêu chuẩn trong lòng mương (m)")]
    public float canalWaterDepth = 0.22f;
    [Tooltip("Chiều dài dòng chảy mương tối đa tính từ mép ao (m)")]
    public float maxCanalLength = 18f;
    [Tooltip("Tốc độ nước tự rút cạn khi bị đắp đập chặn nguồn hoặc cắt đứt (m/giây)")]
    public float drainRate = 0.35f;
    [Tooltip("Độ sâu tối thiểu để hiển thị mặt nước (m)")]
    public float minRenderDepth = 0.025f;

    [Header("Sóng 3D trên mặt nước")]
    public float waveAmplitude = 0.025f;
    public float waveFrequency = 2.6f;
    public float waveSpeed = 2.2f;

    [Header("Hiệu ứng giọt nước 3D (Droplets)")]
    [Tooltip("(Tùy chọn) Kéo ParticleSystem giọt nước vào đây; nếu trống code sẽ tự tạo")]
    public ParticleSystem dropletSystem;
    public int dropletsPerDig = 24;
    [Tooltip("Bán kính quanh vùng nước để cho phép bắn giọt nước khi đào/lấp")]
    public float dropletWaterCheckRadius = 1.6f;

    private class FluidCell
    {
        public Vector2Int coord;
        public float groundY;
        public float depth;         // Độ sâu cột nước (m)
        public float targetDepth;   // Độ sâu mục tiêu theo dòng chảy hiện tại
        public float distFromPond;
        public bool isSource;       // Nguồn nước vĩnh cửu (lòng ao gốc)
        public bool isFedBySource;  // Đang được nối thông với nguồn ao hay đã bị chặn đập
        public float sourceSurfaceY;

        // Lưu lượng chảy ra 4 hướng (Right, Left, Forward, Back)
        public float fluxR, fluxL, fluxF, fluxB;
        public Vector2 velocity;    // Vector vận tốc dòng chảy truyền vào Shader
    }

    private readonly Dictionary<Vector2Int, FluidCell> grid = new Dictionary<Vector2Int, FluidCell>();
    private readonly Dictionary<Vector2Int, float> initialHeights = new Dictionary<Vector2Int, float>();
    private readonly List<FluidCell> activeCells = new List<FluidCell>();

    private float initialPondY;
    private int waterLayerIndex;
    private Mesh waterMesh;
    private float meshRebuildTimer = 0f;
    private bool isDirty = false;

    private static readonly Vector2Int[] FlowDirs =
    {
        new Vector2Int(1, 0),  new Vector2Int(-1, 0),
        new Vector2Int(0, 1),  new Vector2Int(0, -1),
        new Vector2Int(1, 1),  new Vector2Int(1, -1),
        new Vector2Int(-1, 1), new Vector2Int(-1, -1)
    };

    void Awake()
    {
        Instance = this;
        int layer = LayerMask.NameToLayer("Water");
        waterLayerIndex = layer >= 0 ? layer : 0;
    }

    void Start()
    {
        if (terrain == null) terrain = Terrain.activeTerrain;
        SetupWaterMeshObject();
        InitializeFluidDomain();
        RecalculateFlowConnectivity();
        RebuildWaterMesh();
    }

    private void EnsureDropletSystem()
    {
        if (dropletSystem != null) return;

        GameObject go = new GameObject("WaterDropletEmitter");
        go.transform.SetParent(transform, false);
        dropletSystem = go.AddComponent<ParticleSystem>();

        var main = dropletSystem.main;
        main.loop = false;
        main.playOnAwake = false;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.9f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(1.8f, 4.5f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.13f);
        main.gravityModifier = 1.2f;
        main.startColor = new Color(0.55f, 0.88f, 1f, 0.85f);
        main.simulationSpace = ParticleSystemSimulationSpace.World;

        var emission = dropletSystem.emission;
        emission.rateOverTime = 0f;

        var shape = dropletSystem.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.35f;

        var renderer = dropletSystem.GetComponent<ParticleSystemRenderer>();
        Material dropMat = new Material(Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default"));
        dropMat.color = new Color(0.6f, 0.9f, 1f, 0.85f);
        renderer.sharedMaterial = dropMat;
    }

    public void EmitDropletsAt(Vector3 worldPos, int count = 20)
    {
        EnsureDropletSystem();
        if (dropletSystem == null) return;

        float groundY = terrain != null ? terrain.SampleHeight(worldPos) + terrain.transform.position.y : worldPos.y;
        dropletSystem.transform.position = new Vector3(worldPos.x, groundY + 0.15f, worldPos.z);
        dropletSystem.Emit(count);
    }

    private void SetupWaterMeshObject()
    {
        GameObject meshObj = new GameObject("FluidWaterSurface");
        meshObj.layer = waterLayerIndex;
        meshObj.transform.SetParent(transform, false);
        meshObj.transform.position = Vector3.zero;

        MeshFilter mf = meshObj.AddComponent<MeshFilter>();
        MeshRenderer mr = meshObj.AddComponent<MeshRenderer>();
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        // Không gắn MeshCollider rắn để mặt nước không làm sàn đứng cứng chặn nhân vật
        if (waterMaterial != null)
            mr.sharedMaterial = waterMaterial;

        waterMesh = new Mesh { name = "FluidWaterMesh" };
        waterMesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        mf.sharedMesh = waterMesh;
    }

    public void InitializeFluidDomain()
    {
        if (terrain == null || pondWaterPlane == null) return;

        initialPondY = pondWaterPlane.position.y;
        Bounds b = GetPondBounds();

        if (pondWaterPlane.TryGetComponent<Renderer>(out Renderer pondRenderer))
            pondRenderer.enabled = false;
        if (pondWaterPlane.TryGetComponent<Collider>(out Collider pondCollider))
            pondCollider.enabled = false;

        Vector2Int centerCoord = WorldToCoord(b.center);
        int range = Mathf.CeilToInt(simulationRadius / cellSize);

        for (int x = centerCoord.x - range; x <= centerCoord.x + range; x++)
        {
            for (int z = centerCoord.y - range; z <= centerCoord.y + range; z++)
            {
                Vector2Int c = new Vector2Int(x, z);
                Vector3 wPos = CoordToWorld(c);
                float gY = GetGroundHeight(wPos);
                initialHeights[c] = gY;

                FluidCell cell = new FluidCell
                {
                    coord = c,
                    groundY = gY,
                    depth = 0f,
                    targetDepth = 0f,
                    distFromPond = 0f
                };

                bool insidePondPlane = wPos.x >= b.min.x && wPos.x <= b.max.x &&
                                       wPos.z >= b.min.z && wPos.z <= b.max.z;

                if (insidePondPlane && gY < initialPondY - 0.04f)
                {
                    cell.isSource = true;
                    cell.isFedBySource = true;
                    cell.sourceSurfaceY = initialPondY;
                    cell.targetDepth = Mathf.Max(0f, initialPondY - gY);
                    cell.depth = cell.targetDepth;
                }

                grid[c] = cell;
                activeCells.Add(cell);
            }
        }
    }

    public void RefreshTerrainHeightsAround(Vector3 worldPos, float radius)
    {
        if (terrain == null) return;

        Vector2Int center = WorldToCoord(worldPos);
        int range = Mathf.CeilToInt((radius + cellSize * 2f) / cellSize);

        for (int x = center.x - range; x <= center.x + range; x++)
        {
            for (int z = center.y - range; z <= center.y + range; z++)
            {
                Vector2Int c = new Vector2Int(x, z);
                if (!initialHeights.ContainsKey(c))
                    initialHeights[c] = GetGroundHeight(CoordToWorld(c));

                if (grid.TryGetValue(c, out FluidCell cell))
                {
                    float oldGround = cell.groundY;
                    float newGround = GetGroundHeight(CoordToWorld(c));
                    cell.groundY = newGround;

                    if (newGround > oldGround && cell.depth > 0f && !cell.isSource)
                    {
                        float displaced = Mathf.Min(cell.depth, (newGround - oldGround) * 0.5f);
                        cell.depth = Mathf.Max(0f, cell.depth - displaced);
                        DistributeDisplacedWater(c, displaced);
                    }
                }
            }
        }

        RecalculateFlowConnectivity();
        isDirty = true;
    }

    private void RecalculateFlowConnectivity()
    {
        Queue<FluidCell> queue = new Queue<FluidCell>();

        for (int i = 0; i < activeCells.Count; i++)
        {
            FluidCell c = activeCells[i];
            c.isFedBySource = false;
            c.targetDepth = 0f;
            c.distFromPond = float.MaxValue;

            if (c.isSource && initialPondY > c.groundY + 0.03f)
            {
                c.isFedBySource = true;
                c.distFromPond = 0f;
                c.sourceSurfaceY = initialPondY;
                c.targetDepth = initialPondY - c.groundY;
                queue.Enqueue(c);
            }
        }

        while (queue.Count > 0)
        {
            FluidCell curr = queue.Dequeue();
            float currSurfaceY = curr.groundY + curr.targetDepth;

            for (int i = 0; i < FlowDirs.Length; i++)
            {
                Vector2Int nextCoord = curr.coord + FlowDirs[i];
                if (!grid.TryGetValue(nextCoord, out FluidCell nextCell)) continue;
                if (nextCell.isSource) continue;

                float stepDist = (FlowDirs[i].x != 0 && FlowDirs[i].y != 0) ? cellSize * 1.414f : cellSize;
                float nextDist = curr.distFromPond + stepDist;
                if (nextDist > maxCanalLength) continue;

                float origY = initialHeights.TryGetValue(nextCoord, out float savedY) ? savedY : nextCell.groundY;
                if (origY - nextCell.groundY < minDigDepth) continue;
                if (nextCell.groundY >= currSurfaceY - 0.02f) continue;

                float taper = Mathf.Clamp01(1f - (nextDist / maxCanalLength) * 0.5f);
                float desiredDepth = canalWaterDepth * taper;
                float flowSurfaceY = Mathf.Min(currSurfaceY - 0.008f, nextCell.groundY + desiredDepth);
                float computedDepth = Mathf.Max(0f, flowSurfaceY - nextCell.groundY);

                if (computedDepth < minRenderDepth) continue;

                if (!nextCell.isFedBySource || computedDepth > nextCell.targetDepth + 0.005f)
                {
                    nextCell.isFedBySource = true;
                    nextCell.distFromPond = nextDist;
                    nextCell.targetDepth = computedDepth;
                    queue.Enqueue(nextCell);
                }
            }
        }
    }

    public void RecordOriginalHeightsAround(Vector3 worldPos, float radius)
    {
        if (terrain == null) return;
        Vector2Int center = WorldToCoord(worldPos);
        int range = Mathf.CeilToInt((radius + cellSize * 2f) / cellSize);

        for (int x = center.x - range; x <= center.x + range; x++)
        {
            for (int z = center.y - range; z <= center.y + range; z++)
            {
                Vector2Int c = new Vector2Int(x, z);
                if (!initialHeights.ContainsKey(c))
                    initialHeights[c] = GetGroundHeight(CoordToWorld(c));
            }
        }
    }

    public void SimulateAround(Vector3 centerWorldPos)
    {
        float rad = Terrain.activeTerrain != null && Terrain.activeTerrain.TryGetComponent<TerrainInteraction>(out var ti)
            ? ti.flattenRadius
            : 2.5f;

        RefreshTerrainHeightsAround(centerWorldPos, rad);

        if (IsNearAnyWater(centerWorldPos, dropletWaterCheckRadius))
        {
            EmitDropletsAt(centerWorldPos, dropletsPerDig);
        }
    }

    public bool IsNearAnyWater(Vector3 worldPos, float maxDist = 1.6f)
    {
        for (int i = 0; i < activeCells.Count; i++)
        {
            FluidCell c = activeCells[i];
            if (c.depth < minRenderDepth) continue;

            Vector3 w = CoordToWorld(c.coord);
            float horizDist = Vector2.Distance(new Vector2(worldPos.x, worldPos.z), new Vector2(w.x, w.z));
            float surfaceY = c.groundY + c.depth;

            if (horizDist <= maxDist && Mathf.Abs(surfaceY - worldPos.y) <= 1.0f)
                return true;
        }

        if (pondWaterPlane != null)
        {
            Bounds b = GetPondBounds();
            float clampedX = Mathf.Clamp(worldPos.x, b.min.x, b.max.x);
            float clampedZ = Mathf.Clamp(worldPos.z, b.min.z, b.max.z);
            float distToPondXZ = Vector2.Distance(new Vector2(worldPos.x, worldPos.z), new Vector2(clampedX, clampedZ));
            if (distToPondXZ <= maxDist && Mathf.Abs(pondWaterPlane.position.y - worldPos.y) <= 1.2f)
                return true;
        }

        return false;
    }

    public bool TryGetWaterSurfaceYAt(Vector3 worldPos, out float surfaceY)
    {
        surfaceY = 0f;
        Vector2Int c = WorldToCoord(worldPos);
        if (grid.TryGetValue(c, out FluidCell cell) && cell.depth >= 0.03f)
        {
            surfaceY = cell.groundY + cell.depth;
            return true;
        }
        return false;
    }

    void FixedUpdate()
    {
        if (activeCells.Count == 0) return;

        float dt = Time.fixedDeltaTime / 3f;
        for (int step = 0; step < 3; step++)
        {
            StepFluidSimulation(dt);
        }

        meshRebuildTimer += Time.fixedDeltaTime;
        if (isDirty || meshRebuildTimer >= 0.045f)
        {
            meshRebuildTimer = 0f;
            isDirty = false;
            RebuildWaterMesh();
        }
    }

    private void StepFluidSimulation(float dt)
    {
        float crossSectionArea = cellSize * 0.6f;
        float g = 9.81f * flowSpeed;
        float cellArea = cellSize * cellSize;

        for (int i = 0; i < activeCells.Count; i++)
        {
            FluidCell c = activeCells[i];

            if (c.isSource)
            {
                c.depth = Mathf.Max(0f, c.sourceSurfaceY - c.groundY);
            }

            if (c.depth <= 0.0001f)
            {
                c.fluxR = c.fluxL = c.fluxF = c.fluxB = 0f;
                continue;
            }

            float totalH = c.groundY + c.depth;

            c.fluxR = ComputeOutflow(c.fluxR, totalH, c.coord + Vector2Int.right, dt, crossSectionArea, g);
            c.fluxL = ComputeOutflow(c.fluxL, totalH, c.coord + Vector2Int.left, dt, crossSectionArea, g);
            c.fluxF = ComputeOutflow(c.fluxF, totalH, c.coord + Vector2Int.up, dt, crossSectionArea, g);
            c.fluxB = ComputeOutflow(c.fluxB, totalH, c.coord + Vector2Int.down, dt, crossSectionArea, g);

            float totalOut = (c.fluxR + c.fluxL + c.fluxF + c.fluxB) * dt;
            if (totalOut > c.depth * cellArea)
            {
                float scale = (c.depth * cellArea) / Mathf.Max(0.00001f, totalOut);
                c.fluxR *= scale;
                c.fluxL *= scale;
                c.fluxF *= scale;
                c.fluxB *= scale;
            }
        }

        for (int i = 0; i < activeCells.Count; i++)
        {
            FluidCell c = activeCells[i];
            if (c.isSource)
            {
                c.depth = Mathf.Max(0f, c.sourceSurfaceY - c.groundY);
                continue;
            }

            float inR = GetNeighborFlux(c.coord + Vector2Int.left, 0);
            float inL = GetNeighborFlux(c.coord + Vector2Int.right, 1);
            float inF = GetNeighborFlux(c.coord + Vector2Int.down, 2);
            float inB = GetNeighborFlux(c.coord + Vector2Int.up, 3);

            float netVolume = ((inR + inL + inF + inB) - (c.fluxR + c.fluxL + c.fluxF + c.fluxB)) * dt;
            float prevDepth = c.depth;
            float nextDepth = Mathf.Max(0f, c.depth + netVolume / cellArea);

            if (!c.isFedBySource)
            {
                nextDepth = Mathf.MoveTowards(nextDepth, 0f, drainRate * dt);
            }
            else if (nextDepth > c.targetDepth + 0.01f)
            {
                nextDepth = Mathf.MoveTowards(nextDepth, c.targetDepth, drainRate * dt);
            }
            else if (nextDepth > 0f && nextDepth < 0.08f && netVolume <= 0.00001f)
            {
                nextDepth = Mathf.Max(0f, nextDepth - drainRate * 0.25f * dt);
            }

            c.depth = nextDepth;

            float avgDepth = Mathf.Max(0.05f, (prevDepth + c.depth) * 0.5f);
            float vx = ((inR - c.fluxR) + (c.fluxL - inL)) * 0.5f / (cellSize * avgDepth);
            float vz = ((inF - c.fluxF) + (c.fluxB - inB)) * 0.5f / (cellSize * avgDepth);
            c.velocity = new Vector2(vx, vz);

            if (Mathf.Abs(c.depth - prevDepth) > 0.0005f)
                isDirty = true;
        }
    }

    private float ComputeOutflow(float currentFlux, float currentTotalH, Vector2Int neighborCoord, float dt, float area, float g)
    {
        if (!grid.TryGetValue(neighborCoord, out FluidCell neighbor))
            return 0f;

        float neighborTotalH = neighbor.groundY + neighbor.depth;
        float deltaH = currentTotalH - neighborTotalH;

        return Mathf.Max(0f, currentFlux * damping + dt * area * g * (deltaH / cellSize));
    }

    private float GetNeighborFlux(Vector2Int coord, int dirIndex)
    {
        if (!grid.TryGetValue(coord, out FluidCell n)) return 0f;
        switch (dirIndex)
        {
            case 0: return n.fluxR;
            case 1: return n.fluxL;
            case 2: return n.fluxF;
            default: return n.fluxB;
        }
    }

    private void DistributeDisplacedWater(Vector2Int center, float amount)
    {
        Vector2Int[] dirs = { Vector2Int.right, Vector2Int.left, Vector2Int.up, Vector2Int.down };
        float share = amount / 4f;
        for (int i = 0; i < 4; i++)
        {
            if (grid.TryGetValue(center + dirs[i], out FluidCell n) && !n.isSource)
                n.depth += share;
        }
    }

    private void RebuildWaterMesh()
    {
        if (waterMesh == null) return;

        List<Vector3> vertices = new List<Vector3>();
        List<Vector2> uvs = new List<Vector2>();
        List<Vector2> flowUVs = new List<Vector2>();
        List<int> triangles = new List<int>();

        float half = cellSize * 0.5f;
        float t = Time.time * waveSpeed;

        for (int i = 0; i < activeCells.Count; i++)
        {
            FluidCell cell = activeCells[i];
            if (cell.depth < minRenderDepth) continue;

            Vector3 c = CoordToWorld(cell.coord);
            float amp = cell.isSource ? waveAmplitude * 0.65f : waveAmplitude * 1.35f;

            Vector3 pBL = MakeWaveVertex(c.x - half, c.z - half, cell, t, amp);
            Vector3 pTL = MakeWaveVertex(c.x - half, c.z + half, cell, t, amp);
            Vector3 pTR = MakeWaveVertex(c.x + half, c.z + half, cell, t, amp);
            Vector3 pBR = MakeWaveVertex(c.x + half, c.z - half, cell, t, amp);

            int baseIdx = vertices.Count;

            vertices.Add(pBL);
            vertices.Add(pTL);
            vertices.Add(pTR);
            vertices.Add(pBR);

            uvs.Add(new Vector2(pBL.x * uvScale, pBL.z * uvScale));
            uvs.Add(new Vector2(pTL.x * uvScale, pTL.z * uvScale));
            uvs.Add(new Vector2(pTR.x * uvScale, pTR.z * uvScale));
            uvs.Add(new Vector2(pBR.x * uvScale, pBR.z * uvScale));

            for (int v = 0; v < 4; v++)
                flowUVs.Add(cell.velocity);

            triangles.Add(baseIdx + 0);
            triangles.Add(baseIdx + 1);
            triangles.Add(baseIdx + 2);

            triangles.Add(baseIdx + 0);
            triangles.Add(baseIdx + 2);
            triangles.Add(baseIdx + 3);
        }

        waterMesh.Clear();
        if (vertices.Count > 0)
        {
            waterMesh.SetVertices(vertices);
            waterMesh.SetUVs(0, uvs);
            waterMesh.SetUVs(1, flowUVs);
            waterMesh.SetTriangles(triangles, 0);
            waterMesh.RecalculateNormals();
            waterMesh.RecalculateBounds();
        }
    }

    private Vector3 MakeWaveVertex(float wx, float wz, FluidCell cell, float t, float amp)
    {
        float baseY = GetSmoothCornerY(cell.coord, wx, wz, cell.groundY + cell.depth);
        float w1 = Mathf.Sin(wx * waveFrequency + t) * Mathf.Cos(wz * waveFrequency * 0.85f + t * 0.7f);
        float w2 = Mathf.Sin((wx + wz) * waveFrequency * 1.5f - t * 1.2f) * 0.35f;
        return new Vector3(wx, baseY + (w1 + w2) * amp, wz);
    }

    private float GetSmoothCornerY(Vector2Int coord, float wx, float wz, float fallbackY)
    {
        float sum = fallbackY;
        int count = 1;

        int dx = wx < coord.x * cellSize ? -1 : 1;
        int dz = wz < coord.y * cellSize ? -1 : 1;

        Vector2Int[] neighbors =
        {
            new Vector2Int(coord.x + dx, coord.y),
            new Vector2Int(coord.x, coord.y + dz),
            new Vector2Int(coord.x + dx, coord.y + dz)
        };

        for (int i = 0; i < neighbors.Length; i++)
        {
            if (grid.TryGetValue(neighbors[i], out FluidCell n) && n.depth >= minRenderDepth)
            {
                sum += (n.groundY + n.depth);
                count++;
            }
        }

        float avgY = sum / count;
        if (count < 4)
            avgY -= 0.02f;

        return avgY;
    }

    private Bounds GetPondBounds()
    {
        if (pondWaterPlane.TryGetComponent<Renderer>(out Renderer r))
            return r.bounds;
        if (pondWaterPlane.TryGetComponent<Collider>(out Collider c))
            return c.bounds;
        return new Bounds(pondWaterPlane.position, new Vector3(10f, 1f, 10f));
    }

    private Vector2Int WorldToCoord(Vector3 worldPos)
    {
        return new Vector2Int(
            Mathf.RoundToInt(worldPos.x / cellSize),
            Mathf.RoundToInt(worldPos.z / cellSize)
        );
    }

    private Vector3 CoordToWorld(Vector2Int coord)
    {
        return new Vector3(coord.x * cellSize, 0f, coord.y * cellSize);
    }

    private float GetGroundHeight(Vector3 worldPos)
    {
        return terrain.SampleHeight(worldPos) + terrain.transform.position.y;
    }
}