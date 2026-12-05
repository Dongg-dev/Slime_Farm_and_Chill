using UnityEngine;

[CreateAssetMenu(fileName = "NewCrop", menuName = "Farming/Crop Data")]
public class CropData : ScriptableObject
{
    [Header("Thông tin chung")]
    public string cropName = "Cây mới";
    public bool needsWater = true;

    [Header("Tốc độ & Mốc EXP sinh trưởng (24 EXP = 1 ngày ở tốc độ 1 EXP/giờ)")]
    public float baseExpPerHour = 1f;
    [Tooltip("Tốc độ lớn khi đất khô (0 = đứng yên, 0.25 = lớn chậm bằng 25%)")]
    [Range(0f, 1f)]
    public float dryGrowthMultiplier = 0f;

    [Header("Các giai đoạn phát triển (Mầm -> Cây non -> Chín)")]
    public GameObject[] stagePrefabs;
    [Tooltip("EXP cần để vượt qua từng giai đoạn (để trống = mặc định 24 EXP/giai đoạn)")]
    public float[] expPerStage;

    [Header("Cây thu hoạch nhiều lần (Dâu, Cà chua...)")]
    public bool canRegrow = false;
    [Header("Cây ngập nước (Lúa nước, Sen...)")]
    [Tooltip("Đánh dấu đây là cây trồng dưới nước")]
    public bool isWaterCrop = false;
    [Tooltip("Bắt buộc phải trồng ở ô đất ngập nước (tắt đi nếu muốn trồng đất thường vẫn được)")]
    public bool requireFloodedSoil = true;
    public int regrowStageIndex = 1;
    [Tooltip("EXP cần để ra quả lại sau mỗi lần thu hoạch")]
    public float regrowExp = 24f;

    [Header("Cây leo giàn (Trellis Crops - Nho, Đậu, Cà chua...)")]
    public bool blocksPlayer = false;
    [Tooltip("Bắt buộc phải có khung giàn (Trellis) trên ô đất mới trồng được")]
    public bool requiresTrellis = false;
    [Tooltip("Thu hoạch nhiều đợt trên giàn")]
    public bool isMultiHarvest = true;
    [Tooltip("Thời gian (giờ trong game) mọc lại đợt quả mới sau khi hái")]
    [Min(0f)]
    public float regrowTime = 24f;

    public bool IsMultiHarvestEnabled => (requiresTrellis && isMultiHarvest) || canRegrow;
    public float EffectiveRegrowHours => regrowTime > 0f ? regrowTime : Mathf.Max(1f, regrowExp);

    [Header("Thu hoạch")]
    public ToolType harvestTool = ToolType.Hand;
    public ItemData harvestItem;
    public int minYield = 1;
    public int maxYield = 2;

    [Header("Đột biến cây trồng")]
    [Tooltip("Hệ số nhân chung lên tỉ lệ đột biến của cây này (1 = giữ nguyên tỉ lệ ở CropMutationData)")]
    [Range(0f, 3f)]
    public float mutationChanceMultiplier = 1f;
    [Tooltip("Danh sách các loại đột biến có thể xuất hiện trên cây này")]
    public CropMutationData[] possibleMutations;

    public int MaxStage => stagePrefabs != null && stagePrefabs.Length > 1
        ? stagePrefabs.Length - 1
        : 2;

    public float GetExpForStage(int stage)
    {
        if (expPerStage != null && stage >= 0 && stage < expPerStage.Length && expPerStage[stage] > 0f)
            return expPerStage[stage];
        return 24f;
    }

    public CropMutationData RollMutation(float externalChanceMultiplier = 1f, float additiveMutationBonus = 0f)
    {
        if (possibleMutations == null || possibleMutations.Length == 0)
            return null;

        float multiplier = Mathf.Max(0f, mutationChanceMultiplier) * Mathf.Max(0f, externalChanceMultiplier);
        if (multiplier <= 0f && additiveMutationBonus <= 0f)
            return null;

        float totalBaseChance = 0f;
        for (int i = 0; i < possibleMutations.Length; i++)
        {
            if (possibleMutations[i] == null) continue;
            totalBaseChance += Mathf.Max(0f, possibleMutations[i].mutationChance * multiplier);
        }

        float bonus = Mathf.Max(0f, additiveMutationBonus) + Mathf.Max(0f, CropMutationData.GetWeatherMutationBonus());
        float totalChance = totalBaseChance + bonus;
        if (totalChance <= 0f || totalBaseChance <= 0f)
            return null;

        float weightScale = totalChance / totalBaseChance;
        float clampedTarget = Mathf.Clamp01(totalChance);
        float roll = Random.Range(0f, 1f);
        if (roll >= clampedTarget)
            return null;

        float cumulative = 0f;
        float ratio = clampedTarget / totalBaseChance;

        for (int i = 0; i < possibleMutations.Length; i++)
        {
            CropMutationData candidate = possibleMutations[i];
            if (candidate == null) continue;

            float chance = Mathf.Max(0f, candidate.mutationChance * multiplier) * ratio;
            if (chance <= 0f) continue;

            cumulative += chance;
            if (roll < cumulative)
                return candidate;
        }

        return null;
    }
}