using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Unity.VisualScripting;
using UnityEngine;

public class DuelManager : MonoBehaviour
{
    private const float NetworkReactionTimeoutSeconds = 30f;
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
    [SerializeField] private Hero heroPrefab;
    private Hero[] players;
    public PlayerController[] playerControllers;
    public List<GameObject> TempWeaponList;
    public IReadOnlyList<Hero> Heroes => players;
    [SerializeField] private int teamCount;
    [SerializeField] private List<HuskData> HuskDatas;
    [SerializeField] private SkillManager skillManager;
    public LayerMask Targetable;
    public LayerMask Ground;
    public Actor CurrentActiveCharacter => activeChar;
    private Actor activeChar;
    private Round round;
    private Dictionary<Actor, List<IHitBit>> heroesToReact;
    public int RoundNumber { get; private set; }
    public bool IsBattleOver => _isBattleOver;
    private bool _isBattleOver;

    //Events
    public event System.Action<List<SimpleAction>> OnPlayerDeclareTurn;
    public event System.Action<List<SimpleAction>> OnPlayerDeclareReaction;
    public event System.Action<IResolvable> OnResolvable;
    public event System.Action<Actor> OnResolutionEnded;
    public event System.Action<TurnEvent> OnActionOrderChanged;
    public event System.Action<Actor> OnTurnStarted;
    public event System.Action<Actor> OnTurnPrompted;
    public event System.Action OnRoundEnd;
    public event System.Action OnBeginResolve;
    public event System.Action<Round> OnRoundStart;

    //Pop Up Events
    public event System.Action<Actor, int> OnCharacterTakeDamage; //character, damage taken
    public event System.Action<ITargetable, string, DamageNumberColor> OnCharacterSpecialDamagePopUp;
    public event System.Action<Actor, Buff> OnCharacterReceiveStatus;
    public event System.Action<Actor, string> OnCharacterSpecialStatus;
    public event System.Action<Actor, int> OnCharacterActionCountAffected;
    public event System.Action<Actor> OnCharacterStanceBreak;
    public event System.Action<int> OnDeclareWin;
    public enum State
    {
        Turn,
        Reaction,
        Resolve,
        InBetweenTurns,
        Over,
    }
    private State currState;
    public State CurrentState => currState;
    private List<SimpleAction> declaredActions;
    public IReadOnlyList<GhostState> DeclaredACtionGhostStates => _declaredActionGhostStates;
    private List<GhostState> _declaredActionGhostStates;
    public IReadOnlyList<IResolvable> CurrentQueue => resolveQueue;
    private List<IResolvable> resolveQueue;
    private List<IResolvable> eventQueue {get; set;}
    private List<IResolvable> turnStartEventQueue = new List<IResolvable>();
    private List<IResolvable> turnEndEventQueue = new List<IResolvable>();
    private List<IResolvable> roundStartEventQueue = new List<IResolvable>();
    private List<IResolvable> roundEndEventQueue = new List<IResolvable>();
    
    private Actor[] initialOrder;
    private List<Hero> activeActors;

    void Start()
    {
        players = new Hero[4];
        playerControllers = new PlayerController[4];

        for (int i = 0; i < 4; i++) {
            players[i] = Instantiate(heroPrefab);
            players[i].AssignDuelID(i);
            // Network ownership uses contiguous DuelID pairs:
            // host/team 0 = 0,1; guest/team 1 = 2,3.
            players[i].AssignTeamID(i / 2);
            players[i].AssignHuskData(HuskDatas[i]);
            playerControllers[i] = players[i].GetComponentInChildren<PlayerController>();
        }

        Queue<Actor>[] teams = new Queue<Actor>[teamCount];
        for (int i = 0; i < teamCount; i++)
        {
            teams[i] = new Queue<Actor>();
        }
        foreach (var p in players)
        {
            teams[p.TeamID].Enqueue(p);
        }

        var result = new List<Actor>(players.Length);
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
        activeActors = new List<Hero>(players);
        round = new Round(initialOrder);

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
        NetworkSession.Instance?.TryConsumePendingSkillLoadout(out _);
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
        BattleField.Instance.CalibrateBattleField();
        initialOrder[0].Spawn(new Vector2Int(-1, -1));
        initialOrder[2].Spawn(new Vector2Int(1, -2));

        initialOrder[1].Spawn(new Vector2Int(-1, 2));
        initialOrder[3].Spawn(new Vector2Int(1, 1));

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
            pc.SetEnabledDebug(false);
        }

