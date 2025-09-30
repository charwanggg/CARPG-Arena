using NUnit.Framework;
using UnityEngine;

[CreateAssetMenu(fileName = "New WeaponData", menuName = "WeaponData", order = 500)]
public class WeaponData : ScriptableObject
{
    public string name;
    public int id;
    public int BD;
    public WeaponType weaponType;
    public Stat scalingStat;
    public float scalingFactor;
    public float blockNeg;
    public float parryNeg;
    public Vector2Int range;
    public int baActionCount; //basic attack Action Count;
    public GameObject basicAttackToken;
}

public enum WeaponType
{
    Melee,
    Ranged,
    Magic, 
}