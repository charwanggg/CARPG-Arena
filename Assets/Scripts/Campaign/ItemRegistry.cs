using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "Item Registry", menuName = "CARPG/Items/Item Registry")]
public class ItemRegistry : ScriptableObject
{
    [SerializeField] private List<ItemDefinition> items = new();

    private Dictionary<string, ItemDefinition> itemsByID;

    public IReadOnlyList<ItemDefinition> Items => items;

    public bool Contains(string itemID)
    {
        return TryGet(itemID, out _);
    }

    public ItemDefinition Get(string itemID)
    {
        TryGet(itemID, out ItemDefinition definition);
        return definition;
    }

    public bool TryGet(string itemID, out ItemDefinition definition)
    {
        EnsureLookupIsBuilt();

        if (string.IsNullOrWhiteSpace(itemID))
        {
            definition = null;
            return false;
        }

        return itemsByID.TryGetValue(itemID, out definition);
    }

    private void OnEnable()
    {
        RebuildLookup();
    }

    private void OnValidate()
    {
        RebuildLookup();
    }

    private void EnsureLookupIsBuilt()
    {
        if (itemsByID == null)
        {
            RebuildLookup();
        }
    }

    private void RebuildLookup()
    {
        itemsByID = new Dictionary<string, ItemDefinition>(System.StringComparer.Ordinal);

        if (items == null)
        {
            items = new List<ItemDefinition>();
            return;
        }

        for (int i = 0; i < items.Count; i++)
        {
            ItemDefinition item = items[i];
            if (item == null)
            {
                Debug.LogWarning($"{name} contains a null item definition at index {i}.", this);
                continue;
            }

            if (string.IsNullOrWhiteSpace(item.ID))
            {
                Debug.LogError($"Item definition '{item.name}' does not have an ID.", item);
                continue;
            }

            if (!itemsByID.TryAdd(item.ID, item))
            {
                Debug.LogError($"Item ID '{item.ID}' appears more than once in {name}.", this);
            }
        }
    }
}
