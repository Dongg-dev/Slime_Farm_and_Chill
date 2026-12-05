using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class TreeTypeConfig
{
    public string treeName;         // Tên dễ nhớ trong Inspector (VD: Cây Sồi, Cây Thông)
    public GameObject treePrefab;   // Kéo đúng file Prefab cây đang dùng trong Paint Trees
    public int hitsToChop = 3;      // Số nhát chặt để đổ loại cây này
    public GameObject woodLogPrefab;// Prefab khúc gỗ rơi ra tương ứng
    public int woodDropAmount = 3;  // Số khúc gỗ rơi ra
}

public class TerrainInteraction : MonoBehaviour
{
    public Terrain terrain;

    [Header("Cài đặt Xẻng (San phẳng đất)")]
    public float flattenRadius = 2.5f;
    [Range(0.1f, 1f)]
    public float flattenStrength = 0.4f;
    [Header("Cài đặt Sơn Đất Cày (Kiểu Valheim)")]
    [Tooltip("Số thứ tự (Index) của Layer trong Paint Texture, đếm từ 0")]
    public int grassLayerIndex = 0;
    public int drySoilLayerIndex = 2;
    public int wetSoilLayerIndex = 3;
    public float soilPaintRadius = 1.05f;

    [Header("Cài đặt Rìu (Nhiều loại cây & gỗ)")]
    public float treeChopRange = 2.2f;
    public List<TreeTypeConfig> treeConfigs = new List<TreeTypeConfig>();
    public GameObject woodChipVFX;
    public GameObject leafFallVFX;

    [Header("An toàn khi test trong Editor")]
    public bool restoreTerrainOnExit = true;
    [Header("Tái sinh cây trên Terrain")]
    public bool respawnTerrainTrees = true;
    [Min(1f)]
    public float terrainTreeRespawnTime = 60f;

    private TerrainData terrainData;
    private TerrainCollider terrainCollider;
    private List<FallingTree> activeTrees = new List<FallingTree>();
    private readonly List<TerrainTreeRespawnEntry> pendingTerrainTreeRespawns = new List<TerrainTreeRespawnEntry>();
    private float[,] originalHeights;
    private float[,,] originalAlphamaps;
    private TreeInstance[] originalTrees;
    private bool terrainRestored = false;

    private Dictionary<Vector3, int> treeHitCounts = new Dictionary<Vector3, int>();

    void Awake()
    {
        if (terrain == null) terrain = GetComponent<Terrain>();
        if (terrain != null)
        {
            terrainData = terrain.terrainData;
            terrainCollider = terrain.GetComponent<TerrainCollider>();
            if (terrainData != null)
            {
                originalAlphamaps = terrainData.GetAlphamaps(0, 0, terrainData.alphamapWidth, terrainData.alphamapHeight);
                originalHeights = terrainData.GetHeights(0, 0, terrainData.heightmapResolution, terrainData.heightmapResolution);
                originalTrees = (TreeInstance[])terrainData.treeInstances.Clone();
            }
        }
    }

    void OnApplicationQuit()
    {
        RestoreOriginalTerrain();
    }

    void OnDestroy()
    {
        RestoreOriginalTerrain();
    }

    void Update()
    {
        FallingTree.TickTerrainTreeRespawns(pendingTerrainTreeRespawns);
    }

    private void RestoreOriginalTerrain()
    {
        for (int i = pendingTerrainTreeRespawns.Count - 1; i >= 0; i--)
        {
            if (pendingTerrainTreeRespawns[i] != null && pendingTerrainTreeRespawns[i].stumpObject != null)
                Destroy(pendingTerrainTreeRespawns[i].stumpObject);
        }
        pendingTerrainTreeRespawns.Clear();

        if (terrainRestored || !restoreTerrainOnExit || terrainData == null) return;
        terrainRestored = true;
        if (originalAlphamaps != null) terrainData.SetAlphamaps(0, 0, originalAlphamaps);
        if (originalHeights != null) terrainData.SetHeights(0, 0, originalHeights);
        if (originalTrees != null) terrainData.treeInstances = originalTrees;
    }

    // Tìm cấu hình tương ứng với Prefab cây trên Terrain
    private TreeTypeConfig GetTreeConfig(int prototypeIndex)
    {
        if (prototypeIndex < 0 || prototypeIndex >= terrainData.treePrototypes.Length)
            return null;

        GameObject prefab = terrainData.treePrototypes[prototypeIndex].prefab;
        foreach (TreeTypeConfig config in treeConfigs)
        {
            if (config.treePrefab == prefab)
                return config;
        }
        return null;
    }

