using System.Collections.Generic;
using UnityEngine;

public class CampaignDuelManager : DuelManager
{
    [SerializeField] private GameObject slimePrefab;
    [SerializeField] private GameObject huskEnemyPrefab;
    [SerializeField] private DumbEnemyController DumbEnemyController;
    [SerializeField] private int NumOfEnemies;
    [SerializeField] private bool UseHuskEnemies;
    [Tooltip("Assign these weapons to husk enemy inventory slots in order, starting with the first enemy. Remaining slots use random weapons.")]
    [SerializeField] private List<GameObject> ForceEnemyWeaponList = new List<GameObject>();

    protected override int AdditionalRandomWeaponSlots
    {
        get
        {
            if (!UseHuskEnemies) return 0;

            Hero enemyHero = huskEnemyPrefab != null
                ? huskEnemyPrefab.GetComponentInChildren<Hero>()
                : null;
            return enemyHero == null
                ? 0
                : NumOfEnemies * (enemyHero.HandSize + enemyHero.BagSize);
        }
    }

    protected override List<GameObject> BuildWeaponCatalog()
    {
        List<GameObject> catalog = base.BuildWeaponCatalog();
        if (UseHuskEnemies && ForceEnemyWeaponList != null)
        {
            foreach (GameObject prefab in ForceEnemyWeaponList)
            {
                if (prefab != null && !catalog.Contains(prefab)) catalog.Add(prefab);
            }
        }
        return catalog;
    }

    protected override bool TryChooseWeaponPrefabs(int weaponCount, out int[] prefabIDs)
    {
        prefabIDs = null;
        if (UseHuskEnemies && ForceEnemyWeaponList != null)
        {
            if (ForceEnemyWeaponList.Count > AdditionalRandomWeaponSlots)
            {
                Debug.LogError($"ForceEnemyWeaponList has {ForceEnemyWeaponList.Count} entries, but husk enemies only have {AdditionalRandomWeaponSlots} inventory slots.", this);
                return false;
            }
            if (ForceEnemyWeaponList.Contains(null))
            {
                Debug.LogError("ForceEnemyWeaponList contains a null entry.", this);
                return false;
            }
        }

        if (!base.TryChooseWeaponPrefabs(weaponCount, out prefabIDs)) return false;
        if (!UseHuskEnemies || ForceEnemyWeaponList == null) return true;

        List<GameObject> catalog = BuildWeaponCatalog();
        int firstEnemySlot = weaponCount - AdditionalRandomWeaponSlots;
        for (int i = 0; i < ForceEnemyWeaponList.Count; i++)
        {
            prefabIDs[firstEnemySlot + i] = catalog.IndexOf(ForceEnemyWeaponList[i]);
        }
        return true;
    }

    protected override List<Actor> CreateActors()
    {
        List<Actor> actors = base.CreateActors();

        for (int i = 0; i < NumOfEnemies; i++)
        {
            Actor actor = UseHuskEnemies ? SpawnHuskEnemy() : SpawnSlime();
            actors.Add(actor);
        }

        return actors;
    }

    protected Actor SpawnSlime()
    {
        Actor actor = Instantiate(slimePrefab).GetComponent<Actor>();
        actor.AssignDuelID(GetNextDuelID());
        actor.AssignTeamID(1);
        
        Controller dec = actor.GetComponentInChildren<Controller>();
        controllers.Add(dec);
        return actor;
    }

    protected Actor SpawnHuskEnemy()
    {
        GameObject enemy = Instantiate(huskEnemyPrefab);

        Hero actor = enemy.GetComponentInChildren<Hero>();
        Controller controller = enemy.GetComponentInChildren<Controller>();
        actor.AssignActorData(actor.ActorData);

        if (spawningWeaponOrder != null)
        {
            GiveWeaponsAndSkills(
                actor,
                spawningWeaponOrder,
                spawningSkillIDs,
                ref spawningWeaponIndex);
        }

        actor.AssignDuelID(GetNextDuelID());
        actor.AssignTeamID(1);

        controllers.Add(controller);
        return actor;
    }
}
