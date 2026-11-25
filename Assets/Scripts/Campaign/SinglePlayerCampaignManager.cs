using UnityEngine;

public class SinglePlayerCampaignManager : MonoBehaviour
{
    public static SinglePlayerCampaignManager Instance { get; private set; }

    [SerializeField] private ItemRegistry itemRegistry;
    [SerializeField] private PlayerInventoryData startingInventory = new();
    [SerializeField] private bool persistAcrossScenes = true;

    //[SerializeField] private List<

    public PlayerInventory Inventory { get; private set; }

    public ItemDefinition GetItemDefinition(string itemID)
    {
        return itemRegistry == null ? null : itemRegistry.Get(itemID);
    }

    public bool GiveItem(ItemDefinition item, int quantity)
    {
        return Inventory != null && Inventory.Add(item, quantity);
    }

    public bool GiveItem(string itemID, int quantity)
    {
        return Inventory != null && Inventory.Add(itemID, quantity);
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        if (persistAcrossScenes)
        {
            DontDestroyOnLoad(gameObject);
        }

        if (itemRegistry == null)
        {
            Debug.LogError($"{nameof(SinglePlayerCampaignManager)} requires an {nameof(ItemRegistry)}.", this);
            enabled = false;
            return;
        }

        Inventory = new PlayerInventory(CloneInventoryData(startingInventory), itemRegistry);
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    private static PlayerInventoryData CloneInventoryData(PlayerInventoryData source)
    {
        PlayerInventoryData clone = new();
        if (source?.Items == null)
        {
            return clone;
        }

        foreach (InventoryEntry entry in source.Items)
        {
            if (entry != null)
            {
                clone.MutableItems.Add(new InventoryEntry(entry.ItemID, entry.Quantity));
            }
        }

        return clone;
    }

    public void GoToLevel(int actIndex, int levelIndex)
    {
        
    }

    public void StartNewCampaign()
    {
        
    }

    //Start new Campaign
    //Open next Level
    //Query Campaign: what enemies should I spawn?
    
}
