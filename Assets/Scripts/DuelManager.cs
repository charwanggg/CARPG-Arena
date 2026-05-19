using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Net.Security;
using Unity.VisualScripting;
using Unity.Networking.Transport;
using UnityEngine;
using UnityEngine.AI;

public class DuelManager : MonoBehaviour
{
    private static DuelManager instance;
    public static DuelManager Instance
    {
        get
        {
            return instance;
        }
    }
    private Queue<IEnumerator> events;
    private void Awake()
    {
        events = new Queue<IEnumerator>();
        if (instance == null)
        {
            instance = this;
        }
        else
        {
            Destroy(gameObject);
        }
    }
    [SerializeField] private Hero[] players;
    public PlayerController[] playerControllers;
    public List<GameObject> TempWeaponList;
    public IReadOnlyList<Hero> Heroes => players;
    [SerializeField] private int teamCount;
    [SerializeField] private SkillManager skillManager;
    public LayerMask Units;
    public LayerMask Ground;
    private ICharacter active;
    private Round round;
    private Dictionary<ICharacter, List<IHitBit>> heroesToReact;
    public event System.Action<List<IAction>> OnPlayerDeclareTurn;
    public event System.Action<List<IAction>> OnPlayerDeclareReaction;
    public event System.Action<IResolvable> OnResolvable;
    public event System.Action<ICharacter> OnResolutionEnded;
    public event System.Action<TurnEvent> OnActionOrderChanged;
    public event System.Action OnRoundEnd;
    public event System.Action OnBeginResolve;
    public event System.Action<Round> OnNewRound;
    public enum State
    {
        Turn,
        Reaction,
        Resolve,
        Event,
    }
    private State currState;
    private List<IAction> declaredActions;
    private List<IResolvable> resolveQueue;
    public int RoundNumber { get; private set; }

    private ICharacter[] initialOrder;

