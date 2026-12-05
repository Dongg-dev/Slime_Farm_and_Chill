using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public enum CastingMoldType
{
    Sword,
    Axe,
    Pickaxe,
    Hoe
}

public enum CastingState
{
    Empty,
    HasMoltenAlloy,
    Cooling,
    ReadyHotBlank
}

[Serializable]
public class ForgedBlankData
{
    public CastingMoldType moldType;
    public ItemData targetBaseItem;
    public MoltenAlloyData alloyData;
    public MutationRarity blankRarity = MutationRarity.Common;
    [Range(0f, 1f)]
    public float blankScore = 0f;
    public string alloyName;
    public Color alloyColor = new Color(1f, 0.55f, 0.18f, 1f);
    public float baseDamage = 0f;
    public int baseToolPower = 1;
    public int safeEnhanceLimit = 2;
    [Range(0f, 0.5f)]
    public float successRateBonus = 0f;
    public WeaponTrait specialTrait = WeaponTrait.None;
    public float initialTemperature = 1f;
}

[Serializable]
public class HotBlankData : ForgedBlankData
{
}

public class CastingTable : MonoBehaviour
{
    [Header("Tham chiếu hệ thống & Trạm kế tiếp")]
    public HotbarManager hotbar;
    public BlacksmithAnvil targetAnvil;

    [Header("Trang bị gốc tương ứng với từng Khuôn")]
    public ItemData swordBaseItem;
    public ItemData axeBaseItem;
    public ItemData pickaxeBaseItem;
    public ItemData hoeBaseItem;

    [Header("Cấu hình Đúc Khuôn")]
    [Min(0.5f)]
    public float coolDuration = 3f;
    [Min(0.5f)]
    public float interactRadius = 3.2f;
    [Min(1f)]
    public float statusVisibleRadius = 8f;
    public KeyCode interactKey = KeyCode.F;
    public KeyCode cycleMoldKey = KeyCode.R;

    [Header("Hiển thị 3D & UI (tự tạo nếu trống)")]
    public Renderer moldMetalRenderer;
    public GameObject statusCanvasRoot;
    public TMP_Text statusText;
    public Image progressFillImage;

    public CastingState CurrentState { get; private set; } = CastingState.Empty;
    public CastingMoldType SelectedMold { get; private set; } = CastingMoldType.Sword;
    public MoltenAlloyData CurrentMoltenAlloy { get; private set; }
    public ForgedBlankData ReadyHotBlank { get; private set; }
    public float RemainingCoolTime { get; private set; }
    public bool CanAcceptMoltenAlloy => CurrentState == CastingState.Empty;

    public event Action<ForgedBlankData> OnHotBlankCreated;

    private Transform player;
    private Material runtimeMetalMat;

    void Awake()
    {
        ResolveDependencies();
        EnsureStatusUI();
        UpdateMetalVisual();
        RefreshStatusUI();
    }

    void OnDestroy()
    {
        if (runtimeMetalMat != null)
            Destroy(runtimeMetalMat);
    }

    void Update()
    {
        ResolveDependencies();

        if (CurrentState == CastingState.Cooling)
        {
            RemainingCoolTime -= Time.deltaTime;
            UpdateMetalVisual();

            if (RemainingCoolTime <= 0f)
            {
                RemainingCoolTime = 0f;
                FinishCooling();
            }
        }

        float dist = player != null ? Vector3.Distance(transform.position, player.position) : float.MaxValue;
        bool inRange = dist <= interactRadius;
        bool showUI = (player != null && dist <= statusVisibleRadius) || CurrentState != CastingState.Empty;

        if (statusCanvasRoot != null)
        {
            if (statusCanvasRoot.activeSelf != showUI)
                statusCanvasRoot.SetActive(showUI);
            if (showUI)
                RefreshStatusUI();
        }

        if (!inRange || IsInputBlocked())
            return;

        if (CurrentState == CastingState.HasMoltenAlloy)
        {
            if (Input.GetKeyDown(cycleMoldKey))
                CycleMold();
            else if (Input.GetKeyDown(KeyCode.Alpha1)) SelectMold(CastingMoldType.Sword);
            else if (Input.GetKeyDown(KeyCode.Alpha2)) SelectMold(CastingMoldType.Axe);
            else if (Input.GetKeyDown(KeyCode.Alpha3)) SelectMold(CastingMoldType.Pickaxe);
            else if (Input.GetKeyDown(KeyCode.Alpha4)) SelectMold(CastingMoldType.Hoe);
        }

        if (Input.GetKeyDown(interactKey))
            HandleInteract();
    }

    void LateUpdate()
    {
        if (statusCanvasRoot != null && statusCanvasRoot.activeSelf && Camera.main != null)
            statusCanvasRoot.transform.forward = Camera.main.transform.forward;
    }

