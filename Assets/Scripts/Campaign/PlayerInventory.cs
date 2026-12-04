using System;
using System.Collections.Generic;

public sealed class PlayerInventory
{
    private readonly PlayerInventoryData data;
    private readonly ItemRegistry registry;
    private readonly Dictionary<string, InventoryEntry> entriesByID = new();
    public event Action<string, int> OnQuantityChanged;
    public IReadOnlyList<InventoryEntry> Entries => data.Items;
    public IReadOnlyList<OwnedWeapon> OwnedWeapons => data.OwnedWeapons;

    public IReadOnlyList<CampaignHusk> OwnedHusks => _ownedHusks;
    private readonly List<CampaignHusk> _ownedHusks = new();

    public static string GetTypeString(ItemCategory category)
    {
        switch (category)
        {
            case ItemCategory.CraftingMaterial: return "Resource";
            case ItemCategory.StatUp: return "Stat Up";
            case ItemCategory.Consumable: return "Consumable";
            default: return category.ToString();
        }
    }

    public static bool IsConsumable(ItemCategory category)
    {
        return category == ItemCategory.Consumable 
        || category == ItemCategory.StatUp;
    }

    public PlayerInventory(PlayerInventoryData data, ItemRegistry registry)
    {
        this.data = data ?? throw new ArgumentNullException(nameof(data));
        this.registry = registry ?? throw new ArgumentNullException(nameof(registry));

        NormalizeData();
        var instanceIDs = new HashSet<string>();

        //Cleans up inventory data given
        data.MutableOwnedWeapons.RemoveAll(weapon => weapon == null);
        foreach (var weapon in data.OwnedWeapons)
        {
            if (string.IsNullOrWhiteSpace(weapon.instanceID) || !instanceIDs.Add(weapon.instanceID))
            {
                weapon.instanceID = Guid.NewGuid().ToString("N");
                instanceIDs.Add(weapon.instanceID);
            }
        }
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

    public OwnedWeapon GrantWeapon(int weaponID)
    {
        var weapon = new OwnedWeapon { instanceID = Guid.NewGuid().ToString("N"), weaponID = weaponID };
        data.MutableOwnedWeapons.Add(weapon);
        return weapon;
    }

    public CampaignHusk GrantHusk(int colorVariation = 0)
    {
        var husk = new CampaignHusk { instanceID = Guid.NewGuid().ToString("N"), skinID = colorVariation, iconID = colorVariation };
        _ownedHusks.Add(husk);
        return husk;
    }

    private CampaignHusk FindCarrier(string weaponInstanceID)
    {
        foreach (var husk in OwnedHusks)
        {
            foreach (var carried in husk.CarriedWeapons)
            {
                if (carried.weapon.instanceID == weaponInstanceID)
                    return husk;
            }
        }

        return null;
    }

    public bool GiveHuskWeapon(string huskInstanceID, string weaponInstanceID)
    {
        var husk = _ownedHusks.Find(h => h.instanceID == huskInstanceID);
        var weapon = data.MutableOwnedWeapons.Find(w => w.instanceID == weaponInstanceID);
        
        if (husk == null || weapon == null) return false;

        var carrier = FindCarrier(weaponInstanceID);

        if (carrier != null) return carrier == husk;

        int capacity = Hero.HandCount + husk.stats.HeroBagSize;
        if (husk.CarriedWeapons.Count >= capacity)
            return false;

        husk.AddCarriedWeapon(weapon);

        return true;
    }

    public bool AttachSkillOrb(string weaponInstanceID, int skillID)
    {
        if (string.IsNullOrWhiteSpace(weaponInstanceID) || skillID < 0) return false;

        var weapon = data.MutableOwnedWeapons.Find(w => w.instanceID == weaponInstanceID);
        var looseOrbs = data.MutableLooseOrbs;
        var stack = looseOrbs.Find(s => s != null && s.skillID == skillID && s.quantity > 0);

        if (weapon == null || stack == null)
            return false;

        var catalog = GeneralInfoManager.Instance;

        if (catalog == null || catalog.WeaponRegistry == null || catalog.SkillRegistry == null ||
            !catalog.WeaponRegistry.TryGetPrefab(weapon.weaponID, out var prefab))
            return false;

        var candidate = weapon.ToBuildEntry(0);
        int emptySocket = candidate.socketSkillIDs.IndexOf(-1);
        
        if (emptySocket >= 0)
            candidate.socketSkillIDs[emptySocket] = skillID;
        else
            candidate.socketSkillIDs.Add(skillID);

        try
        {
            HuskBuildApplier.ResolveSkills(candidate, prefab, catalog.SkillRegistry);
        }
        catch (ArgumentException)
        {
            return false;
        }

        weapon.socketSkillIDs = candidate.socketSkillIDs;
        stack.quantity--;
        if (stack.quantity == 0)
            looseOrbs.Remove(stack);
        return true;
    }

    public bool GrantBonusStats(string huskInstanceID, Stat stat, int bonus)
    {
        var husk = _ownedHusks.Find(h => h.instanceID == huskInstanceID);
        if (husk == null) return false;
        bool success = husk.GrantBonusStats(stat, bonus);
        SinglePlayerCampaignManager.Instance.StatChangeHusk(husk);
        return success;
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