    void Start()
    {
        int currID = 0;
        foreach (Hero p in players)
        {
            p.AssignDuelID(currID);
            currID++;
        }

        Queue<ICharacter>[] teams = new Queue<ICharacter>[teamCount];
        for (int i = 0; i < teamCount; i++)
        {
            teams[i] = new Queue<ICharacter>();
        }
        foreach (var p in players)
        {
            teams[p.TeamID].Enqueue(p);
        }

        var result = new List<ICharacter>(players.Length);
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

        initialOrder = result.ToArray();
        round = new Round(initialOrder);

        // Branch on networking. Guest defers RNG-dependent init until it receives NetSkillLoadout.
        bool isNetworkedGuest = NetworkSession.Instance != null
                                 && NetworkSession.Instance.IsConnected
                                 && !NetworkSession.Instance.IsHost;

        if (isNetworkedGuest)
        {
            NetUtility.SubscribeOnClient(OpCode.SKILL_LOADOUT, OnSkillLoadoutReceived);
            return;
        }

        // Host or single-player: do the random init locally.
        int[] weaponOrder = ShuffleWeaponsAndCapturePermutation();
        int[][] skillIDs = AssignSkillsAndCaptureIDs();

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

    private int[] ShuffleWeaponsAndCapturePermutation()
    {
        List<GameObject> originalOrder = new List<GameObject>(TempWeaponList);

        for (int i = TempWeaponList.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            (TempWeaponList[i], TempWeaponList[j]) = (TempWeaponList[j], TempWeaponList[i]);
        }

        int[] perm = new int[TempWeaponList.Count];
        for (int i = 0; i < TempWeaponList.Count; i++)
        {
            perm[i] = originalOrder.IndexOf(TempWeaponList[i]);
        }
        return perm;
    }

    private int[][] AssignSkillsAndCaptureIDs()
    {
        int[][] skillIDs = new int[8][];
        for (int i = 0; i < 4; i++)
        {
            List<IWeapon> weapons = new List<IWeapon>();
            for (int j = 0; j < 2; j++)
            {
                int idx = i * 2 + j;
                List<int> ids = skillManager.GiveWeaponSkillsAndCaptureIDs(TempWeaponList[idx]);
                skillIDs[idx] = ids.ToArray();
                weapons.Add(TempWeaponList[idx].GetComponent<IWeapon>());
            }
            players[i].InitializeInventory(weapons);
        }
        return skillIDs;
    }

    private void OnSkillLoadoutReceived(NetMessage nm)
    {
        NetUtility.UnsubscribeOnClient(OpCode.SKILL_LOADOUT, OnSkillLoadoutReceived);
        NetSkillLoadout loadout = (NetSkillLoadout)nm;
        ApplyBroadcastLoadout(loadout);
        CompleteMatchInit();
    }

    private void ApplyBroadcastLoadout(NetSkillLoadout loadout)
    {
        // Apply weapon order (permutation of TempWeaponList).
        List<GameObject> originalOrder = new List<GameObject>(TempWeaponList);
        TempWeaponList.Clear();
        for (int i = 0; i < loadout.weaponOrder.Length; i++)
        {
            TempWeaponList.Add(originalOrder[loadout.weaponOrder[i]]);
        }

        // Apply skill IDs to each weapon and initialize inventories.
        for (int i = 0; i < 4; i++)
        {
            List<IWeapon> weapons = new List<IWeapon>();
            for (int j = 0; j < 2; j++)
            {
                int idx = i * 2 + j;
                IWeapon w = TempWeaponList[idx].GetComponent<IWeapon>();
                if (idx < loadout.skillIDsPerWeapon.Length && loadout.skillIDsPerWeapon[idx] != null)
                {
                    skillManager.ApplySkillIDs(w, loadout.skillIDsPerWeapon[idx]);
                }
                weapons.Add(w);
            }
            players[i].InitializeInventory(weapons);
        }
    }

    private void CompleteMatchInit()
    {
        BattleField.Instance.InitializeBattleField();
        initialOrder[0].Spawn(new Vector2Int(0, BattleField.Instance.length / 2 - 2));
        initialOrder[1].Spawn(new Vector2Int(0, BattleField.Instance.length / 2 + 1));
        initialOrder[2].Spawn(new Vector2Int(2, BattleField.Instance.length / 2 - 2));
        initialOrder[3].Spawn(new Vector2Int(2, BattleField.Instance.length / 2 + 1));

        foreach (Hero h in players)
        {
            h.FaceClosestEnemyInstant();
            h.StartRound(1);
        }

        foreach (PlayerController p in playerControllers)
        {
            p.InitializeController();
        }
        foreach (PlayerController pc in playerControllers)
        {
            pc.SetEnabled(false);
        }

        NextTurn();
        RoundNumber = 1;
    }

    void Update()
    {
        for (int i = 0; i < PlayerArray().Length; i++)
        {
            if (Input.GetKeyUp(KeyCode.Alpha1 + i))
            {
                for (int j = 0; j < PlayerArray().Length; j++) 
                {
                    if (i != j) {
                        playerControllers[j].SetEnabled(false);
                    } else {
                        playerControllers[j].SetEnabled(true);
                    }
                }
            }
        }
    }

    public void InitSetUpActionOrder(ActionOrder ao)
    {
        ao.MakeNewRound(round);
    }

    public void LockInTurn(List<IAction> actions, int declaredCharID) //replace with encrypted Token?
    {
        if (declaredCharID == active.DuelID && currState == State.Turn)
        {
            Debug.Log(active.Name + " declared their turn!");
            declaredActions = actions;

            heroesToReact = new Dictionary<ICharacter, List<IHitBit>>();
            foreach (IAction a in declaredActions)
            {
                foreach (IActionBit bit in a.Bits)
                {
                    if (bit is IHitBit)
                    {
                        IHitBit hbit = (IHitBit)bit;
                        List<IHitBit> toReact;
                        if (hbit is SingleTargetHit && ((SingleTargetHit)hbit).Target is ICharacter c) {
                            if (heroesToReact.TryGetValue(c, out toReact))
                            {
                                toReact.Add(hbit);
                            }
                            else 
                            {
                                heroesToReact.Add(c, new List<IHitBit> { hbit });
                            }
                        }

                        if (hbit is AOEHit aoeHit)
                        {
                            List<ITargetable> threatened = aoeHit.GetAllThreatenedTargets();
                            foreach (Hero h in players)
                            {
                                if (h.TeamID == active.TeamID) continue;
                                if (heroesToReact.TryGetValue(h, out toReact))
                                {
                                    toReact.Add(hbit);
                                }
                                else 
                                {
                                    heroesToReact.Add(h, new List<IHitBit> { hbit });
                                }
                            }
                        }
                    }
                }
            }
            heroesToReact.Remove(active);
            foreach (KeyValuePair<ICharacter, List<IHitBit>> kv in heroesToReact)
            {
                if (kv.Key is Hero && kv.Key.canReact)
                {
                    ((Hero)kv.Key).PromptReaction(kv.Value, declaredActions);
                    currState = State.Reaction;
                }
            }
            if (heroesToReact.Count == 0)
            {
                currState = State.Resolve;
                StartCoroutine(ResolveActions());
            }
        }
    }
    public void LockInReaction(ICharacter c)
    {
        Debug.Log("Reactions locked in for " + c.Name);
        heroesToReact.Remove(c);
        Debug.Log("No longer waiting for response from " + c.Name + ". \n Still Waiting for " + heroesToReact.Count + " other characters");
        if (heroesToReact.Count == 0)
        {
            currState = State.Resolve;
            StartCoroutine(ResolveActions());
        }
        foreach (KeyValuePair<ICharacter, List<IHitBit>> react in heroesToReact)
        {
            Debug.Log(react.Key.Name);
        }
    }
    private int currIndex;
    IEnumerator ResolveActions()
    {
        OnBeginResolve?.Invoke();
        resolveQueue = declaredActions.Cast<IResolvable>().ToList();
        currIndex = 0;
        for (int i = 0; i < resolveQueue.Count; i++)
        {
            currIndex = i;
            IResolvable curr = resolveQueue.ElementAt(i);
            //HandleCameraWork(curr);
            OnResolvable?.Invoke(curr);
            
            yield return StartCoroutine(curr.ResolveCoroutine);

            if (i < resolveQueue.Count - 1)
            {
                IResolvable next = resolveQueue.ElementAt(i + 1);
                if (next is IAction a)
                {
                    if (a.IsAttack)
                    {
                        yield return new WaitForSeconds(0.2f);
                    } 
                    else if (a is Movement)
                    {
                        
                    } 
                } 
                else
                {
                    yield return new WaitForSeconds(1f);
                }
            }
        }
        yield return new WaitForSeconds(0.5f);
        OnResolutionEnded?.Invoke(active);

        // End-of-resolve hash (Phase 6e). Host computes and broadcasts; guest compares
        // in its NetStateHash handler. Mismatch is logged loudly but is not fatal.
        if (NetworkSession.Instance != null && NetworkSession.Instance.IsHost && NetworkSession.Instance.IsConnected)
        {
            NetworkSession.Instance.BroadcastStateHash(ComputeStateHash());
        }

        EndCurrentTurn();
    }

    // Snapshot fingerprint of all live Hero state. Includes HP, STM, Poise, AC, and
    // board position for every Hero in DuelID order. Buffs are not yet included —
    // their wire format (Phase 6.1) needs per-buff param serialization first.
    public long ComputeStateHash()
    {
        unchecked
        {
            long h = 1469598103934665603L; // FNV-1a 64-bit offset basis
            const long prime = 1099511628211L;

            // Sort by DuelID for deterministic ordering independent of array layout.
            var sorted = new List<Hero>(players);
            sorted.Sort((a, b) =>
            {
                int ai = a != null && a.DuelID.HasValue ? (int)a.DuelID : int.MaxValue;
                int bi = b != null && b.DuelID.HasValue ? (int)b.DuelID : int.MaxValue;
                return ai.CompareTo(bi);
            });

            foreach (var hero in sorted)
            {
                if (hero == null) { h = (h ^ -1L) * prime; continue; }
                h = (h ^ hero.HP) * prime;
                h = (h ^ hero.STM) * prime;
                h = (h ^ hero.Poise) * prime;
                h = (h ^ hero.ActionCount) * prime;
                h = (h ^ hero.BoardPosition.x) * prime;
                h = (h ^ hero.BoardPosition.y) * prime;
            }
            return h;
        }
    }

    public void InsertActionFront(IResolvable a)
    {
        if (currState == State.Resolve)
        {
            resolveQueue.Insert(currIndex + 1, a);
        }
        else
        {
            Debug.Log("CANNOT INSERT NOW");
        }
    }
    public void InsertActionEnd(IResolvable a)
    {
        if (currState == State.Resolve)
        {
            resolveQueue.Add(a);
        }
        else
        {
            Debug.Log("CANNOT INSERT NOW");
        }
    }

    private void EndCurrentTurn()
    {
        active.EndTurn();
        round.Requeue();
        foreach (ICharacter c in EndRoundQueue)
        {
            round.EndRound(c);
        }
        EndRoundQueue = new Queue<ICharacter>();   
        NextTurn();
    }

    public void NextTurn()
    {
        if (round.isOver())
        {
            Debug.Log("Round " + RoundNumber + " is over");
            NewRound();
            return;
        }

        TurnEvent t = round.Pop();
        if (t is CharacterTurn)
        {
            active = ((CharacterTurn)t).character;
        }
        else { active = null; }
        t.Execute();

        currState = State.Turn;
        OnActionOrderChanged?.Invoke(t);
    }
    private Queue<ICharacter> EndRoundQueue = new Queue<ICharacter>();
    public void PlayerEndsRound(ICharacter c)
    {
        OnActionOrderChanged?.Invoke(null);
        Debug.Log(c.Name + " has ended their Round");
        EndRoundQueue.Enqueue(c);
    }

    private void NewRound()
    {
        OnRoundEnd?.Invoke();
        RoundNumber++;
        Debug.Log("Round " + RoundNumber + " begins");
        round = new Round(round.NextRoundInitalOrder());
        foreach (ICharacter c in round.GetCharacters())
        {
            c.StartRound(RoundNumber);
        }
        OnNewRound?.Invoke(round);
        EndRoundQueue = new Queue<ICharacter>();
        NextTurn();
    }
    public Hero[] PlayerArray()
    {
        return players;
    }
    
    public void QueueTurnEvent(IEnumerator coroutine)
    {
        events.Enqueue(coroutine);
        StartCoroutine(RunEvents());
    }

    private IEnumerator RunEvents()
    {
        // State oldstate = currState;
        // currState = State.Event;

        while (events.Count > 0)
        {
            yield return StartCoroutine(events.Dequeue());
        }
        yield return null;
    }

    public void Rally(ICharacter player)
    {
        round.Rally(player);
        Debug.Log("RALLY");
        OnActionOrderChanged?.Invoke(null);
    }

    public void Advance(ICharacter player, int positions)
    {
        round.Advance(player, positions);
        OnActionOrderChanged?.Invoke(null);
    }   

    public void Delay(ICharacter player, int positions)
    {
        round.Delay(player, positions);
        OnActionOrderChanged?.Invoke(null);
    }
    public void CallHitStun()
    {
        //StartCoroutine(HitStun());
    }

    private IEnumerator HitStun() {
        yield return null;
        Time.timeScale = 0.01f;
        yield return new WaitForSecondsRealtime(0.25f);
        Time.timeScale = 1f;
    }

    // Note: welcome/team-assignment + start-game broadcast are owned by Server.cs and
    // NetworkSession.cs. DuelManager only consumes those events via NetworkSession.OnMatchReady.
}