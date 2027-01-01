using System;
using UnityEngine;

public enum IslandBiome
{
    Meadow,     // Đảo Thảo Nguyên Xanh
    Tropical,   // Đảo Biển Nhiệt Đới
    Crystal,    // Đảo Pha Lê Thạch Anh
    Frost       // Đảo Băng Hồ Tuyết
}

/// <summary>
/// Hồ sơ định danh duy nhất của mỗi hòn đảo người chơi (kiểu Petit Planet / Animal Crossing).
/// Cùng một (islandSeed + biome) luôn tái tạo chính xác 100% địa hình & tài nguyên gốc của đảo.
/// </summary>
[Serializable]
public class IslandProfile
{
    public string islandName = "Đảo Slime Xanh";
    public int islandSeed = 102026;
    public IslandBiome biome = IslandBiome.Meadow;

    public IslandProfile Clone()
    {
        return new IslandProfile
        {
            islandName = islandName,
            islandSeed = islandSeed,
            biome = biome
        };
    }

    public static int GenerateRandomSeed()
    {
        return UnityEngine.Random.Range(100000, 999999);
    }

    public static string GetBiomeDisplayName(IslandBiome biome) => biome switch
    {
        IslandBiome.Meadow => "Đảo Thảo Nguyên",
        IslandBiome.Tropical => "Đảo Biển Nhiệt Đới",
        IslandBiome.Crystal => "Đảo Pha Lê Thạch Anh",
        IslandBiome.Frost => "Đảo Băng Tuyết",
        _ => biome.ToString()
    };

    public static string GetBiomeDescription(IslandBiome biome) => biome switch
    {
        IslandBiome.Meadow => "Cỏ xanh mướt, đồi thoai thoải, cân bằng trồng trọt & Slime Mật Ong.",
        IslandBiome.Tropical => "Bãi cát vàng rộng, nhiều dừa, sò, ngọc trai & cá biển quý.",
        IslandBiome.Crystal => "Nhiều đồi đá & tinh thể phát sáng, giàu quặng hiếm & Slime Tinh Thể.",
        IslandBiome.Frost => "Tuyết trắng tinh khôi, thông trầm & Slime Cực Quang huyền bí.",
        _ => string.Empty
    };
}
