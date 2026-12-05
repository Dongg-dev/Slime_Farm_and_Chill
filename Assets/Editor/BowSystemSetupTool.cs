using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class BowSystemSetupTool
{
    private const string BowItemAssetPath = "Assets/Items/Item_WoodenBow.asset";
    private const string BowIconAssetPath = "Assets/Items/Icons/Icon_WoodenBow.png";

    [MenuItem("Tools/Anime Bow/Setup Bow System & Add Wooden Bow")]
    public static void SetupBowSystem()
    {
        EnsureFolder("Assets/Items/Icons");

        // 1. Generate crisp Bow icon sprite
        Sprite bowIcon = CreateOrLoadBowIconSprite();

        // 2. Create or update Wooden Bow ItemData asset
        ItemData bowItem = AssetDatabase.LoadAssetAtPath<ItemData>(BowItemAssetPath);
        bool isNewItem = bowItem == null;
        if (isNewItem)
            bowItem = ScriptableObject.CreateInstance<ItemData>();

        bowItem.itemName = "Cung Gỗ";
        bowItem.description = "Giữ Chuột Trái để kéo cung (ô highlight tự kéo lên tụ vào làm tâm ngắm), thả để bắn mũi tên. Giữ Chuột Phải để giương cung ngắm trước.";
        bowItem.toolType = ToolType.Bow;
        bowItem.icon = bowIcon;
        bowItem.isStackable = false;
        bowItem.attackDamage = 18f;
        bowItem.attackRange = 35f;
        bowItem.attackCooldown = 0.28f;
        bowItem.attackKnockback = 7.5f;
        bowItem.sellPrice = 45;
        bowItem.baseSellValue = 45;

        if (isNewItem)
            AssetDatabase.CreateAsset(bowItem, BowItemAssetPath);
        else
            EditorUtility.SetDirty(bowItem);

        // 3. Attach & wire PlayerBowCombat on Player
        GameObject playerObj = GameObject.Find("Player") ?? GameObject.FindGameObjectWithTag("Player");
        HotbarManager hotbar = Object.FindAnyObjectByType<HotbarManager>(FindObjectsInactive.Include);
        GameObject tileHighlightObj = GameObject.Find("TileHighlight");

        if (playerObj != null)
        {
            PlayerBowCombat bowCombat = playerObj.GetComponent<PlayerBowCombat>();
            if (bowCombat == null)
                bowCombat = playerObj.AddComponent<PlayerBowCombat>();

            bowCombat.hotbar = hotbar;
            bowCombat.playerStats = playerObj.GetComponent<PlayerStats>();
            bowCombat.playerFarming = playerObj.GetComponent<PlayerFarming>();
            bowCombat.movement = playerObj.GetComponent<ThirdPersonMovement>();
            bowCombat.heldEquipmentVisual = playerObj.GetComponent<HeldEquipmentVisual>();
            if (Camera.main != null)
            {
                CameraFollow cf = Camera.main.GetComponent<CameraFollow>();
                bowCombat.cameraFollow = cf;
                if (cf != null)
                {
                    cf.aimDistance = 4.65f;
                    cf.aimDrawExtraZoom = 0.85f;
                    cf.aimShoulderOffset = new Vector3(1.45f, -0.52f, 0f);
                    cf.aimEnterSmoothTime = 0.12f;
                    cf.aimExitSmoothTime = 0.28f;
                    cf.aimFOV = 58f;
                    cf.fullDrawFOV = 43f;
                    cf.drawLeanRollDegrees = -2.4f;
                    EditorUtility.SetDirty(cf);
                }
            }
            // Sync upgraded weighted draw & charge-scaled stamina parameters on scene component
            bowCombat.fullDrawDuration = 1.55f;
            bowCombat.minDrawToShoot = 0.12f;
            bowCombat.shotCooldown = 0.36f;
            bowCombat.minStaminaCost = 2.5f;
            bowCombat.maxStaminaCost = 12.0f;
            bowCombat.minArrowSpeed = 14f;
            bowCombat.maxArrowSpeed = 54f;
            bowCombat.fullChargeDamageMultiplier = 1.75f;
            bowCombat.defaultBowKnockback = 10.5f;
            bowCombat.minConvergeRatio = 0.28f;
            bowCombat.reticleEmissionIntensity = 2.0f;
            if (bowCombat.tileHighlight == null)
            {
                if (bowCombat.playerFarming != null && bowCombat.playerFarming.tileHighlight != null)
                    bowCombat.tileHighlight = bowCombat.playerFarming.tileHighlight;
                else if (tileHighlightObj != null)
                    bowCombat.tileHighlight = tileHighlightObj.transform;
            }

            EditorUtility.SetDirty(bowCombat);
            EditorUtility.SetDirty(playerObj);
        }
        else
        {
            Debug.LogWarning("[BowSystemSetupTool] Không tìm thấy GameObject 'Player' trong scene.");
        }

        // 4. Add Wooden Bow into Hotbar without losing any existing item
        if (hotbar != null)
        {
            bool alreadyHasBow = false;
            for (int i = 0; i < hotbar.slots.Count; i++)
            {
                if (hotbar.slots[i] != null && hotbar.slots[i].item == bowItem)
                {
                    alreadyHasBow = true;
                    break;
                }
            }

            if (!alreadyHasBow)
            {
                int totalNeeded = Mathf.Max(hotbar.hotbarSize + hotbar.initialBackpackSlots, 18);
                while (hotbar.slots.Count < totalNeeded)
                    hotbar.slots.Add(new InventorySlot { item = null, amount = 0 });

                int targetIdx = -1;
                for (int i = 0; i < hotbar.hotbarSize; i++)
                {
                    if (hotbar.slots[i] == null || hotbar.slots[i].IsEmpty)
                    {
                        targetIdx = i;
                        break;
                    }
                }

                if (targetIdx < 0)
                {
                    // Move last hotbar slot item into first empty backpack slot so nothing is lost
                    int lastHotbar = Mathf.Max(0, hotbar.hotbarSize - 1);
                    for (int b = hotbar.hotbarSize; b < hotbar.slots.Count; b++)
                    {
                        if (hotbar.slots[b] == null || hotbar.slots[b].IsEmpty)
                        {
                            hotbar.slots[b] = hotbar.slots[lastHotbar];
                            hotbar.slots[lastHotbar] = new InventorySlot();
                            targetIdx = lastHotbar;
                            break;
                        }
                    }
                }

                if (targetIdx >= 0)
                {
                    hotbar.slots[targetIdx] = new InventorySlot { item = bowItem, amount = 1 };
                    Debug.Log($"[BowSystemSetupTool] Đã thêm 'Cung Gỗ' vào ô Hotbar #{targetIdx + 1}!");
                }
            }

            EditorUtility.SetDirty(hotbar);
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        EditorSceneManager.SaveOpenScenes();
        Debug.Log("[BowSystemSetupTool] Hoàn tất cài đặt hệ thống bắn cung & tâm ngắm TileHighlight!");
    }

    [MenuItem("Tools/Anime Bow/Debug Preview Draw 40% (Play Mode)")]
    public static void DebugPreviewDraw40()
    {
        SetDebugPreview(true, 0.40f);
    }

    [MenuItem("Tools/Anime Bow/Debug Preview Full Draw 100% (Play Mode)")]
    public static void DebugPreviewDraw100()
    {
        SetDebugPreview(true, 1.0f);
    }

    [MenuItem("Tools/Anime Bow/Debug Stop Aim Preview")]
    public static void DebugStopPreview()
    {
        SetDebugPreview(false, 0f);
    }

    private static void SetDebugPreview(bool active, float charge)
    {
        PlayerBowCombat bow = Object.FindAnyObjectByType<PlayerBowCombat>();
        if (bow == null) return;

        if (active && bow.hotbar != null)
        {
            ItemData bowItem = AssetDatabase.LoadAssetAtPath<ItemData>(BowItemAssetPath);
            for (int i = 0; i < bow.hotbar.hotbarSize && i < bow.hotbar.slots.Count; i++)
            {
                if (bow.hotbar.slots[i] != null && bow.hotbar.slots[i].item == bowItem)
                {
                    if (bow.hotbar.selectedIndex != i)
                        bow.hotbar.SelectOrToggleSlot(i);
                    break;
                }
            }
        }

        bow.debugForceAimPreview = active;
        bow.debugPreviewCharge = charge;
    }

    private static Sprite CreateOrLoadBowIconSprite()
    {
        int size = 64;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Color clear = new Color(0f, 0f, 0f, 0f);
        Color wood = new Color(0.58f, 0.34f, 0.14f, 1f);
        Color woodHi = new Color(0.82f, 0.54f, 0.24f, 1f);
        Color strCol = new Color(0.95f, 0.95f, 0.90f, 0.95f);
        Color arrowTip = new Color(0.35f, 0.94f, 1.0f, 1f);

        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
                tex.SetPixel(x, y, clear);

        // Draw curved anime bow arc
        for (float t = -1f; t <= 1f; t += 0.012f)
        {
            float bx = 34f - t * t * 18f;
            float by = 32f + t * 23f;
            DrawDisc(tex, bx, by, 3.0f, t > 0f ? woodHi : wood);
        }

        // Draw bowstring connecting tips
        DrawLine(tex, 16, 9, 16, 55, 1.1f, strCol);

        // Draw diagonal arrow & glowing cyan tip
        DrawLine(tex, 12, 32, 54, 32, 1.4f, woodHi);
        DrawDisc(tex, 54, 32, 3.6f, arrowTip);
        DrawLine(tex, 49, 27, 56, 32, 1.4f, arrowTip);
        DrawLine(tex, 49, 37, 56, 32, 1.4f, arrowTip);

        tex.Apply();
        File.WriteAllBytes(BowIconAssetPath, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);

        AssetDatabase.ImportAsset(BowIconAssetPath, ImportAssetOptions.ForceUpdate);
        TextureImporter importer = AssetImporter.GetAtPath(BowIconAssetPath) as TextureImporter;
        if (importer != null)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.filterMode = FilterMode.Bilinear;
            importer.SaveAndReimport();
        }

        return AssetDatabase.LoadAssetAtPath<Sprite>(BowIconAssetPath);
    }

    private static void DrawDisc(Texture2D tex, float cx, float cy, float r, Color col)
    {
        int x0 = Mathf.Max(0, Mathf.FloorToInt(cx - r));
        int x1 = Mathf.Min(tex.width - 1, Mathf.CeilToInt(cx + r));
        int y0 = Mathf.Max(0, Mathf.FloorToInt(cy - r));
        int y1 = Mathf.Min(tex.height - 1, Mathf.CeilToInt(cy + r));
        for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
                if ((x - cx) * (x - cx) + (y - cy) * (y - cy) <= r * r)
                    tex.SetPixel(x, y, col);
    }

    private static void DrawLine(Texture2D tex, float x0, float y0, float x1, float y1, float r, Color col)
    {
        int steps = Mathf.CeilToInt(Vector2.Distance(new Vector2(x0, y0), new Vector2(x1, y1)) * 2f);
        for (int i = 0; i <= steps; i++)
        {
            float t = steps > 0 ? (float)i / steps : 0f;
            DrawDisc(tex, Mathf.Lerp(x0, x1, t), Mathf.Lerp(y0, y1, t), r, col);
        }
    }

    private static void EnsureFolder(string assetFolder)
    {
        if (AssetDatabase.IsValidFolder(assetFolder)) return;
        string[] parts = assetFolder.Split('/');
        string current = parts[0];
        for (int i = 1; i < parts.Length; i++)
        {
            string next = current + "/" + parts[i];
            if (!AssetDatabase.IsValidFolder(next))
                AssetDatabase.CreateFolder(current, parts[i]);
            current = next;
        }
    }
}
