using System.Collections.Generic;
using UnityEngine;

public class BattleSession : MonoBehaviour
{
    public static BattleSession Instance { get; private set; }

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
        DontDestroyOnLoad(this.gameObject);
    }
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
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
    public BattleType BattleType;
    public List<TeamInfo> TeamInfo;
}

public struct TeamInfo
{
    public bool isPlayer;
    public List<ActorData> ControlledHuskDatas;
    public int TeamID;
}
