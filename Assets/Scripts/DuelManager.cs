using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.SceneManagement;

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
    [SerializeField] protected bool OnePlayerController;
    [SerializeField] protected Hero heroPrefab;
    [SerializeField] protected PlayerController PlayerPrefab;
    [SerializeField] private BattleIntro battleIntro;
    [SerializeField] private bool skipBattleIntro;
    protected List<Hero> heroes;
    protected List<Actor> Actors;
    public List<Controller> controllers;
    public IReadOnlyList<Hero> Heroes => heroes;
    public IReadOnlyList<Actor> TurnActors => Actors;
    [SerializeField] protected List<SpawnPoint> spawnPoints;
    private List<Space>[] spawnPointsByTeam;
    [Header("Weapon Assignment")]
    [SerializeField] private WeaponRegistry weaponRegistry;
    [SerializeField] private List<GameObject> ForceWeaponList = new List<GameObject>();
    [Tooltip("Assign ForceWeaponList in order, starting with the first player-controlled HuskHero. Remaining slots use random weapons.")]
    [SerializeField] private bool AssignForcedWeaponsInOrder;
    [SerializeField] protected int teamCount;
    [SerializeField] protected List<PlayerInfo> PlayerInfos;
    [SerializeField] private SkillManager skillManager;
    protected int[] spawningWeaponOrder;
    protected int[][] spawningSkillIDs;
    protected int spawningWeaponIndex;
    protected virtual int AdditionalRandomWeaponSlots => 0;
    public LayerMask Targetable;
    public LayerMask Ground;
    

    //Turn Order
    public Actor CurrentActiveCharacter => activeChar;
    private Actor activeChar;
    public Round CurrentRound => round;
    protected Round round;
    private Dictionary<Actor, List<IHitBit>> actorsToReact;
    public int RoundNumber { get; private set; }
    public bool IsBattleOver => _isBattleOver;
    private bool _isBattleOver;

    //FPS Debug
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
    public event System.Action<Actor> OnCharacterPoiseHealed;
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

    protected void MakeSpawnPointsByTeam()
    {
        spawnPointsByTeam = new List<Space>[teamCount];
        for (int i = 0; i < teamCount; i++)
        {
            spawnPointsByTeam[i] = new List<Space>();
        }
        foreach (SpawnPoint sp in spawnPoints)
        {
            if (sp.teamID < 0 || sp.teamID >= spawnPointsByTeam.Length)
            {
                Debug.LogWarning($"Ignoring spawn point with invalid team ID {sp.teamID}.", this);
                continue;
            }
            if (sp.space == null)
            {
                Debug.LogWarning($"Ignoring null spawn point for team {sp.teamID}.", this);
                continue;
            }
            spawnPointsByTeam[sp.teamID].Add(sp.space);
        }
    }
    public virtual void OnStart()
    {
        MakeSpawnPointsByTeam();

        heroes = new List<Hero>();
        controllers = new List<Controller>();

        // Guests must wait for the host-selected loadout. Hosts and offline games
        // prepare it before hero creation so each hero receives its inventory in SpawnPlayer.
        bool isNetworkedGuest = NetworkSession.Instance != null
                                 && NetworkSession.Instance.IsConnected
                                 && !NetworkSession.Instance.IsHost;
        if (!isNetworkedGuest)
        {
            int heroCount = PlayerInfos.Sum(playerInfo => playerInfo.ControlledHuskDatas.Count);
            int weaponCount = heroCount * (heroPrefab.HandSize + heroPrefab.BagSize)
                              + AdditionalRandomWeaponSlots;
            if (!TryChooseWeaponPrefabs(weaponCount, out spawningWeaponOrder)) return;

            spawningSkillIDs = new int[spawningWeaponOrder.Length][];
            spawningWeaponIndex = 0;
        }

        Actors = CreateActors();
        Actors = MakeTurnOrder(Actors);

        activeActors = new List<Actor>(Actors);
        round = new Round(Actors.ToArray());

        // Branch on networking. Guest defers RNG-dependent init until it receives NetSkillLoadout.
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

        // Host broadcasts the resulting loadout so guest can apply it.
        if (NetworkSession.Instance != null && NetworkSession.Instance.IsHost && Server.Instance != null)
        {
            Server.Instance.Broadcast(new NetSkillLoadout
            {
                weaponOrder = spawningWeaponOrder,
                skillIDsPerWeapon = spawningSkillIDs
            });
        }

        CompleteMatchInit();
    }

    public void GoToNextScene(bool isVictory) {
        if (isVictory)
        {
            SceneManager.LoadScene("Reward");
        }
        else
        {
            Debug.Log("I would go back to a main menu... IF THERE WAS ONE!");
        }
    }

    protected virtual List<Actor> CreateActors()
    {
        foreach (PlayerInfo playerInfo in PlayerInfos)
        {
            SpawnPlayer(playerInfo);
        }

        return heroes.Cast<Actor>().ToList();
    }

    protected List<Actor> MakeTurnOrder(List<Actor> actors)
    {
        Queue<Actor>[] teams = new Queue<Actor>[teamCount];
        for (int i = 0; i < teamCount; i++)
        {
            teams[i] = new Queue<Actor>();
        }
        foreach (Actor actor in actors)
        {
            teams[actor.TeamID].Enqueue(actor);
        }

        var result = new List<Actor>(Actors.Count);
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
        return result;
    }

    protected void SpawnPlayer(PlayerInfo pf)
    {
        PlayerController pc = Instantiate(PlayerPrefab);
        List<Hero> thisPCsHeroes = new List<Hero>();
        foreach (ActorData hd in pf.ControlledHuskDatas) {
            Hero hero = Instantiate(heroPrefab);
            hero.AssignDuelID(GetNextDuelID());
            hero.AssignTeamID(pf.TeamID);
            hero.AssignActorData(hd);
            if (spawningWeaponOrder != null)
            {
                GiveWeaponsAndSkills(
                    hero,
                    spawningWeaponOrder,
                    spawningSkillIDs,
                    ref spawningWeaponIndex);
            }
            thisPCsHeroes.Add(hero);
            heroes.Add(hero);
        }

        pc.SetHeroes(thisPCsHeroes);

        controllers.Add(pc);
    }

    private int currDuelID = -1;
    protected int GetNextDuelID()
    {
        currDuelID++;
        return currDuelID;
    }
    protected virtual bool TryChooseWeaponPrefabs(int weaponCount, out int[] prefabIDs)
    {
        prefabIDs = null;
        WeaponRegistry registry = weaponRegistry != null
            ? weaponRegistry
            : GeneralInfoManager.Instance?.WeaponRegistry;
        if (registry == null || registry.Prefabs == null || registry.Prefabs.Count == 0)
        {
            Debug.LogError("DuelManager requires a WeaponRegistry with at least one weapon prefab.", this);
            return false;
        }
        if (registry.Prefabs.Any(prefab => prefab == null))
        {
            Debug.LogError("WeaponRegistry contains a null weapon prefab.", this);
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
            selectedPrefabIDs.Add(Random.Range(0, registry.Prefabs.Count));
        }

        if (!AssignForcedWeaponsInOrder)
        {
            for (int i = selectedPrefabIDs.Count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                (selectedPrefabIDs[i], selectedPrefabIDs[j]) = (selectedPrefabIDs[j], selectedPrefabIDs[i]);
            }
        }

        prefabIDs = selectedPrefabIDs.ToArray();
        return true;
    }

    protected virtual List<GameObject> BuildWeaponCatalog()
    {
        WeaponRegistry registry = weaponRegistry != null
            ? weaponRegistry
            : GeneralInfoManager.Instance?.WeaponRegistry;
        List<GameObject> catalog = registry.Prefabs.Select(prefab => prefab.gameObject).ToList();
        foreach (GameObject forcedPrefab in ForceWeaponList)
        {
            if (forcedPrefab != null && !catalog.Contains(forcedPrefab)) catalog.Add(forcedPrefab);
        }
        return catalog;
    }

    protected int[][] InstantiateWeaponsAndCaptureSkillIDs(int[] prefabIDs)
    {
        int[][] skillIDs = new int[prefabIDs.Length][];
        int weaponIndex = 0;
        for (int i = 0; i < heroes.Count; i++)
        {
            GiveWeaponsAndSkills(heroes[i], prefabIDs, skillIDs, ref weaponIndex);
        }
        return skillIDs;
    }

    protected void GiveWeaponsAndSkills(
        Hero hero,
        IReadOnlyList<int> prefabIDs,
        int[][] skillIDs,
        ref int weaponIndex)
    {
        List<GameObject> weaponCatalog = BuildWeaponCatalog();
        List<IWeapon> weapons = new List<IWeapon>();
        int inventorySize = hero.HandSize + hero.BagSize;

        for (int i = 0; i < inventorySize; i++)
        {
            GameObject weaponObject = Instantiate(weaponCatalog[prefabIDs[weaponIndex]]);
            IWeapon weapon = weaponObject.GetComponent<IWeapon>();
            weapon.AssignPlayer(hero);
            weaponObject.SetActive(false);
            skillIDs[weaponIndex] = skillManager.GiveWeaponSkillsAndCaptureIDs(weaponObject).ToArray();
            weapons.Add(weapon);
            weaponIndex++;
        }

        hero.InitializeInventory(weapons);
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
        List<Hero> loadoutHeroes = new List<Hero>(heroes);
        loadoutHeroes.AddRange(Actors.OfType<Hero>().Where(hero => !heroes.Contains(hero)));
        for (int i = 0; i < loadoutHeroes.Count; i++)
        {
            List<IWeapon> weapons = new List<IWeapon>();
            int inventorySize = loadoutHeroes[i].HandSize + loadoutHeroes[i].BagSize;
            for (int j = 0; j < inventorySize; j++)
            {
                int prefabID = loadout.weaponOrder[weaponIndex];
                GameObject weaponObject = Instantiate(weaponCatalog[prefabID]);
                IWeapon weapon = weaponObject.GetComponent<IWeapon>();
                weapon.AssignPlayer(loadoutHeroes[i]);
                weaponObject.SetActive(false);
                if (weaponIndex < loadout.skillIDsPerWeapon.Length && loadout.skillIDsPerWeapon[weaponIndex] != null)
                {
                    skillManager.ApplySkillIDs(weapon, loadout.skillIDsPerWeapon[weaponIndex]);
                }
                weapons.Add(weapon);
                weaponIndex++;
            }
            loadoutHeroes[i].InitializeInventory(weapons);
        }
    }

    protected virtual void CompleteMatchInit()
    {
        BattleField.Instance.CalibrateBattleField();

        List<SpawnEvent.Entry> spawns = SpawnActorsByTeam();

        if (Actors.Count == 0)
        {
            Debug.LogError("DuelManager could not start because no actors had valid spawn points.", this);
            return;
        }

        foreach (PlayerController playerController in controllers.OfType<PlayerController>())
        {
            playerController.SetEnabledDebug(false);
        }

        currState = State.InBetweenTurns;
        foreach (Controller controller in controllers)
        {
            controller.InitializeController();
        }
        StartCoroutine(BeginBattle(spawns));
    }

    private IEnumerator BeginBattle(List<SpawnEvent.Entry> spawns)
    {
        PlayerController startingPlayer = GetStartingPlayerController();
        if (!skipBattleIntro && battleIntro != null)
        {
            yield return battleIntro.PlayBattleIntro(keepCameraActive: true);
        }

        // Controllers and cameras are already initialized; show the camera for spawn events.
        if (startingPlayer != null)
        {
            startingPlayer.PlayerCamera.gameObject.SetActive(true);
        }
        if (battleIntro != null && battleIntro.cam != null)
        {
            battleIntro.cam.gameObject.SetActive(false);
        }

        int allyTeam = NetworkSession.Instance != null && NetworkSession.Instance.IsConnected
            ? NetworkSession.Instance.LocalTeam
            : startingPlayer != null ? startingPlayer.AssignedCharacter.TeamID
            : PlayerInfos.Count > 0 ? PlayerInfos[0].TeamID : Actors[0].TeamID;
        List<IResolvable> spawnEvents = new List<IResolvable>
        {
            new SpawnEvent(spawns.Where(entry => entry.Entity is Actor actor && actor.TeamID != allyTeam)),
            new SpawnEvent(spawns.Where(entry => entry.Entity is Actor actor && actor.TeamID == allyTeam)),
        };
        yield return ResolveQueue(spawnEvents);

        // Show the initialized HUD; input remains disabled until the first turn.
        if (startingPlayer != null)
        {
            startingPlayer.SetViewEnabled(true);
        }
        
        RoundNumber = 1;
        foreach (Actor actor in Actors)
        {
            actor.StartRound(RoundNumber);
        }
        

        if (roundStartEventQueue.Count > 0)
        {
            yield return ResolveQueue(roundStartEventQueue);
        }
        
        OnRoundStart?.Invoke(round);

        StartNextTurn();
        ConfigureLocalTurnController();
    }

    private PlayerController GetStartingPlayerController()
    {
        bool isNetworked = NetworkSession.Instance != null && NetworkSession.Instance.IsConnected;
        return controllers.OfType<PlayerController>()
            .Where(pc => pc.AssignedCharacter != null && Actors.Contains(pc.AssignedCharacter)
                && pc.PlayerCamera != null && pc.PlayerCamera.main != null
                && (!isNetworked || (pc.AssignedCharacter.DuelID.HasValue
                    && NetworkSession.Instance.IsLocalCharacter((int)pc.AssignedCharacter.DuelID))))
            .OrderBy(pc => Actors.IndexOf(pc.AssignedCharacter))
            .FirstOrDefault();
    }

    private List<SpawnEvent.Entry> SpawnActorsByTeam()
    {
        int[] nextSpawnIndexByTeam = new int[teamCount];
        List<Actor> preparedActors = new List<Actor>(Actors.Count);
        List<SpawnEvent.Entry> spawns = new List<SpawnEvent.Entry>(Actors.Count);

        foreach (Actor actor in Actors)
        {
            int teamID = actor.TeamID;
            bool hasTeamSpawnList = teamID >= 0 && teamID < spawnPointsByTeam.Length;
            int spawnIndex = hasTeamSpawnList ? nextSpawnIndexByTeam[teamID] : 0;
            bool hasSpawnPoint = hasTeamSpawnList
                                 && spawnIndex < spawnPointsByTeam[teamID].Count;

            if (!hasSpawnPoint)
            {
                Debug.LogWarning(
                    $"No spawn point is available for actor {actor.name} on team {teamID}. Destroying the actor.",
                    actor);
                RemoveActorControllers(actor);
                if (actor is Hero hero) heroes.Remove(hero);
                Destroy(actor.gameObject);
                continue;
            }

            Space spawnSpace = spawnPointsByTeam[teamID][spawnIndex];
            nextSpawnIndexByTeam[teamID]++;
            // Stage all positions so Spawn can face enemies at their intended locations.
            actor.ObjectTransform.position = BattleField.Instance.BoardToWorldSpace(spawnSpace.boardPosition);
            spawns.Add(new SpawnEvent.Entry(actor, spawnSpace.boardPosition));
            preparedActors.Add(actor);
        }

        Actors = preparedActors;
        activeActors = new List<Actor>(Actors);
        round = new Round(Actors.ToArray());

        foreach (SpawnEvent.Entry entry in spawns)
        {
            entry.Entity.Spawn(entry.BoardPosition);
            entry.Entity.ObjectTransform.gameObject.SetActive(false);
        }
        foreach (Actor actor in Actors)
        {
            actor.FaceClosestEnemyInstant();
        }
        return spawns;
    }

    private void RemoveActorControllers(Actor actor)
    {
        Destroy(actor.gameObject);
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

    public void ToggleControllerTo(int ind)
    {
        for (int i = 0; i < controllers.Count; i++)
        {
            if (controllers[i] is PlayerController pc) {
                pc.SetEnabledDebug(i == ind);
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

            actorsToReact = ReactionPlanning.CollectIncomingHits(
                declaredActions, activeChar, Actors);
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
        c.ObjectTransform.gameObject.SetActive(false);
        c.Die();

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
    public List<Hero> PlayerList()
    {
        return heroes;
    }

    public List<Actor> ActiveActorsList()
    {
        return activeActors;
    }

    private bool EvaluateWinCondition(out int winningTeam)
    {
        bool[] isTeamOfThisIDHasAliveMember = new bool[2]; 
        winningTeam = -1;

        foreach (Actor actor in Actors)
        {
            if (!actor.IsActuallyDead)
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
        yield return StartCoroutine(ResolveQueue(turnStartEventQueue, 0.5f));
        //ConfigureLocalTurnController();
        currState = State.Turn;
        OnTurnPrompted?.Invoke(activeChar);
        //yield return new WaitForSeconds(0.5f);
        t.Execute();
    }

    private void ConfigureLocalTurnController()
    {
        List<PlayerController> humanControllers = controllers.OfType<PlayerController>().ToList();
        CameraWrapper outgoingCamera = null;
        for (int i = 0; i < humanControllers.Count; i++)
        {
            CameraWrapper candidate = humanControllers[i].PlayerCamera;
            if (candidate != null && candidate.gameObject.activeSelf)
            {
                outgoingCamera = candidate;
                break;
            }
        }

        for (int i = 0; i < humanControllers.Count; i++)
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

        // Keep a local view when the opening turn belongs to an enemy or a remote player.
        if (!humanControllers.Any(pc => pc.PlayerCamera != null && pc.PlayerCamera.gameObject.activeSelf))
        {
            GetStartingPlayerController()?.SetViewEnabled(true);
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

        var poiseHeal = new RoundStartPoiseHealResolvable(round.GetCharacters());
        if (poiseHeal.HasHealingActors)
            AddRoundStartResolvable(poiseHeal);

        foreach (Actor c in round.GetCharacters())
        {
            c.StartRound(RoundNumber);
        }
        OnRoundStart?.Invoke(round);
        
        ExhaustQueue = new List<Actor>();
    }

    IEnumerator ResolveRoundEnd()
    {
        yield return StartCoroutine(ResolveQueue(roundEndEventQueue));
        StartNextRound();
        yield return StartCoroutine(ResolveQueue(roundStartEventQueue));
        OnEndResolution?.Invoke(null);
        StartNextTurn();
    }

    IEnumerator ResolveQueue(List<IResolvable> r, float waitTime = 0f)
    {
        resolveQueue = r;
        if (resolveQueue.Count == 0)
        {
            yield return new WaitForSeconds(waitTime);
        }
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
    public void CharacterPoiseHealed(Actor character)
    {
        OnCharacterPoiseHealed?.Invoke(character);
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

public class RoundStartPoiseHealResolvable : IResolvable, SpecialCameraRule
{
    private readonly List<Actor> actors;

    public RoundStartPoiseHealResolvable(IEnumerable<Actor> roundActors)
    {
        actors = roundActors.Where(actor => actor != null && !actor.IsDead && !actor.IsStanceBroken).ToList();
    }

    private static bool WillHeal(Actor actor) =>
        actor != null && !actor.IsDead && !actor.IsStanceBroken &&
        (int)((actor.MaxPoise - actor.Poise) * 0.5f) > 0;

    public bool HasHealingActors => actors.Any(WillHeal);

    public List<Vector3> CriticalLocations => actors
        .Where(WillHeal)
        .Select(actor => BattleField.Instance.BoardToWorldSpace(actor.BoardPosition))
        .ToList();

    public IEnumerator ResolveCoroutine
    {
        get
        {
            yield return new WaitForSeconds(0.5f);
            foreach (Actor actor in actors)
            {
                if (actor != null && !actor.IsDead && !actor.IsStanceBroken)
                    actor.RoundStartPoiseHeal();
            }
            yield return new WaitForSeconds(1f);
        }
    }
}


public struct SpecialCameraEvent
{
    public List<Vector3> LocationsToFocus;
    public float timeBeforeZoomOut;
}


[System.Serializable]
public struct SpawnPoint
{
    public Space space;
    public int teamID;
}


[System.Serializable]

public struct PlayerInfo
{
    public List<ActorData> ControlledHuskDatas;
    public int TeamID;
}