    public bool ReceiveMoltenAlloy(MoltenAlloyData alloy)
    {
        if (!CanAcceptMoltenAlloy || alloy == null) return false;

        CurrentMoltenAlloy = alloy;
        CurrentState = CastingState.HasMoltenAlloy;
        UpdateMetalVisual();
        RefreshStatusUI();
        Debug.Log($"Bàn Khuôn Đúc đã nhận hợp kim nóng chảy: {alloy.alloyName}!");
        return true;
    }

    public void SelectMold(CastingMoldType moldType)
    {
        SelectedMold = moldType;
        RefreshStatusUI();
    }

    public void CycleMold()
    {
        int next = ((int)SelectedMold + 1) % 4;
        SelectedMold = (CastingMoldType)next;
        RefreshStatusUI();
    }

    private void HandleInteract()
    {
        if (BlacksmithUIController.Instance != null)
        {
            BlacksmithUIController.Instance.OpenCastingPanel(this);
            return;
        }

        if (CurrentState == CastingState.Empty)
        {
            NotifyPlayer("Bàn Khuôn Đúc đang trống! Hãy nung quặng ở Lò Nung rồi rót vào đây.");
            return;
        }

        if (CurrentState == CastingState.Cooling)
        {
            NotifyPlayer($"Phôi đang nguội, còn {RemainingCoolTime:0.0}s!");
            return;
        }

        if (CurrentState == CastingState.ReadyHotBlank)
        {
            if (!TryTransferToAnvil())
                NotifyPlayer("Đe Rèn đang bận hoặc chưa được nối vào Bàn Khuôn Đúc!");
            return;
        }

        // Nếu đang cầm khuôn trên tay, tự động chọn đúng loại khuôn đó
        ItemData held = hotbar != null ? hotbar.CurrentItem : null;
        if (held != null && held.IsMold && TryResolveMoldFromItem(held, out CastingMoldType heldMold))
            SelectedMold = heldMold;

        TryStartCasting(SelectedMold);
    }

    public bool TryStartCasting(CastingMoldType moldType)
    {
        if (CurrentState != CastingState.HasMoltenAlloy || CurrentMoltenAlloy == null)
            return false;

        SelectedMold = moldType;
        CurrentState = CastingState.Cooling;
        RemainingCoolTime = Mathf.Max(0.5f, coolDuration);
        UpdateMetalVisual();
        RefreshStatusUI();

        Debug.Log($"Đổ {CurrentMoltenAlloy.alloyName} vào khuôn {GetMoldDisplayName(SelectedMold)}, làm nguội trong {coolDuration:0.#}s...");
        return true;
    }

    private void FinishCooling()
    {
        ItemData baseItem = ResolveBaseItemForMold(SelectedMold);
        MoltenAlloyData alloy = CurrentMoltenAlloy;
        MutationRarity rarity = alloy != null ? alloy.blankRarity : MutationRarity.Common;
        float hardFactor = alloy != null ? Mathf.Clamp01(alloy.averageHardness / 100f) : 0.25f;

        float resolvedBaseDmg = (baseItem != null && baseItem.GetCombatDamage() > 0f)
            ? baseItem.GetCombatDamage()
            : GetDefaultBaseDamageForMold(SelectedMold);
        resolvedBaseDmg = Mathf.Round((resolvedBaseDmg + hardFactor * 16f) * 10f) * 0.1f;

        int resolvedBasePower = GetDefaultBaseToolPowerForMold(SelectedMold, baseItem) + Mathf.RoundToInt(hardFactor * 1.6f);

        ReadyHotBlank = new ForgedBlankData
        {
            moldType = SelectedMold,
            targetBaseItem = baseItem,
            alloyData = alloy,
            blankRarity = rarity,
            blankScore = alloy != null ? alloy.blankScore : 0f,
            alloyName = alloy != null ? alloy.alloyName : "Hợp Kim Thô",
            alloyColor = alloy != null ? alloy.alloyColor : new Color(1f, 0.55f, 0.18f, 1f),
            baseDamage = resolvedBaseDmg,
            baseToolPower = Mathf.Max(1, resolvedBasePower),
            safeEnhanceLimit = alloy != null ? alloy.safeEnhanceLimit : ForgedEquipmentInstance.GetDefaultSafeEnhanceLimit(rarity),
            successRateBonus = alloy != null ? alloy.successRateBonus : ForgedEquipmentInstance.GetDefaultSuccessRateBonus(rarity),
            specialTrait = alloy != null ? alloy.guaranteedTraitHint : WeaponTrait.None,
            initialTemperature = 1f
        };
        CurrentMoltenAlloy = null;
        CurrentState = CastingState.ReadyHotBlank;

        UpdateMetalVisual();
        RefreshStatusUI();
        OnHotBlankCreated?.Invoke(ReadyHotBlank);

        Debug.Log($"Đúc xong Phôi Đúc [{MutationRarityUtility.GetDisplayName(ReadyHotBlank.blankRarity)}] ({GetMoldDisplayName(ReadyHotBlank.moldType)}, Giới hạn +{ReadyHotBlank.safeEnhanceLimit}, Bonus +{Mathf.RoundToInt(ReadyHotBlank.successRateBonus * 100f)}%)! Chuyển sang Đe Rèn.");
    }

