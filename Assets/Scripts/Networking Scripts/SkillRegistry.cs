using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "SkillRegistry", menuName = "CARPG/Skill Registry")]
public class SkillRegistry : ScriptableObject
{
    [SerializeField] private List<GameObject> skillPrefabs = new();

    private SkillIndex index;
    private SkillIndex Index => index ??= new SkillIndex(skillPrefabs);

    public IReadOnlyCollection<SkillData> SkillData => Index.Definitions.Values;
    public IReadOnlyList<GameObject> Melee => Index.Pools[WeaponType.Melee];
    public IReadOnlyList<GameObject> Ranged => Index.Pools[WeaponType.Ranged];
    public IReadOnlyList<GameObject> Magic => Index.Pools[WeaponType.Magic];
    public IReadOnlyList<GameObject> MagicSpells => Index.Spells;
    public int TotalCount => Index.Definitions.Count;

    private void OnEnable() => index = new SkillIndex(skillPrefabs);

    // Rebuild on the next lookup so component access stays out of OnValidate.
    private void OnValidate() => index = null;

    public SkillData GetSkillData(int skillID)
    {
        Index.Definitions.TryGetValue(LegacySkillIDs.Resolve(skillID), out var data);
        return data;
    }

    public SkillData GetSkillData(int skillID, WeaponType weaponType)
    {
        SkillData data = GetSkillData(skillID);
        return data != null && data.WeaponType == weaponType ? data : null;
    }

    public GameObject GetSkillPrefab(SkillData data)
    {
        return data != null && Index.Prefabs.TryGetValue(data, out var prefab) ? prefab : null;
    }

    public GameObject GetSkillPrefab(int skillID) => GetSkillPrefab(GetSkillData(skillID));

    public int GetID(GameObject prefab)
    {
        return prefab != null && Index.IDs.TryGetValue(prefab, out int id) ? id : -1;
    }

    public IReadOnlyList<GameObject> GetForWeaponType(WeaponType type)
    {
        return Index.Pools.TryGetValue(type, out var pool) ? pool : Array.Empty<GameObject>();
    }

    private sealed class SkillIndex
    {
        public readonly Dictionary<int, SkillData> Definitions = new();
        public readonly Dictionary<SkillData, GameObject> Prefabs = new();
        public readonly Dictionary<GameObject, int> IDs = new();
        public readonly Dictionary<WeaponType, List<GameObject>> Pools = new()
        {
            [WeaponType.Melee] = new(),
            [WeaponType.Ranged] = new(),
            [WeaponType.Magic] = new()
        };
        public readonly List<GameObject> Spells = new();

        public SkillIndex(List<GameObject> prefabs)
        {
            foreach (GameObject prefab in prefabs)
            {
                ISkill skill = prefab.GetComponent<ISkill>();
                if (skill is not ISkillObj && skill is not IReactionSkillObj)
                    throw new InvalidOperationException($"Registered prefab '{prefab.name}' requires a skill component.");

                SkillData data = skill.Data;
                if (data == null)
                    throw new InvalidOperationException($"Registered skill '{prefab.name}' requires SkillData.");
                if (data.SkillID <= 0 || LegacySkillIDs.Resolve(data.SkillID) != data.SkillID)
                    throw new InvalidOperationException($"Skill '{data.name}' uses invalid or reserved ID {data.SkillID}.");
                if (!Definitions.TryAdd(data.SkillID, data))
                    throw new InvalidOperationException($"Duplicate skill ID {data.SkillID} on '{data.name}'.");

                bool isSpell = data.SkillSlotType == SkillSlotType.Spell;
                if (isSpell != (skill is ISpellObj) || (isSpell && data.WeaponType != WeaponType.Magic))
                    throw new InvalidOperationException($"Spell configuration on '{prefab.name}' conflicts with its SkillData.");

                Prefabs.Add(data, prefab);
                IDs.Add(prefab, data.SkillID);
                if (isSpell)
                    Spells.Add(prefab);
                else
                    Pools[data.WeaponType].Add(prefab);
            }
        }
    }
}
