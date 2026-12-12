using UnityEngine;

[CreateAssetMenu(fileName = "New WeaponData", menuName = "WeaponData", order = 500)]
public class WeaponData : ScriptableObject
{
    public string DisplayName;
    public Sprite sprite;
    public Color spriteColor;
    public int id;
    public int BD;
    public WeaponType weaponType;
    public Stat scalingStat;
    public int baActionCount; //basic attack Action Count;
    public float scalingFactor;
    public float blockNeg;
    public int parryRed;
    public int magazineSize;
    [TextArea] public string description;
    //public int Range;
    public GameObject basicAttackToken;
    public Attribute[] WeaponAttributes;
    
}

public enum WeaponType
{
    Melee,
    Ranged,
    Magic,
}


public enum SkillSlotType
{
    Skill, 
    Spell,
    Ultimate
}
public enum Attribute
{
    // WeaponData assets serialize these numeric values. Keep existing IDs stable.
    Light = 0,
    Heavy = 1,
    Skilled = 2,
    Reach = 3,
    Short = 4,
    Versatile = 5,
    Powerful = 6,
    Parrier = 7,
    Blocker = 8,
    Counter = 9,
    Defender = 10,
    DefenderII = 11,
    Bash = 12,
    Reload = 13,
    Complex = 14,
    Dynamic = 15,
    Arcane = 16,
    Reach2 = 17,
}
