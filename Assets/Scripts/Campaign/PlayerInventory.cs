using System;
using System.Collections.Generic;

public sealed class PlayerInventory
{
    private readonly PlayerInventoryData data;
    private readonly ItemRegistry registry;
    private readonly Dictionary<string, InventoryEntry> entriesByID = new();

    public event Action<string, int> OnQuantityChanged;

    public IReadOnlyList<InventoryEntry> Entries => data.Items;

    public PlayerInventory(PlayerInventoryData data, ItemRegistry registry)
    {
        this.data = data ?? throw new ArgumentNullException(nameof(data));
        this.registry = registry ?? throw new ArgumentNullException(nameof(registry));

        NormalizeData();
    }

    public int GetQuantity(string itemID)
    {
        return IsKnownItem(itemID) && entriesByID.TryGetValue(itemID, out InventoryEntry entry)
            ? entry.Quantity
            : 0;
    }

    public int GetQuantity(ItemDefinition item)
    {
        return item == null ? 0 : GetQuantity(item.ID);
    }

    public bool Has(string itemID, int quantity = 1)
    {
        return quantity > 0 && GetQuantity(itemID) >= quantity;
    }

    public bool Has(ItemDefinition item, int quantity = 1)
    {
        return item != null && Has(item.ID, quantity);
    }

    public bool Add(string itemID, int quantity)
    {
        if (!IsKnownItem(itemID) || quantity <= 0)
        {
            return false;
        }

        if (entriesByID.TryGetValue(itemID, out InventoryEntry entry))
        {
            if (entry.Quantity > int.MaxValue - quantity)
            {
                return false;
            }

            entry.SetQuantity(entry.Quantity + quantity);
        }
        else
        {
            entry = new InventoryEntry(itemID, quantity);
            entriesByID.Add(itemID, entry);
            data.MutableItems.Add(entry);
        }

        OnQuantityChanged?.Invoke(itemID, entry.Quantity);
        return true;
    }

    public bool Add(ItemDefinition item, int quantity)
    {
        return item != null && Add(item.ID, quantity);
    }

    public bool TryRemove(string itemID, int quantity)
    {
        if (!IsKnownItem(itemID) || quantity <= 0 ||
            !entriesByID.TryGetValue(itemID, out InventoryEntry entry) ||
            entry.Quantity < quantity)
        {
            return false;
        }

        int newQuantity = entry.Quantity - quantity;
        entry.SetQuantity(newQuantity);

        if (newQuantity == 0)
        {
            entriesByID.Remove(itemID);
            data.MutableItems.Remove(entry);
        }

        OnQuantityChanged?.Invoke(itemID, newQuantity);
        return true;
    }

    public bool TryRemove(ItemDefinition item, int quantity)
    {
        return item != null && TryRemove(item.ID, quantity);
    }

    private bool IsKnownItem(string itemID)
    {
        return !string.IsNullOrWhiteSpace(itemID) && registry.Contains(itemID);
    }

    private void NormalizeData()
    {
        List<InventoryEntry> normalizedItems = new();

        if (data.MutableItems != null)
        {
            foreach (InventoryEntry entry in data.MutableItems)
            {
                if (entry == null || entry.Quantity <= 0 || !IsKnownItem(entry.ItemID))
                {
                    continue;
                }

                if (entriesByID.TryGetValue(entry.ItemID, out InventoryEntry existingEntry))
                {
                    long combinedQuantity = (long)existingEntry.Quantity + entry.Quantity;
                    existingEntry.SetQuantity(combinedQuantity > int.MaxValue
                        ? int.MaxValue
                        : (int)combinedQuantity);
                    continue;
                }

                InventoryEntry normalizedEntry = new(entry.ItemID, entry.Quantity);
                entriesByID.Add(normalizedEntry.ItemID, normalizedEntry);
                normalizedItems.Add(normalizedEntry);
            }
        }

        data.MutableItems = normalizedItems;
    }
}


public struct WeaponInventoryEntry
{
    public string instanceID;
    public int weaponID;                  
    public List<string> equippedOrbIDs;  
}

public struct SkillOrbInventoryEntry
{
    public string instanceID;
    public int skillID;
}