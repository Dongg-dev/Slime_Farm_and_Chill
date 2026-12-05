using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class CraftingRecipeRowUI : MonoBehaviour
{
    public Image backgroundImage;
    public Image iconImage;
    public TMP_Text nameText;
    public TMP_Text amountText;
    public Image craftableDot;
    public Button selectButton;

    private CraftingRecipe boundRecipe;
    private Action<CraftingRecipe> onSelected;

    public void Bind(
        CraftingRecipe recipe,
        bool isSelected,
        bool canCraft,
        Color normalBg,
        Color selectedBg,
        Action<CraftingRecipe> clickCallback)
    {
        boundRecipe = recipe;
        onSelected = clickCallback;

        if (recipe == null) return;

        if (iconImage != null)
        {
            Sprite sp = recipe.resultItem != null ? recipe.resultItem.icon : null;
            iconImage.sprite = sp;
            iconImage.enabled = sp != null;
        }

        if (nameText != null)
            nameText.text = recipe.GetDisplayName();

        if (amountText != null)
        {
            int amt = Mathf.Max(1, recipe.resultAmount);
            amountText.text = amt > 1 ? $"x{amt}" : "x1";
            amountText.color = canCraft ? new Color(0.55f, 0.96f, 0.62f, 1f) : new Color(0.75f, 0.78f, 0.85f, 0.85f);
        }

        if (craftableDot != null)
            craftableDot.color = canCraft ? new Color(0.30f, 0.92f, 0.48f, 1f) : new Color(0.92f, 0.34f, 0.34f, 0.85f);

        if (backgroundImage != null)
            backgroundImage.color = isSelected ? selectedBg : normalBg;

        if (selectButton != null)
        {
            selectButton.onClick.RemoveAllListeners();
            selectButton.onClick.AddListener(() => onSelected?.Invoke(boundRecipe));
        }
    }
}
