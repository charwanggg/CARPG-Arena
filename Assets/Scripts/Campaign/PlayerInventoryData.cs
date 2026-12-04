using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class InventoryEntry
{
    [SerializeField] private string itemID;
    [SerializeField] private int quantity;

    public string ItemID => itemID;
    public int Quantity => quantity;

    public InventoryEntry()
    {
    }

    public InventoryEntry(string itemID, int quantity)
    {
        this.itemID = itemID;
        this.quantity = quantity;
    }

    internal void SetQuantity(int value)
    {
        quantity = value;
    }
}

[System.Serializable]
public sealed class SkillOrbStack
{
    public int skillID;
    public int quantity;
}

[System.Serializable]
public class PlayerInventoryData
{
    [SerializeField] private List<InventoryEntry> items = new();
    [SerializeField] private List<SkillOrbStack> looseOrbs = new();
    [SerializeField] private List<OwnedWeapon> ownedWeapons = new();

    public IReadOnlyList<InventoryEntry> Items => items;
    public IReadOnlyList<SkillOrbStack> LooseOrbs => looseOrbs;
    internal List<SkillOrbStack> MutableLooseOrbs => looseOrbs ??= new();
    public IReadOnlyList<OwnedWeapon> OwnedWeapons => ownedWeapons;
    internal List<OwnedWeapon> MutableOwnedWeapons => ownedWeapons ??= new();
    internal List<InventoryEntry> MutableItems
    {
        get => items;
        set => items = value;
    }
}
