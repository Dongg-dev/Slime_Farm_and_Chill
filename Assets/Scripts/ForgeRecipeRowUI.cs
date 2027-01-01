using System;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ForgeRecipeRowUI : MonoBehaviour
{
    public Image iconImage;
    public TMP_Text iconBadgeText;
    public TMP_Text nameText;
    public TMP_Text statsText;
    public TMP_Text ingredientsText;
    public TMP_Text goldCostText;
    public Button forgeButton;
    public TMP_Text forgeButtonText;

    private ForgingRecipe boundRecipe;
    private Action<ForgingRecipe> onForgeClicked;

    public void Bind(
        ForgingRecipe recipe,
        HotbarManager hotbar,
        EconomyManager economy,
        Action<ForgingRecipe> forgeCallback)
    {
        boundRecipe = recipe;
        onForgeClicked = forgeCallback;

        if (recipe == null || recipe.resultItem == null)
            return;

        ItemData result = recipe.resultItem;

        if (iconImage != null)
        {
            if (result.icon != null)
            {
                iconImage.sprite = result.icon;
                iconImage.color = Color.white;
                if (iconBadgeText != null) iconBadgeText.gameObject.SetActive(false);
            }
            else
            {
                iconImage.sprite = null;
                iconImage.color = GetFallbackColor(result.toolType);
                if (iconBadgeText != null)
                {
                    iconBadgeText.gameObject.SetActive(true);
                    iconBadgeText.text = BuildShortTag(result.itemName);
                }
            }
        }

        if (nameText != null)
        {
            nameText.color = PastelPalette.Ink;
            string qty = recipe.resultAmount > 1 ? $" x{recipe.resultAmount}" : string.Empty;
            nameText.text = $"{recipe.GetDisplayTitle()}{qty}";
        }

        if (statsText != null)
        {
            statsText.color = PastelPalette.InkSoft;
            statsText.text = BuildStatsSummary(result);
        }

        if (ingredientsText != null)
        {
            ingredientsText.color = PastelPalette.InkSoft;
            StringBuilder sb = new StringBuilder();
            if (recipe.ingredients != null)
            {
                for (int i = 0; i < recipe.ingredients.Count; i++)
                {
                    ForgingIngredient ing = recipe.ingredients[i];
                    if (ing == null || ing.item == null) continue;

                    int owned = hotbar != null ? hotbar.GetItemCount(ing.item) : 0;
                    int needed = Mathf.Max(1, ing.amount);
                    string hex = owned >= needed ? "#26A66D" : "#D9384F";

                    if (sb.Length > 0) sb.Append("   ");
                    sb.Append($"<color={hex}>{ing.item.itemName} {owned}/{needed}</color>");
                }
            }
            ingredientsText.richText = true;
            ingredientsText.text = sb.Length > 0 ? sb.ToString() : "Không cần nguyên liệu";
        }

        bool enoughGold = recipe.goldCost <= 0 || (economy != null && economy.HasEnoughGold(recipe.goldCost));
        if (goldCostText != null)
        {
            goldCostText.richText = true;
            if (recipe.goldCost <= 0)
            {
                goldCostText.text = "<color=#B8F2C8>Miễn phí</color>";
            }
            else
            {
                string goldHex = enoughGold ? "#FFD64C" : "#FF6464";
                goldCostText.text = $"<color={goldHex}>{recipe.goldCost:N0} G</color>";
            }
        }

        bool canCraft = recipe.CanCraft(hotbar, economy, out _);
        if (forgeButton != null)
        {
            forgeButton.onClick.RemoveAllListeners();
            forgeButton.onClick.AddListener(HandleClick);
            forgeButton.interactable = canCraft;

            Image btnImg = forgeButton.GetComponent<Image>();
            if (btnImg != null)
                btnImg.color = canCraft ? new Color(0.84f, 0.48f, 0.14f, 1f) : new Color(0.28f, 0.30f, 0.34f, 1f);
        }

        if (forgeButtonText != null)
            forgeButtonText.text = canCraft ? "Rèn" : "Thiếu đồ";
    }

    private void HandleClick()
    {
        if (boundRecipe != null)
            onForgeClicked?.Invoke(boundRecipe);
    }

    private static string BuildStatsSummary(ItemData item)
    {
        if (item == null) return string.Empty;
        switch (item.toolType)
        {
            case ToolType.Weapon:
                return $"Vũ khí | Sát thương: {item.GetCombatDamage():0.#} | Tầm: {item.GetCombatRange():0.#}m | Hồi: {item.GetCombatCooldown():0.##}s";
            case ToolType.Axe:
                return $"Rìu | Chặt cây: {item.axeDamage} | Sát thương: {item.GetCombatDamage():0.#}";
            case ToolType.Pickaxe:
                return $"Cuốc chim | Sức đào cấp {item.GetMiningPower()} | Sát thương: {item.GetCombatDamage():0.#}";
            default:
                return item.description;
        }
    }

    private static Color GetFallbackColor(ToolType type)
    {
        return type switch
        {
            ToolType.Weapon => new Color(0.32f, 0.56f, 0.86f, 1f),
            ToolType.Axe => new Color(0.62f, 0.38f, 0.22f, 1f),
            ToolType.Pickaxe => new Color(0.45f, 0.50f, 0.58f, 1f),
            _ => new Color(0.35f, 0.38f, 0.42f, 1f)
        };
    }

    private static string BuildShortTag(string itemName)
    {
        if (string.IsNullOrWhiteSpace(itemName)) return "?";
        string[] parts = itemName.Trim().Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 1)
            return parts[0].Substring(0, Mathf.Min(2, parts[0].Length)).ToUpperInvariant();
        return $"{char.ToUpperInvariant(parts[0][0])}{char.ToUpperInvariant(parts[1][0])}";
    }
}
