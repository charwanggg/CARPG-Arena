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
    [SerializeField] private Hero heroPrefab;
    private Hero[] players;
    public PlayerController[] playerControllers;
    [Header("Weapon Assignment")]
    [SerializeField] private List<GameObject> WeaponPrefabs = new List<GameObject>();
    [SerializeField] private List<GameObject> ForceWeaponList = new List<GameObject>();
    public IReadOnlyList<Hero> Heroes => players;
    [SerializeField] private int teamCount;
    [SerializeField] private List<HuskData> HuskDatas;
    [SerializeField] private SkillManager skillManager;
    public LayerMask Targetable;
    public LayerMask Ground;
    public Actor CurrentActiveCharacter => activeChar;
    private Actor activeChar;
    public Round CurrentRound => round;
    private Round round;
    private Dictionary<Actor, List<IHitBit>> heroesToReact;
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

    private bool TryChooseWeaponPrefabs(out int[] prefabIDs)
    {
        prefabIDs = null;
        int weaponCount = players.Sum(hero => hero.HandSize + hero.BagSize);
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

    private int[][] InstantiateWeaponsAndCaptureSkillIDs(int[] prefabIDs)
    {
        int[][] skillIDs = new int[prefabIDs.Length][];
        List<GameObject> weaponCatalog = BuildWeaponCatalog();
        int weaponIndex = 0;
        for (int i = 0; i < 4; i++)
        {
            List<IWeapon> weapons = new List<IWeapon>();
            int inventorySize = players[i].HandSize + players[i].BagSize;
            for (int j = 0; j < inventorySize; j++)
            {
                GameObject weaponObject = Instantiate(weaponCatalog[prefabIDs[weaponIndex]]);
                IWeapon weapon = weaponObject.GetComponent<IWeapon>();
                weapon.AssignPlayer(players[i]);
                weaponObject.SetActive(false);
                skillIDs[weaponIndex] = skillManager.GiveWeaponSkillsAndCaptureIDs(weaponObject).ToArray();
                weapons.Add(weapon);
                weaponIndex++;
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
        // Instantiate the host-selected prefabs, apply skills, and initialize inventories.
        List<GameObject> weaponCatalog = BuildWeaponCatalog();
        int weaponIndex = 0;
        for (int i = 0; i < 4; i++)
        {
            List<IWeapon> weapons = new List<IWeapon>();
            int inventorySize = players[i].HandSize + players[i].BagSize;
            for (int j = 0; j < inventorySize; j++)
            {
                int prefabID = loadout.weaponOrder[weaponIndex];
                GameObject weaponObject = Instantiate(weaponCatalog[prefabID]);
                IWeapon weapon = weaponObject.GetComponent<IWeapon>();
                weapon.AssignPlayer(players[i]);
                weaponObject.SetActive(false);
                if (weaponIndex < loadout.skillIDsPerWeapon.Length && loadout.skillIDsPerWeapon[weaponIndex] != null)
                {
                    skillManager.ApplySkillIDs(weapon, loadout.skillIDsPerWeapon[weaponIndex]);
                }
                weapons.Add(weapon);
                weaponIndex++;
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
        for (int j = 0; j < PlayerArray().Length; j++) 
        {
            if (i != j) {
                playerControllers[j].SetEnabledDebug(false);
            } else {
                playerControllers[j].SetEnabledDebug(true);
            }
        }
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
                if (actor is not Hero || !actor.canReact || actor.Exhausted || actor.IsDead)
                {
                    toRemove.Add(actor);
                }
            }

            foreach (Actor actor in toRemove)
            {
                heroesToReact.Remove(actor);
            }
            currState = State.TurnIntro;
            StartCoroutine(BeginEndTurnPhase());
        }
    }

    private IEnumerator BeginEndTurnPhase()
    {
        PlayEndTurnShot(CurrentActiveCharacter);
        yield return new WaitForSecondsRealtime(EndTurnFocusSeconds);

        if (currState != State.TurnIntro || heroesToReact == null) yield break;

        if (heroesToReact.Count == 0)
        {
            currState = State.Resolve;
            StartCoroutine(ResolveActions());
            yield break;
        }

        currState = State.ReactionIntro;

        int[] reactorDuelIDs = heroesToReact.Keys
            .OfType<Hero>()
            .Select(hero => (int)hero.DuelID)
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
            heroesToReact.Keys.ToArray(),
            ReactionIntroFocusSeconds));

        if (currState != State.ReactionIntro || heroesToReact == null) yield break;

        currState = State.Reaction;
        foreach (KeyValuePair<Actor, List<IHitBit>> kv in heroesToReact)
        {
            Hero hero = (Hero)kv.Key;
            hero.PromptReaction(kv.Value, declaredActions);

            if (NetworkSession.Instance != null && NetworkSession.Instance.IsHost && NetworkSession.Instance.IsConnected)
            {
                NetworkSession.Instance.BroadcastReactionPrompt(
                    (int)hero.DuelID,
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
        Hero turnActor = players?.FirstOrDefault(hero =>
            hero != null && hero.DuelID.HasValue && (int)hero.DuelID == turnActorDuelID);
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

        if (reactorLocations != null && reactorLocations.Count > 0)
        {
            OnSpecialCameraEvent?.Invoke(new SpecialCameraEvent
            {
                LocationsToFocus = reactorLocations,
                timeBeforeZoomOut = 1f,
            });
        }

        yield return new WaitForSecondsRealtime(reactorsFocusSeconds);
    }

    public void PlayMirroredReactionIntro(
        IReadOnlyList<int> reactorDuelIDs,
        float reactorsFocusSeconds)
    {
        if (reactorDuelIDs == null || players == null) return;

        List<Actor> reactors = new List<Actor>();
        foreach (int duelID in reactorDuelIDs)
        {
            Hero reactor = players.FirstOrDefault(hero =>
                hero != null && hero.DuelID.HasValue && (int)hero.DuelID == duelID);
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
