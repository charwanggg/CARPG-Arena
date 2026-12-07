using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "New CraftingRecipe", menuName = "CraftingRecipe", order = 500)]
public class CraftingRecipe : ScriptableObject
{
    public RewardType RecipeType;
    public ItemDefinition Item;
    public WeaponData Weapon;
    public SkillData SkillOrb;
    public int CraftedAmount = 1;
    public List<CraftingIngredient> Recipe;
}


[System.Serializable]
public struct CraftingIngredient
{
    public ItemDefinition ingredient;
    public int count;
}