        StartNextTurn();
        RoundNumber = 1;
    }

    void Update()
    {
        // Character switching is an offline debug convenience. Never let it
        // bypass network ownership and activate another player's controller.
        if (NetworkSession.Instance != null && NetworkSession.Instance.IsConnected)
            return;

        // for (int i = 0; i < PlayerArray().Length; i++)
        // {
        //     if (Input.GetKeyUp(KeyCode.Alpha1 + i))
        //     {
        //         for (int j = 0; j < PlayerArray().Length; j++) 
        //         {
        //             if (i != j) {
        //                 playerControllers[j].SetEnabledDebug(false);
        //             } else {
        //                 playerControllers[j].SetEnabledDebug(true);
        //             }
        //         }
        //     }
        // }
    }

    public void ToggleControllerTo(int i)
    {
        for (int j = 0; j < PlayerArray().Length; j++) 
        {
            if (i != j) {
                playerControllers[j].SetEnabledDebug(false);
            } else {
                playerControllers[j].SetEnabledDebug(true);
            }
        }
    }

    public void InitSetUpActionOrder(ActionOrder ao)
    {
        ao.MakeNewRound(round);
    }

    public void LockInTurn(List<SimpleAction> actions, List<GhostState> ghostStates, int declaredCharID) //replace with encrypted Token?
    {
        if (declaredCharID == activeChar.DuelID && currState == State.Turn)
        {
            Debug.Log(activeChar.Name + " declared their turn!");
            declaredActions = actions;
            _declaredActionGhostStates = ghostStates;

            heroesToReact = new Dictionary<Actor, List<IHitBit>>();
            foreach (SimpleAction a in declaredActions)
            {
                foreach (IActionBit bit in a.Bits)
                {
                    if (bit is IHitBit)
                    {
                        IHitBit hbit = (IHitBit)bit;
                        List<IHitBit> toReact;
                        if (hbit is SingleTargetHit && ((SingleTargetHit)hbit).Target is Actor c) {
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
                                if (h.TeamID == activeChar.TeamID) continue;
                                // if (!threatened.Contains(h)) continue;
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
            heroesToReact.Remove(activeChar);
            List<Actor> toRemove = new List<Actor>();
            foreach (KeyValuePair<Actor, List<IHitBit>> kv in heroesToReact)
            {
                Actor actor = kv.Key;
                if (actor.canReact && !actor.Exhausted && !actor.IsDead)
                {
                    ((Hero)kv.Key).PromptReaction(kv.Value, declaredActions);
                    currState = State.Reaction;
                    if (NetworkSession.Instance != null && NetworkSession.Instance.IsHost && NetworkSession.Instance.IsConnected)
                    {
                        NetworkSession.Instance.BroadcastReactionPrompt((int)((Hero)kv.Key).DuelID,
                            (int)(NetworkReactionTimeoutSeconds * 1000), declaredActions);
                    }
                
                }
                else
                {
                    toRemove.Add(actor);
                }
            }

            foreach (Actor actor in toRemove)
            {
                heroesToReact.Remove(actor);
            }
            if (heroesToReact.Count == 0)
            {
                currState = State.Resolve;
                StartCoroutine(ResolveActions());
            }
            else if (NetworkSession.Instance != null && NetworkSession.Instance.IsHost && NetworkSession.Instance.IsConnected)
            {
                StartCoroutine(NetworkReactionTimeout());
            }
        }
    }

    private IEnumerator NetworkReactionTimeout()
    {
        yield return new WaitForSecondsRealtime(NetworkReactionTimeoutSeconds);
        if (currState != State.Reaction || heroesToReact == null) yield break;

        foreach (Actor reactor in heroesToReact.Keys.ToList())
        {
            if (reactor is Hero hero) hero.EndReactionDeclaration();
            LockInReaction(reactor);
        }
    }
    public void LockInReaction(Actor c)
    {
        Debug.Log("Reactions locked in for " + c.Name);
        heroesToReact.Remove(c);
        Debug.Log("No longer waiting for response from " + c.Name + ". \n Still Waiting for " + heroesToReact.Count + " other characters");
        if (heroesToReact.Count == 0)
        {
            currState = State.Resolve;
            StartCoroutine(ResolveActions());
        }
        foreach (KeyValuePair<Actor, List<IHitBit>> react in heroesToReact)
        {
            Debug.Log(react.Key.Name);
        }
    }

    public bool IsAwaitingReaction(int duelID)
    {
        return currState == State.Reaction
            && heroesToReact != null
            && heroesToReact.Keys.Any(actor => actor.DuelID.HasValue && (int)actor.DuelID == duelID);
    }

    public void PromptMirroredReaction(int reactorDuelID, List<SimpleAction> actions, int timerMs)
    {
        if (NetworkSession.Instance == null || NetworkSession.Instance.IsHost) return;
        Hero reactor = players.FirstOrDefault(hero => (int)hero.DuelID == reactorDuelID);
        if (reactor == null || actions == null) return;

        var hits = new List<IHitBit>();
        foreach (SimpleAction action in actions)
        foreach (IActionBit bit in action.Bits)
        {
            if (bit is SingleTargetHit single && ReferenceEquals(single.Target, reactor)) hits.Add(single);
            else if (bit is AOEHit aoe && aoe.Threatens(reactor)) hits.Add(aoe);
        }
        if (hits.Count == 0) return;
        reactor.PromptReaction(hits, actions);
        ConfigureLocalTurnController();
        PlayerController controller = playerControllers.FirstOrDefault(pc => ReferenceEquals(pc.AssignedCharacter, reactor));
        controller?.StartNetworkReactionCountdown(timerMs);
    }

    public void CompleteMirroredReaction(int reactorDuelID)
    {
        Hero reactor = players.FirstOrDefault(hero => (int)hero.DuelID == reactorDuelID);
        if (reactor != null && reactor.CurrState == PCState.Reacting) reactor.EndReactionDeclaration();
    }
    public int CurrResolveIndex => currIndex;
    private int currIndex;
    IEnumerator ResolveActions()
    {
        OnBeginResolve?.Invoke();
        
        resolveQueue = declaredActions.Cast<IResolvable>().ToList();
        eventQueue = resolveQueue;

        currIndex = 0;
        yield return new WaitForSeconds(0.5f);
        for (int i = 0; i < resolveQueue.Count; i++)
        {
            currIndex = i;
            IResolvable curr = resolveQueue.ElementAt(i);
            if (curr is ICharacterResolvable cr && !cr.ActionUser.canAct)
            {
                continue;
            }
            OnResolvable?.Invoke(curr);
            if (curr is SimpleAction sa)
            {
                sa.ActionUser.HandleBeforeAction(sa);
            }

            yield return StartCoroutine(curr.ResolveCoroutine);

            if (i < resolveQueue.Count - 1)
            {
                IResolvable next = resolveQueue.ElementAt(i + 1);
                if (curr is Movement)
                {

                } else
                {
                
                }
            }
            else
            {
            }

            if (curr is SimpleAction currSimpleAction)
            {
                currSimpleAction.ActionUser.HandleAfterAction(currSimpleAction);
            }
            
            if (fillerTime != 0)
            {
                yield return new WaitForSeconds(fillerTime);
                fillerTime = 0;
            }
        }

        OnResolutionEnded?.Invoke(activeChar);
        yield return new WaitForSeconds(0.5f);
        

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
    public void InsertActionAt(IResolvable a, int index)
    {
        if (currState == State.Resolve)
        {
            resolveQueue.Insert(index, a);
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

    public void RemoveCharacterFromPlay(Actor c)
    {
        bool b = ExhaustQueue.Remove(c);
        if (b) Debug.Log("Removed from EndRoundQueue" + c);
        if (c is Hero hero) activeActors.Remove(hero);
        round.RemoveCharacterTurnFromRound(c);
        BroadcastTurnOrder();

        int winningTeam;
        bool endBattle = EvaluateWinCondition(out winningTeam);
        if (endBattle)
        {
            DeclareWin(winningTeam);
        } 
        else
        {
            if (activeChar == c)
            {
                c.ghost.SetGhostActive(false);
                StartNextTurn();
            }
        }
        
    }

    private void DeclareWin(int winningTeam)
    {
        Debug.Log("Game Over");
        currState = State.Over;
        OnDeclareWin?.Invoke(winningTeam);
    }

    //This is the queue that stores the list of characters that should exhaust this turn. The queue is dumped at the end of every turn.
    private List<Actor> ExhaustQueue = new List<Actor>();
    public void ExhaustPlayer(Actor c)
    {
        OnActionOrderChanged?.Invoke(null);
        c.Exhaust();
        Debug.Log(c.Name + " has exhausted");
        ExhaustQueue.Add(c);
    }
    private float fillerTime;
    public void AddFillerTime(float t)
    {
        fillerTime = t;
    }

    public void ExhaustPlayerImmediate(Actor c)
    {
        c.Exhaust();
        round.Exhaust(c);
        BroadcastTurnOrder();
    }
    public Hero[] PlayerArray()
    {
        return players;
    }

    public List<Hero> ActiveActorsList()
    {
        return activeActors;
    }

    private bool EvaluateWinCondition(out int winningTeam)
    {
        bool[] isTeamOfThisIDHasAliveMember = new bool[2]; 
        winningTeam = -1;

        foreach (Hero p in players)
        {
            if (!p.IsDead)
            {
                isTeamOfThisIDHasAliveMember[p.TeamID] = true;
            }
        }

        if (isTeamOfThisIDHasAliveMember[0] == false)
        {
            winningTeam = 1;
            return true;
        }
        else if (isTeamOfThisIDHasAliveMember[1] == false)
        {
            winningTeam = 0;
            return true;
        }
        return false;    
    }

    private Coroutine TimePulseCor;
    public void TimePulse(float effect = 0.05f, float dur = 0.5f, float startUp = 0.0f)
    {
        if (TimePulseCor != null)
        {
            StopCoroutine(TimePulseCor);
        }
        TimePulseCor = StartCoroutine(TimePulseCoroutine(effect, dur, startUp));
    }

    private IEnumerator TimePulseCoroutine(float effect, float dur, float startUp) {

        yield return new WaitForSeconds(startUp);
        Time.timeScale = effect;
        yield return new WaitForSecondsRealtime(dur);
        Time.timeScale = 1f;
        TimePulseCor = null;
    }
    
    
    //==================================================
    // Adding actions during resolution
    //==================================================
    public void AddRoundEndResolvable(IResolvable r)
    {
        roundEndEventQueue.Add(r);
    }
    public void AddRoundStartResolvable(IResolvable r)
    {
        roundStartEventQueue.Add(r);
    }
    public void AddTurnStartResolvable(IResolvable r)
    {
        turnStartEventQueue.Add(r);
    }
    public void AddTurnEndResolvable(IResolvable r)
    {
        turnEndEventQueue.Add(r);
    }


    //==================================================
    // Turn End
    //==================================================
    private void EndCurrentTurn()
    {
        activeChar.EndTurn();
        round.Requeue();
        foreach (Actor c in ExhaustQueue)
        {
            round.Exhaust(c);
        }
        ExhaustQueue = new List<Actor>(); 
        OnActionOrderChanged?.Invoke(null);

        StartCoroutine(ResolveTurnEnd());
    }
    private IEnumerator ResolveTurnEnd()
    {
        yield return StartCoroutine(ResolveQueue(turnEndEventQueue));
        if (round.isOver())
        {
            Debug.Log("Round " + RoundNumber + " is over");
            EndCurrentRound();
        }
        else
        {
            StartNextTurn();
            if (NetworkSession.Instance != null
                && NetworkSession.Instance.IsHost
                && NetworkSession.Instance.IsConnected
                && activeChar != null)
            {
                NetworkSession.Instance.BroadcastTurnAdvanced((int)activeChar.DuelID);
            }
        }
    }

    public void AdvanceMirroredTurn(int expectedNextDuelID)
    {
        if (NetworkSession.Instance == null || NetworkSession.Instance.IsHost) return;
        if (activeChar == null) return;

        activeChar.EndTurn();
        round.Requeue();
        ExhaustQueue = new List<Actor>();
        OnActionOrderChanged?.Invoke(null);
        StartNextTurn();

        if (activeChar == null || (int)activeChar.DuelID != expectedNextDuelID)
        {
            Debug.LogError($"Turn queue desync: host advanced to {expectedNextDuelID}, guest advanced to {(activeChar == null ? -1 : (int)activeChar.DuelID)}");
        }
    }

    private void StartNextTurn()
    {
        if (currState == State.Over) return;
        
        TurnEvent t = round.Pop();
        if (t is CharacterTurn)
        {
            activeChar = ((CharacterTurn)t).character;
            Debug.Log("Active: " + activeChar.Name);
            activeChar.StartTurn();
        }
        else 
        { 
            activeChar = null; 
        }
        OnActionOrderChanged?.Invoke(null);
        StartCoroutine(ResolveTurnStart(t));
    }
    private IEnumerator ResolveTurnStart(TurnEvent t)
    {
        OnTurnStarted?.Invoke(activeChar);
        yield return StartCoroutine(ResolveQueue(turnStartEventQueue));
        ConfigureLocalTurnController();
        t.Execute();
        OnTurnPrompted?.Invoke(activeChar);
        currState = State.Turn; 
    }

    private void ConfigureLocalTurnController()
    {
        CameraWrapper outgoingCamera = null;
        for (int i = 0; i < playerControllers.Length; i++)
        {
            CameraWrapper candidate = playerControllers[i].PlayerCamera;
            if (candidate != null && candidate.gameObject.activeSelf)
            {
                outgoingCamera = candidate;
                break;
            }
        }

        for (int i = 0; i < playerControllers.Length; i++)
        {
            bool isActive = players[i] == activeChar;
            if (NetworkSession.Instance != null && NetworkSession.Instance.IsConnected)
                isActive &= NetworkSession.Instance.IsLocalCharacter((int)players[i].DuelID);

            CameraWrapper incomingCamera = playerControllers[i].PlayerCamera;
            if (isActive
                && outgoingCamera != null
                && incomingCamera != null
                && incomingCamera != outgoingCamera)
            {
                incomingCamera.transform.SetPositionAndRotation(
                    outgoingCamera.transform.position,
                    outgoingCamera.transform.rotation);
            }

            playerControllers[i].SetEnabledDebug(isActive);
        }
    }
    
    //==================================================
    // Round End
    //==================================================
    private void EndCurrentRound()
    {
        OnRoundEnd?.Invoke();
        currState = State.InBetweenTurns;
        StartCoroutine(ResolveRoundEnd());
    }
    private void StartNextRound()
    {
        if (currState == State.Over) return;

        RoundNumber++;
        Debug.Log("Round " + RoundNumber + " begins");
        round = new Round(round.NextRoundInitalOrder());
        foreach (Actor c in round.GetCharacters())
        {
            c.StartRound(RoundNumber);
        }
        OnRoundStart?.Invoke(round);
        BroadcastTurnOrder();
        ExhaustQueue = new List<Actor>();
        
    }

    IEnumerator ResolveRoundEnd()
    {
        yield return new WaitForSeconds(2f);
        yield return StartCoroutine(ResolveQueue(roundEndEventQueue));
        StartNextRound();
        yield return StartCoroutine(ResolveQueue(roundStartEventQueue));
        OnResolutionEnded?.Invoke(null);
        StartNextTurn();
    }

    IEnumerator ResolveQueue(List<IResolvable> r)
    {
        resolveQueue = r;
        for (int i = 0; i < resolveQueue.Count; i++)
        {
            currIndex = i;
            IResolvable resolvable = resolveQueue[i];
            OnResolvable?.Invoke(resolvable);
            yield return StartCoroutine(resolvable.ResolveCoroutine);
        }
        r.Clear();
    }


    //==================================================
    // Turn Events (May be Deprecated Soon)
    //==================================================
    public void DispatchCoroutine(IEnumerator coroutine)
    {
        StartCoroutine(coroutine);
        // events.Enqueue(coroutine);
        // StartCoroutine(RunEvents());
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

    //==================================================
    // Turn Manipulation
    //==================================================
    public void Rally(Actor player)
    {
        round.Rally(player);
        Debug.Log("RALLY");
        OnActionOrderChanged?.Invoke(null);
        BroadcastTurnOrder();
    }

    public void Advance(Actor player, int positions)
    {
        round.Advance(player, positions);
        OnActionOrderChanged?.Invoke(null);
        BroadcastTurnOrder();
    }   

    public void Delay(Actor player, int positions)
    {
        round.Delay(player, positions);
        OnActionOrderChanged?.Invoke(null);
        BroadcastTurnOrder();
    }

    private void BroadcastTurnOrder()
    {
        if (NetworkSession.Instance == null || !NetworkSession.Instance.IsHost || round == null) return;
        NetworkSession.Instance.BroadcastTurnOrder(new NetTurnOrder
        {
            roundNumber = RoundNumber,
            currentDuelID = round.CurrentTurn is CharacterTurn current ? (int)current.character.DuelID : -1,
            queuedDuelIDs = round.QueuedActors().Select(actor => (int)actor.DuelID).ToArray(),
            nextRoundDuelIDs = round.NextRoundActors().Select(actor => (int)actor.DuelID).ToArray()
        });
    }

    public void ApplyMirroredTurnOrder(NetTurnOrder state)
    {
        if (state == null || round == null) return;
        Actor Find(int id) => id < 0 ? null : players.FirstOrDefault(hero => (int)hero.DuelID == id);
        RoundNumber = state.roundNumber;
        round.ApplyNetworkState(Find(state.currentDuelID),
            state.queuedDuelIDs.Select(Find).Where(actor => actor != null).ToArray(),
            state.nextRoundDuelIDs.Select(Find).Where(actor => actor != null).ToArray());
        OnActionOrderChanged?.Invoke(null);
    }

    //==================================================
    // Cosmetic/Visual Only
    //==================================================
    public void CharacterActionCountChange(Actor character, int acChange)
    {
        OnCharacterActionCountAffected?.Invoke(character, acChange);
    }
    public void CharacterTakesDamage(Actor character, int damage)
    {
        Debug.Log("Duel manager Damage called");
        OnCharacterTakeDamage?.Invoke(character, damage);
        //OnCharacterDamagePopUp?.Invoke(character, damage.ToString(), damage);
    }

    public void DamagePopUp(ITargetable targetable, string text, DamageNumberColor col = DamageNumberColor.Red)
    {
        OnCharacterSpecialDamagePopUp?.Invoke(targetable, text, col);
    }
    public void CharacterReceivesStatus(Actor character, Buff status)
    {
        Debug.Log("Duel manager Recieve Status called");
        OnCharacterReceiveStatus?.Invoke(character, status);
    }

    public void CharacterSpecialStatus(Actor character, string status)
    {
        Debug.Log("Duel manager Recieve Status called");
        OnCharacterSpecialStatus?.Invoke(character, status);
    }

    // Note: welcome/team-assignment + start-game broadcast are owned by Server.cs and
    // NetworkSession.cs. DuelManager only consumes those events via NetworkSession.OnMatchReady.
}