    // 1. HÀM ĐÀO / SAN PHẲNG ĐỊA HÌNH
    public void FlattenAt(Vector3 worldPos, float targetWorldY)
    {
        Vector3 localPos = worldPos - terrain.transform.position;
        int hmRes = terrainData.heightmapResolution;

        int centerX = Mathf.RoundToInt((localPos.x / terrainData.size.x) * (hmRes - 1));
        int centerZ = Mathf.RoundToInt((localPos.z / terrainData.size.z) * (hmRes - 1));

        int radiusX = Mathf.CeilToInt((flattenRadius / terrainData.size.x) * (hmRes - 1));
        int radiusZ = Mathf.CeilToInt((flattenRadius / terrainData.size.z) * (hmRes - 1));

        int startX = Mathf.Clamp(centerX - radiusX, 0, hmRes - 1);
        int startZ = Mathf.Clamp(centerZ - radiusZ, 0, hmRes - 1);
        int endX = Mathf.Clamp(centerX + radiusX, 0, hmRes - 1);
        int endZ = Mathf.Clamp(centerZ + radiusZ, 0, hmRes - 1);

        int width = endX - startX + 1;
        int height = endZ - startZ + 1;

        float[,] heights = terrainData.GetHeights(startX, startZ, width, height);
        float normalizedTargetY = Mathf.Clamp01((targetWorldY - terrain.transform.position.y) / terrainData.size.y);

        for (int z = 0; z < height; z++)
        {
            for (int x = 0; x < width; x++)
            {
                float dx = (startX + x - centerX) / (float)Mathf.Max(1, radiusX);
                float dz = (startZ + z - centerZ) / (float)Mathf.Max(1, radiusZ);
                float dist = Mathf.Sqrt(dx * dx + dz * dz);

                if (dist <= 1f)
                {
                    float falloff = Mathf.SmoothStep(1f, 0f, dist);
                    heights[z, x] = Mathf.Lerp(heights[z, x], normalizedTargetY, flattenStrength * falloff);
                }
            }
        }
        if (CanalWaterSystem.Instance != null)
            CanalWaterSystem.Instance.RecordOriginalHeightsAround(worldPos, flattenRadius);
        terrainData.SetHeights(startX, startZ, heights);
        if (CanalWaterSystem.Instance != null)
            CanalWaterSystem.Instance.SimulateAround(worldPos);
        Debug.Log("Đã san phẳng địa hình!");
        // Cập nhật dòng chảy nước mương mỗi khi địa hình thay đổi
        if (CanalWaterSystem.Instance != null)
            CanalWaterSystem.Instance.SimulateAround(worldPos); 
    }
    // San phẳng vùng đất trước mặt bằng đúng mặt đất ngay dưới chân Player
    public void FlattenToPlayerGround(Vector3 targetWorldPos, Vector3 playerPos)
    {
        float footGroundY = terrain.SampleHeight(playerPos) + terrain.transform.position.y;
        FlattenAt(targetWorldPos, footGroundY);
    }

    // Đào trũng đất xuống
    public void DigDownAt(Vector3 targetWorldPos, float digDepth = 0.5f)
    {
        float currentGroundY = terrain.SampleHeight(targetWorldPos) + terrain.transform.position.y;
        FlattenAt(targetWorldPos, currentGroundY - digDepth);
    }

