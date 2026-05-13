using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class SkillManager : MonoBehaviour
{
    [SerializeField] private SkillRegistry registry;
    [SerializeField] private List<GameObject> Melee_SkillGameObjects;
    [SerializeField] private List<GameObject> Ranged_SkillGameObjects;
    [SerializeField] private List<GameObject> Magic_SkillGameObjects;

    void Start()
    {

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
        if (registry == null)
        {
            Debug.LogError("SkillManager.ApplySkillIDs: no SkillRegistry assigned");
            return;
        }
        for (int i = 0; i < skillIDs.Count; i++)
        {
            GameObject prefab = registry.GetByID(skillIDs[i]);
            if (prefab == null) continue;
            GameObject g = Instantiate(prefab);
            w.AddSkill(g);
        }
    }

    public List<GameObject> GetSkillPoolFor(WeaponType type)
    {
        if (registry != null) return registry.GetForWeaponType(type);
        switch (type)
        {
            case WeaponType.Melee: return Melee_SkillGameObjects;
            case WeaponType.Ranged: return Ranged_SkillGameObjects;
            case WeaponType.Magic: return Magic_SkillGameObjects;
            default: return new List<GameObject>();
        }
    }

    private void GiveWeaponSkillsFromList(IWeapon w, List<GameObject> skills)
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
        IWeapon w = weaponGameObject.GetComponent<IWeapon>();
        if (w == null) return new List<int>();
        var pool = GetSkillPoolFor(w.WeaponInfo.weaponType);
        var shuffled = pool.OrderBy(_ => Random.value).ToList();
        var ids = new List<int>();
        for (int i = 0; i < Mathf.Min(w.MaxSkillsKnown, shuffled.Count); i++)
        {
            GameObject g = Instantiate(shuffled[i]);
            w.AddSkill(g);
            if (registry != null)
            {
                int id = registry.GetID(shuffled[i]);
                if (id >= 0) ids.Add(id);
            }
        }
        return ids;
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
