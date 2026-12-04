using System.Collections.Generic;
using log4net.Core;
using UnityEngine;

public class SinglePlayerCampaignManager : MonoBehaviour
{
    public static SinglePlayerCampaignManager Instance { get; private set; }

    [SerializeField] private LevelData[] levels;
    [SerializeField] private ItemRegistry itemRegistry;
    [SerializeField] private PlayerInventoryData startingInventory = new();
    [SerializeField] private bool seedTestInventory;
    [SerializeField] private bool persistAcrossScenes = true;
    
    [SerializeField] private List<TextAsset> playerHuskBuilds;
    private int currLevel;
    public CampaignHusk CurrSelectedHusk { get; set; }
    public PlayerInventory Inventory { get; private set; }
    public System.Action<CampaignHusk> OnHuskStatChange;
    public System.Action<CampaignHusk> OnHuskChange;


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

    public void StatChangeHusk(CampaignHusk husk)
    {
        OnHuskStatChange?.Invoke(husk);
    }

    public bool TryUseItem(ItemDefinition item)
    {
        if (item is not StatUpItemDefinition statUp || CurrSelectedHusk == null ||
            Inventory == null || !Inventory.Has(item))
            return false;

        if (!Inventory.GrantBonusStats(CurrSelectedHusk.instanceID, statUp.StatUpStat, statUp.StatUpAmount))
            return false;

        return Inventory.TryRemove(item, 1);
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

        CreateStartingInventory();
        if (seedTestInventory)
        {
            CurrSelectedHusk = Inventory.GrantHusk(1);
            CurrSelectedHusk = Inventory.GrantHusk(2);
            CurrSelectedHusk = Inventory.GrantHusk(3);
        }
            

    }

    private void CreateStartingInventory()
    {
        Inventory = new PlayerInventory(CloneInventoryData(startingInventory), itemRegistry);
        if (!seedTestInventory)
            return;

        GiveItem("17", 12); // Wood
        GiveItem("18", 4);  // Metal
        GiveItem("1", 80);   
        GiveItem("2", 80);
        GiveItem("3", 80);
        GiveItem("4", 80);
        GiveItem("5", 80);
        GiveItem("6", 80);
        GiveItem("7", 80);
        GiveItem("8", 80);
        GiveItem("9", 80);
        GiveItem("10", 80);
        GiveItem("11", 80);
        GiveItem("12", 80);
        GiveItem("13", 80);
        GiveItem("14", 80);
        GiveItem("15", 80);
        GiveItem("16", 80);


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
        if (source != null)
        {
            JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(source), clone);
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

    public void SelectHusk(CampaignHusk husk)
    {
        CurrSelectedHusk = husk;
        OnHuskChange?.Invoke(husk);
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
        CreateStartingInventory();
        currLevel = 0;
        CampaignHusk husk = Inventory.GrantHusk();
        CurrSelectedHusk = husk;
        OwnedWeapon blade = Inventory.GrantWeapon(0);
        if (!Inventory.GiveHuskWeapon(husk.instanceID, blade.instanceID))
            throw new System.InvalidOperationException("Could not give the starting Blade to the campaign husk.");
        GoToLevel(currLevel);   
    }

    private TeamInfo BuildPlayerTeam()
    {
        var husks = Inventory.OwnedHusks;
        if (husks.Count == 0)
            throw new System.ArgumentException("The player has no husks to bring into battle.");

        var members = new List<ActorDataAndBuild>(husks.Count);
        foreach (var husk in husks)
        {
            members.Add(new ActorDataAndBuild
            {
                Data = GeneralInfoManager.Instance.DefaultHuskActorData,
                Build = husk.ToBuild()
            });
        }

        return new TeamInfo
        {
            TeamID = 0,
            isPlayer = true,
            Members = members
        };
    }

    public BattleRequest BuildBattleRequest(LevelData levelData)
    {
        if (levelData == null)
        {
            throw new System.ArgumentNullException(nameof(levelData));
        }

        TeamInfo playerTeam = BuildPlayerTeam();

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
