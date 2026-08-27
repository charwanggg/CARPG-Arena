using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Unity.VisualScripting;
using UnityEngine;

public class DuelManager : MonoBehaviour
{
    private const float NetworkReactionTimeoutSeconds = 30f;
    private const float EndTurnFocusSeconds = 0.9f;
    private const float ReactionIntroFocusSeconds = 0.5f;
    private static DuelManager instance;
    public static DuelManager Instance
    {
        get
        {
            return instance;
        }
    }
    private void Awake()
    {
        if (instance == null)
        {
            instance = this;
        }
        else
        {
            Destroy(gameObject);
        }
    }
    [SerializeField] protected Hero heroPrefab;
    protected Hero[] Players;
    protected Actor[] Actors;
    public Controller[] controllers;
    public IReadOnlyList<Hero> Heroes => Players;
    public IReadOnlyList<Actor> TurnActors => Actors;
    [Header("Weapon Assignment")]
    [SerializeField] private List<GameObject> WeaponPrefabs = new List<GameObject>();
    [SerializeField] private List<GameObject> ForceWeaponList = new List<GameObject>();
    
    [SerializeField] protected int teamCount;
    [SerializeField] protected List<HuskData> HuskDatas;
    [SerializeField] private SkillManager skillManager;
    public LayerMask Targetable;
    public LayerMask Ground;
    public Actor CurrentActiveCharacter => activeChar;
    private Actor activeChar;
    public Round CurrentRound => round;
    protected Round round;
    private Dictionary<Actor, List<IHitBit>> actorsToReact;
    public int RoundNumber { get; private set; }
    public bool IsBattleOver => _isBattleOver;
    private bool _isBattleOver;
    private const float FpsUpdateInterval = 0.5f;
    private float fpsSampleElapsed;
    private int fpsSampleFrames;
    private string fpsText = "FPS: --";

    //Events
    public event System.Action<List<SimpleAction>> OnPlayerDeclareTurn;
    public event System.Action<List<SimpleAction>> OnPlayerDeclareReaction;
    public event System.Action<SpecialCameraEvent> OnSpecialCameraEvent;
    public event System.Action<IResolvable> OnResolvablePrepared;
    public event System.Action<IResolvable> OnResolvableStart;
    public event System.Action<IResolvable> OnResolvableEnd;
    public event System.Action<Actor> OnEndResolution;
    public event System.Action<TurnEvent> OnActionOrderChanged;
    public event System.Action<Actor> OnTurnStarted;
    public event System.Action<Actor> OnTurnPrompted;
    public event System.Action OnRoundEnd;
    public event System.Action OnBeginResolve;
    public event System.Action<Round> OnRoundStart;

    //Pop Up Events
    public event System.Action<Actor, int> OnCharacterTakeDamage; //character, damage taken
    public event System.Action<ITargetable, string, DamageFeedbackType> OnCharacterSpecialDamageFeedback;
    public event System.Action<Actor, Buff> OnCharacterReceiveStatus;
    public event System.Action<Actor, string> OnCharacterSpecialStatus;
    public event System.Action<Actor, int> OnCharacterActionCountAffected;
    public event System.Action<Actor> OnCharacterStanceBreak;
    public event System.Action<int> OnDeclareWin;
    public enum State
    {
        Turn,
        ReactionIntro,
        Reaction,
        Resolve,
        TurnIntro,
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
    
    protected List<Actor> activeActors;

    void Start()
    {
        OnStart();
    }

