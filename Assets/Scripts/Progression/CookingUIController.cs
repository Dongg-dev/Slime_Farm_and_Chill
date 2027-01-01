using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Giao diện Nấu Ăn (mở khi nhấn F tại Bếp Lửa Đồng Quê).
/// Kiểm tra nguyên liệu thật trong HotbarManager, trừ nguyên liệu, hồi HP/Stamina, kích hoạt PlayerBuffManager,
/// cộng Skill EXP và cập nhật tiến độ Nhiệm vụ Nấu Ăn.
/// </summary>
public class CookingUIController : MonoBehaviour
{
    public static CookingUIController Instance { get; private set; }

    [Header("Panel & Điều khiển")]
    public GameObject cookingPanel;
    public TMP_Text titleText;
    public Transform recipeListContainer;
    public Button closeButton;

    public bool IsOpen { get; private set; }
    public CookingStation CurrentStation { get; private set; }

    private HotbarManager cachedHotbar;
    private CameraFollow cachedCamera;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }
        Instance = this;

        if (closeButton != null)
        {
            closeButton.onClick.RemoveAllListeners();
            closeButton.onClick.AddListener(CloseCooking);
        }

        if (cookingPanel != null) cookingPanel.SetActive(false);
    }

    void OnEnable()
    {
        CookingStation.OnAnyCookingOpenRequested += HandleOpenRequested;
        CookingStation.OnAnyCookingClosed += HandleClosedExternally;
    }

    void OnDisable()
    {
        CookingStation.OnAnyCookingOpenRequested -= HandleOpenRequested;
        CookingStation.OnAnyCookingClosed -= HandleClosedExternally;
    }

    void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    void Update()
    {
        if (!IsOpen) return;
        if (Input.GetKeyDown(KeyCode.Escape))
            CloseCooking();
    }

    public void OpenCooking(CookingStation station)
    {
        if (station == null) return;
        if (GameStateManager.Instance != null)
            GameStateManager.Instance.CloseAllGameplayWindows();

        CurrentStation = station;
        IsOpen = true;

        if (cookingPanel != null) cookingPanel.SetActive(true);
        if (titleText != null) titleText.text = station.stationTitle;

        if (cachedCamera == null) cachedCamera = FindAnyObjectByType<CameraFollow>();
        if (cachedCamera != null) cachedCamera.IsCameraPaused = true;
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;

        AudioManager.Play(SoundId.UIOpen, 0.7f, 0.02f);
        RefreshRecipeList();
    }

    public void CloseCooking()
    {
        if (!IsOpen) return;
        IsOpen = false;
        if (cookingPanel != null) cookingPanel.SetActive(false);

        CookingStation closing = CurrentStation;
        CurrentStation = null;
        if (closing != null && closing.IsOpen)
            closing.CloseStation();

        if (cachedCamera == null) cachedCamera = FindAnyObjectByType<CameraFollow>();
        if (cachedCamera != null) cachedCamera.IsCameraPaused = false;
        Cursor.visible = false;
        Cursor.lockState = CursorLockMode.Locked;

        AudioManager.Play(SoundId.UIClose, 0.65f, 0.02f);
    }

    public void RefreshRecipeList()
    {
        if (recipeListContainer == null || CurrentStation == null) return;

        for (int i = recipeListContainer.childCount - 1; i >= 0; i--)
            Destroy(recipeListContainer.GetChild(i).gameObject);

        if (cachedHotbar == null) cachedHotbar = FindAnyObjectByType<HotbarManager>();
        GameAssetRegistry reg = GameAssetRegistry.GetOrLoad();

        for (int i = 0; i < CurrentStation.recipes.Count; i++)
        {
            CookingDishRecipe r = CurrentStation.recipes[i];
            if (r == null) continue;
            CreateRecipeRow(r, reg);
        }
    }

    private void CreateRecipeRow(CookingDishRecipe recipe, GameAssetRegistry reg)
    {
        bool canCook = CanCookRecipe(recipe, reg, out string ingredientSummary);

        GameObject row = new GameObject($"Dish_{recipe.dishId}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        row.transform.SetParent(recipeListContainer, false);
        row.GetComponent<Image>().color = canCook
            ? new Color(0.16f, 0.24f, 0.22f, 0.96f)
            : new Color(0.14f, 0.16f, 0.21f, 0.85f);

        LayoutElement rowLe = row.AddComponent<LayoutElement>();
        rowLe.preferredHeight = 104f;
        rowLe.minHeight = 104f;

        HorizontalLayoutGroup hlg = row.AddComponent<HorizontalLayoutGroup>();
        hlg.padding = new RectOffset(18, 18, 10, 10);
        hlg.spacing = 14f;
        hlg.childAlignment = TextAnchor.MiddleLeft;
        hlg.childControlWidth = true;
        hlg.childControlHeight = true;
        hlg.childForceExpandWidth = false;

        StringBuilder effectSb = new StringBuilder();
        effectSb.Append($"<color=#55EFC4>+{recipe.healHP:0} HP</color>  |  <color=#FFEAA7>+{recipe.restoreStamina:0} Stamina</color>");
        if (recipe.buffType != MutationEffectType.None && recipe.buffDurationSeconds > 0f)
        {
            string val = recipe.buffIsPercent ? $"+{recipe.buffValue:0}%" : $"+{recipe.buffValue:0.#}";
            effectSb.Append($"  |  <color=#A29BFE>{RolledMutationEffect.GetDefaultEffectName(recipe.buffType)} {val} ({recipe.buffDurationSeconds:0}s)</color>");
        }

        GameObject textGo = new GameObject("Info", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        textGo.transform.SetParent(row.transform, false);
        TextMeshProUGUI tmp = textGo.GetComponent<TextMeshProUGUI>();
        tmp.text = $"<b>{recipe.dishName}</b>\n<size=84%>Nguyên liệu: {ingredientSummary}</size>\n<size=84%>Hiệu ứng: {effectSb}</size>";
        tmp.fontSize = 19f;
        tmp.color = Color.white;
        tmp.richText = true;
        tmp.alignment = TextAlignmentOptions.MidlineLeft;
        tmp.textWrappingMode = TextWrappingModes.Normal;
        LayoutElement txtLe = textGo.AddComponent<LayoutElement>();
        txtLe.flexibleWidth = 1f;

        GameObject btnGo = new GameObject("Btn_Cook", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        btnGo.transform.SetParent(row.transform, false);
        btnGo.GetComponent<Image>().color = canCook ? new Color(0.84f, 0.48f, 0.16f, 1f) : new Color(0.30f, 0.32f, 0.38f, 0.7f);
        LayoutElement btnLe = btnGo.AddComponent<LayoutElement>();
        btnLe.preferredWidth = 148f;
        btnLe.minWidth = 148f;
        btnLe.preferredHeight = 48f;

        GameObject btnTxtGo = new GameObject("Text", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        btnTxtGo.transform.SetParent(btnGo.transform, false);
        TextMeshProUGUI btnTmp = btnTxtGo.GetComponent<TextMeshProUGUI>();
        btnTmp.text = "<b>Nấu & Ăn</b>";
        btnTmp.fontSize = 19f;
        btnTmp.color = Color.white;
        btnTmp.alignment = TextAlignmentOptions.Center;
        btnTmp.rectTransform.anchorMin = Vector2.zero;
        btnTmp.rectTransform.anchorMax = Vector2.one;
        btnTmp.rectTransform.offsetMin = Vector2.zero;
        btnTmp.rectTransform.offsetMax = Vector2.zero;

        Button btn = btnGo.GetComponent<Button>();
        btn.interactable = canCook;
        CookingDishRecipe captured = recipe;
        btn.onClick.AddListener(() => TryCookDish(captured));
    }

    private bool CanCookRecipe(CookingDishRecipe recipe, GameAssetRegistry reg, out string summary)
    {
        summary = string.Empty;
        if (recipe == null || recipe.ingredients == null || recipe.ingredients.Count == 0) return false;
        if (cachedHotbar == null) cachedHotbar = FindAnyObjectByType<HotbarManager>();

        bool allOk = true;
        StringBuilder sb = new StringBuilder();
        for (int i = 0; i < recipe.ingredients.Count; i++)
        {
            CookingIngredient ing = recipe.ingredients[i];
            ItemData item = reg != null ? reg.FindItem(ing.itemId) : null;
            int owned = (cachedHotbar != null && item != null) ? cachedHotbar.GetItemCount(item) : 0;
            bool ok = item != null && owned >= ing.amount;
            if (!ok) allOk = false;

            if (i > 0) sb.Append(", ");
            string name = item != null ? item.itemName : ing.itemId;
            string color = ok ? "#55EFC4" : "#FF7675";
            sb.Append($"<color={color}>{name} ({owned}/{ing.amount})</color>");
        }
        summary = sb.ToString();
        return allOk;
    }

    private void TryCookDish(CookingDishRecipe recipe)
    {
        GameAssetRegistry reg = GameAssetRegistry.GetOrLoad();
        if (!CanCookRecipe(recipe, reg, out _)) return;

        // Trừ nguyên liệu (ưu tiên nông sản thường trước nông sản đột biến)
        for (int i = 0; i < recipe.ingredients.Count; i++)
        {
            CookingIngredient ing = recipe.ingredients[i];
            ItemData item = reg.FindItem(ing.itemId);
            if (item != null)
                cachedHotbar.ConsumeItemByData(item, ing.amount);
        }

        // Hồi máu & thể lực + kích hoạt Buff
        PlayerStats stats = PlayerStats.Instance != null ? PlayerStats.Instance : FindAnyObjectByType<PlayerStats>();
        if (stats != null)
        {
            if (recipe.healHP > 0f) stats.Heal(recipe.healHP);
            if (recipe.restoreStamina > 0f) stats.RestoreStamina(recipe.restoreStamina);
        }

        if (recipe.buffType != MutationEffectType.None && recipe.buffDurationSeconds > 0f)
        {
            PlayerBuffManager buffMgr = PlayerBuffManager.Instance != null
                ? PlayerBuffManager.Instance
                : FindAnyObjectByType<PlayerBuffManager>();
            if (buffMgr != null)
                buffMgr.ApplyBuff(recipe.buffType, recipe.buffValue, recipe.buffDurationSeconds, recipe.buffIsPercent, recipe.dishName);
        }

        if (SkillProgressionManager.Instance != null)
            SkillProgressionManager.Instance.AddExp(SkillType.Foraging, 28f);

        if (QuestManager.Instance != null)
            QuestManager.Instance.NotifyDishCooked(1);

        AudioManager.Play(SoundId.SaveSuccess, 0.85f, 0.04f);
        if (PauseSettingsUI.Instance != null)
            PauseSettingsUI.Instance.ShowToast($"Đã thưởng thức '{recipe.dishName}'! (+{recipe.healHP:0} HP, +{recipe.restoreStamina:0} Stamina)");

        RefreshRecipeList();
    }

    private void HandleOpenRequested(CookingStation station) => OpenCooking(station);
    private void HandleClosedExternally(CookingStation station)
    {
        if (CurrentStation == station && IsOpen)
            CloseCooking();
    }
}
