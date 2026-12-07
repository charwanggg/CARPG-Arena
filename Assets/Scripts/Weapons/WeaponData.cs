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