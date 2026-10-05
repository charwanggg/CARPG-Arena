using System.Collections.Generic;
using UnityEngine;

public class CampaignDuelManager : DuelManager
{
    [SerializeField] private GameObject slimePrefab;
    [SerializeField] private GameObject huskEnemyPrefab;
    [SerializeField] private DumbEnemyController DumbEnemyController;
    [SerializeField] private int NumOfEnemies;
    [SerializeField] private bool UseHuskEnemies;

    protected override int AdditionalRandomWeaponSlots
    {
        get
        {
            Hero enemyHero = huskEnemyPrefab != null
                ? huskEnemyPrefab.GetComponentInChildren<Hero>()
                : null;
            return enemyHero == null
                ? 0
                : NumOfEnemies * (enemyHero.HandSize + enemyHero.BagSize);
        }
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
