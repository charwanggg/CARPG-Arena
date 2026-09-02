using System.Collections.Generic;
using UnityEngine;

public class CampaignDuelManager : DuelManager
{
    [SerializeField] private GameObject slimePrefab;
    [SerializeField] private DumbEnemyController DumbEnemyController;
    [SerializeField] private int NumOfEnemies;

    protected override List<Actor> CreateActors()
    {
        List<Actor> actors = base.CreateActors();

        for (int i = 0; i < NumOfEnemies; i++)
        {
            Actor actor = SpawnSlime();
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
}
