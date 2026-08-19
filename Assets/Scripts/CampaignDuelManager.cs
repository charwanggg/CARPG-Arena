
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Unity.VisualScripting;
using UnityEngine;
public class CampaignDuelManager : DuelManager
{
    [SerializeField] private GameObject slimePrefab;
    [SerializeField] private int NumOfHeroes;
    [SerializeField] private int NumOfEnemies;
    public override void OnStart()
    {
        Players = new Hero[NumOfHeroes];
        
        List<Actor> actors = new List<Actor>();
        int id = 0;
        for (int i = 0; i < NumOfHeroes; i++) {
            Players[i] = Instantiate(heroPrefab);
            Players[i].AssignDuelID(id);
            // Network ownership uses contiguous DuelID pairs:
            // host/team 0 = 0,1; guest/team 1 = 2,3.
            Players[i].AssignTeamID(0);
            Players[i].AssignHuskData(HuskDatas[i]);
            actors.Add(Players[i]);
            id++;
        }

        for (int i = 0; i < NumOfEnemies; i++)
        {
            Actor a = Instantiate(slimePrefab).GetComponent<Actor>();
            a.AssignDuelID(id);
            a.AssignTeamID(1);
            actors.Add(a);
            id++;
        }

        Actors = actors.ToArray();
        controllers = FindControllers(Actors);

        Queue<Actor>[] teams = new Queue<Actor>[teamCount];
        for (int i = 0; i < teamCount; i++)
        {
            teams[i] = new Queue<Actor>();
        }
        foreach (Actor actor in Actors)
        {
            teams[actor.TeamID].Enqueue(actor);
        }

        var result = new List<Actor>(Actors.Length);
        bool anyLeft = true;
        while (anyLeft)
        {
            anyLeft = false;
            for (int i = 0; i < teamCount; i++)
            {
                if (teams[i].Count > 0)
                {
                    result.Add(teams[i].Dequeue());
                    anyLeft = true;
                }
            }
        }

        Actors = result.ToArray();
        activeActors = new List<Actor>(Actors);
        round = new Round(Actors);

        // Branch on networking. Guest defers RNG-dependent init until it receives NetSkillLoadout.
        bool isNetworkedGuest = NetworkSession.Instance != null
                                 && NetworkSession.Instance.IsConnected
                                 && !NetworkSession.Instance.IsHost;

        if (isNetworkedGuest)
        {
            if (NetworkSession.Instance.TryConsumePendingSkillLoadout(out NetSkillLoadout cachedLoadout))
            {
                ApplyBroadcastLoadout(cachedLoadout);
                CompleteMatchInit();
                return;
            }
            NetUtility.SubscribeOnClient(OpCode.SKILL_LOADOUT, OnSkillLoadoutReceived);
            return;
        }

        // Host or single-player: do the random init locally.
        if (!TryChooseWeaponPrefabs(out int[] weaponOrder)) return;
        int[][] skillIDs = InstantiateWeaponsAndCaptureSkillIDs(weaponOrder);

        // Host broadcasts the resulting loadout so guest can apply it.
        if (NetworkSession.Instance != null && NetworkSession.Instance.IsHost && Server.Instance != null)
        {
            Server.Instance.Broadcast(new NetSkillLoadout
            {
                weaponOrder = weaponOrder,
                skillIDsPerWeapon = skillIDs
            });
        }

        CompleteMatchInit();
    }
}
