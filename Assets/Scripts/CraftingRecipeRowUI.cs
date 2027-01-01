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
        {
            nameText.color = PastelPalette.Ink;
            nameText.text = recipe.GetDisplayName();
        }

        if (amountText != null)
        {
            int amt = Mathf.Max(1, recipe.resultAmount);
            amountText.text = amt > 1 ? $"x{amt}" : "x1";
            amountText.color = canCraft ? PastelPalette.Mint : PastelPalette.InkSoft;
        }

        if (craftableDot != null)
            craftableDot.color = canCraft ? PastelPalette.Mint : PastelPalette.Peach;

        if (backgroundImage != null)
        {
            Color bg = isSelected ? PastelPalette.MintLight : new Color(0.96f, 0.93f, 0.88f, 0.92f);
            PastelSprites.ApplySliced(backgroundImage, PastelSprites.Card20, bg);
        }

        if (selectButton != null)
        {
            selectButton.onClick.RemoveAllListeners();
            selectButton.onClick.AddListener(() => onSelected?.Invoke(boundRecipe));
        }
    }
}
