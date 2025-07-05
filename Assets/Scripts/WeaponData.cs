using NUnit.Framework;
using UnityEngine;

[CreateAssetMenu(fileName = "New WeaponData", menuName = "WeaponData", order = 500)]
public class WeaponData : ScriptableObject
{
    public string name;
    public int id;
    public int BD;
    public Stat scalingStat;
    public int scalingFactor;
    public int range;
    public int baActionCount; //basic attack Action Count;
    public GameObject basicAttackToken;
}