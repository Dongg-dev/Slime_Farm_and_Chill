using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Công cụ 1-Click áp dụng toàn bộ giao diện Pastel Anime × Frosted Milk Glassmorphism
/// (dựa theo bản mẫu HTML Slime Farm & Chill) cho cả MainMenu.unity và ProceduralIsland.unity:
/// 1. Sinh 8 Sprite PNG 9-Slice bo tròn siêu nét (SDF anti-aliased) vào Assets/Resources/UI/PastelAnime/
/// 2. Dựng lại Gameplay HUD theo bố cục HTML: Avatar + Radial Stamina Ring, Top-Left Milk Pill,
///    Compact Peach HP Pill, 4 nút tròn góc phải, Quest Card gọn, Hotbar squircle nổi vàng + nhãn tên,
///    Minimap la bàn tròn + chữ N
/// 3. Áp dụng Frosted Milk Glass, Ink typography, Starsea Glass (Du Hành Biển Sao), Visual Novel Dialogue neo đáy,
///    PastelBouncyButton & PastelModalAnimator lên toàn bộ cửa sổ và MainMenu Dreamscape!
/// </summary>
public static class PastelAnimeUIThemeTool
{
    private const string SpriteFolder = "Assets/Resources/UI/PastelAnime";
    private const string MainMenuScenePath = "Assets/Scenes/MainMenu.unity";
    private const string ProceduralScenePath = "Assets/Scenes/ProceduralIsland.unity";

    [MenuItem("Tools/SlimeGame/Apply Pastel Anime Glass UI Theme (MainMenu + ProceduralIsland)")]
    public static void ApplyFullPastelAnimeUI()
    {
        // 1. Tạo trọn bộ Sprite 9-Slice sắc nét (anti-aliased SDF)
        GenerateAllPastelSprites();

        // 2. Nâng cấp MainMenu.unity sang Pastel Anime Dreamscape
        if (File.Exists(MainMenuScenePath))
            ApplyPastelThemeToMainMenu();

        // 3. Nâng cấp toàn bộ HUD + 5 Canvas trong ProceduralIsland.unity
        if (File.Exists(ProceduralScenePath))
            ApplyPastelThemeToProceduralIsland();

        AssetDatabase.SaveAssets();
        Debug.Log("[PastelAnimeUI] Đã áp dụng trọn bộ giao diện Pastel Anime × Frosted Milk Glassmorphism cho MainMenu.unity & ProceduralIsland.unity!");
    }

    #region 1. SDF Anti-Aliased Sprite Generator
    private static void GenerateAllPastelSprites()
    {
        Directory.CreateDirectory(SpriteFolder);

        SaveRoundedRectPng($"{SpriteFolder}/Pastel_Card_28.png", 128, 128, 28f, borderPx: 2.2f, fillCol: Color.white, borderCol: Color.white);
        SaveRoundedRectPng($"{SpriteFolder}/Pastel_Card_20.png", 128, 128, 20f, borderPx: 2.0f, fillCol: Color.white, borderCol: Color.white);
        SaveRoundedRectPng($"{SpriteFolder}/Pastel_Pill.png", 128, 64, 30f, borderPx: 1.8f, fillCol: Color.white, borderCol: Color.white);
        SaveRoundedRectPng($"{SpriteFolder}/Pastel_Slot.png", 128, 128, 24f, borderPx: 2.2f, fillCol: Color.white, borderCol: Color.white);
        SaveActiveHotbarSlotPng($"{SpriteFolder}/Pastel_Slot_Active.png", 128, 128, 24f);
        SaveCirclePng($"{SpriteFolder}/Pastel_Circle.png", 128);
        SaveRingPng($"{SpriteFolder}/Pastel_Ring.png", 128, outerR: 60f, innerR: 48f);
        SaveChibiAvatarPng($"{SpriteFolder}/Pastel_AvatarIcon.png", 128);
        SaveSoftEdgeVignettePng($"{SpriteFolder}/Pastel_Vignette.png", 256);

        AssetDatabase.Refresh();

        ConfigureSpriteImporter($"{SpriteFolder}/Pastel_Card_28.png", new Vector4(36, 36, 36, 36));
        ConfigureSpriteImporter($"{SpriteFolder}/Pastel_Card_20.png", new Vector4(28, 28, 28, 28));
        ConfigureSpriteImporter($"{SpriteFolder}/Pastel_Pill.png", new Vector4(34, 0, 34, 0));
        ConfigureSpriteImporter($"{SpriteFolder}/Pastel_Slot.png", new Vector4(30, 30, 30, 30));
        ConfigureSpriteImporter($"{SpriteFolder}/Pastel_Slot_Active.png", new Vector4(32, 32, 32, 32));
        ConfigureSpriteImporter($"{SpriteFolder}/Pastel_Circle.png", Vector4.zero);
        ConfigureSpriteImporter($"{SpriteFolder}/Pastel_Ring.png", Vector4.zero);
        ConfigureSpriteImporter($"{SpriteFolder}/Pastel_AvatarIcon.png", Vector4.zero);
        ConfigureSpriteImporter($"{SpriteFolder}/Pastel_Vignette.png", Vector4.zero);
    }

    private static void ConfigureSpriteImporter(string assetPath, Vector4 border)
    {
        TextureImporter ti = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        if (ti == null) return;
        ti.textureType = TextureImporterType.Sprite;
        ti.spriteImportMode = SpriteImportMode.Single;
        ti.spritePixelsPerUnit = 100f;
        ti.spriteBorder = border;
        ti.alphaIsTransparency = true;
        ti.mipmapEnabled = false;
        ti.filterMode = FilterMode.Bilinear;
        ti.wrapMode = TextureWrapMode.Clamp;
        ti.textureCompression = TextureImporterCompression.Uncompressed;
        ti.SaveAndReimport();
    }

    private static float SdRoundedBox(Vector2 p, Vector2 halfSize, float radius)
    {
        Vector2 q = new Vector2(Mathf.Abs(p.x) - halfSize.x + radius, Mathf.Abs(p.y) - halfSize.y + radius);
        Vector2 qMax = new Vector2(Mathf.Max(q.x, 0f), Mathf.Max(q.y, 0f));
        return qMax.magnitude + Mathf.Min(Mathf.Max(q.x, q.y), 0f) - radius;
    }

