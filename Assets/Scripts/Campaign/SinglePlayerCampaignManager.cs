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
    public int CurrentLevel => currLevel;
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
            SeedTestHuskLoadouts();

        var husks = Inventory.OwnedHusks;
        CurrSelectedHusk = husks.Count > 0 ? husks[0] : null;
    }

    private void SeedTestHuskLoadouts()
    {
        var meleeHusk = Inventory.GrantHusk(1);
        GrantTestWeapon(meleeHusk, 3, 2, 12, 4); // Claymore

        var bagHusk = Inventory.GrantHusk(2);
        bagHusk.GrantBonusStats(Stat.END, 10); // Unlock one bag slot.
        GrantTestWeapon(bagHusk, 1, 1, 1, 8); // Pike
        GrantTestWeapon(bagHusk, 6, 1, 9); // Shield
        GrantTestWeapon(bagHusk, 0, 0); // Blade, bagged and unsocketed

        var magicHusk = Inventory.GrantHusk(3);
        GrantTestWeapon(magicHusk, 18, 1, 1031, 1036); // Staff with a skill, a spell, and room for one more of each.
        GrantTestWeapon(magicHusk, 0, 1, 5, 3, 13); // Blade with full skill sockets
    }

    private void GrantTestWeapon(CampaignHusk husk, int weaponID, int handsOn, params int[] socketSkillIDs)
    {
        var weapon = Inventory.GiveWeapon(weaponID);
        weapon.socketSkillIDs.AddRange(socketSkillIDs);
        if (!Inventory.GiveHuskWeapon(husk.instanceID, weapon.instanceID))
            throw new System.InvalidOperationException($"Could not give test weapon {weaponID} to a seeded husk.");

        husk.CarriedWeapons[^1].startingHandsOn = handsOn;
    }

    private void CreateStartingInventory()
    {
        var inventoryData = CloneInventoryData(startingInventory);
        Inventory = new PlayerInventory(inventoryData, itemRegistry);
        if (!seedTestInventory)
            return;

        GiveItem("0", 1000);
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

        inventoryData.MutableLooseOrbs.AddRange(new[]
        {
            new SkillOrbStack { skillID = 2, quantity = 2 }, // Spinning Slash
            new SkillOrbStack { skillID = 6, quantity = 1 }, // Low Sweep
            new SkillOrbStack { skillID = 11, quantity = 1 }, // Blade Beam
        });

        Inventory.GiveWeapon(0);  // Blade
        Inventory.GiveWeapon(9);  // Handgun
        Inventory.GiveWeapon(15); // Wand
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
        if (currLevel == 0)
        {
            CampaignHusk husk = Inventory.GrantHusk(1, "Deckard");
            OwnedWeapon wand = Inventory.GiveWeapon(15);
                if (!Inventory.GiveHuskWeapon(husk.instanceID, wand.instanceID));
        }
        currLevel++;
    }

    public void StartNewCampaign()
    {
        CreateStartingInventory();
        currLevel = 0;
        CampaignHusk husk = Inventory.GrantHusk(0, "Leonard");
        CurrSelectedHusk = husk;
        OwnedWeapon blade = Inventory.GiveWeapon(0);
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
