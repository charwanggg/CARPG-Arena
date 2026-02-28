using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class SkillManager : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    [SerializeField] private List<GameObject> Melee_SkillGameObjects;
    [SerializeField] private List<GameObject> Ranged_SkillGameObjects;
    [SerializeField] private List<GameObject> Magic_SkillGameObjects;

    void Start()
    {
        
    }

    public void GiveWeaponSkills(GameObject weaponGameObject)
    {
        IWeapon w = weaponGameObject.GetComponent<IWeapon>();
        if (w == null) return;

        switch (w.WeaponInfo.weaponType)
        {
            case (WeaponType.Melee): GiveWeaponSkillsFromList(w, Melee_SkillGameObjects); break;
            case (WeaponType.Ranged): GiveWeaponSkillsFromList(w, Ranged_SkillGameObjects); break;
            case (WeaponType.Magic): GiveWeaponSkillsFromList(w, Magic_SkillGameObjects); break;
        }
    }

    private void GiveWeaponSkillsFromList(IWeapon w, List<GameObject> skills)
    {
        var shuffled = skills.OrderBy(_ => Random.value).ToList();
        Debug.Log(w + " " + w.SkillsKnown);
        for (int i = 0; i < Mathf.Min(w.SkillsKnown, shuffled.Count); i++)
        {
            GameObject g = Instantiate(shuffled[i]);
            w.AddSkill(g);
        }
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
