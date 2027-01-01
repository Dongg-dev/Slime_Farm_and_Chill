using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class StarseaDestination
{
    public string isletName;
    public int seed;
    public IslandBiome biome;
    public string highlightNote;
}

/// <summary>
/// Hệ thống Du Hành Biển Sao (Starsea Voyage kiểu Petit Planet / Animal Crossing):
/// - Lưu an toàn toàn bộ Đảo Nhà (Ruộng, Cây ăn quả, Công trình, Rương, Đàn Slime) trước khi ra khơi
/// - Sinh ra Tiểu Đảo Hoang ngẫu nhiên giàu tài nguyên, Rương Kho Báu & sinh vật Ánh Sao hiếm
/// - Khi quay về Đảo Nhà: giữ nguyên 100% chiến lợi phẩm trong túi đồ + khôi phục nguyên vẹn Đảo Nhà!
/// </summary>
public class StarseaVoyageManager : MonoBehaviour
{
    public static StarseaVoyageManager Instance { get; private set; }

    public IslandProfile HomeIslandProfile { get; private set; }
    public IslandProfile ActiveIsletProfile { get; private set; }
    public bool IsOnWildIslet { get; private set; }

    public List<StarseaDestination> chartedDestinations = new List<StarseaDestination>();
    public event Action OnVoyageStateChanged;

    private static readonly string[] MeadowIsletNames = { "Tiểu Đảo Hoa Mật Ong", "Tiểu Đảo Cỏ Bốn Lá", "Tiểu Đảo Gió Xuân" };
    private static readonly string[] TropicalIsletNames = { "Tiểu Đảo Đôi San Hô", "Tiểu Đảo Ngọc Trai", "Tiểu Đảo Dừa Nắng" };
    private static readonly string[] CrystalIsletNames = { "Tiểu Đảo Thạch Anh Đêm", "Tiểu Đảo Quặng Ánh Sao", "Tiểu Đảo Pha Lê Tím" };
    private static readonly string[] FrostIsletNames = { "Tiểu Đảo Tuyết Cực Quang", "Tiểu Đảo Hồ Băng", "Tiểu Đảo Bông Tuyết" };

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        RollChartedDestinations();
    }

    void Start()
    {
        if (ProceduralIslandGenerator.Instance != null && ProceduralIslandGenerator.Instance.activeProfile != null)
            HomeIslandProfile = ProceduralIslandGenerator.Instance.activeProfile.Clone();
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    public void RollChartedDestinations()
    {
        chartedDestinations.Clear();
        IslandBiome[] biomes = { IslandBiome.Tropical, IslandBiome.Crystal, IslandBiome.Frost, IslandBiome.Meadow };

        // Xáo trộn chọn 3 quần xã khác nhau mỗi lần dò bản đồ sao
        for (int i = biomes.Length - 1; i > 0; i--)
        {
            int j = UnityEngine.Random.Range(0, i + 1);
            (biomes[i], biomes[j]) = (biomes[j], biomes[i]);
        }

        for (int i = 0; i < 3; i++)
        {
            IslandBiome b = biomes[i];
            chartedDestinations.Add(new StarseaDestination
            {
                isletName = PickRandomName(b),
                seed = IslandProfile.GenerateRandomSeed(),
                biome = b,
                highlightNote = GetHighlightForBiome(b)
            });
        }

        OnVoyageStateChanged?.Invoke();
    }

    public void SailToWildIslet(StarseaDestination dest)
    {
        if (dest == null || ProceduralIslandGenerator.Instance == null) return;

        if (!IsOnWildIslet)
        {
            HomeIslandProfile = ProceduralIslandGenerator.Instance.activeProfile.Clone();
            if (SaveSystem.Instance != null)
                SaveSystem.Instance.SaveHomeIslandSnapshot();
        }

        IsOnWildIslet = true;
        ActiveIsletProfile = new IslandProfile
        {
            islandName = dest.isletName,
            islandSeed = dest.seed,
            biome = dest.biome
        };

        // Tăng mạnh tỉ lệ sinh vật Hiếm / Ánh Sao trên Tiểu Đảo Hoang!
        if (IslandCreatureSpawner.Instance != null)
        {
            IslandCreatureSpawner.Instance.rareVariantChance = 0.34f;
            IslandCreatureSpawner.Instance.mythicVariantChance = 0.14f;
        }

        ProceduralIslandGenerator.Instance.GenerateIsland(ActiveIsletProfile, isWildIslet: true);
        AudioManager.Play(SoundId.MutationSparkle, 0.85f, 0.02f);
        ShowToast($"Cập bến {dest.isletName}! Tìm lửa trại để mời cư dân về đảo, Rương Kho Báu & sinh vật hiếm!");
        OnVoyageStateChanged?.Invoke();
    }

    public void ReturnToHomeIsland()
    {
        if (!IsOnWildIslet || ProceduralIslandGenerator.Instance == null) return;

        IsOnWildIslet = false;
        ActiveIsletProfile = null;

        if (IslandCreatureSpawner.Instance != null)
        {
            IslandCreatureSpawner.Instance.rareVariantChance = 0.16f;
            IslandCreatureSpawner.Instance.mythicVariantChance = 0.05f;
        }

        IslandProfile home = HomeIslandProfile != null
            ? HomeIslandProfile
            : new IslandProfile { islandName = "Đảo Nhà", islandSeed = 102026, biome = IslandBiome.Meadow };

        ProceduralIslandGenerator.Instance.GenerateIsland(home, isWildIslet: false);

        // Khôi phục lại toàn bộ ruộng, cây ăn quả, công trình xây, rương & đàn Slime nhà (GIỮ NGUYÊN túi đồ/vàng vừa kiếm!)
        if (SaveSystem.Instance != null)
        {
            SaveSystem.Instance.RestoreHomeIslandWorldOnly();
            SaveSystem.Instance.SaveGame(SaveSystem.AutosaveSlot);
        }

        AudioManager.Play(SoundId.SaveSuccess, 0.85f, 0.02f);
        ShowToast($"Đã cập bến trở về {home.islandName}! Chiến lợi phẩm trong túi đồ đã được giữ nguyên.");
        OnVoyageStateChanged?.Invoke();
    }

    private static string PickRandomName(IslandBiome b)
    {
        string[] pool = b switch
        {
            IslandBiome.Tropical => TropicalIsletNames,
            IslandBiome.Crystal => CrystalIsletNames,
            IslandBiome.Frost => FrostIsletNames,
            _ => MeadowIsletNames
        };
        return pool[UnityEngine.Random.Range(0, pool.Length)];
    }

    private static string GetHighlightForBiome(IslandBiome b) => b switch
    {
        IslandBiome.Tropical => "Giàu Ngọc Trai, Dừa, Sao Biển • Slime San Hô hiếm • Có Rương Kho Báu",
        IslandBiome.Crystal => "Giàu Quặng Sắt/Bạc/Mythril • Slime Tinh Tú Ánh Sao • Có Rương Kho Báu",
        IslandBiome.Frost => "Giàu Quặng Bạc, Quả Sao • Slime Cực Quang hiếm • Có Rương Kho Báu",
        _ => "Rừng cây trù phú, Phân Đột Biến • Slime Mật Ong hiếm • Có Rương Kho Báu"
    };

    private static void ShowToast(string msg)
    {
        if (PauseSettingsUI.Instance != null) PauseSettingsUI.Instance.ShowToast(msg);
        else if (PlayerHUDController.Instance != null) PlayerHUDController.Instance.ShowWarning(msg);
    }
}
