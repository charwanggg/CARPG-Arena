using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class SkillManager : MonoBehaviour
{
    [SerializeField] private SkillRegistry registry;


    private void Awake()
    {
        if (registry == null)
        {
            Debug.LogError($"{nameof(SkillManager)} on {name} requires a {nameof(SkillRegistry)}.", this);
        }
    }

    public SkillRegistry Registry => registry;

    public void GiveWeaponSkills(GameObject weaponGameObject)
    {
        GiveWeaponSkillsAndCaptureIDs(weaponGameObject);
    }

    // Apply a deterministic, host-decided skill list to a weapon. Used by guest in Phase 3.
    public void ApplySkillIDs(IWeapon w, IReadOnlyList<int> skillIDs)
    {
        if (registry == null || w == null || skillIDs == null) return;

        for (int i = 0; i < skillIDs.Count; i++)
        {
            GameObject prefab = registry.GetSkillPrefab(skillIDs[i]);
            if (prefab == null) continue;
            GameObject g = Instantiate(prefab);
            w.AddSkill(g);
        }
    }

    public IReadOnlyList<GameObject> GetSkillPoolFor(WeaponType type)
    {
        return registry != null ? registry.GetForWeaponType(type) : new List<GameObject>();
    }

    // Same as GiveWeaponSkills but returns the registry IDs of the skills assigned.
    // Used by host in Phase 3 to capture loadout for broadcast.
    public List<int> GiveWeaponSkillsAndCaptureIDs(GameObject weaponGameObject)
    {
        if (weaponGameObject == null || registry == null) return new List<int>();

        IWeapon w = weaponGameObject.GetComponent<IWeapon>();
        if (w == null) return new List<int>();
        var ids = new List<int>();

        if (w.WeaponInfo.weaponType == WeaponType.Magic)
        {
            AddRandomSkills(w, registry.MagicSpells, w.SpellSlots, ids, true);
        }

        AddRandomSkills(w, GetSkillPoolFor(w.WeaponInfo.weaponType),
            w.MaxSkillsKnown - w.SkillsKnown, ids);
        return ids;
    }

    private void AddRandomSkills(IWeapon weapon, IReadOnlyList<GameObject> pool,
        int count, List<int> ids, bool spells = false)
    {
        var shuffled = pool.OrderBy(_ => Random.value).ToList();
        for (int i = 0; i < Mathf.Min(count, shuffled.Count); i++)
        {
            if (spells ? weapon.SkillObjs.Count(skill => skill is ISpellObj) >= weapon.SpellSlots
                       : weapon.SkillsKnown >= weapon.MaxSkillsKnown) break;

            GameObject g = Instantiate(shuffled[i]);
            int previousCount = spells ? weapon.SkillObjs.Count(skill => skill is ISpellObj)
                                       : weapon.SkillsKnown;
            weapon.AddSkill(g);
            int currentCount = spells ? weapon.SkillObjs.Count(skill => skill is ISpellObj)
                                      : weapon.SkillsKnown;
            if (currentCount == previousCount) continue;

            int id = registry.GetID(shuffled[i]);
            if (id >= 0) ids.Add(id);
        }
    }
}
