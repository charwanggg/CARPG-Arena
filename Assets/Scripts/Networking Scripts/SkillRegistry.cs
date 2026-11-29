using System;
using System.Collections.Generic;
using UnityEngine;

// Maps stable integer IDs to skill prefabs for network serialization.
// IDs are assigned by position in the flat layout: melee block first, then ranged, then magic.
// Create one .asset of this in Unity (Assets > Create > CARPG > Skill Registry) and reference it
// from SkillManager.
[CreateAssetMenu(fileName = "SkillRegistry", menuName = "CARPG/Skill Registry")]
public class SkillRegistry : ScriptableObject
{
    [SerializeField] private List<GameObject> meleeSkills = new List<GameObject>();
    [SerializeField] private List<GameObject> rangedSkills = new List<GameObject>();
    [SerializeField] private List<GameObject> magicSkills = new List<GameObject>();
    [SerializeField] private List<GameObject> magicSpells = new List<GameObject>();
    [SerializeField] private List<SkillData> skillData = new List<SkillData>();

    public IReadOnlyList<GameObject> Melee => meleeSkills;
    public IReadOnlyList<GameObject> Ranged => rangedSkills;
    public IReadOnlyList<GameObject> Magic => magicSkills;
    public IReadOnlyList<GameObject> MagicSpells => magicSpells;
    public IReadOnlyList<SkillData> SkillData => skillData;

    [Serializable]
    private struct BuildSkill
    {
        public SkillData definition;
        // Skills without a SkillData asset still need permanent IDs in saved builds.
        public int id;
        public WeaponType weaponType;
        public int ID => definition != null ? definition.SkillID : id;
        public WeaponType Type => definition != null ? definition.WeaponType : weaponType;
        public GameObject prefab;
    }
    [SerializeField] private List<BuildSkill> buildSkills = new();

    public GameObject GetBuildSkill(int skillID, WeaponType weaponType)
    {
        foreach (var skill in buildSkills)
            if (skill.ID == skillID && skill.Type == weaponType)
                return skill.prefab;
        return null;
    }

    public int GetBuildSkillID(GameObject prefab, WeaponType type)
    {
        foreach (var skill in buildSkills)
            if (skill.prefab == prefab && skill.Type == type) return skill.ID;
        throw new InvalidOperationException($"Skill prefab '{prefab?.name}' has no build ID for {type}.");
    }

    public IReadOnlyList<GameObject> GetForWeaponType(WeaponType type)
    {
        switch (type)
        {
            case WeaponType.Melee: return meleeSkills;
            case WeaponType.Ranged: return rangedSkills;
            case WeaponType.Magic: return magicSkills;
            default: return Array.Empty<GameObject>();
        }
    }

    public int GetID(GameObject prefab)
    {
        if (prefab == null) return -1;
        int idx = meleeSkills.IndexOf(prefab);
        if (idx >= 0) return idx;
        idx = rangedSkills.IndexOf(prefab);
        if (idx >= 0) return meleeSkills.Count + idx;
        idx = magicSkills.IndexOf(prefab);
        if (idx >= 0) return meleeSkills.Count + rangedSkills.Count + idx;
        idx = magicSpells.IndexOf(prefab);
        if (idx >= 0) return meleeSkills.Count + rangedSkills.Count + magicSkills.Count + idx;
        return -1;
    }

    public GameObject GetByID(int id)
    {
        if (id < 0) return null;
        if (id < meleeSkills.Count) return meleeSkills[id];
        id -= meleeSkills.Count;
        if (id < rangedSkills.Count) return rangedSkills[id];
        id -= rangedSkills.Count;
        if (id < magicSkills.Count) return magicSkills[id];
        id -= magicSkills.Count;
        if (id < magicSpells.Count) return magicSpells[id];
        return null;
    }

    public int TotalCount => meleeSkills.Count + rangedSkills.Count + magicSkills.Count + magicSpells.Count;
}
