using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PlayerStats : MonoBehaviour
{
    public int[] stats = new int[8];
    public int Get(Stat s)
    {
        return stats[(int)s];
    }
    public PlayerStats() { }
}

public enum Stat
{
    VIT, END, STR, DEX, MAG, DFS, SPD, RES
}