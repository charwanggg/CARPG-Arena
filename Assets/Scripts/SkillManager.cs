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
        IWeapon w = weaponGameObject.GetComponent<IWeapon>();
        if (w == null) return;
        GiveWeaponSkillsFromList(w, GetSkillPoolFor(w.WeaponInfo.weaponType));
    }

    // Apply a deterministic, host-decided skill list to a weapon. Used by guest in Phase 3.
    public void ApplySkillIDs(IWeapon w, IReadOnlyList<int> skillIDs)
    {
        if (registry == null || w == null || skillIDs == null) return;

        for (int i = 0; i < skillIDs.Count; i++)
        {
            GameObject prefab = registry.GetByID(skillIDs[i]);
            if (prefab == null) continue;
            GameObject g = Instantiate(prefab);
            w.AddSkill(g);
        }
    }

    public IReadOnlyList<GameObject> GetSkillPoolFor(WeaponType type)
    {
        return registry != null ? registry.GetForWeaponType(type) : new List<GameObject>();
    }

    private void GiveWeaponSkillsFromList(IWeapon w, IReadOnlyList<GameObject> skills)
    {
        var shuffled = skills.OrderBy(_ => Random.value).ToList();
        for (int i = 0; i < Mathf.Min(w.MaxSkillsKnown, shuffled.Count); i++)
        {
            GameObject g = Instantiate(shuffled[i]);
            w.AddSkill(g);
        }
    }

    // Same as GiveWeaponSkills but returns the registry IDs of the skills assigned.
    // Used by host in Phase 3 to capture loadout for broadcast.
    public List<int> GiveWeaponSkillsAndCaptureIDs(GameObject weaponGameObject)
    {
        if (weaponGameObject == null || registry == null) return new List<int>();

        IWeapon w = weaponGameObject.GetComponent<IWeapon>();
        if (w == null) return new List<int>();
        var pool = GetSkillPoolFor(w.WeaponInfo.weaponType);
        var shuffled = pool.OrderBy(_ => Random.value).ToList();
        var ids = new List<int>();
        for (int i = 0; i < Mathf.Min(w.MaxSkillsKnown, shuffled.Count); i++)
        {
            GameObject g = Instantiate(shuffled[i]);
            w.AddSkill(g);
            int id = registry.GetID(shuffled[i]);
            if (id >= 0) ids.Add(id);
        }
        return ids;
    }
}