    private static float GetDefaultBaseDamageForMold(CastingMoldType mold)
    {
        return mold switch
        {
            CastingMoldType.Sword => 26f,
            CastingMoldType.Axe => 18f,
            CastingMoldType.Pickaxe => 14f,
            _ => 10f
        };
    }

    private static int GetDefaultBaseToolPowerForMold(CastingMoldType mold, ItemData baseItem)
    {
        if (baseItem != null)
        {
            if (mold == CastingMoldType.Pickaxe) return Mathf.Max(1, baseItem.GetMiningPower());
            if (mold == CastingMoldType.Axe) return Mathf.Max(1, baseItem.axeDamage);
        }
        return (mold == CastingMoldType.Pickaxe || mold == CastingMoldType.Axe) ? 2 : 1;
    }

    public bool TryTransferToAnvil()
    {
        if (CurrentState != CastingState.ReadyHotBlank || ReadyHotBlank == null)
            return false;

        if (targetAnvil == null)
            targetAnvil = FindAnyObjectByType<BlacksmithAnvil>();

        if (targetAnvil == null || !targetAnvil.CanAcceptBlank)
            return false;

        ForgedBlankData blank = ReadyHotBlank;
        ReadyHotBlank = null;
        CurrentState = CastingState.Empty;
        UpdateMetalVisual();
        RefreshStatusUI();

        return targetAnvil.ReceiveHotBlank(blank);
    }

    public ItemData ResolveBaseItemForMold(CastingMoldType mold)
    {
        return mold switch
        {
            CastingMoldType.Sword => swordBaseItem,
            CastingMoldType.Axe => axeBaseItem,
            CastingMoldType.Pickaxe => pickaxeBaseItem,
            CastingMoldType.Hoe => hoeBaseItem,
            _ => swordBaseItem
        };
    }

    public static bool TryResolveMoldFromItem(ItemData item, out CastingMoldType moldType)
    {
        moldType = CastingMoldType.Sword;
        if (item == null || !item.IsMold) return false;

        string id = $"{item.name} {item.itemName}".ToLowerInvariant();
        if (id.Contains("axe") || id.Contains("rìu")) { moldType = CastingMoldType.Axe; return true; }
        if (id.Contains("pick") || id.Contains("cuốc chim")) { moldType = CastingMoldType.Pickaxe; return true; }
        if (id.Contains("hoe") || id.Contains("cuốc đất")) { moldType = CastingMoldType.Hoe; return true; }
        moldType = CastingMoldType.Sword;
        return true;
    }

    public static string GetMoldDisplayName(CastingMoldType mold)
    {
        return mold switch
        {
            CastingMoldType.Sword => "Kiếm",
            CastingMoldType.Axe => "Rìu",
            CastingMoldType.Pickaxe => "Cuốc Chim",
            CastingMoldType.Hoe => "Cuốc Đất",
            _ => "Trang bị"
        };
    }

    private void UpdateMetalVisual()
    {
        if (moldMetalRenderer == null) return;

        if (runtimeMetalMat == null)
        {
            Shader s = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            if (s != null)
            {
                runtimeMetalMat = new Material(s);
                moldMetalRenderer.sharedMaterial = runtimeMetalMat;
            }
        }

        if (runtimeMetalMat == null) return;

        bool hasMetal = CurrentState != CastingState.Empty;
        moldMetalRenderer.enabled = hasMetal;
        if (!hasMetal) return;

        Color baseCol = CurrentMoltenAlloy != null
            ? CurrentMoltenAlloy.alloyColor
            : (ReadyHotBlank != null && ReadyHotBlank.alloyData != null ? ReadyHotBlank.alloyData.alloyColor : Color.white);
        Color glowCol = CurrentState == CastingState.HasMoltenAlloy
            ? new Color(1f, 0.48f, 0.10f, 1f)
            : Color.Lerp(new Color(1f, 0.42f, 0.12f, 1f), baseCol, CurrentState == CastingState.Cooling ? 0.5f : 0.75f);

        if (runtimeMetalMat.HasProperty("_BaseColor")) runtimeMetalMat.SetColor("_BaseColor", glowCol);
        if (runtimeMetalMat.HasProperty("_Color")) runtimeMetalMat.SetColor("_Color", glowCol);
        if (runtimeMetalMat.HasProperty("_EmissionColor"))
        {
            runtimeMetalMat.EnableKeyword("_EMISSION");
            runtimeMetalMat.SetColor("_EmissionColor", glowCol * (CurrentState == CastingState.ReadyHotBlank ? 0.8f : 1.6f));
        }
    }

