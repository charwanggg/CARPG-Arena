using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class CampaignInventoryUI : MonoBehaviour
{
    [SerializeField] private Transform content;
    [SerializeField] private GameObject inventorySlotPrefab;
    [SerializeField] private GameObject inventoryGridPrefab;
    [SerializeField] private GameObject divider;
    [SerializeField] private GameObject inventoryWeaponEntryPrefab;

    private readonly List<GameObject> generatedSections = new();
    private readonly Dictionary<ItemDefinition, InventorySlot> slotsByItem = new();
    private PlayerInventory inventory;

    private void OnEnable()
    {
        InitializeInventory();
    }

    private void Start()
    {
        InitializeInventory();
    }

    private void OnDisable()
    {
        if (inventory != null)
            inventory.OnQuantityChanged -= HandleQuantityChanged;

        inventory = null;
    }

    public void InitializeInventory()
    {
        BindInventory();
        foreach (GameObject section in generatedSections)
        {
            section.SetActive(false);
            Destroy(section);
        }
        generatedSections.Clear();
        slotsByItem.Clear();
        if (inventory == null)
            return;

        var campaign = SinglePlayerCampaignManager.Instance;
        List<InventoryEntry> entries = new(inventory.Entries);
        entries.Sort((a, b) => string.CompareOrdinal(a.ItemID, b.ItemID));

        foreach (ItemCategory category in Enum.GetValues(typeof(ItemCategory)))
        {
            GameObject grid = null;
            foreach (InventoryEntry entry in entries)
            {
                ItemDefinition item = campaign.GetItemDefinition(entry.ItemID);
                if (item == null || item.Category != category || entry.Quantity <= 0)
                    continue;

                if (grid == null)
                {
                    GameObject heading = Instantiate(divider, content);
                    heading.GetComponent<TextMeshProUGUI>().text = PlayerInventory.GetTypeString(category);
                    heading.SetActive(true);
                    generatedSections.Add(heading);
                    grid = Instantiate(inventoryGridPrefab, content);
                    grid.SetActive(true);
                    generatedSections.Add(grid);
                }

                InventorySlot slot = Instantiate(inventorySlotPrefab, grid.transform).GetComponent<InventorySlot>();
                slot.SetItem(item, entry.Quantity);
                slotsByItem[item] = slot;
            }
        }

        GameObject wheading = Instantiate(divider, content);
        wheading.GetComponent<TextMeshProUGUI>().text = "Unequipped Weapons";
        wheading.SetActive(true);
        GameObject wgrid = Instantiate(inventoryGridPrefab, content);
        generatedSections.Add(wgrid);
        generatedSections.Add(wheading);

        foreach (OwnedWeapon weapon in inventory.GetLooseWeapons())
        {   
            GameObject g = Instantiate(inventoryWeaponEntryPrefab, wgrid.transform); 
            g.GetComponent<WeaponInfoCard>().InitializeCard(GeneralInfoManager.Instance.WeaponRegistry.GetByID(weapon.weaponID));
        }
    }

    public void UpdateAllSlots() => InitializeInventory();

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
