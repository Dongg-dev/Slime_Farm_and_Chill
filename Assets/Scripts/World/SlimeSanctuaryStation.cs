using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>
/// Trạm Nuôi Slime 3D trên nông trại (Nhấn F để mở bảng quản lý).
/// Cho phép dùng Vàng + Nhựa Slime (Item_SlimeGel) để thuần hóa & triệu hồi Slime Nước / Tinh Thể / Mật Ong,
/// cho cả đàn ăn hồi năng lượng, hoặc gọi cả đàn về gần trạm.
/// </summary>
public class SlimeSanctuaryStation : MonoBehaviour
{
    public static SlimeSanctuaryStation ActiveStation { get; private set; }
    public static SlimeSanctuaryStation PrimaryInstance { get; private set; }
    public static event Action<SlimeSanctuaryStation> OnAnySanctuaryOpenRequested;
    public static event Action<SlimeSanctuaryStation> OnAnySanctuaryClosed;

    [Header("Cấu hình Trạm Nuôi Slime")]
    public string stationTitle = "Trạm Thuần Hóa Slime Nông Trại";
    [Min(1)] public int maxSlimes = 6;
    [Min(1f)] public float interactRadius = 3.2f;
    public KeyCode interactKey = KeyCode.F;
    public GameObject interactPromptUI;

    [Header("Visual Slime Prefab / Model (tùy chọn)")]
    public GameObject slimeVisualPrefab;

    [Header("Chi phí thuần hóa")]
    public int watererGoldCost = 180;
    public int fertilizerGoldCost = 260;
    public int harvesterGoldCost = 320;
    public int slimeGelCost = 2;

    [Header("Mở rộng Trạm Slime bằng nguyên liệu (tối đa 12 con)")]
    public int maxCapacityCap = 12;
    public int expandWoodCost = 8;
    public int expandStoneCost = 6;
    public int expandGelCost = 4;

    public bool IsOpen => ActiveStation == this;

    private Transform player;

    void Awake()
    {
        if (PrimaryInstance == null) PrimaryInstance = this;
    }

    void Start()
    {
        FindPlayer();
        EnsurePromptUI();
        if (interactPromptUI != null)
            interactPromptUI.SetActive(false);
    }

    void OnDisable()
    {
        if (ActiveStation == this) CloseStation();
    }

    void OnDestroy()
    {
        if (PrimaryInstance == this) PrimaryInstance = null;
    }

    void Update()
    {
        if (player == null) FindPlayer();
        if (player == null) return;

        bool blocked = GameStateManager.GameplayBlocked;
        bool inRange = Vector3.Distance(transform.position, player.position) <= interactRadius;

        if (interactPromptUI != null)
        {
            bool show = inRange && !blocked && !IsOpen;
            if (interactPromptUI.activeSelf != show)
                interactPromptUI.SetActive(show);
            if (show && Camera.main != null)
                interactPromptUI.transform.forward = Camera.main.transform.forward;
        }

        if (inRange && !blocked && !IsOpen && Input.GetKeyDown(interactKey))
            OpenStation();
    }

    public void OpenStation()
    {
        ActiveStation = this;
        OnAnySanctuaryOpenRequested?.Invoke(this);
    }

    public void CloseStation()
    {
        if (ActiveStation == this) ActiveStation = null;
        OnAnySanctuaryClosed?.Invoke(this);
    }

    public int GetGoldCost(FarmSlimeRole role)
    {
        return role switch
        {
            FarmSlimeRole.Waterer => watererGoldCost,
            FarmSlimeRole.Fertilizer => fertilizerGoldCost,
            FarmSlimeRole.Harvester => harvesterGoldCost,
            _ => 200
        };
    }

