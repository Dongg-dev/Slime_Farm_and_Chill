using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Bộ sinh Icon 2D Pastel Anime (128x128 SDF anti-aliased, viền nâu Ink #4A3B32 & bóng sáng trắng)
/// cho toàn bộ 54+ ItemData chưa có icon (Công cụ, Vũ khí, Hạt giống, Cây giống, Phân bón, Quặng, Cá, Nông sản, Khuôn đúc...).
/// </summary>
public static class PastelItemIconGenerator
{
    private const string IconFolder = "Assets/UI/ItemIcons";
    private const int S = 128;

    private static readonly Color Ink = PastelPalette.Hex("#4A3B32");
    private static readonly Color WoodLight = PastelPalette.Hex("#C79263");
    private static readonly Color WoodDark = PastelPalette.Hex("#9B6B43");
    private static readonly Color SteelLight = PastelPalette.Hex("#CBD5E1");
    private static readonly Color SteelMid = PastelPalette.Hex("#94A3B8");
    private static readonly Color SteelDark = PastelPalette.Hex("#64748B");
    private static readonly Color Copper = PastelPalette.Hex("#F2994A");
    private static readonly Color Silver = PastelPalette.Hex("#8EE0F9");
    private static readonly Color Mythril = PastelPalette.Hex("#B8A0F5");
    private static readonly Color Mint = PastelPalette.Hex("#48C78E");
    private static readonly Color LeafLight = PastelPalette.Hex("#6EE7B7");
    private static readonly Color Honey = PastelPalette.Hex("#FFC857");
    private static readonly Color Peach = PastelPalette.Hex("#FF8FA3");
    private static readonly Color Coral = PastelPalette.Hex("#FF6B6B");
    private static readonly Color Sky = PastelPalette.Hex("#56CCF2");
    private static readonly Color CarrotOrange = PastelPalette.Hex("#FF9F43");
    private static readonly Color GrapePurple = PastelPalette.Hex("#9B6BF2");
    private static readonly Color Cream = PastelPalette.Hex("#FFF7E4");

    [MenuItem("Tools/SlimeGame/Generate Pastel Item & Tool Icons (All Missing)")]
    public static void GenerateAllMissingIcons()
    {
        Directory.CreateDirectory(IconFolder);

        string[] guids = AssetDatabase.FindAssets("t:ItemData");
        int generated = 0;

        for (int i = 0; i < guids.Length; i++)
        {
            string path = AssetDatabase.GUIDToAssetPath(guids[i]);
            ItemData item = AssetDatabase.LoadAssetAtPath<ItemData>(path);
            if (item == null) continue;

            // Chỉ sinh cho item chưa có icon hoặc đang dùng icon sinh tự động của bộ này
            if (item.icon != null)
            {
                string existingPath = AssetDatabase.GetAssetPath(item.icon);
                if (!existingPath.StartsWith(IconFolder))
                    continue;
            }

            string pngPath = $"{IconFolder}/Icon_{item.name}.png";
            Texture2D tex = RenderIconForItem(item);
            File.WriteAllBytes(pngPath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            generated++;
        }

        AssetDatabase.Refresh();

        // Cấu hình Sprite importer & gán trực tiếp vào ItemData
        int assigned = 0;
        for (int i = 0; i < guids.Length; i++)
        {
            string path = AssetDatabase.GUIDToAssetPath(guids[i]);
            ItemData item = AssetDatabase.LoadAssetAtPath<ItemData>(path);
            if (item == null) continue;

            string pngPath = $"{IconFolder}/Icon_{item.name}.png";
            if (!File.Exists(pngPath)) continue;

            TextureImporter ti = AssetImporter.GetAtPath(pngPath) as TextureImporter;
            if (ti != null)
            {
                bool changed = ti.textureType != TextureImporterType.Sprite || ti.mipmapEnabled;
                ti.textureType = TextureImporterType.Sprite;
                ti.spriteImportMode = SpriteImportMode.Single;
                ti.alphaIsTransparency = true;
                ti.mipmapEnabled = false;
                ti.filterMode = FilterMode.Bilinear;
                ti.wrapMode = TextureWrapMode.Clamp;
                ti.textureCompression = TextureImporterCompression.Uncompressed;
                if (changed) ti.SaveAndReimport();
            }

            Sprite sp = AssetDatabase.LoadAssetAtPath<Sprite>(pngPath);
            if (sp != null && item.icon != sp)
            {
                item.icon = sp;
                EditorUtility.SetDirty(item);
                assigned++;
            }
        }

        AssetDatabase.SaveAssets();
        Debug.Log($"[PastelItemIcons] Đã sinh {generated} icon Pastel Anime sắc nét và gắn cho {assigned} ItemData!");
    }

    private static Texture2D RenderIconForItem(ItemData item)
    {
        Color[] buf = new Color[S * S];
        string id = item.name.ToLowerInvariant();

        // 1. Công cụ & Vũ khí
        if (item.toolType == ToolType.Hoe || id.Contains("hoe") && !id.Contains("mold"))
            DrawHoe(buf, WoodLight, SteelMid);
        else if (item.toolType == ToolType.WateringCan || id.Contains("watering"))
            DrawWateringCan(buf, Sky, PastelPalette.Hex("#2D9CDB"));
        else if (item.toolType == ToolType.Pickaxe || (id.Contains("pickaxe") && !id.Contains("mold")))
            DrawPickaxe(buf, WoodLight, id.Contains("iron") ? SteelLight : WoodDark);
        else if (item.toolType == ToolType.Axe || (id.Contains("axe") && !id.Contains("mold") && !id.Contains("pick")))
            DrawAxe(buf, WoodLight, id.Contains("iron") ? SteelLight : Copper);
        else if (item.toolType == ToolType.Scythe || id.Contains("scythe"))
            DrawScythe(buf, WoodLight, SteelLight);
        else if (item.toolType == ToolType.Shovel || id.Contains("shovel"))
            DrawShovel(buf, WoodLight, SteelMid);
        else if (item.toolType == ToolType.BlacksmithHammer || id.Contains("hammer"))
            DrawHammer(buf, WoodDark, SteelDark);
        else if (item.toolType == ToolType.FishingRod || id.Contains("fishingrod"))
            DrawFishingRod(buf);
        else if (item.toolType == ToolType.Weapon || (id.Contains("sword") && !id.Contains("mold")))
        {
            Color blade = id.Contains("slime") ? LeafLight : (id.Contains("iron") ? SteelLight : WoodLight);
            Color guard = id.Contains("slime") ? Mint : Honey;
            DrawSword(buf, blade, guard, WoodDark);
        }
        // 2. Khuôn Đúc (Molds)
        else if (item.toolType == ToolType.Mold || id.Contains("mold"))
        {
            Color badge = id.Contains("sword") ? Peach : (id.Contains("pick") ? Sky : (id.Contains("axe") ? Copper : Mint));
            DrawMold(buf, badge);
        }
        // 3. Phân Bón (Fertilizers)
        else if (item.toolType == ToolType.Fertilizer || id.Contains("fert"))
        {
            Color tag = id.Contains("mutation") ? Mythril
                : (id.Contains("instant") ? Peach
                : (id.Contains("speed") ? Honey
                : (id.Contains("water") ? Sky : Mint)));
            DrawFertilizerBag(buf, tag);
        }
        // 4. Hạt Giống (Seeds)
        else if (item.toolType == ToolType.Seed || id.Contains("seed"))
        {
            Color accent = id.Contains("carrot") ? CarrotOrange
                : (id.Contains("tomato") ? Coral
                : (id.Contains("rice") ? Honey
                : (id.Contains("grape") ? GrapePurple
                : (id.Contains("melon") ? Sky
                : (id.Contains("mutation") ? Mythril : Mint)))));
            DrawSeedPacket(buf, accent);
        }
        // 5. Cây Giống (Saplings)
        else if (item.toolType == ToolType.Sapling || id.Contains("sapling"))
        {
            Color fruitDot = id.Contains("peach") ? Honey : (id.Contains("star") ? Mythril : Coral);
            DrawSapling(buf, fruitDot);
        }
        // 6. Quặng & Đá
        else if (item.toolType == ToolType.Ore || id.Contains("ore") || id.Contains("stone"))
        {
            Color crystal = id.Contains("mythril") ? Mythril
                : (id.Contains("silver") ? Silver
                : (id.Contains("iron") ? SteelLight
                : (id.Contains("copper") ? Copper
                : (id.Contains("tin") ? PastelPalette.Hex("#D8E2EC") : SteelMid))));
            DrawOreCluster(buf, id.Contains("stone") ? SteelMid : SteelDark, crystal, !id.Contains("stone"));
        }
        // 7. Cá (Fish)
        else if (item.toolType == ToolType.Fish || id.Contains("carp") || id.Contains("koi") || id.Contains("catfish"))
        {
            Color body = id.Contains("golden") || id.Contains("koi") ? Honey
                : (id.Contains("catfish") ? PastelPalette.Hex("#6C8EAD")
                : (id.Contains("river") ? Peach : Silver));
            DrawFish(buf, body);
        }
        // 8. Nông sản, Trái cây & Vật liệu
        else if (id.Contains("carrot")) DrawCarrot(buf);
        else if (id.Contains("tomato")) DrawRoundFruit(buf, Coral, Mint, hasStarCalyx: true);
        else if (id.Contains("apple")) DrawRoundFruit(buf, PastelPalette.Hex("#FF6B78"), Mint, hasStarCalyx: false);
        else if (id.Contains("peach")) DrawRoundFruit(buf, PastelPalette.Hex("#FFB870"), LeafLight, hasStarCalyx: false);
        else if (id.Contains("grape")) DrawGrapeCluster(buf);
        else if (id.Contains("melon")) DrawCrystalMelon(buf);
        else if (id.Contains("starberry")) DrawStarBerry(buf);
        else if (id.Contains("rice")) DrawRiceBundle(buf);
        else if (id.Contains("slimegel")) DrawSlimeGel(buf);
        else if (id.Contains("wood") && !id.Contains("trellis")) DrawWoodLog(buf);
        else if (id.Contains("trellis")) DrawTrellis(buf);
        else DrawRoundFruit(buf, Mythril, Honey, hasStarCalyx: true);

        // Thêm viền nâu Ink mềm (#4A3B32) xung quanh toàn bộ silhouette để nổi bật cực rõ trên ô kem!
        AddSoftInkOutline(buf, 3);

        Texture2D tex = new Texture2D(S, S, TextureFormat.RGBA32, false);
        tex.SetPixels(buf);
        tex.Apply();
        return tex;
    }

    #region Custom Pastel Vector Shapes
    private static void DrawHoe(Color[] b, Color handle, Color blade)
    {
        DrawCapsule(b, new Vector2(28, 26), new Vector2(92, 92), 6.5f, handle);
        DrawCapsule(b, new Vector2(88, 92), new Vector2(104, 72), 9f, blade);
        DrawCapsule(b, new Vector2(96, 80), new Vector2(104, 62), 7f, blade);
        DrawCircle(b, new Vector2(90, 90), 8f, SteelDark);
        DrawCircle(b, new Vector2(98, 76), 3.5f, new Color(1, 1, 1, 0.55f));
    }

    private static void DrawWateringCan(Color[] b, Color body, Color dark)
    {
        // Tay cầm vòng cung phía trên-trái
        DrawRingArc(b, new Vector2(54, 72), 26f, 5.5f, dark);
        // Vòi tưới vươn sang phải
        DrawCapsule(b, new Vector2(78, 50), new Vector2(106, 76), 5.5f, dark);
        DrawCircle(b, new Vector2(108, 78), 7.5f, body);
        // Thân bình bo tròn
        DrawRoundedBox(b, new Vector2(58, 48), new Vector2(27, 22), 11f, body);
        DrawRoundedBox(b, new Vector2(58, 66), new Vector2(24, 5), 4f, dark);
        // Bóng sáng & giọt nước
        DrawEllipse(b, new Vector2(46, 54), new Vector2(6, 10), new Color(1, 1, 1, 0.45f));
        DrawCircle(b, new Vector2(114, 62), 3.8f, Sky);
        DrawCircle(b, new Vector2(110, 48), 3.2f, Sky);
    }

    private static void DrawPickaxe(Color[] b, Color handle, Color head)
    {
        DrawCapsule(b, new Vector2(28, 26), new Vector2(92, 92), 6.5f, handle);
        // Đầu cuốc cong hai nhánh
        DrawCapsule(b, new Vector2(56, 102), new Vector2(88, 92), 8f, head);
        DrawCapsule(b, new Vector2(88, 92), new Vector2(104, 58), 8f, head);
        DrawCircle(b, new Vector2(88, 90), 9.5f, SteelDark);
        DrawCircle(b, new Vector2(70, 98), 3.5f, new Color(1, 1, 1, 0.5f));
    }

    private static void DrawAxe(Color[] b, Color handle, Color blade)
    {
        DrawCapsule(b, new Vector2(30, 24), new Vector2(88, 96), 6.5f, handle);
        DrawRoundedBoxRotated(b, new Vector2(86, 82), new Vector2(20, 17), 8f, -38f, blade);
        DrawCircle(b, new Vector2(78, 86), 8f, SteelDark);
        DrawCircle(b, new Vector2(95, 76), 4.5f, new Color(1, 1, 1, 0.55f));
    }

    private static void DrawScythe(Color[] b, Color handle, Color blade)
    {
        DrawCapsule(b, new Vector2(30, 22), new Vector2(90, 96), 6f, handle);
        DrawCapsule(b, new Vector2(88, 96), new Vector2(54, 104), 8f, blade);
        DrawCapsule(b, new Vector2(54, 104), new Vector2(28, 84), 6.5f, blade);
        DrawCircle(b, new Vector2(88, 95), 7.5f, WoodDark);
    }

    private static void DrawShovel(Color[] b, Color handle, Color scoop)
    {
        DrawCapsule(b, new Vector2(32, 32), new Vector2(76, 76), 6f, handle);
        DrawCapsule(b, new Vector2(22, 42), new Vector2(42, 22), 5.5f, WoodDark);
        DrawRoundedBoxRotated(b, new Vector2(90, 90), new Vector2(18, 22), 11f, -45f, scoop);
        DrawCircle(b, new Vector2(86, 94), 4.5f, new Color(1, 1, 1, 0.5f));
    }

    private static void DrawHammer(Color[] b, Color handle, Color head)
    {
        DrawCapsule(b, new Vector2(30, 26), new Vector2(80, 76), 7f, handle);
        DrawRoundedBoxRotated(b, new Vector2(86, 86), new Vector2(25, 14), 6f, -45f, head);
        DrawRoundedBoxRotated(b, new Vector2(89, 89), new Vector2(18, 5), 3f, -45f, SteelLight);
    }

    private static void DrawSword(Color[] b, Color blade, Color guard, Color grip)
    {
        DrawCapsule(b, new Vector2(28, 28), new Vector2(46, 46), 5.5f, grip);
        DrawCircle(b, new Vector2(24, 24), 7f, guard);
        DrawCapsule(b, new Vector2(52, 52), new Vector2(102, 102), 9.5f, blade);
        DrawCapsule(b, new Vector2(56, 56), new Vector2(98, 98), 3.2f, new Color(1, 1, 1, 0.55f));
        DrawCapsule(b, new Vector2(36, 62), new Vector2(62, 36), 6.5f, guard);
    }

    private static void DrawFishingRod(Color[] b)
    {
        DrawCapsule(b, new Vector2(24, 26), new Vector2(64, 78), 5.5f, WoodLight);
        DrawCapsule(b, new Vector2(64, 78), new Vector2(96, 102), 4.2f, Honey);
        DrawCapsule(b, new Vector2(96, 102), new Vector2(96, 52), 2.2f, Sky);
        // Phao câu tròn đỏ-trắng dễ thương
        DrawCircle(b, new Vector2(96, 42), 11f, Coral);
        DrawHalfCircleBottom(b, new Vector2(96, 42), 11f, Color.white);
        DrawCircle(b, new Vector2(92, 46), 3.2f, new Color(1, 1, 1, 0.65f));
    }

    private static void DrawMold(Color[] b, Color accent)
    {
        DrawRoundedBox(b, new Vector2(64, 64), new Vector2(40, 34), 12f, SteelMid);
        DrawRoundedBox(b, new Vector2(64, 64), new Vector2(31, 25), 8f, SteelDark);
        DrawRoundedBoxRotated(b, new Vector2(64, 64), new Vector2(18, 8), 4f, 45f, accent);
        DrawCircle(b, new Vector2(64, 64), 8f, accent);
    }

    private static void DrawSeedPacket(Color[] b, Color accent)
    {
        DrawRoundedBox(b, new Vector2(64, 60), new Vector2(34, 42), 12f, Cream);
        DrawRoundedBox(b, new Vector2(64, 96), new Vector2(36, 8), 5f, WoodLight);
        DrawCircle(b, new Vector2(64, 58), 18f, accent);
        DrawEllipse(b, new Vector2(58, 72), new Vector2(9, 5), Mint);
        DrawCircle(b, new Vector2(58, 63), 4.5f, new Color(1, 1, 1, 0.55f));
    }

    private static void DrawSapling(Color[] b, Color fruitCol)
    {
        // Chậu đất nung dễ thương
        DrawRoundedBox(b, new Vector2(64, 34), new Vector2(22, 16), 8f, Copper);
        DrawRoundedBox(b, new Vector2(64, 48), new Vector2(26, 6), 4f, WoodDark);
        // Thân cây nhỏ & tán lá tròn
        DrawCapsule(b, new Vector2(64, 52), new Vector2(64, 82), 5.5f, WoodLight);
        DrawCircle(b, new Vector2(64, 88), 22f, Mint);
        DrawCircle(b, new Vector2(50, 82), 14f, LeafLight);
        DrawCircle(b, new Vector2(78, 82), 14f, Mint);
        DrawCircle(b, new Vector2(60, 92), 6.5f, fruitCol);
        DrawCircle(b, new Vector2(73, 84), 5.5f, fruitCol);
    }

    private static void DrawFertilizerBag(Color[] b, Color tagCol)
    {
        DrawRoundedBox(b, new Vector2(64, 54), new Vector2(32, 34), 16f, PastelPalette.Hex("#E9D8B8"));
        DrawRoundedBox(b, new Vector2(64, 88), new Vector2(18, 7), 4f, WoodDark);
        DrawEllipse(b, new Vector2(54, 98), new Vector2(10, 7), PastelPalette.Hex("#E9D8B8"));
        DrawEllipse(b, new Vector2(74, 98), new Vector2(10, 7), PastelPalette.Hex("#E9D8B8"));
        DrawCircle(b, new Vector2(64, 54), 16f, tagCol);
        DrawCircle(b, new Vector2(59, 59), 4.5f, new Color(1, 1, 1, 0.55f));
    }

    private static void DrawOreCluster(Color[] b, Color rockCol, Color veinCol, bool hasCrystals)
    {
        DrawCircle(b, new Vector2(62, 54), 30f, rockCol);
        DrawCircle(b, new Vector2(82, 48), 20f, rockCol);
        DrawCircle(b, new Vector2(44, 48), 19f, rockCol);
        if (hasCrystals)
        {
            DrawRoundedBoxRotated(b, new Vector2(64, 82), new Vector2(11, 22), 5f, -12f, veinCol);
            DrawRoundedBoxRotated(b, new Vector2(82, 68), new Vector2(9, 17), 4f, 24f, veinCol);
            DrawRoundedBoxRotated(b, new Vector2(46, 68), new Vector2(9, 16), 4f, -28f, veinCol);
            DrawCircle(b, new Vector2(62, 86), 4.5f, new Color(1, 1, 1, 0.65f));
        }
        else
        {
            DrawCircle(b, new Vector2(56, 64), 7f, SteelLight);
        }
    }

    private static void DrawFish(Color[] b, Color bodyCol)
    {
        // Đuôi cá
        DrawRoundedBoxRotated(b, new Vector2(94, 68), new Vector2(16, 12), 5f, 32f, bodyCol);
        DrawRoundedBoxRotated(b, new Vector2(94, 56), new Vector2(16, 12), 5f, -32f, bodyCol);
        // Thân cá mũm mĩm
        DrawEllipse(b, new Vector2(56, 62), new Vector2(34, 22), bodyCol);
        DrawEllipse(b, new Vector2(54, 53), new Vector2(22, 10), new Color(1, 1, 1, 0.35f));
        // Mắt & vây
        DrawCircle(b, new Vector2(38, 66), 4.5f, Ink);
        DrawCircle(b, new Vector2(36.5f, 67.5f), 1.6f, Color.white);
        DrawEllipse(b, new Vector2(62, 70), new Vector2(10, 5), new Color(1, 1, 1, 0.45f));
    }

    private static void DrawCarrot(Color[] b)
    {
        DrawCapsule(b, new Vector2(74, 82), new Vector2(96, 104), 7f, Mint);
        DrawCapsule(b, new Vector2(72, 82), new Vector2(80, 108), 6f, LeafLight);
        DrawCapsule(b, new Vector2(76, 80), new Vector2(104, 88), 6f, Mint);
        DrawCapsule(b, new Vector2(32, 32), new Vector2(72, 74), 16f, CarrotOrange);
        DrawCapsule(b, new Vector2(28, 28), new Vector2(48, 48), 9f, CarrotOrange);
        DrawCircle(b, new Vector2(62, 70), 5.5f, new Color(1, 1, 1, 0.45f));
    }

    private static void DrawRoundFruit(Color[] b, Color fruitCol, Color leafCol, bool hasStarCalyx)
    {
        DrawCircle(b, new Vector2(64, 56), 34f, fruitCol);
        DrawCapsule(b, new Vector2(64, 86), new Vector2(68, 102), 4f, WoodDark);
        DrawEllipse(b, new Vector2(80, 94), new Vector2(14, 7), leafCol);
        if (hasStarCalyx)
            DrawEllipse(b, new Vector2(52, 92), new Vector2(12, 6), leafCol);
        DrawEllipse(b, new Vector2(48, 68), new Vector2(7, 11), new Color(1, 1, 1, 0.45f));
    }

    private static void DrawGrapeCluster(Color[] b)
    {
        DrawCapsule(b, new Vector2(64, 92), new Vector2(64, 106), 4f, WoodDark);
        DrawEllipse(b, new Vector2(78, 98), new Vector2(14, 7), Mint);
        Vector2[] berries =
        {
            new Vector2(48, 76), new Vector2(64, 78), new Vector2(80, 76),
            new Vector2(54, 58), new Vector2(72, 58),
            new Vector2(64, 40)
        };
        foreach (Vector2 c in berries)
        {
            DrawCircle(b, c, 14f, GrapePurple);
            DrawCircle(b, c + new Vector2(-4, 4), 4f, new Color(1, 1, 1, 0.45f));
        }
    }

    private static void DrawCrystalMelon(Color[] b)
    {
        DrawRoundedBoxRotated(b, new Vector2(64, 60), new Vector2(30, 34), 14f, 0f, Sky);
        DrawRoundedBoxRotated(b, new Vector2(64, 60), new Vector2(18, 26), 10f, 0f, LeafLight);
        DrawCircle(b, new Vector2(52, 74), 6f, new Color(1, 1, 1, 0.6f));
        DrawEllipse(b, new Vector2(74, 98), new Vector2(14, 6), Mint);
    }

    private static void DrawStarBerry(Color[] b)
    {
        for (int i = 0; i < 5; i++)
        {
            float ang = (i * 72f + 90f) * Mathf.Deg2Rad;
            Vector2 tip = new Vector2(64 + Mathf.Cos(ang) * 34f, 62 + Mathf.Sin(ang) * 34f);
            DrawCapsule(b, new Vector2(64, 62), tip, 12f, Honey);
        }
        DrawCircle(b, new Vector2(64, 62), 20f, PastelPalette.Hex("#FFE07D"));
        DrawCircle(b, new Vector2(56, 68), 6f, new Color(1, 1, 1, 0.65f));
    }

    private static void DrawRiceBundle(Color[] b)
    {
        DrawCapsule(b, new Vector2(40, 26), new Vector2(72, 98), 7f, Honey);
        DrawCapsule(b, new Vector2(56, 26), new Vector2(88, 96), 7f, PastelPalette.Hex("#F4B942"));
        DrawCapsule(b, new Vector2(68, 26), new Vector2(50, 96), 7f, Honey);
        DrawCapsule(b, new Vector2(44, 52), new Vector2(82, 52), 5.5f, Coral);
    }

    private static void DrawSlimeGel(Color[] b)
    {
        DrawCircle(b, new Vector2(64, 54), 32f, LeafLight);
        DrawCircle(b, new Vector2(64, 78), 20f, LeafLight);
        DrawCircle(b, new Vector2(52, 66), 7.5f, new Color(1, 1, 1, 0.65f));
        DrawCircle(b, new Vector2(55, 52), 3.6f, Ink);
        DrawCircle(b, new Vector2(73, 52), 3.6f, Ink);
    }

    private static void DrawWoodLog(Color[] b)
    {
        DrawRoundedBoxRotated(b, new Vector2(60, 60), new Vector2(36, 18), 12f, 25f, WoodDark);
        DrawCircle(b, new Vector2(88, 72), 18f, Cream);
        DrawCircle(b, new Vector2(88, 72), 11f, WoodLight);
        DrawCircle(b, new Vector2(88, 72), 4.5f, WoodDark);
    }

    private static void DrawTrellis(Color[] b)
    {
        DrawCapsule(b, new Vector2(32, 24), new Vector2(32, 104), 5.5f, WoodLight);
        DrawCapsule(b, new Vector2(96, 24), new Vector2(96, 104), 5.5f, WoodLight);
        DrawCapsule(b, new Vector2(28, 42), new Vector2(100, 42), 5f, WoodDark);
        DrawCapsule(b, new Vector2(28, 70), new Vector2(100, 70), 5f, WoodDark);
        DrawCapsule(b, new Vector2(28, 96), new Vector2(100, 96), 5f, WoodDark);
        DrawCircle(b, new Vector2(46, 86), 9f, Mint);
        DrawCircle(b, new Vector2(80, 58), 9f, LeafLight);
    }
    #endregion

    #region Low-level AA Drawing Primitives
    private static void BlendPixel(Color[] b, int x, int y, Color col, float alpha)
    {
        if (x < 0 || x >= S || y < 0 || y >= S || alpha <= 0.001f) return;
        float a = col.a * alpha;
        Color dst = b[y * S + x];
        float outA = a + dst.a * (1f - a);
        if (outA <= 0.001f) return;
        b[y * S + x] = new Color(
            (col.r * a + dst.r * dst.a * (1f - a)) / outA,
            (col.g * a + dst.g * dst.a * (1f - a)) / outA,
            (col.b * a + dst.b * dst.a * (1f - a)) / outA,
            outA);
    }

    private static void DrawCircle(Color[] b, Vector2 c, float r, Color col)
    {
        int x0 = Mathf.Max(0, Mathf.FloorToInt(c.x - r - 2));
        int x1 = Mathf.Min(S - 1, Mathf.CeilToInt(c.x + r + 2));
        int y0 = Mathf.Max(0, Mathf.FloorToInt(c.y - r - 2));
        int y1 = Mathf.Min(S - 1, Mathf.CeilToInt(c.y + r + 2));
        for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
                BlendPixel(b, x, y, col, Mathf.Clamp01(r - Vector2.Distance(new Vector2(x, y), c) + 0.5f));
    }

    private static void DrawHalfCircleBottom(Color[] b, Vector2 c, float r, Color col)
    {
        int x0 = Mathf.Max(0, Mathf.FloorToInt(c.x - r - 2));
        int x1 = Mathf.Min(S - 1, Mathf.CeilToInt(c.x + r + 2));
        int y0 = Mathf.Max(0, Mathf.FloorToInt(c.y - r - 2));
        int y1 = Mathf.Min(S - 1, Mathf.CeilToInt(c.y));
        for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
                BlendPixel(b, x, y, col, Mathf.Clamp01(r - Vector2.Distance(new Vector2(x, y), c) + 0.5f));
    }

    private static void DrawEllipse(Color[] b, Vector2 c, Vector2 rad, Color col)
    {
        int x0 = Mathf.Max(0, Mathf.FloorToInt(c.x - rad.x - 2));
        int x1 = Mathf.Min(S - 1, Mathf.CeilToInt(c.x + rad.x + 2));
        int y0 = Mathf.Max(0, Mathf.FloorToInt(c.y - rad.y - 2));
        int y1 = Mathf.Min(S - 1, Mathf.CeilToInt(c.y + rad.y + 2));
        for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
            {
                Vector2 d = new Vector2((x - c.x) / rad.x, (y - c.y) / rad.y);
                float dist = (d.magnitude - 1f) * Mathf.Min(rad.x, rad.y);
                BlendPixel(b, x, y, col, Mathf.Clamp01(0.5f - dist));
            }
    }

    private static void DrawRingArc(Color[] b, Vector2 c, float r, float thickness, Color col)
    {
        for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                float d = Mathf.Abs(Vector2.Distance(new Vector2(x, y), c) - r) - thickness * 0.5f;
                BlendPixel(b, x, y, col, Mathf.Clamp01(0.5f - d));
            }
    }

    private static void DrawCapsule(Color[] b, Vector2 a, Vector2 p2, float r, Color col)
    {
        Vector2 ba = p2 - a;
        float denom = Mathf.Max(0.0001f, Vector2.Dot(ba, ba));
        int x0 = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(a.x, p2.x) - r - 2));
        int x1 = Mathf.Min(S - 1, Mathf.CeilToInt(Mathf.Max(a.x, p2.x) + r + 2));
        int y0 = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(a.y, p2.y) - r - 2));
        int y1 = Mathf.Min(S - 1, Mathf.CeilToInt(Mathf.Max(a.y, p2.y) + r + 2));
        for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
            {
                Vector2 pa = new Vector2(x, y) - a;
                float h = Mathf.Clamp01(Vector2.Dot(pa, ba) / denom);
                float d = (pa - ba * h).magnitude - r;
                BlendPixel(b, x, y, col, Mathf.Clamp01(0.5f - d));
            }
    }

    private static void DrawRoundedBox(Color[] b, Vector2 c, Vector2 half, float r, Color col)
    {
        DrawRoundedBoxRotated(b, c, half, r, 0f, col);
    }

    private static void DrawRoundedBoxRotated(Color[] b, Vector2 c, Vector2 half, float r, float angleDeg, Color col)
    {
        float rad = -angleDeg * Mathf.Deg2Rad;
        float cs = Mathf.Cos(rad), sn = Mathf.Sin(rad);
        for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                Vector2 d = new Vector2(x, y) - c;
                Vector2 p = new Vector2(d.x * cs - d.y * sn, d.x * sn + d.y * cs);
                Vector2 q = new Vector2(Mathf.Abs(p.x) - half.x + r, Mathf.Abs(p.y) - half.y + r);
                float dist = new Vector2(Mathf.Max(q.x, 0f), Mathf.Max(q.y, 0f)).magnitude + Mathf.Min(Mathf.Max(q.x, q.y), 0f) - r;
                BlendPixel(b, x, y, col, Mathf.Clamp01(0.5f - dist));
            }
    }

    private static void AddSoftInkOutline(Color[] b, int radius)
    {
        Color[] copy = (Color[])b.Clone();
        for (int y = 0; y < S; y++)
        {
            for (int x = 0; x < S; x++)
            {
                if (copy[y * S + x].a >= 0.95f) continue;
                float maxNeighbor = 0f;
                for (int dy = -radius; dy <= radius; dy++)
                {
                    int ny = y + dy;
                    if (ny < 0 || ny >= S) continue;
                    for (int dx = -radius; dx <= radius; dx++)
                    {
                        if (dx * dx + dy * dy > radius * radius + 1) continue;
                        int nx = x + dx;
                        if (nx < 0 || nx >= S) continue;
                        float na = copy[ny * S + nx].a;
                        if (na > maxNeighbor) maxNeighbor = na;
                    }
                }
                if (maxNeighbor > 0.1f)
                {
                    Color src = copy[y * S + x];
                    float outA = Mathf.Max(src.a, maxNeighbor * 0.92f);
                    Color blended = Color.Lerp(Ink, src, src.a);
                    blended.a = outA;
                    b[y * S + x] = blended;
                }
            }
        }
    }
    #endregion
}
