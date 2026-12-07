using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class CraftingManager : MonoBehaviour
{
    [Header("Crafting Recipes")]
    [SerializeField] private List<CraftingRecipe> recipes = new();
    [SerializeField] private GameObject divider;
    [SerializeField] private GameObject recipeGridPrefab;
    [SerializeField] private CraftingRecipeButton recipeButton;
    [SerializeField] private Transform recipeContainer;
    [SerializeField] private SelectableButtonGroup buttonGroup;

    [Header("Crafting Table")]
    [SerializeField] private GameObject craftingTable;
    [SerializeField] private IngredientSlot[] ingredientSlots;
    [SerializeField] private Image coreSlotIcon;
    [SerializeField] private TextMeshProUGUI coreSlotText;
    [SerializeField] private TextMeshProUGUI coreSlotQuantity;

    private readonly List<GameObject> generatedSections = new();
    private CraftingRecipe currRecipe;

    private void Start()
    {
        SetUpRecipeGrid();
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    public void SetUpRecipeGrid()
    {
        if (recipeContainer == null || divider == null || recipeGridPrefab == null ||
            recipeButton == null || buttonGroup == null)
        {
            Debug.LogWarning("Crafting recipe grid references are incomplete.", this);
            return;
        }

        buttonGroup.Clear();
        foreach (GameObject section in generatedSections)
        {
            section.SetActive(false);
            Destroy(section);
        }
        generatedSections.Clear();

        CraftingRecipeButton selectedButton = null;
        foreach (RewardType category in Enum.GetValues(typeof(RewardType)))
        {
            GameObject grid = null;
            string name = "";
            foreach (CraftingRecipe recipe in recipes)
            {
                if (recipe == null || recipe.RecipeType != category ||
                    !TryGetRecipeOutput(recipe, out Sprite icon, out Color color, out _))
                    continue;

                if (grid == null)
                {
                    GameObject heading = Instantiate(divider, recipeContainer);
                    heading.GetComponent<TextMeshProUGUI>().text = category switch
                    {
                        RewardType.Item => "Items",
                        RewardType.Weapon => "Weapons",
                        RewardType.SkillOrb => "Skill Orbs",
                        _ => category.ToString()
                    };
                    heading.SetActive(true);
                    generatedSections.Add(heading);

                    grid = Instantiate(recipeGridPrefab, recipeContainer);
                    grid.SetActive(true);
                    generatedSections.Add(grid);
                }

                if (recipe.RecipeType == RewardType.SkillOrb)
                {
                    name = recipe.SkillOrb.name;
                }

                CraftingRecipeButton slot = Instantiate(recipeButton, grid.transform);
                int quantity = category == RewardType.Item ? recipe.CraftedAmount : 1;
                slot.SetOutput(icon, color, quantity, name);
                slot.OnSelectEvent.AddListener(() => SelectRecipe(recipe));
                buttonGroup.AddButton(slot);
                slot.gameObject.SetActive(true);

                if (selectedButton == null || recipe == currRecipe)
                    selectedButton = slot;
            }
        }

        if (selectedButton != null)
            buttonGroup.Select(selectedButton);
        else
            SelectRecipe(null);
    }

    private static bool TryGetRecipeOutput(CraftingRecipe recipe, out Sprite icon, out Color iconColor, out string displayName)
    {
        icon = null;
        iconColor = Color.white;
        displayName = string.Empty;

        if (recipe == null)
            return false;

        switch (recipe.RecipeType)
        {
            case RewardType.Item when recipe.Item != null:
                icon = recipe.Item.Icon;
                displayName = recipe.Item.DisplayName;
                return true;

            case RewardType.Weapon when recipe.Weapon != null:
                icon = recipe.Weapon.sprite;
                iconColor = recipe.Weapon.spriteColor;
                displayName = recipe.Weapon.DisplayName;
                return true;

            case RewardType.SkillOrb when recipe.SkillOrb != null:
                icon = recipe.SkillOrb.Icon;
                displayName = recipe.SkillOrb.DisplayName;
                return true;

            default:
                return false;
        }
    }

    public void UpdateCraftingTable()
    {
        bool hasOutput = TryGetRecipeOutput(currRecipe, out Sprite icon, out Color iconColor, out string displayName);

        if (coreSlotIcon != null)
        {
            coreSlotIcon.sprite = icon;
            coreSlotIcon.color = iconColor;
            coreSlotIcon.enabled = icon != null;
        }

        if (coreSlotText != null)
            coreSlotText.text = displayName;

        if (coreSlotQuantity != null)
            coreSlotQuantity.text = hasOutput ? currRecipe.CraftedAmount.ToString() : string.Empty;

        PlayerInventory inventory = SinglePlayerCampaignManager.Instance?.Inventory;
        var ingredients = currRecipe?.Recipe;
        int ingredientCount = ingredients?.Count ?? 0;

        for (int i = 0; i < ingredientSlots.Length; i++)
        {
            IngredientSlot slot = ingredientSlots[i];
            if (slot == null)
                continue;

            CraftingIngredient entry = i < ingredientCount ? ingredients[i] : default;
            bool hasIngredient = entry.ingredient != null;
            if (hasIngredient)
            {
                int owned = inventory?.GetQuantity(entry.ingredient) ?? 0;
                slot.SetUp(entry.ingredient.Icon, owned, entry.count);
            }

            slot.gameObject.SetActive(hasIngredient);
        }
    }

    public void SelectRecipe(CraftingRecipe cr)
    {
        currRecipe = cr;
        UpdateCraftingTable();
    }

    public void Craft()
    {
        PlayerInventory inventory = SinglePlayerCampaignManager.Instance?.Inventory;
        if (inventory != null && inventory.TryCraft(currRecipe))
            UpdateCraftingTable();
    }
}