    public void EnsureStatusUI()
    {
        Transform existing = transform.Find("CastingStatusCanvas");
        if (existing != null) statusCanvasRoot = existing.gameObject;

        if (statusCanvasRoot == null)
        {
            statusCanvasRoot = new GameObject("CastingStatusCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            statusCanvasRoot.transform.SetParent(transform, false);
            statusCanvasRoot.transform.localPosition = new Vector3(0f, 1.95f, 0f);
            statusCanvasRoot.transform.localScale = Vector3.one * 0.01f;
        }

        statusCanvasRoot.GetComponent<RectTransform>().sizeDelta = new Vector2(400f, 96f);
        statusCanvasRoot.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;

        statusText = statusCanvasRoot.GetComponentInChildren<TMP_Text>(true);
        progressFillImage = statusCanvasRoot.transform.Find("Panel/ProgressBg/Fill")?.GetComponent<Image>();
        if (statusText == null || progressFillImage == null)
            SmeltingFurnace.BuildWorldStatusChildren(statusCanvasRoot.transform, out statusText, out progressFillImage);
    }

    private void RefreshStatusUI()
    {
        if (statusText == null && progressFillImage == null) return;

        if (CurrentState == CastingState.Empty)
        {
            if (progressFillImage != null) progressFillImage.fillAmount = 0f;
            if (statusText != null)
                statusText.text = "Bàn Khuôn Đúc (Trống)\nHãy nung hợp kim ở Lò Nung trước";
        }
        else if (CurrentState == CastingState.HasMoltenAlloy)
        {
            if (progressFillImage != null)
            {
                progressFillImage.fillAmount = 0.25f;
                progressFillImage.color = CurrentMoltenAlloy != null ? CurrentMoltenAlloy.alloyColor : Color.yellow;
            }
            if (statusText != null)
            {
                string alloyName = CurrentMoltenAlloy != null ? CurrentMoltenAlloy.alloyName : "Hợp kim";
                statusText.text = $"Hợp kim: {alloyName} | Khuôn: [{GetMoldDisplayName(SelectedMold)}]\n[{cycleMoldKey}/1-4] Đổi khuôn | [{interactKey}] Đổ khuôn";
            }
        }
        else if (CurrentState == CastingState.Cooling)
        {
            float ratio = 1f - Mathf.Clamp01(RemainingCoolTime / Mathf.Max(0.1f, coolDuration));
            if (progressFillImage != null)
            {
                progressFillImage.fillAmount = ratio;
                progressFillImage.color = new Color(0.35f, 0.78f, 1f, 1f);
            }
            if (statusText != null)
                statusText.text = $"Đang làm nguội phôi {GetMoldDisplayName(SelectedMold)}...\nCòn {RemainingCoolTime:0.0}s";
        }
        else
        {
            if (progressFillImage != null)
            {
                progressFillImage.fillAmount = 1f;
                progressFillImage.color = new Color(1f, 0.45f, 0.15f, 1f);
            }
            if (statusText != null)
                statusText.text = $"Phôi {GetMoldDisplayName(ReadyHotBlank.moldType)} đã sẵn sàng!\n[{interactKey}] Chuyển lên Đe Rèn";
        }
    }

    private bool IsInputBlocked()
    {
        if (BlacksmithAnvil.AnyMinigameActive) return true;
        if (TimeManager.Instance != null && TimeManager.Instance.IsSleeping) return true;
        if (hotbar != null && (hotbar.IsInventoryOpen || (hotbar.inventoryController != null && hotbar.inventoryController.IsOpen))) return true;
        if (ShopUIController.Instance != null && ShopUIController.Instance.IsOpen) return true;
        if (ForgeUIController.Instance != null && ForgeUIController.Instance.IsOpen) return true;
        if (BlacksmithUIController.Instance != null && BlacksmithUIController.Instance.IsOpen) return true;
        return false;
    }

    private void ResolveDependencies()
    {
        if (player == null)
        {
            GameObject p = GameObject.FindGameObjectWithTag("Player");
            if (p != null) player = p.transform;
        }
        if (hotbar == null)
            hotbar = FindAnyObjectByType<HotbarManager>();
    }

    private void NotifyPlayer(string msg)
    {
        Debug.Log(msg);
        PlayerStats stats = PlayerStats.Instance != null ? PlayerStats.Instance : FindAnyObjectByType<PlayerStats>();
        stats?.NotifyWarning(msg);
    }
}
