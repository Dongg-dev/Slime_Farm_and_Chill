using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Bảng màu & thư viện Sprite 9-Slice chuẩn phong cách Pastel Anime × Frosted Milk Glassmorphism
/// (dựa theo thiết kế mẫu HTML Slime Farm & Chill).
/// </summary>
public static class PastelPalette
{
    public static readonly Color Ink = Hex("#4A3B32");
    public static readonly Color InkSoft = Hex("#7D6B5E");
    public static readonly Color GlassMilk = new Color(1.00f, 0.992f, 0.973f, 0.88f);
    public static readonly Color GlassMilkStrong = new Color(1.00f, 0.995f, 0.980f, 0.95f);
    public static readonly Color GlassMilkSoft = new Color(1.00f, 1.00f, 1.00f, 0.72f);
    public static readonly Color GlassStarsea = new Color(0.20f, 0.28f, 0.50f, 0.92f);
    public static readonly Color GlassStarseaRow = new Color(1.00f, 1.00f, 1.00f, 0.14f);
    public static readonly Color ModalScrim = new Color(0.18f, 0.28f, 0.35f, 0.26f);

    public static readonly Color Mint = Hex("#48C78E");
    public static readonly Color MintLight = Hex("#E3F9EF");
    public static readonly Color Honey = Hex("#FFC857");
    public static readonly Color HoneyLight = Hex("#FFF5DA");
    public static readonly Color Peach = Hex("#FF8FA3");
    public static readonly Color PeachLight = Hex("#FFE9EE");
    public static readonly Color Starsea = Hex("#56CCF2");
    public static readonly Color StarseaLight = Hex("#E1F6FC");
    public static readonly Color Lavender = Hex("#B8A0F5");
    public static readonly Color LavenderLight = Hex("#F0EBFE");
    public static readonly Color FrostBlue = Hex("#64B5F6");
    public static readonly Color FrostLight = Hex("#E5F2FD");
    public static readonly Color WhiteSoft = new Color(1f, 1f, 1f, 0.86f);
    public static readonly Color ShadowWarm = new Color(0.36f, 0.29f, 0.23f, 0.16f);

    public static Color Hex(string hex, float alpha = 1f)
    {
        if (ColorUtility.TryParseHtmlString(hex, out Color c))
        {
            c.a = alpha;
            return c;
        }
        return Color.white;
    }

    public static Color GetBiomeCardBg(IslandBiome b) => b switch
    {
        IslandBiome.Tropical => StarseaLight,
        IslandBiome.Crystal => LavenderLight,
        IslandBiome.Frost => FrostLight,
        _ => MintLight
    };

    public static Color GetBiomeAccent(IslandBiome b) => b switch
    {
        IslandBiome.Tropical => Hex("#2DBCE3"),
        IslandBiome.Crystal => Hex("#9B7CF0"),
        IslandBiome.Frost => FrostBlue,
        _ => Mint
    };
}

/// <summary>
/// Tải các Sprite bo tròn 9-Slice Pastel từ Resources/UI/PastelAnime/ (dùng chung cho cả Editor & Runtime UI).
/// </summary>
public static class PastelSprites
{
    private static Sprite card28;
    private static Sprite card20;
    private static Sprite pill;
    private static Sprite slot;
    private static Sprite slotActive;
    private static Sprite circle;
    private static Sprite ring;
    private static Sprite avatar;
    private static Sprite vignette;

    public static Sprite Card28 => card28 ??= Resources.Load<Sprite>("UI/PastelAnime/Pastel_Card_28");
    public static Sprite Card20 => card20 ??= Resources.Load<Sprite>("UI/PastelAnime/Pastel_Card_20");
    public static Sprite Pill => pill ??= Resources.Load<Sprite>("UI/PastelAnime/Pastel_Pill");
    public static Sprite Slot => slot ??= Resources.Load<Sprite>("UI/PastelAnime/Pastel_Slot");
    public static Sprite SlotActive => slotActive ??= Resources.Load<Sprite>("UI/PastelAnime/Pastel_Slot_Active");
    public static Sprite Circle => circle ??= Resources.Load<Sprite>("UI/PastelAnime/Pastel_Circle");
    public static Sprite Ring => ring ??= Resources.Load<Sprite>("UI/PastelAnime/Pastel_Ring");
    public static Sprite Avatar => avatar ??= Resources.Load<Sprite>("UI/PastelAnime/Pastel_AvatarIcon");
    public static Sprite Vignette => vignette ??= Resources.Load<Sprite>("UI/PastelAnime/Pastel_Vignette");

    public static void ApplySliced(Image img, Sprite sp, Color color)
    {
        if (img == null) return;
        if (sp != null)
        {
            img.sprite = sp;
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = 1f;
        }
        img.color = color;
    }
}