    public bool TryAdoptSlime(FarmSlimeRole role, out string failReason)
    {
        failReason = string.Empty;
        if (FarmSlimeCompanion.ActiveCompanions.Count >= maxSlimes)
        {
            failReason = $"Trạm đã đạt tối đa {maxSlimes} Slime!";
            return false;
        }

        int goldCost = GetGoldCost(role);
        EconomyManager eco = EconomyManager.Instance != null ? EconomyManager.Instance : FindAnyObjectByType<EconomyManager>();
        if (eco == null || !eco.HasEnoughGold(goldCost))
        {
            failReason = $"Cần {goldCost:N0} G để thuần hóa!";
            return false;
        }

        HotbarManager hotbar = FindAnyObjectByType<HotbarManager>();
        GameAssetRegistry reg = GameAssetRegistry.GetOrLoad();
        ItemData gelItem = reg != null ? reg.FindItem("Item_SlimeGel") : null;
        if (gelItem != null && slimeGelCost > 0)
        {
            if (hotbar == null || hotbar.GetItemCount(gelItem) < slimeGelCost)
            {
                failReason = $"Cần {slimeGelCost} Nhựa Slime (hạ Slime hoang để thu thập)!";
                return false;
            }
            hotbar.ConsumeItemByData(gelItem, slimeGelCost);
        }

        eco.SpendGold(goldCost);

        int num = FarmSlimeCompanion.ActiveCompanions.Count + 1;
        string defaultName = role switch
        {
            FarmSlimeRole.Waterer => $"Slime Nước #{num}",
            FarmSlimeRole.Fertilizer => $"Slime Tinh Thể #{num}",
            FarmSlimeRole.Harvester => $"Slime Mật Ong #{num}",
            _ => $"Slime #{num}"
        };

        Vector2 offset = UnityEngine.Random.insideUnitCircle * 2.5f;
        Vector3 pos = transform.position + new Vector3(offset.x, 0.4f, offset.y);
        SpawnTamedSlime(role, defaultName, pos, 15, 100f);

        AudioManager.Play(SoundId.MutationSparkle, 0.85f, 0.04f);
        if (SkillProgressionManager.Instance != null)
            SkillProgressionManager.Instance.AddExp(SkillType.Farming, 45f);

        return true;
    }

    public FarmSlimeCompanion SpawnTamedSlime(FarmSlimeRole role, string customName, Vector3 worldPos, int friendship, float energy)
    {
        GameObject slimeGo;
        if (slimeVisualPrefab != null)
        {
            slimeGo = Instantiate(slimeVisualPrefab, worldPos, Quaternion.identity);
            // Gỡ bỏ các thành phần quái vật hoang nếu dùng chung model Slime
            SlimeWander wander = slimeGo.GetComponent<SlimeWander>();
            if (wander != null) Destroy(wander);
            EnemyHealth eh = slimeGo.GetComponent<EnemyHealth>();
            if (eh != null) Destroy(eh);
            EnemyHealthBar bar = slimeGo.GetComponentInChildren<EnemyHealthBar>();
            if (bar != null) Destroy(bar.gameObject);
            UnityEngine.AI.NavMeshAgent nav = slimeGo.GetComponent<UnityEngine.AI.NavMeshAgent>();
            if (nav != null) Destroy(nav);
            slimeGo.transform.localScale = Vector3.one * 0.85f;
        }
        else
        {
            slimeGo = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            slimeGo.transform.position = worldPos;
            slimeGo.transform.localScale = new Vector3(0.75f, 0.58f, 0.75f);
        }

        slimeGo.name = $"TamedSlime_{role}";
        int ignoreLayer = LayerMask.NameToLayer("Ignore Raycast");
        if (ignoreLayer >= 0) slimeGo.layer = ignoreLayer;

        // Tinted color theo vai trò Slime
        Color roleColor = FarmSlimeCompanion.GetRoleColor(role);
        Renderer[] rends = slimeGo.GetComponentsInChildren<Renderer>(true);
        for (int i = 0; i < rends.Length; i++)
        {
            if (rends[i] == null) continue;
            Material mat = new Material(rends[i].sharedMaterial);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", roleColor);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", roleColor);
            if (mat.HasProperty("_InnerColor")) mat.SetColor("_InnerColor", roleColor * 1.15f);
            if (mat.HasProperty("_OuterColor")) mat.SetColor("_OuterColor", new Color(roleColor.r, roleColor.g, roleColor.b, 0.78f));
            rends[i].sharedMaterial = mat;
        }

