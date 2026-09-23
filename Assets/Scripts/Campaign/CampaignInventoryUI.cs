using System;
using System.Collections.Generic;
using UnityEngine;

public class CampaignInventoryUI : MonoBehaviour
{
    [SerializeField] private List<InventorySlot> inventorySlots = new();

    private readonly Dictionary<ItemDefinition, InventorySlot> slotsByItem = new();
    private PlayerInventory inventory;

    private void OnEnable()
    {
        BindInventory();
        UpdateAllSlots();
    }

    private void Start()
    {
        BindInventory();
        UpdateAllSlots();
    }

    private void OnDisable()
    {
        if (inventory != null)
            inventory.OnQuantityChanged -= HandleQuantityChanged;

        inventory = null;
    }

    public void UpdateAllSlots()
    {
        slotsByItem.Clear();
        if (inventorySlots == null)
            return;

        foreach (InventorySlot slot in inventorySlots)
            if (slot != null)
                slot.SetEmpty();

        var campaign = SinglePlayerCampaignManager.Instance;
        if (campaign == null || campaign.Inventory == null)
            return;

        List<InventoryEntry> entries = new(campaign.Inventory.Entries);
        entries.Sort((a, b) => string.Compare(a.ItemID, b.ItemID, StringComparison.Ordinal));

        int slotIndex = 0;
        foreach (InventoryEntry entry in entries)
        {
            if (entry.Quantity <= 0)
                continue;

            ItemDefinition definition = campaign.GetItemDefinition(entry.ItemID);
            if (definition == null)
                continue;

            while (slotIndex < inventorySlots.Count && inventorySlots[slotIndex] == null)
                slotIndex++;

            if (slotIndex >= inventorySlots.Count)
                break;

            InventorySlot slot = inventorySlots[slotIndex++];
            slot.SetItem(definition, entry.Quantity);
            slotsByItem[definition] = slot;
        }
    }

    public void UpdateSlotFor(ItemDefinition definition, int newQuantity)
    {
        if (definition == null)
            return;

        if (newQuantity > 0 && slotsByItem.TryGetValue(definition, out InventorySlot slot) && slot != null)
        {
            slot.SetItem(definition, newQuantity);
            return;
        }

        // New or removed items can change the sorted slot order.
        UpdateAllSlots();
    }

    private void BindInventory()
    {
        PlayerInventory current = SinglePlayerCampaignManager.Instance?.Inventory;
        if (inventory == current)
            return;

        if (inventory != null)
            inventory.OnQuantityChanged -= HandleQuantityChanged;

        inventory = current;
        if (inventory != null)
            inventory.OnQuantityChanged += HandleQuantityChanged;
    }

    private void HandleQuantityChanged(string itemID, int newQuantity)
    {
        ItemDefinition definition = SinglePlayerCampaignManager.Instance?.GetItemDefinition(itemID);
        UpdateSlotFor(definition, newQuantity);
    }
}
