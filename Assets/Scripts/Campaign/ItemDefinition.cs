using UnityEngine;

public enum ItemCategory
{
    CraftingMaterial,
    StatUp,
    Consumable,
    Other,
}

[CreateAssetMenu(fileName = "New Item Definition", menuName = "CARPG/Items/Item Definition")]
public class ItemDefinition : ScriptableObject
{
    [SerializeField] private string id;
    [SerializeField] private string displayName;
    [SerializeField] private Sprite icon;
    [SerializeField] private ItemCategory category;
    [TextArea] public string description;

    public string ID => id;
    public string DisplayName => displayName;
    public Sprite Icon => icon;
    public virtual ItemCategory Category => category;

    public string TypeString { 
        get
        {
            switch (Category)
            {
                case ItemCategory.CraftingMaterial: return "Material";
                case ItemCategory.Consumable: return "Consumable";
                default: return Category.ToString();
            }
        }
        
    }
}