        FarmSlimeCompanion comp = slimeGo.GetComponent<FarmSlimeCompanion>() ?? slimeGo.AddComponent<FarmSlimeCompanion>();
        comp.role = role;
        comp.slimeName = customName;
        comp.friendship = Mathf.Clamp(friendship, 0, 100);
        comp.energy = Mathf.Clamp(energy, 0f, 100f);
        comp.homePosition = transform.position;
        return comp;
    }

    public void FeedAllSlimes()
    {
        for (int i = 0; i < FarmSlimeCompanion.ActiveCompanions.Count; i++)
        {
            if (FarmSlimeCompanion.ActiveCompanions[i] != null)
                FarmSlimeCompanion.ActiveCompanions[i].FeedAndPet(5);
        }
    }

    public void RecallAllSlimes()
    {
        for (int i = 0; i < FarmSlimeCompanion.ActiveCompanions.Count; i++)
        {
            if (FarmSlimeCompanion.ActiveCompanions[i] != null)
                FarmSlimeCompanion.ActiveCompanions[i].RecallToHome(transform.position);
        }
    }

    public bool TryExpandCapacityWithMaterials(out string message)
    {
        if (maxSlimes >= maxCapacityCap)
        {
            message = $"Trạm Slime đã đạt sức chứa tối đa ({maxCapacityCap} con)!";
            return false;
        }

        HotbarManager hotbar = FindAnyObjectByType<HotbarManager>();
        GameAssetRegistry reg = GameAssetRegistry.GetOrLoad();
        ItemData wood = reg != null ? reg.FindItem("Item_Wood") : null;
        ItemData stone = reg != null ? reg.FindItem("Item_StoneChunk") : null;
        ItemData gel = reg != null ? reg.FindItem("Item_SlimeGel") : null;

        if (hotbar == null || wood == null || stone == null || gel == null)
        {
            message = "Không tìm thấy đủ dữ liệu nguyên liệu (Gỗ/Đá/Nhựa Slime)!";
            return false;
        }

        if (hotbar.GetItemCount(wood) < expandWoodCost ||
            hotbar.GetItemCount(stone) < expandStoneCost ||
            hotbar.GetItemCount(gel) < expandGelCost)
        {
            message = $"Cần {expandWoodCost} Gỗ + {expandStoneCost} Đá + {expandGelCost} Nhựa Slime để mở rộng trạm!";
            return false;
        }

        hotbar.ConsumeItemByData(wood, expandWoodCost);
        hotbar.ConsumeItemByData(stone, expandStoneCost);
        hotbar.ConsumeItemByData(gel, expandGelCost);

        maxSlimes = Mathf.Min(maxCapacityCap, maxSlimes + 3);
        AudioManager.Play(SoundId.MutationSparkle, 0.85f, 0.02f);
        message = $"Đã mở rộng Trạm Slime bằng nguyên liệu! Sức chứa mới: {maxSlimes} con.";
        return true;
    }

    public List<SavedFarmSlime> ExportAllTamedSlimes()
    {
        List<SavedFarmSlime> list = new List<SavedFarmSlime>();
        for (int i = 0; i < FarmSlimeCompanion.ActiveCompanions.Count; i++)
        {
            FarmSlimeCompanion s = FarmSlimeCompanion.ActiveCompanions[i];
            if (s == null) continue;
            list.Add(new SavedFarmSlime
            {
                slimeName = s.slimeName,
                role = s.role,
                position = s.transform.position,
                friendship = s.friendship,
                energy = s.energy
            });
        }
        return list;
    }

    public void RestoreAllTamedSlimes(List<SavedFarmSlime> saved)
    {
        for (int i = FarmSlimeCompanion.ActiveCompanions.Count - 1; i >= 0; i--)
        {
            if (FarmSlimeCompanion.ActiveCompanions[i] != null)
                Destroy(FarmSlimeCompanion.ActiveCompanions[i].gameObject);
        }
        FarmSlimeCompanion.ActiveCompanions.Clear();

        if (saved == null) return;
        for (int i = 0; i < saved.Count; i++)
        {
            SavedFarmSlime dto = saved[i];
            if (dto == null) continue;
            SpawnTamedSlime(dto.role, dto.slimeName, dto.position, dto.friendship, dto.energy);
        }
    }

    private void FindPlayer()
    {
        GameObject p = GameObject.FindGameObjectWithTag("Player");
        if (p != null) player = p.transform;
        else
        {
            ThirdPersonMovement mv = FindAnyObjectByType<ThirdPersonMovement>();
            if (mv != null) player = mv.transform;
        }
    }

    private void EnsurePromptUI()
    {
        if (interactPromptUI != null) return;
        Transform existing = transform.Find("SanctuaryPromptCanvas");
        if (existing != null)
        {
            interactPromptUI = existing.gameObject;
            return;
        }

        GameObject canvasGo = new GameObject("SanctuaryPromptCanvas", typeof(Canvas));
        canvasGo.transform.SetParent(transform, false);
        canvasGo.transform.localPosition = new Vector3(0f, 2.25f, 0f);
        canvasGo.transform.localScale = Vector3.one * 0.01f;
        canvasGo.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;

        GameObject txtGo = new GameObject("PromptText", typeof(RectTransform), typeof(TextMeshProUGUI));
        txtGo.transform.SetParent(canvasGo.transform, false);
        TextMeshProUGUI tmp = txtGo.GetComponent<TextMeshProUGUI>();
        tmp.text = $"Nhấn [{interactKey}] mở Trạm Slime";
        tmp.fontSize = 36f;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = new Color(0.55f, 0.95f, 1f, 1f);
        tmp.rectTransform.sizeDelta = new Vector2(480f, 70f);
        interactPromptUI = canvasGo;
    }
}
