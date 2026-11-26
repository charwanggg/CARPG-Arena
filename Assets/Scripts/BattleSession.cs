using System.Collections.Generic;
using UnityEngine;

public class BattleSession : MonoBehaviour
{
    public static BattleSession Instance { get; private set; }

    [SerializeField] private BattleRequest _currBattleRequest;
    [SerializeField] private BattleRequest startUpBattleRequest;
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
        _currBattleRequest = startUpBattleRequest;
        DontDestroyOnLoad(this.gameObject);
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

[System.Serializable]
public struct BattleRequest {
    public string MapName;
    public string SpawnSetName;
    public BattleType BattleType;
    public List<TeamInfo> TeamInfo;
}

[System.Serializable]
public struct TeamInfo
{
    public bool isPlayer;
    public List<ActorData> TeamActorDatas;
    public int TeamID;
}
