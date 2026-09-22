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
public class PlayerInventoryData
{
    [SerializeField] private List<InventoryEntry> items = new();

    public IReadOnlyList<InventoryEntry> Items => items;
    internal List<InventoryEntry> MutableItems
    {
        get => items;
        set => items = value;
    }
}
