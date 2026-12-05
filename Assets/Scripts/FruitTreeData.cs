using UnityEngine;

[CreateAssetMenu(fileName = "NewFruitTree", menuName = "Farming/Fruit Tree Data")]
public class FruitTreeData : ScriptableObject
{
    [Header("Thông tin chung")]
    public string treeName = "Cây Táo";
    public float minTreeSpacing = 3.0f; // Khoảng cách tối thiểu giữa 2 cây ăn quả

    [Header("Sinh trưởng (EXP theo giờ, không cần tưới)")]
    public float baseExpPerHour = 1f;
    [Tooltip("Model theo từng giai đoạn: Cây giống -> Cây non -> Cây trưởng thành")]
    public GameObject[] stagePrefabs;
    [Tooltip("EXP cần qua mỗi giai đoạn (mặc định 48 EXP = 2 ngày/giai đoạn)")]
    public float[] expPerStage;

    [Header("Ra quả & Rung cây")]
    public int maxFruits = 3;
    [Tooltip("Số giờ trong game để mọc thêm 1 quả mới (VD: 12 giờ = 1 quả)")]
    public float hoursPerFruit = 12f;
    [Tooltip("Model quả treo trên tán cây (tùy chọn, nếu trống code sẽ tự tạo hình cầu đỏ)")]
    public GameObject fruitVisualPrefab;
    [Tooltip("Prefab quả rơi xuống đất (gắn Rigidbody + PickupItem giống WoodLog)")]
    public GameObject fruitPickupPrefab;

    [Header("Vị trí tán cây")]
    public float canopyHeight = 2.6f;
    public float canopyRadius = 0.9f;

    [Header("Thu hoạch & Đột biến quả")]
    [Tooltip("Vật phẩm quả thu được vào Hotbar (để trống sẽ tự lấy itemData từ PickupItem của Fruit Pickup Prefab)")]
    public ItemData harvestItem;
    [Tooltip("Tỉ lệ đột biến cơ bản cho mỗi quả khi cây sinh quả mới (0 = 0%, 1 = 100%)")]
    [Range(0f, 1f)]
    public float baseMutationChance = 0.15f;
    [Tooltip("Danh sách các loại đột biến có thể xuất hiện ngẫu nhiên trên từng quả")]
    public CropMutationData[] possibleMutations;

    [Header("Chặt cây bằng Rìu")]
    public int hitsToChop = 3;
    public GameObject woodLogPrefab; // Kéo Prefab WoodLog vào đây (để trống vẫn chặt đổ bình thường)
    public int woodDropAmount = 2;
    public int MaxStage => stagePrefabs != null && stagePrefabs.Length > 1
        ? stagePrefabs.Length - 1
        : 2;

    public float GetExpForStage(int stage)
    {
        if (expPerStage != null && stage >= 0 && stage < expPerStage.Length && expPerStage[stage] > 0f)
            return expPerStage[stage];
        return 48f;
    }

    public ItemData GetHarvestItem()
    {
        if (harvestItem != null)
            return harvestItem;

        if (fruitPickupPrefab != null && fruitPickupPrefab.TryGetComponent<PickupItem>(out PickupItem pickup))
            return pickup.itemData;

        return null;
    }

    public CropMutationData RollFruitMutation()
    {
        if (possibleMutations == null || possibleMutations.Length == 0)
            return null;

        float gate = Mathf.Clamp01(baseMutationChance);
        if (gate <= 0f || Random.value > gate)
            return null;

        float totalWeight = 0f;
        for (int i = 0; i < possibleMutations.Length; i++)
        {
            if (possibleMutations[i] == null) continue;
            totalWeight += Mathf.Max(0.001f, possibleMutations[i].mutationChance);
        }

        if (totalWeight <= 0f)
            return null;

        float pick = Random.Range(0f, totalWeight);
        float cumulative = 0f;
        for (int i = 0; i < possibleMutations.Length; i++)
        {
            CropMutationData candidate = possibleMutations[i];
            if (candidate == null) continue;

            cumulative += Mathf.Max(0.001f, candidate.mutationChance);
            if (pick <= cumulative)
                return candidate;
        }

        return null;
    }
}