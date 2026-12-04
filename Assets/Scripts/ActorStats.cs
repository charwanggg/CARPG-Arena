using UnityEngine;

[System.Serializable]
public class ActorStats
{
    public const int HuskBaseStat = 5;
    public const int StartingStatPoints = 8 * HuskBaseStat;
    public const int DefaultMaxLevel = 40;

    public ActorStats Copy() => (ActorStats)MemberwiseClone();
    public ActorStats(int maxLevel, int vit, int end, int str, int dex, int mag, int spd, int dfs, int res)
    {

        _VIT = vit; _END = end; _STR = str; _DEX = dex;
        _MAG = mag; _SPD = spd; _DFS = dfs; _RES = res;
        _MaxLevel = maxLevel;
    }

    private long StatPointSum => (long)VIT + END + STR + DEX + MAG + SPD + DFS + RES;
    public int TotalStatPoints => (int)StatPointSum;
    public int Level => Mathf.Max(0, TotalStatPoints - StartingStatPoints);
    public int HeroBagSize => (Level >= 20 ? 1 : 0) + (END >= 15 ? 1 : 0);

    [SerializeField] private int _MaxLevel = DefaultMaxLevel;
    [SerializeField] private int _VIT = HuskBaseStat;
    [SerializeField] private int _END = HuskBaseStat;
    [SerializeField] private int _STR = HuskBaseStat;
    [SerializeField] private int _DEX = HuskBaseStat;
    [SerializeField] private int _MAG = HuskBaseStat;
    [SerializeField] private int _SPD = HuskBaseStat;
    [SerializeField] private int _DFS = HuskBaseStat;
    [SerializeField] private int _RES = HuskBaseStat;
    public int MaxLevel => _MaxLevel;
    public int VIT => _VIT;
    public int END => _END;
    public int STR => _STR;
    public int DEX => _DEX;
    public int MAG => _MAG;
    public int SPD => _SPD;
    public int DFS => _DFS;
    public int RES => _RES;

    public bool AddVIT(int amount) => TryAdd(ref _VIT, amount);
    public bool AddEND(int amount) => TryAdd(ref _END, amount);
    public bool AddSTR(int amount) => TryAdd(ref _STR, amount);
    public bool AddDEX(int amount) => TryAdd(ref _DEX, amount);
    public bool AddMAG(int amount) => TryAdd(ref _MAG, amount);
    public bool AddSPD(int amount) => TryAdd(ref _SPD, amount);
    public bool AddDFS(int amount) => TryAdd(ref _DFS, amount);
    public bool AddRES(int amount) => TryAdd(ref _RES, amount);

    public bool Add(Stat stat, int amount) => stat switch
    {
        Stat.VIT => AddVIT(amount),
        Stat.END => AddEND(amount),
        Stat.STR => AddSTR(amount),
        Stat.DEX => AddDEX(amount),
        Stat.MAG => AddMAG(amount),
        Stat.SPD => AddSPD(amount),
        Stat.DFS => AddDFS(amount),
        Stat.RES => AddRES(amount),
        _ => false
    };

    private bool TryAdd(ref int value, int amount)
    {
        try
        {
            int result = checked(value + amount);
            int newTotal = checked((int)(StatPointSum + amount));
            if (result < 0 || newTotal - StartingStatPoints > MaxLevel)
                return false;

            value = result;
            return true;
        }
        catch (System.OverflowException)
        {
            return false;
        }
    }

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
