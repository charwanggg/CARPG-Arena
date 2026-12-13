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
    public IReadOnlyList<SkillOrbStack> LooseOrbs => data.MutableLooseOrbs;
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
        foreach (var stack in data.MutableLooseOrbs)
        {
            if (stack != null)
                stack.skillID = LegacySkillIDs.Resolve(stack.skillID);
        }
        var instanceIDs = new HashSet<string>();

        //Cleans up inventory data given
        data.MutableOwnedWeapons.RemoveAll(weapon => weapon == null);
        foreach (var weapon in data.OwnedWeapons)
        {
            LegacySkillIDs.UpgradeSockets(weapon.socketSkillIDs);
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

    public bool TryCraft(CraftingRecipe recipe)
    {
        if (recipe == null || recipe.Recipe == null)
            return false;

        var quantities = new Dictionary<string, int>();
        foreach (CraftingIngredient ingredient in recipe.Recipe)
        {
            if (ingredient.ingredient == null || ingredient.count <= 0)
                return false;

            string itemID = ingredient.ingredient.ID;
            if (string.IsNullOrWhiteSpace(itemID))
                return false;

            int available = quantities.TryGetValue(itemID, out int remaining) ? remaining : GetQuantity(itemID);
            if (available < ingredient.count)
                return false;

            quantities[itemID] = available - ingredient.count;
        }

        Action grantReward = null;
        switch (recipe.RecipeType)
        {
            case RewardType.Item when recipe.Item != null:
            {
                string itemID = recipe.Item.ID;
                int amount = recipe.CraftedAmount;
                if (!IsKnownItem(itemID) || amount <= 0)
                    return false;

                int available = quantities.TryGetValue(itemID, out int remaining) ? remaining : GetQuantity(itemID);
                if (available > int.MaxValue - amount)
                    return false;

                quantities[itemID] = available + amount;
                break;
            }
            case RewardType.Weapon when recipe.Weapon != null && recipe.Weapon.id >= 0:
            {
                int weaponID = recipe.Weapon.id;
                grantReward = () => GiveWeapon(weaponID);
                break;
            }
            case RewardType.SkillOrb:
            {
                var skillRegistry = GeneralInfoManager.Instance?.SkillRegistry;
                if (skillRegistry == null || skillRegistry.GetSkillPrefab(recipe.SkillOrb) == null)
                    return false;

                int skillID = recipe.SkillOrb.SkillID;
                SkillOrbStack stack = FindLooseOrbStack(skillID);
                if (stack != null && stack.quantity == int.MaxValue)
                    return false;

                grantReward = () => StoreSkillOrbs(skillID, 1, stack);
                break;
            }
            default:
                return false;
        }

        foreach (var change in quantities)
            SetItemQuantity(change.Key, change.Value);

        grantReward?.Invoke();

        // Publish the inventory changes after the costs and reward are committed.
        foreach (string itemID in quantities.Keys)
            OnQuantityChanged?.Invoke(itemID, GetQuantity(itemID));

        return true;
    }

    public bool Add(string itemID, int quantity)
    {
        if (!IsKnownItem(itemID) || quantity <= 0)
        {
            return false;
        }

        int currentQuantity = entriesByID.TryGetValue(itemID, out InventoryEntry entry) ? entry.Quantity : 0;
        if (currentQuantity > int.MaxValue - quantity)
            return false;

        int newQuantity = currentQuantity + quantity;
        SetItemQuantity(itemID, newQuantity);
        OnQuantityChanged?.Invoke(itemID, newQuantity);
        return true;
    }

    public bool Add(ItemDefinition item, int quantity)
    {
        return item != null && Add(item.ID, quantity);
    }

    public bool AddSkillOrb(int skillID, int quantity = 1)
    {
        if (skillID < 0 || quantity <= 0)
            return false;

        skillID = LegacySkillIDs.Resolve(skillID);

        SkillOrbStack stack = FindLooseOrbStack(skillID);
        if (stack != null && stack.quantity > int.MaxValue - quantity)
            return false;

        StoreSkillOrbs(skillID, quantity, stack);
        return true;
    }

    private SkillOrbStack FindLooseOrbStack(int skillID)
    {
        return data.MutableLooseOrbs.Find(stack => stack != null && stack.skillID == skillID && stack.quantity > 0);
    }

    private void StoreSkillOrbs(int skillID, int quantity, SkillOrbStack stack)
    {
        if (stack == null)
            data.MutableLooseOrbs.Add(new SkillOrbStack { skillID = skillID, quantity = quantity });
        else
            stack.quantity += quantity;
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
        SetItemQuantity(itemID, newQuantity);
        OnQuantityChanged?.Invoke(itemID, newQuantity);
        return true;
    }

    public bool TryRemove(ItemDefinition item, int quantity)
    {
        return item != null && TryRemove(item.ID, quantity);
    }

    private void SetItemQuantity(string itemID, int quantity)
    {
        if (entriesByID.TryGetValue(itemID, out InventoryEntry entry))
        {
            entry.SetQuantity(quantity);
            if (quantity == 0)
            {
                entriesByID.Remove(itemID);
                data.MutableItems.Remove(entry);
            }
        }
        else if (quantity > 0)
        {
            entry = new InventoryEntry(itemID, quantity);
            entriesByID.Add(itemID, entry);
            data.MutableItems.Add(entry);
        }
    }

    private bool IsKnownItem(string itemID)
    {
        return !string.IsNullOrWhiteSpace(itemID) && registry.Contains(itemID);
    }

    public OwnedWeapon GiveWeapon(int weaponID)
    {
        var weapon = new OwnedWeapon { instanceID = Guid.NewGuid().ToString("N"), weaponID = weaponID };
        data.MutableOwnedWeapons.Add(weapon);
        return weapon;
    }

    public CampaignHusk GrantHusk(int colorVariation = 0, string name = "")
    {
        var husk = new CampaignHusk { instanceID = Guid.NewGuid().ToString("N"), skinID = colorVariation, iconID = colorVariation, displayName = name};
        _ownedHusks.Add(husk);
        return husk;
    }

    public CampaignHusk FindCarrier(string weaponInstanceID)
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

    public void RemoveWeaponFromHuskOwner(string weaponInstanceID)
    {
        CampaignHusk husk = FindCarrier(weaponInstanceID);
        husk.RemoveCarriedWeapon(weaponInstanceID);
    }

    public bool AttachSkillOrb(string weaponInstanceID, int skillID)
    {
        if (string.IsNullOrWhiteSpace(weaponInstanceID) || skillID < 0) return false;

        var weapon = data.MutableOwnedWeapons.Find(w => w.instanceID == weaponInstanceID);
        var stack = FindLooseOrbStack(LegacySkillIDs.Resolve(skillID));

        if (weapon == null || stack == null)
            return false;

        var catalog = GeneralInfoManager.Instance;

        if (catalog == null || catalog.WeaponRegistry == null || catalog.SkillRegistry == null ||
            !catalog.WeaponRegistry.TryGetPrefab(weapon.weaponID, out var prefab))
            return false;

        if (!TryBuildWithSkillOrb(weapon, stack.skillID, prefab, catalog.SkillRegistry, out var candidate))
            return false;

        weapon.socketSkillIDs = candidate.socketSkillIDs;
        stack.quantity--;
        if (stack.quantity == 0)
            data.MutableLooseOrbs.Remove(stack);
        return true;
    }

    public bool DetachSkillOrb(string weaponInstanceID, int socketIndex, int expectedSkillID)
    {
        if (string.IsNullOrWhiteSpace(weaponInstanceID) || socketIndex < 0 || expectedSkillID < 0)
            return false;

        var weapon = data.MutableOwnedWeapons.Find(entry => entry.instanceID == weaponInstanceID);
        var sockets = weapon?.socketSkillIDs;
        if (sockets == null || socketIndex >= sockets.Count || sockets[socketIndex] != expectedSkillID ||
            !AddSkillOrb(expectedSkillID))
            return false;

        sockets[socketIndex] = -1;
        return true;
    }

    internal static bool TryBuildWithSkillOrb(OwnedWeapon weapon, int skillID, BasicWeapon prefab, SkillRegistry registry,
        out HuskWeaponBuild candidate)
    {
        candidate = weapon.ToBuildEntry(0);
        int emptySocket = candidate.socketSkillIDs.IndexOf(-1);

        if (emptySocket >= 0)
            candidate.socketSkillIDs[emptySocket] = skillID;
        else
            candidate.socketSkillIDs.Add(skillID);

        try
        {
            HuskBuildApplier.ResolveSkills(candidate, prefab, registry);
            return true;
        }
        catch (ArgumentException)
        {
            candidate = null;
            return false;
        }
    }

    public bool GrantBonusStats(string huskInstanceID, Stat stat, int bonus)
    {
        var husk = _ownedHusks.Find(h => h.instanceID == huskInstanceID);
        if (husk == null) return false;
        bool success = husk.GrantBonusStats(stat, bonus);
        SinglePlayerCampaignManager.Instance.StatChangeHusk(husk);
        return success;
    }

    public List<OwnedWeapon> GetLooseWeapons()
    {
        return data.MutableOwnedWeapons.FindAll(weapon => FindCarrier(weapon.instanceID) == null);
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
