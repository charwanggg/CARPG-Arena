using System.Collections.Generic;
using log4net.Core;
using UnityEngine;

public class SinglePlayerCampaignManager : MonoBehaviour
{
    public static SinglePlayerCampaignManager Instance { get; private set; }

    [SerializeField] private LevelData[] levels;
    [SerializeField] private ItemRegistry itemRegistry;
    [SerializeField] private PlayerInventoryData startingInventory = new();
    [SerializeField] private bool persistAcrossScenes = true;
    [SerializeField] private List<SerializedActorDataAndBuild> playerRoster;
    private int currLevel;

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

    public void GoToLevel(int levelIndex)
    {
        try
        {
            BattleSession.Instance.PrepareBattle(BuildBattleRequest(levels[levelIndex]));
        }
        catch (System.ArgumentException e)
        {
            Debug.LogError($"Cannot prepare campaign battle: {e.Message}", this);
            return;
        }
        SceneTransitionManager.Instance.TransitionToScene("Battle - " + levels[levelIndex].LevelName);
    }

    public void GoToNextLevel() {
        GoToLevel(currLevel);
    }

    public void MarkCurrentLevelComplete()
    {
        currLevel++;
    }

    public void StartNewCampaign()
    {
        Inventory = new PlayerInventory(CloneInventoryData(startingInventory), itemRegistry);
        currLevel = 0;
        GoToLevel(currLevel);   
    }

    public BattleRequest BuildBattleRequest(LevelData levelData)
    {
        if (levelData == null)
        {
            throw new System.ArgumentNullException(nameof(levelData));
        }

        TeamInfo playerTeam = SerializedActorDataAndBuild.BuildTeam(playerRoster, 0, true);

        TeamInfo enemyTeam = new TeamInfo
        {
            isPlayer = false,
            TeamID = 1,
            Members = new List<ActorDataAndBuild>()
        };

        if (levelData.Enemies != null)
        {
            foreach (ActorData enemy in levelData.Enemies)
            {
                enemyTeam.Members.Add(new ActorDataAndBuild { Data = enemy });
            }
        }

        return new BattleRequest
        {
            MapName = levelData.LevelName,
            SpawnSetName = levelData.SpawnSetName,
            SkipBattleIntro = levelData.skipIntro,
            BattleType = BattleType.Pve,
            TeamInfo = new List<TeamInfo> { playerTeam, enemyTeam }
        };
    }

    //Start new Campaign
    //Open next Level
    //Query Campaign: what enemies should I spawn?
    
}