    private static void SaveRoundedRectPng(string path, int w, int h, float r, float borderPx, Color fillCol, Color borderCol)
    {
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        Color[] px = new Color[w * h];
        Vector2 center = new Vector2((w - 1) * 0.5f, (h - 1) * 0.5f);
        Vector2 half = new Vector2(w * 0.5f - 2f, h * 0.5f - 2f);

        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                float d = SdRoundedBox(new Vector2(x, y) - center, half, r);
                float alpha = Mathf.Clamp01(0.5f - d);
                float borderT = Mathf.Clamp01((d + borderPx) / Mathf.Max(0.5f, borderPx));
                Color c = Color.Lerp(fillCol, borderCol, borderT);
                c.a *= alpha;
                px[y * w + x] = c;
            }
        }
        tex.SetPixels(px);
        tex.Apply();
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
    }

    private static void SaveActiveHotbarSlotPng(string path, int w, int h, float r)
    {
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        Color[] px = new Color[w * h];
        Vector2 center = new Vector2((w - 1) * 0.5f, (h - 1) * 0.5f);
        Vector2 half = new Vector2(w * 0.5f - 5f, h * 0.5f - 5f);
        Color honey = PastelPalette.Honey;

        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                float d = SdRoundedBox(new Vector2(x, y) - center, half, r);
                if (d > 0.5f)
                {
                    // Soft Honey outer glow
                    float glow = Mathf.Clamp01(1f - (d / 5f)) * 0.35f;
                    px[y * w + x] = new Color(honey.r, honey.g, honey.b, glow);
                }
                else if (d > -4.2f)
                {
                    // Crisp Honey #FFC857 active border
                    float a = Mathf.Clamp01(0.5f - d);
                    px[y * w + x] = new Color(honey.r, honey.g, honey.b, a);
                }
                else
                {
                    // Bright crisp white milk interior
                    px[y * w + x] = new Color(1f, 1f, 1f, 0.97f);
                }
            }
        }
        tex.SetPixels(px);
        tex.Apply();
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
    }

    private static void SaveCirclePng(string path, int size)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Color[] px = new Color[size * size];
        Vector2 c = new Vector2((size - 1) * 0.5f, (size - 1) * 0.5f);
        float r = size * 0.5f - 2f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), c) - r;
                px[y * size + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(0.5f - d));
            }
        }
        tex.SetPixels(px);
        tex.Apply();
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
    }

    private static void SaveRingPng(string path, int size, float outerR, float innerR)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Color[] px = new Color[size * size];
        Vector2 c = new Vector2((size - 1) * 0.5f, (size - 1) * 0.5f);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dist = Vector2.Distance(new Vector2(x, y), c);
                float aOut = Mathf.Clamp01(outerR - dist + 0.5f);
                float aIn = Mathf.Clamp01(dist - innerR + 0.5f);
                px[y * size + x] = new Color(1f, 1f, 1f, aOut * aIn);
            }
        }
        tex.SetPixels(px);
        tex.Apply();
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
    }

    private static void SaveChibiAvatarPng(string path, int size)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Color[] px = new Color[size * size];
        Vector2 c = new Vector2(size * 0.5f, size * 0.5f);
        float bgR = size * 0.48f;

        Color bgTop = PastelPalette.Hex("#FFE6EC");
        Color bgBot = PastelPalette.Hex("#FFF4D6");
        Color skin = PastelPalette.Hex("#FFE2C9");
        Color hair = PastelPalette.Hex("#7D5A50");
        Color ink = PastelPalette.Ink;
        Color blush = PastelPalette.Peach;
        Color shirt = PastelPalette.Mint;

        for (int y = 0; y < size; y++)
        {
            float ny = (float)y / size;
            for (int x = 0; x < size; x++)
            {
                Vector2 p = new Vector2(x, y);
                float dBg = Vector2.Distance(p, c) - bgR;
                float clipA = Mathf.Clamp01(0.5f - dBg);
                if (clipA <= 0.001f)
                {
                    px[y * size + x] = Color.clear;
                    continue;
                }

                Color col = Color.Lerp(bgBot, bgTop, ny);

                // Shirt shoulders (bottom semicircle)
                if (Vector2.Distance(p, new Vector2(size * 0.5f, size * 0.12f)) < size * 0.30f)
                    col = shirt;

                // Face circle
                Vector2 faceC = new Vector2(size * 0.5f, size * 0.54f);
                float faceR = size * 0.29f;
                if (Vector2.Distance(p, faceC) < faceR)
                    col = skin;

                // Hair bangs cap (top of head)
                if (Vector2.Distance(p, new Vector2(size * 0.5f, size * 0.63f)) < size * 0.30f && y > size * 0.58f)
                    col = hair;

                // Rosy cheeks
                float dBlushL = Vector2.Distance(new Vector2((x - size * 0.33f) * 0.8f, (y - size * 0.45f) * 1.3f), Vector2.zero);
                float dBlushR = Vector2.Distance(new Vector2((x - size * 0.67f) * 0.8f, (y - size * 0.45f) * 1.3f), Vector2.zero);
                if (dBlushL < 6.5f || dBlushR < 6.5f)
                    col = Color.Lerp(col, blush, 0.55f);

                // Cute eyes
                if (Vector2.Distance(p, new Vector2(size * 0.40f, size * 0.50f)) < 4.5f ||
                    Vector2.Distance(p, new Vector2(size * 0.60f, size * 0.50f)) < 4.5f)
                    col = ink;

                // Tiny smile
                float mx = x - size * 0.5f;
                float my = y - (size * 0.42f + (mx * mx) * 0.045f);
                if (Mathf.Abs(mx) < 6f && Mathf.Abs(my) < 1.6f)
                    col = ink;

                // Crisp white border ring
                if (dBg > -3.5f)
                    col = Color.white;

                col.a = clipA;
                px[y * size + x] = col;
            }
        }
        tex.SetPixels(px);
        tex.Apply();
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
    }

    private static void SaveSoftEdgeVignettePng(string path, int size)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Color[] px = new Color[size * size];
        for (int y = 0; y < size; y++)
        {
            float ny = ((float)y / (size - 1)) * 2f - 1f;
            for (int x = 0; x < size; x++)
            {
                float nx = ((float)x / (size - 1)) * 2f - 1f;
                // Trong suốt hoàn toàn ở giữa, đậm dần mượt về 4 góc & cạnh màn hình!
                float edgeDist = Mathf.Sqrt(nx * nx + ny * ny);
                float a = Mathf.Clamp01((edgeDist - 0.52f) / 0.78f);
                a = a * a * (3f - 2f * a);
                px[y * size + x] = new Color(1f, 1f, 1f, a);
            }
        }
        tex.SetPixels(px);
        tex.Apply();
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
    }
    #endregion

    #region 2. MainMenu Pastel Dreamscape Restyle
    private static void ApplyPastelThemeToMainMenu()
    {
        Scene scene = EditorSceneManager.OpenScene(MainMenuScenePath, OpenSceneMode.Single);
        CleanupMissingScriptsInScene(scene);

        // Nền Pastel Dreamscape sáng tươi (Sky #86D3F6 -> Mint Horizon #E3F6E9 -> Sea #5EC2DE)
        Camera cam = Object.FindAnyObjectByType<Camera>();
        if (cam != null)
            cam.backgroundColor = PastelPalette.Hex("#86D3F6");

        GameObject bg = GameObject.Find("Background");
        if (bg != null)
        {
            Image bgImg = bg.GetComponent<Image>();
            if (bgImg != null) bgImg.color = PastelPalette.Hex("#9EE0F7");

            Transform oldBand = bg.transform.Find("HorizonGlow");
            if (oldBand != null) Object.DestroyImmediate(oldBand.gameObject);

            // Tạo 3 lớp chân trời pastel: Biển ngọc phía dưới, Bãi cát kem, Vầng nắng mềm
            CreateBackdropBand(bg.transform, "SeaLayer", new Vector2(0f, 0f), new Vector2(1f, 0.26f), PastelPalette.Hex("#6BCBE2"));
            CreateBackdropBand(bg.transform, "SandGlow", new Vector2(0f, 0.25f), new Vector2(1f, 0.34f), PastelPalette.Hex("#FFF1D0", 0.85f));
            CreateBackdropBand(bg.transform, "MeadowGlow", new Vector2(0f, 0.33f), new Vector2(1f, 0.45f), PastelPalette.Hex("#C5F2DC", 0.65f));

            GameObject sun = new GameObject("PastelSun", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            sun.transform.SetParent(bg.transform, false);
            Image sunImg = sun.GetComponent<Image>();
            sunImg.sprite = PastelSprites.Circle;
            sunImg.color = PastelPalette.Hex("#FFF6CE", 0.82f);
            RectTransform srt = sun.GetComponent<RectTransform>();
            srt.anchorMin = new Vector2(0.16f, 0.82f);
            srt.anchorMax = new Vector2(0.16f, 0.82f);
            srt.sizeDelta = new Vector2(220f, 220f);
        }

        MainMenuController ctrl = Object.FindAnyObjectByType<MainMenuController>();
        if (ctrl != null)
        {
            // Home Card: Frosted Milk Glass rounded-[32px]
            StyleMilkModalCard(ctrl.homePanel);
            if (ctrl.homePanel != null)
            {
                RectTransform hrt = ctrl.homePanel.GetComponent<RectTransform>();
                hrt.sizeDelta = new Vector2(520f, 680f);
                StyleTextIn(ctrl.homePanel.transform, "GameTitle", PastelPalette.Ink, "SLIME FARM & CHILL");
                StyleTextIn(ctrl.homePanel.transform, "GameSub", PastelPalette.InkSoft);
                if (ctrl.continueSubtitleText != null) ctrl.continueSubtitleText.color = PastelPalette.InkSoft;
            }
            StylePillButton(ctrl.continueButton, PastelPalette.Mint, Color.white);
            StylePillButton(ctrl.openCreateIslandButton, PastelPalette.Starsea, Color.white);
            StylePillButton(ctrl.newGameButton, PastelPalette.WhiteSoft, PastelPalette.Ink);
            StylePillButton(ctrl.openLoadButton, PastelPalette.WhiteSoft, PastelPalette.Ink);
            StylePillButton(ctrl.openSettingsButton, PastelPalette.WhiteSoft, PastelPalette.Ink);
            StylePillButton(ctrl.quitButton, PastelPalette.Peach, Color.white);

            // Create Island Card: Frosted Milk + 4 Pastel Biome Cards
            StyleMilkModalCard(ctrl.createIslandPanel);
            if (ctrl.createIslandPanel != null)
            {
                StyleAllTextsForMilk(ctrl.createIslandPanel.transform);
                StyleInputPill(ctrl.islandNameInput);
                StyleInputPill(ctrl.islandSeedInput);
                StylePillButton(ctrl.randomizeSeedButton, PastelPalette.HoneyLight, PastelPalette.Ink);
                StyleBiomeButton(ctrl.biomeMeadowButton, IslandBiome.Meadow, active: true);
                StyleBiomeButton(ctrl.biomeTropicalButton, IslandBiome.Tropical, active: false);
                StyleBiomeButton(ctrl.biomeCrystalButton, IslandBiome.Crystal, active: false);
                StyleBiomeButton(ctrl.biomeFrostButton, IslandBiome.Frost, active: false);

                Transform descBox = ctrl.createIslandPanel.transform.Find("BiomeDescBox");
                if (descBox != null)
                    PastelSprites.ApplySliced(descBox.GetComponent<Image>(), PastelSprites.Card20, PastelPalette.GlassMilkSoft);
                if (ctrl.biomeDescriptionText != null) ctrl.biomeDescriptionText.color = PastelPalette.InkSoft;

                StylePillButton(ctrl.createIslandBackButton, PastelPalette.WhiteSoft, PastelPalette.Ink);
                StylePillButton(ctrl.launchIslandButton, PastelPalette.Mint, Color.white);
            }

            // Load Panel
            StyleMilkModalCard(ctrl.loadPanel);
            if (ctrl.loadPanel != null)
            {
                StyleAllTextsForMilk(ctrl.loadPanel.transform);
                if (ctrl.slotRows != null)
                {
                    foreach (var row in ctrl.slotRows)
                    {
                        if (row == null) continue;
                        if (row.infoText != null && row.infoText.transform.parent != null)
                            PastelSprites.ApplySliced(row.infoText.transform.parent.GetComponent<Image>(), PastelSprites.Card20, PastelPalette.GlassMilkSoft);
                        if (row.infoText != null) row.infoText.color = PastelPalette.Ink;
                        StylePillButton(row.loadButton, PastelPalette.Mint, Color.white);
                        StylePillButton(row.deleteButton, PastelPalette.Peach, Color.white);
                    }
                }
                StylePillButton(ctrl.loadBackButton, PastelPalette.WhiteSoft, PastelPalette.Ink);
            }

            // Settings Panel
            StyleMilkModalCard(ctrl.settingsPanel);
            if (ctrl.settingsPanel != null)
            {
                StyleAllTextsForMilk(ctrl.settingsPanel.transform);
                StyleSliderPastel(ctrl.masterSlider, PastelPalette.Mint);
                StyleSliderPastel(ctrl.bgmSlider, PastelPalette.Starsea);
                StyleSliderPastel(ctrl.sfxSlider, PastelPalette.Honey);
                StyleSliderPastel(ctrl.ambientSlider, PastelPalette.Lavender);
                StylePillButton(ctrl.qualityButton, PastelPalette.Starsea, Color.white);
                StylePillButton(ctrl.settingsBackButton, PastelPalette.Mint, Color.white);
            }

            // Loading Overlay
            if (ctrl.loadingPanel != null)
            {
                Image lbg = ctrl.loadingPanel.GetComponent<Image>();
                if (lbg != null) lbg.color = PastelPalette.Hex("#8FD8F5", 0.96f);
                Transform box = ctrl.loadingPanel.transform.Find("LoadBox");
                if (box != null)
                {
                    StyleMilkModalCard(box.gameObject);
                    StyleAllTextsForMilk(box);
                }
                if (ctrl.loadingBarFill != null)
                    PastelSprites.ApplySliced(ctrl.loadingBarFill, PastelSprites.Pill, PastelPalette.Mint);
            }
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, MainMenuScenePath);
    }
    #endregion

    #region 3. ProceduralIsland Full Pastel Anime HUD & Modals
    private static void ApplyPastelThemeToProceduralIsland()
    {
        Scene scene = EditorSceneManager.OpenScene(ProceduralScenePath, OpenSceneMode.Single);
        CleanupMissingScriptsInScene(scene);

        // 1. Dựng Pastel Gameplay HUD Overlay mới (Top-Left Avatar Radial Stamina + Pill, Top-Right 4 Nút Tròn, Hotbar Label Pill)
        BuildPastelGameplayHUD();

        // 2. Restyle HotbarPanel sang capsule sữa mờ & ô squircle
        RestyleHotbarPanel();

        // 3. Restyle QuestTrackerHUD góc trên phải (gọn dưới 4 nút tròn)
        RestyleQuestTrackerHUD();

        // 4. Restyle Minimap thành La Bàn Tròn Pastel có chữ N
        RestyleCircularMinimap();

        // 5. Restyle toàn bộ Modal trong 5 Canvas (Frosted Milk Glass + Starsea Glass + Visual Novel Dialogue neo đáy!)
        RestyleAllInGameModals();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, ProceduralScenePath);
    }

    private static void BuildPastelGameplayHUD()
    {
        GameObject mainCanvas = GameObject.Find("Canvas");
        if (mainCanvas == null) return;

        // Ẩn cụm HUD cũ dạng hộp vuông tối (vẫn giữ nguyên object để không vỡ ref cũ nếu có)
        HideIfFound("PlayerStatsHUD");
        HideIfFound("SeasonWeatherHUD");

        Transform oldPastel = mainCanvas.transform.Find("PastelGameplayHUD");
        if (oldPastel != null) Object.DestroyImmediate(oldPastel.gameObject);

        GameObject hudRoot = new GameObject("PastelGameplayHUD", typeof(RectTransform));
        hudRoot.transform.SetParent(mainCanvas.transform, false);
        StretchFull(hudRoot.GetComponent<RectTransform>(), 0f, 0f);
        PastelHUDAddon addon = hudRoot.AddComponent<PastelHUDAddon>();

        // === 0. VIỀN MÀN HÌNH MỀM KHI BỊ RÚT MÁU / KIỆT SỨC (KHÔNG CHE MẮT Ở GIỮA) ===
        GameObject dmgVig = new GameObject("DamageVignetteOverlay", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        dmgVig.transform.SetParent(hudRoot.transform, false);
        StretchFull(dmgVig.GetComponent<RectTransform>(), 0f, 0f);
        Image dvImg = dmgVig.GetComponent<Image>();
        dvImg.sprite = PastelSprites.Vignette;
        dvImg.color = new Color(0.95f, 0.28f, 0.38f, 0f);
        dvImg.raycastTarget = false;
        addon.damageVignetteImage = dvImg;

        GameObject stVig = new GameObject("StaminaWarningVignetteOverlay", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        stVig.transform.SetParent(hudRoot.transform, false);
        StretchFull(stVig.GetComponent<RectTransform>(), 0f, 0f);
        Image svImg = stVig.GetComponent<Image>();
        svImg.sprite = PastelSprites.Vignette;
        svImg.color = new Color(1.00f, 0.72f, 0.25f, 0f);
        svImg.raycastTarget = false;
        addon.staminaWarningVignetteImage = svImg;

        // === A. TOP-LEFT: AVATAR TRÒN + RADIAL STAMINA RING + PILL THỜI GIAN/VÀNG + THANH HP HỒNG ĐÀO ===
        GameObject topLeft = new GameObject("TopLeftCluster", typeof(RectTransform));
        topLeft.transform.SetParent(hudRoot.transform, false);
        RectTransform tlRt = topLeft.GetComponent<RectTransform>();
        tlRt.anchorMin = new Vector2(0f, 1f);
        tlRt.anchorMax = new Vector2(0f, 1f);
        tlRt.pivot = new Vector2(0f, 1f);
        tlRt.anchoredPosition = new Vector2(26f, -24f);
        tlRt.sizeDelta = new Vector2(520f, 92f);

        // Vòng tròn nền trắng mờ + Ring Stamina Mint (#48C78E) + Ghost Ring vàng kéo đuôi!
        GameObject avatarWrap = new GameObject("AvatarRingWrap", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        avatarWrap.transform.SetParent(topLeft.transform, false);
        Image wrapImg = avatarWrap.GetComponent<Image>();
        wrapImg.sprite = PastelSprites.Circle;
        wrapImg.color = PastelPalette.GlassMilkStrong;
        AddSoftShadow(avatarWrap);
        RectTransform awRt = avatarWrap.GetComponent<RectTransform>();
        awRt.anchorMin = new Vector2(0f, 0.5f);
        awRt.anchorMax = new Vector2(0f, 0.5f);
        awRt.pivot = new Vector2(0f, 0.5f);
        awRt.anchoredPosition = Vector2.zero;
        awRt.sizeDelta = new Vector2(78f, 78f);
        addon.avatarRingRect = awRt;

        // Ring track xám nhạt
        GameObject ringTrack = new GameObject("StaminaRingTrack", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        ringTrack.transform.SetParent(avatarWrap.transform, false);
        Image rtImg = ringTrack.GetComponent<Image>();
        rtImg.sprite = PastelSprites.Ring;
        rtImg.color = new Color(0.29f, 0.23f, 0.20f, 0.12f);
        StretchFull(ringTrack.GetComponent<RectTransform>(), 0f, 0f);

        // Ghost Ring vàng mật ong tụt chậm kéo đuôi khi bị rút Stamina!
        GameObject ringGhost = new GameObject("StaminaGhostRingFill", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        ringGhost.transform.SetParent(avatarWrap.transform, false);
        Image rgImg = ringGhost.GetComponent<Image>();
        rgImg.sprite = PastelSprites.Ring;
        rgImg.color = new Color(1.00f, 0.80f, 0.36f, 0.90f);
        rgImg.type = Image.Type.Filled;
        rgImg.fillMethod = Image.FillMethod.Radial360;
        rgImg.fillOrigin = (int)Image.Origin360.Top;
        rgImg.fillClockwise = true;
        rgImg.fillAmount = 1f;
        StretchFull(ringGhost.GetComponent<RectTransform>(), 0f, 0f);
        addon.staminaGhostRingFill = rgImg;

        // Ring Fill Mint Radial360
        GameObject ringFill = new GameObject("StaminaRingFill", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        ringFill.transform.SetParent(avatarWrap.transform, false);
        Image rfImg = ringFill.GetComponent<Image>();
        rfImg.sprite = PastelSprites.Ring;
        rfImg.color = PastelPalette.Mint;
        rfImg.type = Image.Type.Filled;
        rfImg.fillMethod = Image.FillMethod.Radial360;
        rfImg.fillOrigin = (int)Image.Origin360.Top;
        rfImg.fillClockwise = true;
        rfImg.fillAmount = 1f;
        StretchFull(ringFill.GetComponent<RectTransform>(), 0f, 0f);
        addon.staminaRingFill = rfImg;

        // Chibi Farmer Portrait ở giữa
        GameObject portrait = new GameObject("AvatarPortrait", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        portrait.transform.SetParent(avatarWrap.transform, false);
        Image pImg = portrait.GetComponent<Image>();
        pImg.sprite = PastelSprites.Avatar ?? PastelSprites.Circle;
        pImg.color = Color.white;
        StretchFull(portrait.GetComponent<RectTransform>(), 9f, 9f);

        // Badge Lv.X vàng mật ong ở góc dưới phải Avatar
        GameObject lvBadge = new GameObject("LevelBadge", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        lvBadge.transform.SetParent(avatarWrap.transform, false);
        PastelSprites.ApplySliced(lvBadge.GetComponent<Image>(), PastelSprites.Pill, PastelPalette.Honey);
        RectTransform lvRt = lvBadge.GetComponent<RectTransform>();
        lvRt.anchorMin = new Vector2(1f, 0f);
        lvRt.anchorMax = new Vector2(1f, 0f);
        lvRt.pivot = new Vector2(0.85f, 0.15f);
        lvRt.anchoredPosition = Vector2.zero;
        lvRt.sizeDelta = new Vector2(46f, 22f);
        addon.levelBadgeText = CreateTmp(lvBadge.transform, "LvTxt", "Lv.1", 12, FontStyles.Bold, TextAlignmentOptions.Center, PastelPalette.Ink);
        StretchFull(addon.levelBadgeText.rectTransform, 2f, 0f);

        // Pill Thời gian • Mùa • Vàng (Frosted Milk)
        GameObject infoPill = new GameObject("TimeGoldPill", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        infoPill.transform.SetParent(topLeft.transform, false);
        PastelSprites.ApplySliced(infoPill.GetComponent<Image>(), PastelSprites.Pill, PastelPalette.GlassMilk);
        AddSoftShadow(infoPill);
        RectTransform ipRt = infoPill.GetComponent<RectTransform>();
        ipRt.anchorMin = new Vector2(0f, 1f);
        ipRt.anchorMax = new Vector2(0f, 1f);
        ipRt.pivot = new Vector2(0f, 1f);
        ipRt.anchoredPosition = new Vector2(92f, -4f);
        ipRt.sizeDelta = new Vector2(415f, 40f);

        HorizontalLayoutGroup ipHlg = infoPill.AddComponent<HorizontalLayoutGroup>();
        ipHlg.padding = new RectOffset(16, 16, 4, 4);
        ipHlg.spacing = 12f;
        ipHlg.childAlignment = TextAnchor.MiddleLeft;
        ipHlg.childControlWidth = true;
        ipHlg.childControlHeight = true;
        ipHlg.childForceExpandWidth = false;

        addon.timeSeasonText = CreateTmp(infoPill.transform, "TimeSeasonTxt", "<b>07:30</b>  •  Xuân • Ngày 1  •  Nắng", 15, FontStyles.Normal, TextAlignmentOptions.MidlineLeft, PastelPalette.Ink);
        addon.timeSeasonText.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

        // Vòng tròn G vàng mật ong
        GameObject coinDot = new GameObject("GoldBadge", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        coinDot.transform.SetParent(infoPill.transform, false);
        Image cdImg = coinDot.GetComponent<Image>();
        cdImg.sprite = PastelSprites.Circle;
        cdImg.color = PastelPalette.Honey;
        LayoutElement cdLe = coinDot.AddComponent<LayoutElement>();
        cdLe.preferredWidth = 22f;
        cdLe.preferredHeight = 22f;
        TMP_Text gLbl = CreateTmp(coinDot.transform, "G", "G", 12, FontStyles.Bold, TextAlignmentOptions.Center, Color.white);
        StretchFull(gLbl.rectTransform, 0f, 0f);

        addon.goldValueText = CreateTmp(infoPill.transform, "GoldVal", "100", 16, FontStyles.Bold, TextAlignmentOptions.MidlineLeft, PastelPalette.Ink);
        LayoutElement gvLe = addon.goldValueText.gameObject.AddComponent<LayoutElement>();
        gvLe.preferredWidth = 72f;

        // Thanh HP Hồng Đào gọn ngay bên dưới Info Pill + Ghost Bar kéo đuôi!
        GameObject hpPill = new GameObject("PeachHPPill", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        hpPill.transform.SetParent(topLeft.transform, false);
        PastelSprites.ApplySliced(hpPill.GetComponent<Image>(), PastelSprites.Pill, PastelPalette.GlassMilkSoft);
        RectTransform hpRt = hpPill.GetComponent<RectTransform>();
        hpRt.anchorMin = new Vector2(0f, 1f);
        hpRt.anchorMax = new Vector2(0f, 1f);
        hpRt.pivot = new Vector2(0f, 1f);
        hpRt.anchoredPosition = new Vector2(96f, -50f);
        hpRt.sizeDelta = new Vector2(210f, 26f);
        addon.hpPillRect = hpRt;

        GameObject heartBadge = new GameObject("HeartDot", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        heartBadge.transform.SetParent(hpPill.transform, false);
        Image hbImg = heartBadge.GetComponent<Image>();
        hbImg.sprite = PastelSprites.Circle;
        hbImg.color = PastelPalette.Peach;
        RectTransform hbRt = heartBadge.GetComponent<RectTransform>();
        hbRt.anchorMin = new Vector2(0f, 0.5f);
        hbRt.anchorMax = new Vector2(0f, 0.5f);
        hbRt.pivot = new Vector2(0f, 0.5f);
        hbRt.anchoredPosition = new Vector2(4f, 0f);
        hbRt.sizeDelta = new Vector2(18f, 18f);
        TMP_Text hIcon = CreateTmp(heartBadge.transform, "H", "♥", 11, FontStyles.Bold, TextAlignmentOptions.Center, Color.white);
        StretchFull(hIcon.rectTransform, 0f, 0f);

        GameObject hpTrack = new GameObject("HPTrack", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        hpTrack.transform.SetParent(hpPill.transform, false);
        PastelSprites.ApplySliced(hpTrack.GetComponent<Image>(), PastelSprites.Pill, new Color(0.29f, 0.23f, 0.20f, 0.12f));
        RectTransform htRt = hpTrack.GetComponent<RectTransform>();
        htRt.anchorMin = new Vector2(0f, 0.5f);
        htRt.anchorMax = new Vector2(1f, 0.5f);
        htRt.offsetMin = new Vector2(28f, -5f);
        htRt.offsetMax = new Vector2(-42f, 5f);

        // Ghost Bar vàng kem tụt chậm phía sau khi bị rút máu!
        GameObject hpGhostGo = new GameObject("HPGhostFill", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        hpGhostGo.transform.SetParent(hpTrack.transform, false);
        Image hgImg = hpGhostGo.GetComponent<Image>();
        hgImg.sprite = PastelSprites.Pill;
        hgImg.color = PastelPalette.Honey;
        hgImg.type = Image.Type.Filled;
        hgImg.fillMethod = Image.FillMethod.Horizontal;
        hgImg.fillAmount = 1f;
        StretchFull(hpGhostGo.GetComponent<RectTransform>(), 0f, 0f);
        addon.hpGhostFill = hgImg;

        GameObject hpFillGo = new GameObject("HPFill", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        hpFillGo.transform.SetParent(hpTrack.transform, false);
        Image hfImg = hpFillGo.GetComponent<Image>();
        hfImg.sprite = PastelSprites.Pill;
        hfImg.color = PastelPalette.Peach;
        hfImg.type = Image.Type.Filled;
        hfImg.fillMethod = Image.FillMethod.Horizontal;
        hfImg.fillAmount = 1f;
        StretchFull(hpFillGo.GetComponent<RectTransform>(), 0f, 0f);
        addon.hpBarFill = hfImg;

        addon.hpValueText = CreateTmp(hpPill.transform, "HPNum", "100", 13, FontStyles.Bold, TextAlignmentOptions.MidlineRight, PastelPalette.InkSoft);
        RectTransform hnRt = addon.hpValueText.rectTransform;
        hnRt.anchorMin = new Vector2(1f, 0f);
        hnRt.anchorMax = new Vector2(1f, 1f);
        hnRt.pivot = new Vector2(1f, 0.5f);
        hnRt.anchoredPosition = new Vector2(-10f, 0f);
        hnRt.sizeDelta = new Vector2(36f, 0f);

        // === B. TOP-RIGHT: 4 NÚT TRÒN TIỆN ÍCH (BẢN ĐỒ, BALO, NHẬT KÝ, MENU) ===
        GameObject topRight = new GameObject("TopRightQuickButtons", typeof(RectTransform));
        topRight.transform.SetParent(hudRoot.transform, false);
        RectTransform trRt = topRight.GetComponent<RectTransform>();
        trRt.anchorMin = new Vector2(1f, 1f);
        trRt.anchorMax = new Vector2(1f, 1f);
        trRt.pivot = new Vector2(1f, 1f);
        trRt.anchoredPosition = new Vector2(-26f, -24f);
        trRt.sizeDelta = new Vector2(228f, 48f);

        HorizontalLayoutGroup trHlg = topRight.AddComponent<HorizontalLayoutGroup>();
        trHlg.spacing = 10f;
        trHlg.childAlignment = TextAnchor.MiddleRight;
        trHlg.childControlWidth = false;
        trHlg.childControlHeight = false;

        addon.mapQuickButton = CreateCircleQuickButton(topRight.transform, "Btn_QuickMap", "M", PastelPalette.Starsea);
        addon.bagQuickButton = CreateCircleQuickButton(topRight.transform, "Btn_QuickBag", "I", PastelPalette.Ink);
        addon.journalQuickButton = CreateCircleQuickButton(topRight.transform, "Btn_QuickJournal", "J", PastelPalette.Mint);
        addon.menuQuickButton = CreateCircleQuickButton(topRight.transform, "Btn_QuickMenu", "≡", PastelPalette.InkSoft);

        // === C. BOTTOM-CENTER: NHÃN TÊN VẬT PHẨM ĐANG CẦM NỔI PHÍA TRÊN HOTBAR ===
        GameObject itemPill = new GameObject("HotbarSelectedLabelPill", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        itemPill.transform.SetParent(hudRoot.transform, false);
        PastelSprites.ApplySliced(itemPill.GetComponent<Image>(), PastelSprites.Pill, PastelPalette.GlassMilkSoft);
        RectTransform hlpRt = itemPill.GetComponent<RectTransform>();
        hlpRt.anchorMin = new Vector2(0.5f, 0f);
        hlpRt.anchorMax = new Vector2(0.5f, 0f);
        hlpRt.pivot = new Vector2(0.5f, 0f);
        hlpRt.anchoredPosition = new Vector2(0f, 118f);
        hlpRt.sizeDelta = new Vector2(280f, 30f);
        addon.hotbarLabelPill = itemPill;
        addon.hotbarLabelText = CreateTmp(itemPill.transform, "ItemName", "Cuốc Nông Trại", 15, FontStyles.Bold, TextAlignmentOptions.Center, PastelPalette.Ink);
        StretchFull(addon.hotbarLabelText.rectTransform, 12f, 2f);
    }

    private static void RestyleHotbarPanel()
    {
        GameObject hb = GameObject.Find("HotbarPanel");
        if (hb == null) return;

        Image bg = hb.GetComponent<Image>();
        if (bg == null) bg = hb.AddComponent<Image>();
        PastelSprites.ApplySliced(bg, PastelSprites.Card28, PastelPalette.GlassMilkSoft);
        AddSoftShadow(hb);

        RectTransform rt = hb.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0f);
        rt.anchorMax = new Vector2(0.5f, 0f);
        rt.pivot = new Vector2(0.5f, 0f);
        rt.anchoredPosition = new Vector2(0f, 24f);

        GameObject pill = GameObject.Find("HotbarSelectedLabelPill");
        if (pill != null)
        {
            float h = rt.sizeDelta.y > 10f ? rt.sizeDelta.y : 90f;
            pill.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, 24f + h + 14f);
        }

        HorizontalLayoutGroup hlg = hb.GetComponent<HorizontalLayoutGroup>();
        if (hlg != null)
        {
            hlg.padding = new RectOffset(14, 14, 10, 10);
            hlg.spacing = 8f;
        }

        HotbarSlotUI[] slots = hb.GetComponentsInChildren<HotbarSlotUI>(true);
        foreach (HotbarSlotUI s in slots)
        {
            if (s.backgroundImage != null)
                PastelSprites.ApplySliced(s.backgroundImage, PastelSprites.Slot, PastelPalette.GlassMilkSoft);
            if (s.labelText != null)
            {
                s.labelText.color = PastelPalette.Ink;
                s.labelText.fontSize = Mathf.Min(s.labelText.fontSize, 13f);
            }
            s.defaultBorderColor = new Color(1f, 1f, 1f, 0.85f);
        }
    }

    private static void RestyleQuestTrackerHUD()
    {
        GameObject qt = GameObject.Find("QuestTrackerHUD");
        if (qt == null) return;

        PastelSprites.ApplySliced(qt.GetComponent<Image>(), PastelSprites.Card20, PastelPalette.GlassMilk);
        RemoveOldOutlines(qt);
        AddSoftShadow(qt);

        RectTransform rt = qt.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(1f, 1f);
        rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot = new Vector2(1f, 1f);
        rt.anchoredPosition = new Vector2(-26f, -84f);
        rt.sizeDelta = new Vector2(280f, 106f);

        TMP_Text[] texts = qt.GetComponentsInChildren<TMP_Text>(true);
        if (texts.Length > 0) texts[0].color = PastelPalette.Mint;
        for (int i = 1; i < texts.Length; i++) texts[i].color = PastelPalette.Ink;
    }

    private static void RestyleCircularMinimap()
    {
        GameObject mini = GameObject.Find("MinimapRoot");
        if (mini == null) return;

        RemoveOldOutlines(mini);
        Image outerImg = mini.GetComponent<Image>();
        if (outerImg != null)
        {
            outerImg.sprite = PastelSprites.Circle;
            outerImg.type = Image.Type.Simple;
            outerImg.color = PastelPalette.GlassMilk;
        }
        AddSoftShadow(mini);

        RectTransform rt = mini.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(1f, 0f);
        rt.anchorMax = new Vector2(1f, 0f);
        rt.pivot = new Vector2(1f, 0f);
        rt.anchoredPosition = new Vector2(-26f, 24f);
        rt.sizeDelta = new Vector2(126f, 126f);

        WorldMapUIController mapCtrl = Object.FindAnyObjectByType<WorldMapUIController>(FindObjectsInactive.Include);
        if (mapCtrl != null && mapCtrl.minimapArea != null)
        {
            Image areaImg = mapCtrl.minimapArea.GetComponent<Image>();
            if (areaImg != null)
            {
                areaImg.sprite = PastelSprites.Circle;
                areaImg.type = Image.Type.Simple;
                areaImg.color = PastelPalette.Hex("#8DDDF0");
            }
            if (mapCtrl.minimapArea.GetComponent<Mask>() == null)
            {
                Mask m = mapCtrl.minimapArea.gameObject.AddComponent<Mask>();
                m.showMaskGraphic = true;
            }
            StretchFull(mapCtrl.minimapArea, 9f, 9f);

            // Chữ N trắng nhỏ trên đỉnh la bàn (giống HTML prototype)
            Transform oldN = mini.transform.Find("CompassN");
            if (oldN != null) Object.DestroyImmediate(oldN.gameObject);
            GameObject nBadge = new GameObject("CompassN", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            nBadge.transform.SetParent(mini.transform, false);
            PastelSprites.ApplySliced(nBadge.GetComponent<Image>(), PastelSprites.Pill, Color.white);
            RectTransform nRt = nBadge.GetComponent<RectTransform>();
            nRt.anchorMin = new Vector2(0.5f, 1f);
            nRt.anchorMax = new Vector2(0.5f, 1f);
            nRt.pivot = new Vector2(0.5f, 0.5f);
            nRt.anchoredPosition = Vector2.zero;
            nRt.sizeDelta = new Vector2(24f, 18f);
            TMP_Text nTxt = CreateTmp(nBadge.transform, "N", "N", 11, FontStyles.Bold, TextAlignmentOptions.Center, PastelPalette.Ink);
            StretchFull(nTxt.rectTransform, 0f, 0f);

            if (mapCtrl.minimapCoordsText != null)
            {
                mapCtrl.minimapCoordsText.color = PastelPalette.Ink;
                mapCtrl.minimapCoordsText.fontSize = 11f;
                RectTransform cRt = mapCtrl.minimapCoordsText.rectTransform;
                cRt.anchorMin = new Vector2(0.5f, 0f);
                cRt.anchorMax = new Vector2(0.5f, 0f);
                cRt.pivot = new Vector2(0.5f, 1f);
                cRt.anchoredPosition = new Vector2(0f, -2f);
                cRt.sizeDelta = new Vector2(150f, 20f);
            }
        }
    }

    private static void RestyleAllInGameModals()
    {
        // 1. Starsea Voyage: Kính Biển Sao Pastel (#30487E 92%) + Nút Honey & Mint!
        GameObject voyagePanel = FindInactive("StarseaVoyagePanel");
        if (voyagePanel != null)
        {
            SetScrim(voyagePanel);
            Transform card = voyagePanel.transform.Find("VoyageCard");
            if (card != null)
            {
                RemoveOldOutlines(card.gameObject);
                PastelSprites.ApplySliced(card.GetComponent<Image>(), PastelSprites.Card28, PastelPalette.GlassStarsea);
                AddSoftShadow(card.gameObject);
                EnsureModalAnimator(card.gameObject);

                Transform listBox = card.Find("DestinationList");
                if (listBox != null)
                    PastelSprites.ApplySliced(listBox.GetComponent<Image>(), PastelSprites.Card20, new Color(1f, 1f, 1f, 0.08f));

                StarseaVoyageUI vui = Object.FindAnyObjectByType<StarseaVoyageUI>(FindObjectsInactive.Include);
                if (vui != null)
                {
                    if (vui.headerText != null) vui.headerText.color = Color.white;
                    if (vui.subtitleText != null) vui.subtitleText.color = new Color(0.90f, 0.94f, 1f, 0.85f);
                    StylePillButton(vui.closeButton, new Color(1f, 1f, 1f, 0.22f), Color.white);
                    StylePillButton(vui.rerollButton, PastelPalette.Starsea, Color.white);
                    StylePillButton(vui.returnHomeButton, PastelPalette.Mint, Color.white);
                }
            }
        }

        // 2. WildIsletBanner & SystemToastBanner -> Frosted Milk Pill
        RestylePillBanner("WildIsletBanner", PastelPalette.GlassStarsea, PastelPalette.Honey);
        RestylePillBanner("SystemToastBanner", PastelPalette.GlassMilk, PastelPalette.Ink);

        // 3. Visual Novel Dialogue neo đáy (VillagerDialoguePanel + SettlerRecruitPanel)
        RestyleVisualNovelModal("VillagerDialoguePanel", dockBottom: true);
        RestyleVisualNovelModal("SettlerRecruitPanel", dockBottom: false);

        // 4. Toàn bộ Modal Frosted Milk Glass tiêu chuẩn
        string[] milkModals =
        {
            "PauseBackdrop",
            "DaySummaryPanel",
            "JournalPanel",
            "CookingPanel",
            "SlimeRanchPanel",
            "FullWorldMapPanel",
            "InventoryPanel",
            "ShopPanel",
            "ForgePanel",
            "BlacksmithUI",
            "CraftingUI",
            "ChestUI"
        };

        foreach (string name in milkModals)
        {
            GameObject go = FindInactive(name);
            if (go != null)
                AutoRestyleGenericMilkModal(go);
        }
    }

    private static void RestyleVisualNovelModal(string rootName, bool dockBottom)
    {
        GameObject panel = FindInactive(rootName);
        if (panel == null) return;

        SetScrim(panel);
        if (panel.transform.childCount == 0) return;

        GameObject card = panel.transform.GetChild(0).gameObject;
        StyleMilkModalCard(card);
        StyleAllTextsForMilk(card.transform);

        if (dockBottom)
        {
            RectTransform crt = card.GetComponent<RectTransform>();
            crt.anchorMin = new Vector2(0.5f, 0f);
            crt.anchorMax = new Vector2(0.5f, 0f);
            crt.pivot = new Vector2(0.5f, 0f);
            crt.anchoredPosition = new Vector2(0f, 36f);
        }

        foreach (Image img in card.GetComponentsInChildren<Image>(true))
        {
            if (img.gameObject == card) continue;
            if (img.GetComponent<Button>() != null) continue;
            PastelSprites.ApplySliced(img, PastelSprites.Card20,
                img.gameObject.name.Contains("Benefit") ? PastelPalette.MintLight : PastelPalette.GlassMilkSoft);
            RemoveOldOutlines(img.gameObject);
        }

        StyleButtonsSmart(card.transform);
    }

    private static void AutoRestyleGenericMilkModal(GameObject root)
    {
        Image rootImg = root.GetComponent<Image>();
        bool isBackdrop = rootImg != null && root.GetComponent<RectTransform>().anchorMin == Vector2.zero && root.GetComponent<RectTransform>().anchorMax == Vector2.one;

        if (isBackdrop)
        {
            SetScrim(root);
            for (int i = 0; i < root.transform.childCount; i++)
            {
                GameObject card = root.transform.GetChild(i).gameObject;
                if (card.GetComponent<Image>() != null)
                {
                    StyleMilkModalCard(card);
                    RestyleChildSurfaces(card.transform);
                }
            }
        }
        else
        {
            StyleMilkModalCard(root);
            RestyleChildSurfaces(root.transform);
        }
    }

    private static void RestyleChildSurfaces(Transform cardRoot)
    {
        foreach (Image img in cardRoot.GetComponentsInChildren<Image>(true))
        {
            if (img.transform == cardRoot) continue;
            if (img.GetComponent<Button>() != null) continue;
            if (img.GetComponentInParent<Button>() != null) continue;
            if (img.GetComponentInParent<Slider>() != null) continue;
            if (img.GetComponentInParent<Toggle>() != null) continue;
            if (img.GetComponent<HotbarSlotUI>() != null) continue;

            // Giữ nguyên ảnh icon sản phẩm (có sprite sẵn không phải mặc định)
            if (img.sprite != null && !img.sprite.name.StartsWith("Pastel_") && img.sprite.name != "Background" && img.sprite.name != "UISprite")
                continue;

            Color c = img.color;
            if (c.a > 0.1f && (c.r + c.g + c.b) < 1.35f)
            {
                PastelSprites.ApplySliced(img, PastelSprites.Card20, PastelPalette.GlassMilkSoft);
                RemoveOldOutlines(img.gameObject);
            }
        }

        StyleAllTextsForMilk(cardRoot);
        StyleButtonsSmart(cardRoot);

        foreach (Slider sl in cardRoot.GetComponentsInChildren<Slider>(true))
            StyleSliderPastel(sl, PastelPalette.Mint);
    }
    #endregion

    #region 4. Reusable Pastel Styling Helpers
    private static void StyleMilkModalCard(GameObject card)
    {
        if (card == null) return;
        RemoveOldOutlines(card);
        PastelSprites.ApplySliced(card.GetComponent<Image>(), PastelSprites.Card28, PastelPalette.GlassMilk);
        AddSoftShadow(card);
        EnsureModalAnimator(card);
    }

    private static void StyleButtonsSmart(Transform root)
    {
        foreach (Button btn in root.GetComponentsInChildren<Button>(true))
        {
            string n = btn.gameObject.name.ToLowerInvariant();
            if (n.Contains("close") || n.Contains("quit") || n.Contains("del") || n.Contains("cancel") || n.Contains("gift"))
                StylePillButton(btn, PastelPalette.Peach, Color.white);
            else if (n.Contains("back") || n.Contains("tab"))
                StylePillButton(btn, PastelPalette.WhiteSoft, PastelPalette.Ink);
            else if (n.Contains("save") || n.Contains("load") || n.Contains("map") || n.Contains("travel") || n.Contains("reroll"))
                StylePillButton(btn, PastelPalette.Starsea, Color.white);
            else
                StylePillButton(btn, PastelPalette.Mint, Color.white);
        }
    }

    private static void StylePillButton(Button btn, Color bgColor, Color textColor)
    {
        if (btn == null) return;
        RemoveOldOutlines(btn.gameObject);
        PastelSprites.ApplySliced(btn.GetComponent<Image>(), PastelSprites.Pill, bgColor);
        if (btn.GetComponent<PastelBouncyButton>() == null)
            btn.gameObject.AddComponent<PastelBouncyButton>();

        TMP_Text txt = btn.GetComponentInChildren<TMP_Text>(true);
        if (txt != null) txt.color = textColor;
    }

    private static void StyleBiomeButton(Button btn, IslandBiome biome, bool active)
    {
        if (btn == null) return;
        RemoveOldOutlines(btn.gameObject);
        PastelSprites.ApplySliced(btn.GetComponent<Image>(), PastelSprites.Card20,
            active ? PastelPalette.GetBiomeAccent(biome) : PastelPalette.GetBiomeCardBg(biome));
        if (btn.GetComponent<PastelBouncyButton>() == null)
            btn.gameObject.AddComponent<PastelBouncyButton>();

        TMP_Text txt = btn.GetComponentInChildren<TMP_Text>(true);
        if (txt != null) txt.color = active ? Color.white : PastelPalette.Ink;
    }

    private static void StyleInputPill(TMP_InputField input)
    {
        if (input == null) return;
        RemoveOldOutlines(input.gameObject);
        PastelSprites.ApplySliced(input.GetComponent<Image>(), PastelSprites.Pill, PastelPalette.WhiteSoft);
        if (input.textComponent != null) input.textComponent.color = PastelPalette.Ink;
    }

    private static void StyleSliderPastel(Slider sl, Color fillColor)
    {
        if (sl == null) return;
        Transform bg = sl.transform.Find("Background");
        if (bg != null) PastelSprites.ApplySliced(bg.GetComponent<Image>(), PastelSprites.Pill, new Color(0.29f, 0.23f, 0.20f, 0.14f));
        if (sl.fillRect != null) PastelSprites.ApplySliced(sl.fillRect.GetComponent<Image>(), PastelSprites.Pill, fillColor);
        if (sl.handleRect != null)
        {
            Image hImg = sl.handleRect.GetComponent<Image>();
            if (hImg != null) { hImg.sprite = PastelSprites.Circle; hImg.type = Image.Type.Simple; hImg.color = Color.white; }
        }
    }

    private static void StyleAllTextsForMilk(Transform root)
    {
        foreach (TMP_Text t in root.GetComponentsInChildren<TMP_Text>(true))
        {
            if (t.GetComponentInParent<Button>() != null) continue;
            // Đổi mọi màu chữ sáng cũ (trắng / vàng nhạt / xanh nhạt) thành Ink / InkSoft sắc nét trên nền Milk!
            Color c = t.color;
            if ((c.r + c.g + c.b) > 1.85f)
                t.color = t.fontStyle.HasFlag(FontStyles.Bold) ? PastelPalette.Ink : PastelPalette.InkSoft;
        }
    }

    private static void StyleTextIn(Transform root, string childName, Color col, string overrideText = null)
    {
        Transform t = root.Find(childName);
        if (t == null) return;
        TMP_Text tmp = t.GetComponent<TMP_Text>();
        if (tmp == null) return;
        tmp.color = col;
        if (!string.IsNullOrEmpty(overrideText)) tmp.text = overrideText;
    }

    private static void RestylePillBanner(string name, Color bgCol, Color txtCol)
    {
        GameObject go = FindInactive(name);
        if (go == null) return;
        RemoveOldOutlines(go);
        PastelSprites.ApplySliced(go.GetComponent<Image>(), PastelSprites.Pill, bgCol);
        AddSoftShadow(go);
        TMP_Text t = go.GetComponentInChildren<TMP_Text>(true);
        if (t != null) t.color = txtCol;
    }

    private static Button CreateCircleQuickButton(Transform parent, string name, string glyph, Color glyphCol)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        Image img = go.GetComponent<Image>();
        img.sprite = PastelSprites.Circle;
        img.color = PastelPalette.GlassMilk;
        AddSoftShadow(go);
        go.AddComponent<PastelBouncyButton>();

        RectTransform rt = go.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(46f, 46f);

        TMP_Text txt = CreateTmp(go.transform, "Glyph", glyph, 18, FontStyles.Bold, TextAlignmentOptions.Center, glyphCol);
        StretchFull(txt.rectTransform, 0f, 0f);
        return go.GetComponent<Button>();
    }

    private static void CreateBackdropBand(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Color col)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.transform.SetParent(parent, false);
        go.GetComponent<Image>().color = col;
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    private static void SetScrim(GameObject backdrop)
    {
        Image img = backdrop.GetComponent<Image>();
        if (img != null) img.color = PastelPalette.ModalScrim;
    }

    private static void EnsureModalAnimator(GameObject go)
    {
        if (go.GetComponent<PastelModalAnimator>() == null)
            go.AddComponent<PastelModalAnimator>();
    }

    private static void AddSoftShadow(GameObject go)
    {
        Shadow sh = go.GetComponent<Shadow>();
        if (sh == null) sh = go.AddComponent<Shadow>();
        sh.effectColor = PastelPalette.ShadowWarm;
        sh.effectDistance = new Vector2(0f, -6f);
    }

    private static void RemoveOldOutlines(GameObject go)
    {
        foreach (Outline o in go.GetComponents<Outline>())
            Object.DestroyImmediate(o);
    }

    private static void HideIfFound(string name)
    {
        GameObject go = GameObject.Find(name);
        if (go != null) go.SetActive(false);
    }

    private static GameObject FindInactive(string name)
    {
        Transform[] all = Resources.FindObjectsOfTypeAll<Transform>();
        for (int i = 0; i < all.Length; i++)
        {
            if (all[i] != null && all[i].name == name && all[i].gameObject.scene.IsValid())
                return all[i].gameObject;
        }
        return null;
    }

    private static TMP_Text CreateTmp(Transform parent, string name, string text, float size, FontStyles style, TextAlignmentOptions align, Color col)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        TextMeshProUGUI tmp = go.GetComponent<TextMeshProUGUI>();
        tmp.text = text;
        tmp.fontSize = size;
        tmp.fontStyle = style;
        tmp.alignment = align;
        tmp.color = col;
        tmp.richText = true;
        return tmp;
    }

    private static void StretchFull(RectTransform rt, float px, float py)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(px, py);
        rt.offsetMax = new Vector2(-px, -py);
    }

    private static void CleanupMissingScriptsInScene(Scene scene)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                GameObjectUtility.RemoveMonoBehavioursWithMissingScript(t.gameObject);
        }
    }
    #endregion
}
