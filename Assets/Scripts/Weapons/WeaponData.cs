using UnityEngine;

[CreateAssetMenu(fileName = "New WeaponData", menuName = "WeaponData", order = 500)]
public class WeaponData : ScriptableObject
{
    public string WeaponName;
    public int id;
    public int BD;
    public WeaponType weaponType;
    public Stat scalingStat;
    public int baActionCount; //basic attack Action Count;
    public float scalingFactor;
    public float blockNeg;
    public float parryNeg;
    public Vector2Int range;
    public GameObject basicAttackToken;
    public Attribute[] WeaponAttributes;
    
}

public enum WeaponType
{
    Melee,
    Ranged,
    Magic,
}

public enum Attribute
{
    Light,
    Heavy,
    Skilled,
    Reach,
    Short,
    Versatile,
    Powerful,
    Parrier,
    Blocker,
    Counter,
    Defender,
    DefenderII,
    Bash,
    Reload,
    Complex,
    Dynamic,
    Arcane,
}