    public virtual void OnStart()
    {
        Players = new Hero[4];

        for (int i = 0; i < 4; i++) {
            Players[i] = Instantiate(heroPrefab);
            Players[i].AssignDuelID(i);
            // Network ownership uses contiguous DuelID pairs:
            // host/team 0 = 0,1; guest/team 1 = 2,3.
            Players[i].AssignTeamID(i / 2);
            Players[i].AssignHuskData(HuskDatas[i]);
        }

        Actors = Players.Cast<Actor>().ToArray();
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

    protected bool TryChooseWeaponPrefabs(out int[] prefabIDs)
    {
        prefabIDs = null;
        int weaponCount = Players.Sum(hero => hero.HandSize + hero.BagSize);
        if (WeaponPrefabs == null || WeaponPrefabs.Count == 0)
        {
            Debug.LogError("DuelManager requires at least one weapon prefab.", this);
            return false;
        }
        if (WeaponPrefabs.Any(prefab => prefab == null))
        {
            Debug.LogError("WeaponPrefabs contains a null entry.", this);
            return false;
        }

        List<GameObject> weaponCatalog = BuildWeaponCatalog();
        List<int> selectedPrefabIDs = new List<int>(weaponCount);
        foreach (GameObject forcedPrefab in ForceWeaponList)
        {
            if (forcedPrefab == null)
            {
                Debug.LogError("ForceWeaponList contains a null entry.", this);
                return false;
            }
            selectedPrefabIDs.Add(weaponCatalog.IndexOf(forcedPrefab));
        }

        if (selectedPrefabIDs.Count > weaponCount)
        {
            Debug.LogError($"ForceWeaponList has {selectedPrefabIDs.Count} entries, but the heroes only have {weaponCount} inventory slots.", this);
            return false;
        }

        while (selectedPrefabIDs.Count < weaponCount)
        {
            selectedPrefabIDs.Add(Random.Range(0, WeaponPrefabs.Count));
        }

        for (int i = selectedPrefabIDs.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            (selectedPrefabIDs[i], selectedPrefabIDs[j]) = (selectedPrefabIDs[j], selectedPrefabIDs[i]);
        }

        prefabIDs = selectedPrefabIDs.ToArray();
        return true;
    }

    private List<GameObject> BuildWeaponCatalog()
    {
        List<GameObject> catalog = new List<GameObject>(WeaponPrefabs);
        foreach (GameObject forcedPrefab in ForceWeaponList)
        {
            if (forcedPrefab != null && !catalog.Contains(forcedPrefab)) catalog.Add(forcedPrefab);
        }
        return catalog;
    }

    protected int[][] InstantiateWeaponsAndCaptureSkillIDs(int[] prefabIDs)
    {
        int[][] skillIDs = new int[prefabIDs.Length][];
        List<GameObject> weaponCatalog = BuildWeaponCatalog();
        int weaponIndex = 0;
        for (int i = 0; i < Players.Length; i++)
        {
            List<IWeapon> weapons = new List<IWeapon>();
            int inventorySize = Players[i].HandSize + Players[i].BagSize;
            for (int j = 0; j < inventorySize; j++)
            {
                GameObject weaponObject = Instantiate(weaponCatalog[prefabIDs[weaponIndex]]);
                IWeapon weapon = weaponObject.GetComponent<IWeapon>();
                weapon.AssignPlayer(Players[i]);
                weaponObject.SetActive(false);
                skillIDs[weaponIndex] = skillManager.GiveWeaponSkillsAndCaptureIDs(weaponObject).ToArray();
                weapons.Add(weapon);
                weaponIndex++;
            }
            Players[i].InitializeInventory(weapons);
        }
        return skillIDs;
    }

    protected void OnSkillLoadoutReceived(NetMessage nm)
    {
        NetUtility.UnsubscribeOnClient(OpCode.SKILL_LOADOUT, OnSkillLoadoutReceived);
        NetworkSession.Instance?.TryConsumePendingSkillLoadout(out _);
        NetSkillLoadout loadout = (NetSkillLoadout)nm;
        ApplyBroadcastLoadout(loadout);
        CompleteMatchInit();
    }

    protected void ApplyBroadcastLoadout(NetSkillLoadout loadout)
    {
        // Instantiate the host-selected prefabs, apply skills, and initialize inventories.
        List<GameObject> weaponCatalog = BuildWeaponCatalog();
        int weaponIndex = 0;
        for (int i = 0; i < Players.Length; i++)
        {
            List<IWeapon> weapons = new List<IWeapon>();
            int inventorySize = Players[i].HandSize + Players[i].BagSize;
            for (int j = 0; j < inventorySize; j++)
            {
                int prefabID = loadout.weaponOrder[weaponIndex];
                GameObject weaponObject = Instantiate(weaponCatalog[prefabID]);
                IWeapon weapon = weaponObject.GetComponent<IWeapon>();
                weapon.AssignPlayer(Players[i]);
                weaponObject.SetActive(false);
                if (weaponIndex < loadout.skillIDsPerWeapon.Length && loadout.skillIDsPerWeapon[weaponIndex] != null)
                {
                    skillManager.ApplySkillIDs(weapon, loadout.skillIDsPerWeapon[weaponIndex]);
                }
                weapons.Add(weapon);
                weaponIndex++;
            }
            Players[i].InitializeInventory(weapons);
        }
    }

    protected Controller[] FindControllers(IEnumerable<Actor> actors)
    {
        return actors
            .Where(actor => actor != null)
            .SelectMany(actor => actor.GetComponentsInChildren<MonoBehaviour>(true).OfType<Controller>())
            .Distinct()
            .ToArray();
    }

    protected virtual void CompleteMatchInit()
    {
        BattleField.Instance.CalibrateBattleField();
        Actors[0].Spawn(new Vector2Int(-1, -1));
        Actors[2].Spawn(new Vector2Int(1, -2));

        Actors[1].Spawn(new Vector2Int(-1, 2));
        Actors[3].Spawn(new Vector2Int(1, 1));

        foreach (Actor actor in Actors)
        {
            actor.FaceClosestEnemyInstant();
            actor.StartRound(1);
        }

        foreach (Controller controller in controllers)
        {
            controller.InitializeController();
        }
        foreach (PlayerController playerController in controllers.OfType<PlayerController>())
        {
            playerController.SetEnabledDebug(false);
        }

        StartNextTurn();
        ConfigureLocalTurnController();
        RoundNumber = 1;
    }

    void Update()
    {
        fpsSampleElapsed += Time.unscaledDeltaTime;
        fpsSampleFrames++;
        if (fpsSampleElapsed >= FpsUpdateInterval)
        {
            fpsText = $"FPS: {Mathf.RoundToInt(fpsSampleFrames / fpsSampleElapsed)}";
            fpsSampleElapsed = 0f;
            fpsSampleFrames = 0;
        }

        // Character switching is an offline debug convenience. Never let it
        // bypass network ownership and activate another player's controller.
        if (NetworkSession.Instance != null && NetworkSession.Instance.IsConnected)
            return;

    }

    private void OnGUI()
    {
        GUI.Label(new Rect(10f, 10f, 100f, 20f), fpsText);
    }

    public void ToggleControllerTo(int i)
    {
        if (i < 0 || i >= Players.Length) return;

        Hero selectedPlayer = Players[i];
        foreach (PlayerController playerController in controllers.OfType<PlayerController>())
        {
            playerController.SetEnabledDebug(playerController.AssignedCharacter == selectedPlayer);
        }
    }

    public void LockInTurn(List<SimpleAction> actions, List<GhostState> ghostStates, int declaredCharID) //replace with encrypted Token?
    {
        if (declaredCharID == activeChar.DuelID && currState == State.Turn)
        {
            Debug.Log(activeChar.Name + " declared their turn!");
            declaredActions = actions;
            _declaredActionGhostStates = ghostStates;

            actorsToReact = new Dictionary<Actor, List<IHitBit>>();
            foreach (SimpleAction a in declaredActions)
            {
                foreach (IActionBit bit in a.Bits)
                {
                    if (bit is IHitBit)
                    {
                        IHitBit hbit = (IHitBit)bit;
                        List<IHitBit> toReact;
                        if (hbit is SingleTargetHit && ((SingleTargetHit)hbit).Target is Actor c) {
                            if (actorsToReact.TryGetValue(c, out toReact))
                            {
                                toReact.Add(hbit);
                            }
                            else 
                            {
                                actorsToReact.Add(c, new List<IHitBit> { hbit });
                            }
                        }

                        if (hbit is AOEHit aoeHit)
                        {
                            List<ITargetable> threatened = aoeHit.GetAllThreatenedTargets();
                            foreach (Actor actor in Actors)
                            {
                                if (actor.TeamID == activeChar.TeamID) continue;
                                // if (!threatened.Contains(actor)) continue;
                                if (actorsToReact.TryGetValue(actor, out toReact))
                                {
                                    toReact.Add(hbit);
                                }
                                else 
                                {
                                    actorsToReact.Add(actor, new List<IHitBit> { hbit });
                                }
                            }
                        }
                    }
                }
            }
            actorsToReact.Remove(activeChar);
            List<Actor> toRemove = new List<Actor>();
            foreach (KeyValuePair<Actor, List<IHitBit>> kv in actorsToReact)
            {
                Actor actor = kv.Key;
                if (!actor.canReact || actor.Exhausted || actor.IsDead)
                {
                    toRemove.Add(actor);
                }
            }

            foreach (Actor actor in toRemove)
            {
                actorsToReact.Remove(actor);
            }
            currState = State.TurnIntro;
            StartCoroutine(BeginEndTurnPhase());
        }
    }

    private IEnumerator BeginEndTurnPhase()
    {
        // PlayEndTurnShot(CurrentActiveCharacter);
        // yield return new WaitForSecondsRealtime(EndTurnFocusSeconds);

        if (currState != State.TurnIntro || actorsToReact == null) yield break;

        if (actorsToReact.Count == 0)
        {
            currState = State.Resolve;
            StartCoroutine(ResolveActions());
            yield break;
        }

        currState = State.ReactionIntro;

        int[] reactorDuelIDs = actorsToReact.Keys
            .Where(actor => actor.DuelID.HasValue)
            .Select(actor => (int)actor.DuelID)
            .ToArray();

        if (NetworkSession.Instance != null && NetworkSession.Instance.IsHost && NetworkSession.Instance.IsConnected)
        {
            NetworkSession.Instance.BroadcastReactionIntro(
                reactorDuelIDs,
                Mathf.RoundToInt(ReactionIntroFocusSeconds * 1000f));
        }

        StartCoroutine(BeginReactionPhase());
    }

    private IEnumerator BeginReactionPhase()
    {
        yield return StartCoroutine(PlayReactionIntroPresentation(
            actorsToReact.Keys.ToArray(),
            ReactionIntroFocusSeconds));

        if (currState != State.ReactionIntro || actorsToReact == null) yield break;

        currState = State.Reaction;
        foreach (KeyValuePair<Actor, List<IHitBit>> kv in actorsToReact)
        {
            Actor actor = kv.Key;
            actor.PromptReaction(kv.Value, declaredActions);

            if (NetworkSession.Instance != null
                && NetworkSession.Instance.IsHost
                && NetworkSession.Instance.IsConnected
                && actor.DuelID.HasValue)
            {
                NetworkSession.Instance.BroadcastReactionPrompt(
                    (int)actor.DuelID,
                    Mathf.RoundToInt(NetworkReactionTimeoutSeconds * 1000f));
            }
        }

        if (NetworkSession.Instance != null && NetworkSession.Instance.IsHost && NetworkSession.Instance.IsConnected)
        {
            StartCoroutine(NetworkReactionTimeout());
        }
    }

    private void PlayEndTurnShot(Actor turnActor)
    {
        if (turnActor == null) return;

        OnSpecialCameraEvent?.Invoke(new SpecialCameraEvent
        {
            LocationsToFocus = new List<Vector3>
            {
                turnActor.ObjectTransform.position
            },
            timeBeforeZoomOut = -1f,
        });
    }

    public void PlayMirroredEndTurnShot(int turnActorDuelID)
    {
        Actor turnActor = Actors?.FirstOrDefault(actor =>
            actor != null && actor.DuelID.HasValue && (int)actor.DuelID == turnActorDuelID);
        PlayEndTurnShot(turnActor);
    }

    private IEnumerator PlayReactionIntroPresentation(
        IReadOnlyCollection<Actor> reactors,
        float reactorsFocusSeconds)
    {

        List<Vector3> reactorLocations = reactors?
            .Where(actor => actor != null)
            .Select(actor => actor.ObjectTransform.position)
            .ToList();

        reactorLocations.Add(CurrentActiveCharacter.ObjectTransform.position);

        if (reactorLocations != null && reactorLocations.Count > 0)
        {
            OnSpecialCameraEvent?.Invoke(new SpecialCameraEvent
            {
                LocationsToFocus = reactorLocations,
                timeBeforeZoomOut = -1f,
            });
        }

        yield return new WaitForSecondsRealtime(reactorsFocusSeconds);
    }

    public void PlayMirroredReactionIntro(
        IReadOnlyList<int> reactorDuelIDs,
        float reactorsFocusSeconds)
    {
        if (reactorDuelIDs == null || Actors == null) return;

        List<Actor> reactors = new List<Actor>();
        foreach (int duelID in reactorDuelIDs)
        {
            Actor reactor = Actors.FirstOrDefault(actor =>
                actor != null && actor.DuelID.HasValue && (int)actor.DuelID == duelID);
            if (reactor != null) reactors.Add(reactor);
        }

        if (reactors.Count > 0)
        {
            StartCoroutine(PlayReactionIntroPresentation(
                reactors,
                reactorsFocusSeconds));
        }
    }

    private IEnumerator NetworkReactionTimeout()
    {
        yield return new WaitForSecondsRealtime(NetworkReactionTimeoutSeconds);
        if (currState != State.Reaction || actorsToReact == null) yield break;

        foreach (Actor reactor in actorsToReact.Keys.ToList())
        {
            if (reactor is Hero hero) hero.EndReactionDeclaration();
            LockInReaction(reactor);
        }
    }
    public void LockInReaction(Actor c)
    {
        Debug.Log("Reactions locked in for " + c.Name);
        c.EndReactionDeclaration();
        actorsToReact.Remove(c);
        Debug.Log("No longer waiting for response from " + c.Name + ". \n Still Waiting for " + actorsToReact.Count + " other characters");
        if (actorsToReact.Count == 0)
        {
            currState = State.Resolve;
            StartCoroutine(ResolveActions());
        }
        foreach (KeyValuePair<Actor, List<IHitBit>> react in actorsToReact)
        {
            Debug.Log(react.Key.Name);
        }
    }
    public int CurrResolveIndex => currIndex;
    private int currIndex;
    IEnumerator ResolveActions()
    {
        OnBeginResolve?.Invoke();
        CurrentActiveCharacter.PrePerformActions(declaredActions);
        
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
            OnResolvablePrepared?.Invoke(curr);
            if (fillerTime > 0)
            {
                yield return new WaitForSeconds(fillerTime);
                fillerTime = 0;
            }
            if (curr is SimpleAction sa)
            {
                sa.ActionUser.HandleBeforeAction(sa);
            }

            OnResolvableStart?.Invoke(curr);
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
            OnResolvableEnd?.Invoke(curr);
            
            if (fillerTime != 0)
            {
                yield return new WaitForSeconds(fillerTime);
                fillerTime = 0;
            }
        }

        OnEndResolution?.Invoke(activeChar);
        yield return new WaitForSeconds(0.75f);
        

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
            var sorted = new List<Actor>(Actors);
            sorted.Sort((a, b) =>
            {
                int ai = a != null && a.DuelID.HasValue ? (int)a.DuelID : int.MaxValue;
                int bi = b != null && b.DuelID.HasValue ? (int)b.DuelID : int.MaxValue;
                return ai.CompareTo(bi);
            });

            foreach (Actor actor in sorted)
            {
                if (actor == null) { h = (h ^ -1L) * prime; continue; }
                h = (h ^ actor.HP) * prime;
                h = (h ^ actor.STM) * prime;
                h = (h ^ actor.Poise) * prime;
                h = (h ^ actor.ActionCount) * prime;
                h = (h ^ actor.BoardPosition.x) * prime;
                h = (h ^ actor.BoardPosition.y) * prime;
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
        activeActors.Remove(c);
        round.RemoveCharacterTurnFromRound(c);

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
    public float FillerTime => fillerTime;
    private float fillerTime;
    public void AddFillerTime(float t)
    {
        fillerTime = t;
    }

    public void ExhaustPlayerImmediate(Actor c)
    {
        c.Exhaust();
        round.Exhaust(c);
    }
    public Hero[] PlayerArray()
    {
        return Players;
    }

    public List<Actor> ActiveActorsList()
    {
        return activeActors;
    }

    private bool EvaluateWinCondition(out int winningTeam)
    {
        bool[] isTeamOfThisIDHasAliveMember = new bool[2]; 
        winningTeam = -1;

        foreach (Actor actor in activeActors)
        {
            if (!actor.IsDead)
            {
                isTeamOfThisIDHasAliveMember[actor.TeamID] = true;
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
            Time.timeScale = 1f;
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
        //ConfigureLocalTurnController();
        t.Execute();
        OnTurnPrompted?.Invoke(activeChar);
        currState = State.Turn; 
    }

    private void ConfigureLocalTurnController()
    {
        PlayerController[] humanControllers = controllers.OfType<PlayerController>().ToArray();
        CameraWrapper outgoingCamera = null;
        for (int i = 0; i < humanControllers.Length; i++)
        {
            CameraWrapper candidate = humanControllers[i].PlayerCamera;
            if (candidate != null && candidate.gameObject.activeSelf)
            {
                outgoingCamera = candidate;
                break;
            }
        }

        for (int i = 0; i < humanControllers.Length; i++)
        {
            PlayerController playerController = humanControllers[i];
            bool isActive = playerController.AssignedCharacter == activeChar;
            if (NetworkSession.Instance != null && NetworkSession.Instance.IsConnected)
                isActive &= playerController.AssignedCharacter.DuelID.HasValue
                    && NetworkSession.Instance.IsLocalCharacter((int)playerController.AssignedCharacter.DuelID);

            CameraWrapper incomingCamera = playerController.PlayerCamera;
            if (isActive
                && outgoingCamera != null
                && incomingCamera != null
                && incomingCamera != outgoingCamera)
            {
                incomingCamera.transform.SetPositionAndRotation(
                    outgoingCamera.transform.position,
                    outgoingCamera.transform.rotation);
            }

            playerController.SetEnabledDebug(isActive);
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
        ExhaustQueue = new List<Actor>();
        
    }

    IEnumerator ResolveRoundEnd()
    {
        yield return new WaitForSeconds(2f);
        yield return StartCoroutine(ResolveQueue(roundEndEventQueue));
        StartNextRound();
        yield return StartCoroutine(ResolveQueue(roundStartEventQueue));
        OnEndResolution?.Invoke(null);
        StartNextTurn();
    }

    IEnumerator ResolveQueue(List<IResolvable> r)
    {
        resolveQueue = r;
        for (int i = 0; i < resolveQueue.Count; i++)
        {
            currIndex = i;
            IResolvable resolvable = resolveQueue[i];
            OnResolvablePrepared?.Invoke(resolvable);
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

    //==================================================
    // Turn Manipulation
    //==================================================
    public void Rally(Actor player)
    {
        round.Rally(player);
        Debug.Log("RALLY");
        OnActionOrderChanged?.Invoke(null);
    }

    public void Advance(Actor player, int positions)
    {
        round.Advance(player, positions);
        OnActionOrderChanged?.Invoke(null);
    }   

    public void Delay(Actor player, int positions)
    {
        round.Delay(player, positions);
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

    public void ReportDamageFeedback(
        ITargetable targetable,
        string text,
        DamageFeedbackType type = DamageFeedbackType.Damage)
    {
        OnCharacterSpecialDamageFeedback?.Invoke(targetable, text, type);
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


public struct SpecialCameraEvent
{
    public List<Vector3> LocationsToFocus;
    public float timeBeforeZoomOut;
}
