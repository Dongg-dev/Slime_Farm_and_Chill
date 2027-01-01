using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

[Serializable]
public class CookingIngredient
{
    public string itemId;
    [Min(1)] public int amount = 1;
}

[Serializable]
public class CookingDishRecipe
{
    public string dishId;
    public string dishName;
    public string description;
    public List<CookingIngredient> ingredients = new List<CookingIngredient>();
    public float healHP = 25f;
    public float restoreStamina = 40f;
    public MutationEffectType buffType = MutationEffectType.None;
    public float buffValue = 0f;
    public float buffDurationSeconds = 0f;
    public bool buffIsPercent = true;
}

/// <summary>
/// Bếp Nấu Ăn tương tác 3D trong thế giới (Nhấn F khi đứng gần).
/// Cho phép chế biến nông sản, cá và nguyên liệu thành các món ăn nóng hổi hồi HP/Stamina + Buff dài hạn.
/// </summary>
public class CookingStation : MonoBehaviour
{
    public static CookingStation ActiveStation { get; private set; }
    public static event Action<CookingStation> OnAnyCookingOpenRequested;
    public static event Action<CookingStation> OnAnyCookingClosed;

    [Header("Cấu hình Bếp Nấu Ăn")]
    public string stationTitle = "Bếp Lửa Đồng Quê";
    [Min(0.8f)] public float interactRadius = 3.0f;
    public KeyCode interactKey = KeyCode.F;
    public GameObject interactPromptUI;
    public List<CookingDishRecipe> recipes = new List<CookingDishRecipe>();

    public bool IsOpen => ActiveStation == this;

    private Transform player;

    void Awake()
    {
        EnsureDefaultRecipes();
    }

    void Start()
    {
        EnsureDefaultRecipes();
        FindPlayer();
        EnsurePromptUI();
        if (interactPromptUI != null)
            interactPromptUI.SetActive(false);
    }

    void OnDisable()
    {
        if (ActiveStation == this)
            CloseStation();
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
        OnAnyCookingOpenRequested?.Invoke(this);
    }

    public void CloseStation()
    {
        if (ActiveStation == this)
            ActiveStation = null;
        OnAnyCookingClosed?.Invoke(this);
    }

    public void EnsureDefaultRecipes()
    {
        if (recipes != null && recipes.Count > 0) return;

        recipes = new List<CookingDishRecipe>
        {
            new CookingDishRecipe
            {
                dishId = "dish_carrot_soup",
                dishName = "Súp Cà Rốt Ấm Nóng",
                description = "Món súp ngọt thanh giúp hồi thể lực nhanh cho ngày dài đồng áng.",
                ingredients = new List<CookingIngredient> { new CookingIngredient { itemId = "Item_Carrot", amount = 2 } },
                healHP = 20f,
                restoreStamina = 45f,
                buffType = MutationEffectType.EnergyRegen,
                buffValue = 2.5f,
                buffDurationSeconds = 90f,
                buffIsPercent = false
            },
            new CookingDishRecipe
            {
                dishId = "dish_tomato_rice",
                dishName = "Cơm Chiên Cà Chua",
                description = "Bữa ăn chắc bụng, tăng nhẹ tốc độ chạy suốt 2 phút.",
                ingredients = new List<CookingIngredient>
                {
                    new CookingIngredient { itemId = "Item_Rice", amount = 1 },
                    new CookingIngredient { itemId = "Item_Tomato", amount = 1 }
                },
                healHP = 30f,
                restoreStamina = 60f,
                buffType = MutationEffectType.SpeedBoost,
                buffValue = 18f,
                buffDurationSeconds = 120f,
                buffIsPercent = true
            },
            new CookingDishRecipe
            {
                dishId = "dish_grilled_carp",
                dishName = "Cá Chép Nướng Muối",
                description = "Cá sông nướng thơm lừng, phục hồi mạnh cả Máu lẫn Thể lực.",
                ingredients = new List<CookingIngredient> { new CookingIngredient { itemId = "Item_CrucianCarp", amount = 1 } },
                healHP = 55f,
                restoreStamina = 55f,
                buffType = MutationEffectType.LuckBoost,
                buffValue = 15f,
                buffDurationSeconds = 120f,
                buffIsPercent = true
            },
            new CookingDishRecipe
            {
                dishId = "dish_fruit_salad",
                dishName = "Salad Táo Nho Mật Ngọt",
                description = "Tráng miệng thanh mát, tăng sức bật nhảy và hồi thể lực cực tốt.",
                ingredients = new List<CookingIngredient>
                {
                    new CookingIngredient { itemId = "Item_Apple", amount = 1 },
                    new CookingIngredient { itemId = "Item_Grape", amount = 1 }
                },
                healHP = 35f,
                restoreStamina = 65f,
                buffType = MutationEffectType.JumpBoost,
                buffValue = 20f,
                buffDurationSeconds = 120f,
                buffIsPercent = true
            },
            new CookingDishRecipe
            {
                dishId = "dish_coconut_slime_jelly",
                dishName = "Chè Dừa Thạch Slime",
                description = "Đặc sản độc đáo của nông trại Slime! Tăng May Mắn cực mạnh để săn cá & đột biến.",
                ingredients = new List<CookingIngredient>
                {
                    new CookingIngredient { itemId = "Coconut", amount = 1 },
                    new CookingIngredient { itemId = "Item_SlimeGel", amount = 2 }
                },
                healHP = 40f,
                restoreStamina = 70f,
                buffType = MutationEffectType.LuckBoost,
                buffValue = 30f,
                buffDurationSeconds = 180f,
                buffIsPercent = true
            },
            new CookingDishRecipe
            {
                dishId = "dish_apple_tea",
                dishName = "Trà Táo Nóng",
                description = "Đơn giản, dễ làm từ 1 quả Táo để hồi phục nhanh khi đang làm ruộng.",
                ingredients = new List<CookingIngredient> { new CookingIngredient { itemId = "Item_Apple", amount = 1 } },
                healHP = 18f,
                restoreStamina = 35f,
                buffType = MutationEffectType.SpeedBoost,
                buffValue = 12f,
                buffDurationSeconds = 75f,
                buffIsPercent = true
            }
        };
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
        Transform existing = transform.Find("CookingPromptCanvas");
        if (existing != null)
        {
            interactPromptUI = existing.gameObject;
            return;
        }

        GameObject canvasGo = new GameObject("CookingPromptCanvas", typeof(Canvas));
        canvasGo.transform.SetParent(transform, false);
        canvasGo.transform.localPosition = new Vector3(0f, 1.85f, 0f);
        canvasGo.transform.localScale = Vector3.one * 0.01f;
        Canvas c = canvasGo.GetComponent<Canvas>();
        c.renderMode = RenderMode.WorldSpace;

        GameObject txtGo = new GameObject("PromptText", typeof(RectTransform), typeof(TextMeshProUGUI));
        txtGo.transform.SetParent(canvasGo.transform, false);
        TextMeshProUGUI tmp = txtGo.GetComponent<TextMeshProUGUI>();
        tmp.text = $"Nhấn [{interactKey}] để Nấu Ăn";
        tmp.fontSize = 36f;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = new Color(1f, 0.92f, 0.65f, 1f);
        tmp.rectTransform.sizeDelta = new Vector2(460f, 70f);

        interactPromptUI = canvasGo;
    }
}
