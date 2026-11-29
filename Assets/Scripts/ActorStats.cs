using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class ActorStats
{
    public const int StartingStatPoints = 40;
    public int TotalStatPoints => VIT + END + STR + DEX + MAG + SPD + DFS + RES;
    public int Level => Mathf.Max(0, TotalStatPoints - StartingStatPoints);
    public int HeroBagSize => (Level >= 20 ? 1 : 0) + (END >= 15 ? 1 : 0);
    [SerializeField] private int _VIT;
    [SerializeField] private int _END;
    [SerializeField] private int _STR;
    [SerializeField] private int _DEX;
    [SerializeField] private int _MAG;
    [SerializeField] private int _SPD;
    [SerializeField] private int _DFS;
    [SerializeField] private int _RES;    
    public int VIT => _VIT;
    public int END => _END;
    public int STR => _STR;
    public int DEX => _DEX;
    public int MAG => _MAG;
    public int SPD => _SPD;
    public int DFS => _DFS;
    public int RES => _RES;
    public int Get(Stat s)
    {
        switch (s)
        {
            case Stat.VIT: return VIT; 
            case Stat.END: return END; 
            case Stat.STR: return STR; 
            case Stat.DEX: return DEX; 
            case Stat.MAG: return MAG; 
            case Stat.SPD: return SPD; 
            case Stat.DFS: return DFS; 
            case Stat.RES: return RES;
        }
        return VIT;
    }
    public ActorStats() { }
}

public enum Stat
{
    VIT, END, STR, DEX, MAG, DFS, SPD, RES
}