    // Lấp / đắp đất cao lên
    public void RaiseUpAt(Vector3 targetWorldPos, float raiseHeight = 0.5f)
    {
        float currentGroundY = terrain.SampleHeight(targetWorldPos) + terrain.transform.position.y;
        FlattenAt(targetWorldPos, currentGroundY + raiseHeight);
    }
    // 2. HÀM CHẶT CÂY THEO TỪNG LOẠI
    public bool TryChopTreeNear(Vector3 worldPos, Vector3 playerPos)
    {
        // 1. Ưu tiên kiểm tra các cây đã được đánh tráo (đang chặt dở) ở gần
        FallingTree closestActive = null;
        float closestActiveDist = treeChopRange;

        for (int i = activeTrees.Count - 1; i >= 0; i--)
        {
            if (activeTrees[i] == null || activeTrees[i].IsFalling)
            {
                activeTrees.RemoveAt(i);
                continue;
            }

            Vector3 pos = activeTrees[i].transform.position;
            float dist = Vector2.Distance(new Vector2(worldPos.x, worldPos.z), new Vector2(pos.x, pos.z));
            if (dist < closestActiveDist)
            {
                closestActiveDist = dist;
                closestActive = activeTrees[i];
            }
        }

        if (closestActive != null)
        {
            closestActive.TakeHit(playerPos);
            return true;
        }

        // 2. Nếu chưa có cây đang chặt dở -> Tìm cây tĩnh trên Terrain để đánh tráo ngay
        TreeInstance[] trees = terrainData.treeInstances;
        int closestIndex = -1;
        float closestDist = treeChopRange;
        Vector3 closestWorldPos = Vector3.zero;
        TreeTypeConfig matchedConfig = null;

        for (int i = 0; i < trees.Length; i++)
        {
            TreeTypeConfig config = GetTreeConfig(trees[i].prototypeIndex);
            if (config == null) continue;

            Vector3 treeWorldPos = Vector3.Scale(trees[i].position, terrainData.size) + terrain.transform.position;
            float dist = Vector2.Distance(new Vector2(worldPos.x, worldPos.z), new Vector2(treeWorldPos.x, treeWorldPos.z));

            if (dist < closestDist)
            {
                closestDist = dist;
                closestIndex = i;
                closestWorldPos = treeWorldPos;
                matchedConfig = config;
            }
        }

        if (closestIndex == -1 || matchedConfig == null) return false;

        TreeInstance targetTree = trees[closestIndex];
        Quaternion treeRot = Quaternion.Euler(0f, targetTree.rotation * Mathf.Rad2Deg, 0f);
        Vector3 treeScale = new Vector3(targetTree.widthScale, targetTree.heightScale, targetTree.widthScale);

        // Xóa cây tĩnh khỏi Terrain và làm mới va chạm
        List<TreeInstance> treeList = new List<TreeInstance>(trees);
        treeList.RemoveAt(closestIndex);
        terrainData.treeInstances = treeList.ToArray();

        if (terrainCollider != null)
        {
            terrainCollider.enabled = false;
            terrainCollider.enabled = true;
        }

        // Sinh ra cây thật, lưu vào danh sách và rung ngay nhát đầu tiên
        GameObject realTree = Instantiate(matchedConfig.treePrefab, closestWorldPos, treeRot);
        realTree.transform.localScale = Vector3.Scale(matchedConfig.treePrefab.transform.localScale, treeScale);

        FallingTree chopScript = realTree.GetComponent<FallingTree>() ?? realTree.AddComponent<FallingTree>();
        int dropCount = matchedConfig.woodDropAmount > 0 ? matchedConfig.woodDropAmount : 0;
        chopScript.Initialize(matchedConfig.hitsToChop, matchedConfig.woodLogPrefab, dropCount, woodChipVFX, leafFallVFX);
        chopScript.canRespawn = false;
        chopScript.IsTerrainReplacement = true;
        activeTrees.Add(chopScript);

        if (respawnTerrainTrees)
            FallingTree.ScheduleTerrainTreeRespawn(chopScript, terrain, targetTree, closestWorldPos, treeRot, terrainTreeRespawnTime, pendingTerrainTreeRespawns);

        chopScript.TakeHit(playerPos);
        return true;
    }
    // 3. SƠN ĐẤT CÀY TRỰC TIẾP LÊN TERRAIN (KIỂU VALHEIM)
    public void PaintTerrainLayer(Vector3 worldPos, int targetLayer, float radius)
    {
        if (terrainData == null || targetLayer < 0 || targetLayer >= terrainData.alphamapLayers)
            return;

        Vector3 localPos = worldPos - terrain.transform.position;
        int alphaW = terrainData.alphamapWidth;
        int alphaH = terrainData.alphamapHeight;

        int centerX = Mathf.RoundToInt((localPos.x / terrainData.size.x) * (alphaW - 1));
        int centerZ = Mathf.RoundToInt((localPos.z / terrainData.size.z) * (alphaH - 1));

        int radX = Mathf.CeilToInt((radius / terrainData.size.x) * (alphaW - 1));
        int radZ = Mathf.CeilToInt((radius / terrainData.size.z) * (alphaH - 1));

        int startX = Mathf.Clamp(centerX - radX, 0, alphaW - 1);
        int startZ = Mathf.Clamp(centerZ - radZ, 0, alphaH - 1);
        int endX = Mathf.Clamp(centerX + radX, 0, alphaW - 1);
        int endZ = Mathf.Clamp(centerZ + radZ, 0, alphaH - 1);

        int width = endX - startX + 1;
        int height = endZ - startZ + 1;

        float[,,] map = terrainData.GetAlphamaps(startX, startZ, width, height);
        int layers = terrainData.alphamapLayers;

        for (int z = 0; z < height; z++)
        {
            for (int x = 0; x < width; x++)
            {
                float dx = (startX + x - centerX) / (float)Mathf.Max(1, radX);
                float dz = (startZ + z - centerZ) / (float)Mathf.Max(1, radZ);
                float dist = Mathf.Sqrt(dx * dx + dz * dz);

                if (dist <= 1f)
                {
                    // Tâm 100% đất cày, viền ngoài hòa mềm tự nhiên vào cỏ như Valheim
                    float blend = Mathf.SmoothStep(1f, 0.45f, dist);

                    for (int l = 0; l < layers; l++)
                    {
                        float targetWeight = (l == targetLayer) ? 1f : 0f;
                        map[z, x, l] = Mathf.Lerp(map[z, x, l], targetWeight, blend);
                    }
                }
            }
        }

        terrainData.SetAlphamaps(startX, startZ, map);
    }

    public void PaintCultivatedDry(Vector3 worldPos) => PaintTerrainLayer(worldPos, drySoilLayerIndex, soilPaintRadius);
    public void PaintCultivatedWet(Vector3 worldPos) => PaintTerrainLayer(worldPos, wetSoilLayerIndex, soilPaintRadius);
    public void PaintGrassBack(Vector3 worldPos) => PaintTerrainLayer(worldPos, grassLayerIndex, soilPaintRadius);
}