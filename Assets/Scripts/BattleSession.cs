using System.Collections.Generic;
using UnityEngine;

public class BattleSession : MonoBehaviour
{
    public static BattleSession Instance { get; private set; }

    [SerializeField] private bool UseStartUp;
    [SerializeField] private string SceneSpawnName;
    [SerializeField] private bool SkipBattleIntro;
    [SerializeField] private List<SerializedActorDataAndBuild> Team0 = new();
    [SerializeField] private List<SerializedActorDataAndBuild> Team1 = new();

    private BattleRequest _currBattleRequest;
    public BattleRequest GetBattleRequest()
    {
        return _currBattleRequest;
    }
    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this.gameObject);
            return;
        }
        Instance = this;
        PrepareStartUpBattle();
        DontDestroyOnLoad(this.gameObject);
    }

    private void PrepareStartUpBattle()
    {
        if (!UseStartUp) return;

        string sceneName = gameObject.scene.name;
        const string prefix = "Battle - ";
        try
        {
            PrepareBattle(new BattleRequest
            {
                MapName = sceneName.StartsWith(prefix, System.StringComparison.Ordinal) ? sceneName.Substring(prefix.Length) : sceneName,
                SpawnSetName = SceneSpawnName,
                SkipBattleIntro = this.SkipBattleIntro,
                BattleType = BattleType.Pve,
                TeamInfo = new List<TeamInfo>
                {
                    SerializedActorDataAndBuild.BuildTeam(Team0, 0, true),
                    SerializedActorDataAndBuild.BuildTeam(Team1, 1, false)
                }
            });
        }
        catch (System.ArgumentException e)
        {
            Debug.LogError($"Cannot prepare startup battle: {e.Message}", this);
        }
    }

    public void PrepareBattle(BattleRequest request)
    {
        _currBattleRequest = request;
    }


}

public enum BattleType
{
    Duel,
    Pve
}

public struct BattleRequest {
    public string MapName;
    public string SpawnSetName;
    public bool SkipBattleIntro;
    public BattleType BattleType;
    public List<TeamInfo> TeamInfo;
}

public struct TeamInfo
{
    public bool isPlayer;
    public List<ActorDataAndBuild> Members;
    public int TeamID;
}

public struct ActorDataAndBuild
{
    public ActorData Data;
    public HuskBuild Build;
}

[System.Serializable]
public struct SerializedActorDataAndBuild
{
    public ActorData Data;
    [Tooltip("Optional .json file containing this actor's HuskBuild.")]
    public TextAsset BuildJson;
    public static TeamInfo BuildTeam(List<SerializedActorDataAndBuild> entries, int teamID, bool isPlayer)
    {
        if (entries == null || entries.Count == 0)
            throw new System.ArgumentException($"Team {teamID} has no members.");

        var members = new List<ActorDataAndBuild>(entries.Count);
        foreach (var entry in entries)
        {
            if (entry.Data == null)
                throw new System.ArgumentException($"Team {teamID}, member {members.Count + 1} is missing ActorData.");
            try
            {
                members.Add(new ActorDataAndBuild {
                    Data = entry.Data,
                    Build = entry.BuildJson == null ? null : HuskBuild.FromJson(entry.BuildJson.text)
                });
            }
            catch (System.ArgumentException e)
            {
                throw new System.ArgumentException($"Team {teamID}, member {members.Count + 1}: invalid build '{entry.BuildJson.name}'. {e.Message}", e);
            }
        }
        return new TeamInfo { TeamID = teamID, isPlayer = isPlayer, Members = members };
    }
}
