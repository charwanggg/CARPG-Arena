using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Unity.Networking.Transport;
using Unity.Networking.Transport.Relay;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Relay;
using Unity.Services.Relay.Models;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnitySceneManager = UnityEngine.SceneManagement.SceneManager;

// Gameplay-facing seam between DuelManager / Hero and the transport layer.
// Owns IsHost, LocalTeam, IsLocalCharacter, and the OnMatchReady event.
//
// DuelID/team convention (locked in plan):
//   team 0 = host = DuelIDs 0,1
//   team 1 = guest = DuelIDs 2,3
public class NetworkSession : MonoBehaviour
{
    private const string ArenaSceneName = "Arena v0.7";
    private const string LobbySceneName = "Networking stuff";
    private NetSkillLoadout pendingSkillLoadout;
    private bool relayHostWithoutLoopback;
    public static NetworkSession Instance { get; private set; }

    public bool IsHost { get; private set; }
    public int LocalTeam { get; private set; } = -1;
    public bool IsConnected { get; private set; }
    public bool MatchStarted { get; private set; }

    public event System.Action OnMatchReady;
    public event System.Action OnDisconnected;
    public event System.Action<int, int> OnReactionPrompt;

    [SerializeField] private Server server;
    [SerializeField] private Client client;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        if (server != null) server.ActivateAsSessionTransport();
        if (client != null) client.ActivateAsSessionTransport();
        PreserveTransport(server);
        PreserveTransport(client);
        DontDestroyOnLoad(gameObject);
    }

    private static void PreserveTransport(Component transport)
    {
        if (transport == null) return;
        DontDestroyOnLoad(transport.gameObject);
    }

    private void OnEnable()
    {
        if (server != null) server.connectionDropped += HandleTransportDropped;
        if (server != null) server.allPlayersWelcomed += HandleAllPlayersWelcomed;
        if (client != null) client.connectionDropped += HandleTransportDropped;
        NetUtility.SubscribeOnClient(OpCode.WELCOME, OnWelcomeOnClient);
        NetUtility.SubscribeOnClient(OpCode.START_GAME, OnStartGameOnClient);
        NetUtility.SubscribeOnClient(OpCode.TURN_LOCK, OnTurnLockOnClient);
        NetUtility.SubscribeOnServer(OpCode.TURN_LOCK, OnTurnLockOnServer);
        NetUtility.SubscribeOnClient(OpCode.REACTION_LOCK, OnReactionLockOnClient);
        NetUtility.SubscribeOnServer(OpCode.REACTION_LOCK, OnReactionLockOnServer);
        NetUtility.SubscribeOnClient(OpCode.STATE_DELTA, OnStateDeltaOnClient);
        NetUtility.SubscribeOnClient(OpCode.POSITION_DELTA, OnPositionDeltaOnClient);
        NetUtility.SubscribeOnClient(OpCode.BUFF_EVENT, OnBuffEventOnClient);
        NetUtility.SubscribeOnClient(OpCode.STATE_HASH, OnStateHashOnClient);
        NetUtility.SubscribeOnClient(OpCode.ANIMATION_TRIGGER, OnAnimationTriggerOnClient);
        NetUtility.SubscribeOnClient(OpCode.REACTION_PROMPT_V1, OnReactionPromptOnClient);
        NetUtility.SubscribeOnClient(OpCode.REACTION_INTRO, OnReactionIntroOnClient);
        NetUtility.SubscribeOnClient(OpCode.SKILL_LOADOUT, CacheSkillLoadoutOnClient);
        NetUtility.SubscribeOnClient(OpCode.TURN_ADVANCED, OnTurnAdvancedOnClient);
    }

    private void OnDisable()
    {
        if (server != null) server.connectionDropped -= HandleTransportDropped;
        if (server != null) server.allPlayersWelcomed -= HandleAllPlayersWelcomed;
        if (client != null) client.connectionDropped -= HandleTransportDropped;
        NetUtility.UnsubscribeOnClient(OpCode.WELCOME, OnWelcomeOnClient);
        NetUtility.UnsubscribeOnClient(OpCode.START_GAME, OnStartGameOnClient);
        NetUtility.UnsubscribeOnClient(OpCode.TURN_LOCK, OnTurnLockOnClient);
        NetUtility.UnsubscribeOnServer(OpCode.TURN_LOCK, OnTurnLockOnServer);
        NetUtility.UnsubscribeOnClient(OpCode.REACTION_LOCK, OnReactionLockOnClient);
        NetUtility.UnsubscribeOnServer(OpCode.REACTION_LOCK, OnReactionLockOnServer);
        NetUtility.UnsubscribeOnClient(OpCode.STATE_DELTA, OnStateDeltaOnClient);
        NetUtility.UnsubscribeOnClient(OpCode.POSITION_DELTA, OnPositionDeltaOnClient);
        NetUtility.UnsubscribeOnClient(OpCode.BUFF_EVENT, OnBuffEventOnClient);
        NetUtility.UnsubscribeOnClient(OpCode.STATE_HASH, OnStateHashOnClient);
        NetUtility.UnsubscribeOnClient(OpCode.ANIMATION_TRIGGER, OnAnimationTriggerOnClient);
        NetUtility.UnsubscribeOnClient(OpCode.REACTION_PROMPT_V1, OnReactionPromptOnClient);
        NetUtility.UnsubscribeOnClient(OpCode.REACTION_INTRO, OnReactionIntroOnClient);
        NetUtility.UnsubscribeOnClient(OpCode.SKILL_LOADOUT, CacheSkillLoadoutOnClient);
        NetUtility.UnsubscribeOnClient(OpCode.TURN_ADVANCED, OnTurnAdvancedOnClient);

        UnhookHostBroadcasters();
    }

    public void StartHost(ushort port)
    {
        IsHost = true;
        if (server == null) server = Server.Instance;
        if (client == null) client = Client.Instance;
        server.Init(port);
        client.Init("127.0.0.1", port);
    }

    public void JoinHost(string ip, ushort port)
    {
        IsHost = false;
        if (client == null) client = Client.Instance;
        client.Init(ip, port);
    }

    // ----------- Unity Relay (internet / WAN multiplayer) -----------

    private async Task InitServicesAsync()
    {
        if (UnityServices.State == ServicesInitializationState.Initialized) return;
        await UnityServices.InitializeAsync();
        if (!AuthenticationService.Instance.IsSignedIn)
            await AuthenticationService.Instance.SignInAnonymouslyAsync();
    }

    public async Task<string> StartHostOnline()
    {
        await InitServicesAsync();
        IsHost = true;
        Allocation allocation = await RelayService.Instance.CreateAllocationAsync(2);
        string joinCode = await RelayService.Instance.GetJoinCodeAsync(allocation.AllocationId);
        if (server == null) server = Server.Instance;
        if (client == null) client = Client.Instance;

        var hostRelayData = new RelayServerData(allocation, "dtls");
        server.Init(0, hostRelayData, hasLocalHost: true);

        // A Relay allocation's host is already a participant. Joining the same
        // allocation again with the host identity is rejected by Relay.
        relayHostWithoutLoopback = true;
        LocalTeam = 0;
        IsConnected = true;
        Debug.Log("NetworkSession: Relay host ready as local team 0");
        return joinCode;
    }

    public async Task JoinHostOnline(string joinCode)
    {
        await InitServicesAsync();
        IsHost = false;
        JoinAllocation joinAllocation = await RelayService.Instance.JoinAllocationAsync(joinCode);
        var relayData = new RelayServerData(joinAllocation, "dtls");
        if (client == null) client = Client.Instance;
        client.Init(string.Empty, 0, relayData);
    }

    public void Leave()
    {
        if (client != null) client.Shutdown();
        if (IsHost && server != null) server.Shutdown();
        IsHost = false;
        LocalTeam = -1;
        IsConnected = false;
        MatchStarted = false;
        relayHostWithoutLoopback = false;
        OnDisconnected?.Invoke();
        ReturnToLobby();
    }

    private void HandleTransportDropped()
    {
        IsHost = false;
        LocalTeam = -1;
        IsConnected = false;
        MatchStarted = false;
        relayHostWithoutLoopback = false;
        OnDisconnected?.Invoke();
        ReturnToLobby();
    }

    private static void ReturnToLobby()
    {
        if (UnitySceneManager.GetActiveScene().name != LobbySceneName)
            UnitySceneManager.LoadScene(LobbySceneName);
    }

    public bool IsLocalCharacter(int duelID)
    {
        if (LocalTeam == 0) return duelID == 0 || duelID == 1;
        if (LocalTeam == 1) return duelID == 2 || duelID == 3;
        return false;
    }

    public bool IsLocalTeam(int team) => team == LocalTeam && LocalTeam >= 0;

    public static int TeamForDuelID(int duelID) => duelID < 2 ? 0 : 1;

    private void OnWelcomeOnClient(NetMessage nm)
    {
        NetWelcome nw = (NetWelcome)nm;
        LocalTeam = nw.assignedTeam;
        IsConnected = true;
        Debug.Log($"NetworkSession: assigned to team {LocalTeam} (IsHost={IsHost})");
    }

    private void OnStartGameOnClient(NetMessage nm)
    {
        MatchStarted = true;
        Debug.Log($"NetworkSession: match ready (LocalTeam={LocalTeam}, IsHost={IsHost})");
        if (UnitySceneManager.GetActiveScene().name != ArenaSceneName)
        {
            UnitySceneManager.sceneLoaded += OnArenaSceneLoaded;
            UnitySceneManager.LoadScene(ArenaSceneName);
            return;
        }
        FinishMatchStart();
    }

    private void HandleAllPlayersWelcomed()
    {
        // The remote guest receives NetStartGame through Relay. A Relay host has
        // no loopback Client, so start its local scene from the server event.
        if (IsHost && relayHostWithoutLoopback)
            OnStartGameOnClient(new NetStartGame());
    }

    private void OnArenaSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name != ArenaSceneName) return;
        UnitySceneManager.sceneLoaded -= OnArenaSceneLoaded;
        FinishMatchStart();
    }

    private void FinishMatchStart()
    {
        nextTurnSequence = 1;
        lastAppliedTurnSequence = 0;
        OnMatchReady?.Invoke();
        // Defer authority+broadcaster hookup until DuelManager has spawned the four
        // Heroes. Match-ready fires before Start completes on guest in some orderings,
        // so we'll re-attempt on the next frame if Heroes aren't ready yet.
        StartCoroutine(WaitForHeroesThenHook());
    }

    private System.Collections.IEnumerator WaitForHeroesThenHook()
    {
        for (int i = 0; i < 600 && (DuelManager.Instance == null || DuelManager.Instance.Heroes == null); i++)
            yield return null;
        if (DuelManager.Instance == null) yield break;
        ConfigureAuthorityAndHooks(DuelManager.Instance.Heroes);
    }

    // ----------- Phase 6: authority + state delta wiring -----------

    private readonly List<Hero> hookedHeroes = new List<Hero>();

    private void ConfigureAuthorityAndHooks(IReadOnlyList<Hero> heroes)
    {
        UnhookHostBroadcasters();
        foreach (var h in heroes)
        {
            if (h == null) continue;
            h.IsAuthoritative = IsHost;        // Decision #10: host owns all four; guest owns none.
        }

        if (!IsHost) return;
        foreach (var h in heroes)
        {
            if (h == null) continue;
            HookHostBroadcaster(h);
            hookedHeroes.Add(h);
        }
    }

    private void HookHostBroadcaster(Hero h)
    {
        int duelID = (int)(h.DuelID ?? -1);
        if (duelID < 0) return;

        // Resource field deltas — subscribe directly on the ResourceField (cleaner than
        // adapting through the legacy typed events, which lose the pre-clamp `prev` info).
        h.HpField.OnChanged += (prev, curr) => BroadcastStateDelta(duelID, StatKind.HP, curr);
        h.StmField.OnChanged += (prev, curr) => BroadcastStateDelta(duelID, StatKind.STM, curr);
        h.PoiseField.OnChanged += (prev, curr) => BroadcastStateDelta(duelID, StatKind.Poise, curr);
        h.AcField.OnChanged += (prev, curr) => BroadcastStateDelta(duelID, StatKind.ActionCount, curr);
        h.BlockFocusField.OnChanged += (prev, curr) => BroadcastStateDelta(duelID, StatKind.BlockFocus, curr);
        h.DodgeFocusField.OnChanged += (prev, curr) => BroadcastStateDelta(duelID, StatKind.DodgeFocus, curr);
        h.ParryFocusField.OnChanged += (prev, curr) => BroadcastStateDelta(duelID, StatKind.ParryFocus, curr);

        // Position / buffs / animation triggers do not have unified event surfaces yet —
        // the call sites (Hero.MoveTo, Hero.ReceiveBuff, CharacterAnimator.SetTrigger)
        // call NetworkSession.Broadcast* helpers directly. See BroadcastPosition,
        // BroadcastBuffEvent, BroadcastAnimationTrigger below.
    }

    private void UnhookHostBroadcasters()
    {
        // ResourceField.OnChanged uses C# events; subscribers added with lambdas can't
        // be unhooked individually. The Heroes themselves are destroyed at match end /
        // rematch, which releases the subscriptions. We clear our tracking list here.
        hookedHeroes.Clear();
    }

    public void BroadcastStateDelta(int duelID, StatKind kind, int value)
    {
        if (!IsHost || Server.Instance == null) return;
        Server.Instance.Broadcast(new NetStateDelta { duelID = duelID, kind = (byte)kind, value = value });
    }

    public void BroadcastPosition(int duelID, Vector2Int pos)
    {
        if (!IsHost || Server.Instance == null) return;
        Server.Instance.Broadcast(new NetPositionDelta { duelID = duelID, x = pos.x, y = pos.y });
    }

    public void BroadcastBuffEvent(int duelID, bool isApply, int buffID)
    {
        if (!IsHost || Server.Instance == null) return;
        Server.Instance.Broadcast(new NetBuffEvent
        {
            duelID = duelID,
            op = isApply ? NetBuffEvent.OpApply : NetBuffEvent.OpRemove,
            buffID = buffID,
        });
    }

    public void BroadcastAnimationTrigger(int duelID, string triggerName)
    {
        if (!IsHost || Server.Instance == null) return;
        Server.Instance.Broadcast(new NetAnimationTrigger { duelID = duelID, triggerName = triggerName });
    }

    public void BroadcastStateHash(long hash)
    {
        if (!IsHost || Server.Instance == null) return;
        Server.Instance.Broadcast(new NetStateHash { hash = hash });
    }

    public void BroadcastReactionPrompt(int reactorDuelID, int timerMs)
    {
        if (!IsHost || Server.Instance == null) return;
        Server.Instance.Broadcast(new NetReactionPrompt { reactorDuelID = reactorDuelID, timerMs = timerMs });
    }

    public void BroadcastReactionIntro(
        int[] reactorDuelIDs,
        int reactorsFocusMs)
    {
        if (!IsHost || Server.Instance == null) return;
        Server.Instance.Broadcast(new NetReactionIntro
        {
            reactorDuelIDs = reactorDuelIDs,
            reactorsFocusMs = reactorsFocusMs,
        });
    }

    private void OnReactionIntroOnClient(NetMessage nm)
    {
        if (IsHost) return;

        NetReactionIntro intro = (NetReactionIntro)nm;
        DuelManager.Instance?.PlayMirroredReactionIntro(
            intro.reactorDuelIDs,
            intro.reactorsFocusMs / 1000f);
    }

    private void OnReactionPromptOnClient(NetMessage nm)
    {
        if (IsHost) return;
        var prompt = (NetReactionPrompt)nm;
        if (!IsLocalCharacter(prompt.reactorDuelID)) return;
        OnReactionPrompt?.Invoke(prompt.reactorDuelID, prompt.timerMs);
        Debug.Log($"Reaction prompt for hero {prompt.reactorDuelID}: {prompt.timerMs}ms");
    }

    private void CacheSkillLoadoutOnClient(NetMessage nm)
    {
        if (!IsHost) pendingSkillLoadout = (NetSkillLoadout)nm;
    }

    public bool TryConsumePendingSkillLoadout(out NetSkillLoadout loadout)
    {
        loadout = pendingSkillLoadout;
        pendingSkillLoadout = null;
        return loadout != null;
    }

    // Guest-side delta handlers.

    private Hero FindHero(int duelID)
    {
        if (DuelManager.Instance == null) return null;
        foreach (var h in DuelManager.Instance.Heroes)
        {
            if (h != null && h.DuelID.HasValue && (int)h.DuelID == duelID) return h;
        }
        return null;
    }

    private void OnStateDeltaOnClient(NetMessage nm)
    {
        if (IsHost) return;  // Host's state is authoritative; loopback echo is a no-op.
        var d = (NetStateDelta)nm;
        var hero = FindHero(d.duelID);
        if (hero != null) hero.ApplyAuthoritativeDelta((StatKind)d.kind, d.value);
    }

    private void OnPositionDeltaOnClient(NetMessage nm)
    {
        if (IsHost) return;
        var d = (NetPositionDelta)nm;
        var hero = FindHero(d.duelID);
        if (hero != null) hero.ApplyAuthoritativePosition(new Vector2Int(d.x, d.y));
    }

    private void OnBuffEventOnClient(NetMessage nm)
    {
        if (IsHost) return;
        var d = (NetBuffEvent)nm;
        var hero = FindHero(d.duelID);
        if (hero == null) return;
        if (d.op == NetBuffEvent.OpApply) hero.ApplyAuthoritativeBuffApply(d.buffID);
        else hero.ApplyAuthoritativeBuffRemove(d.buffID);
    }

    private void OnAnimationTriggerOnClient(NetMessage nm)
    {
        if (IsHost) return;
        var d = (NetAnimationTrigger)nm;
        var hero = FindHero(d.duelID);
        if (hero != null) hero.ApplyAuthoritativeAnimationTrigger(d.triggerName);
    }

    private void OnStateHashOnClient(NetMessage nm)
    {
        if (IsHost) return;
        var d = (NetStateHash)nm;
        long localHash = DuelManager.Instance != null ? DuelManager.Instance.ComputeStateHash() : 0;
        if (localHash != d.hash)
        {
            Debug.LogError($"DESYNC: host hash {d.hash:X16} != guest hash {localHash:X16}. Inspect last resolve for state-mutating code that bypasses the delta path.");
        }
    }

    // ----------- Turn lock submission & handling -----------
    private int nextTurnSequence = 1;
    private int lastAppliedTurnSequence;
    public void SubmitTurnLock(List<SimpleAction> actions, List<GhostState> ghostStates, int duelID)
    {
        if (!IsConnected)
        {
            // Offline: direct call into DuelManager.
            if (DuelManager.Instance != null)
                DuelManager.Instance.LockInTurn(actions, ghostStates, duelID);
            return;
        }

        var submission = new NetTurnLock
        {
            declaredCharID = duelID,
            actions = ActionSerializer.ListToPayloads(actions)
        };

        if (IsHost)
        {
            AcceptSubmittedTurn(submission, LocalTeam);
        }
        else
        {
            Client.Instance?.SendToServer(submission);
        }
    }

    private void AcceptSubmittedTurn(NetTurnLock turn, int senderTeam)
    {
        if (!IsHost || Server.Instance == null || !CanAcceptTurn(turn, senderTeam))
            return;

        if (!TryPrepareTurn(turn, out var prepared))
        {
            Debug.LogWarning("Rejected invalid turn action sequence");
            return;
        }

        turn.turnSequence = nextTurnSequence++;
        Server.Instance.Broadcast(turn);
        ApplyAcceptedTurn(turn, prepared);
    }

    // Server-side: validate the submission, then broadcast and apply the accepted turn.
    private void OnTurnLockOnServer(NetMessage nm, NetworkConnection cnn)
    {
        // Server-side handlers are only meaningful on the host.
        if (!IsHost || Server.Instance == null ||
            !Server.Instance.TryGetAssignedTeam(cnn, out int senderTeam))
        {
            return;
        }

        AcceptSubmittedTurn((NetTurnLock)nm, senderTeam);
    }

    // LAN host ignores its loopback echo; guests apply the accepted broadcast.
    private void OnTurnLockOnClient(NetMessage message)
    {
        if (IsHost) return;
        ApplyAcceptedTurn((NetTurnLock)message);
    }

    private void ApplyAcceptedTurn(
        NetTurnLock turn,
        PreparedTurn prepared = null)
    {
        if (turn.turnSequence <= lastAppliedTurnSequence)
            return;

        var duel = DuelManager.Instance;
        if (duel == null ||
            duel.CurrentState != DuelManager.State.Turn ||
            duel.CurrentActiveCharacter?.DuelID != turn.declaredCharID)
            return;

        // The host already prepared the payload while validating it. The guest
        // prepares the identical payload on receipt.
        if (prepared == null && !TryPrepareTurn(turn, out prepared))
        {
            Debug.LogError("Could not reconstruct accepted turn");
            return;
        }

        lastAppliedTurnSequence = turn.turnSequence;
        duel.LockInTurn(
            prepared.actions,
            prepared.ghostStates,
            turn.declaredCharID);
    }

    private sealed class PreparedTurn
    {
        public List<SimpleAction> actions;
        public List<GhostState> ghostStates;
    }

    private bool TryPrepareTurn(NetTurnLock turn, out PreparedTurn prepared)
    {
        prepared = null;

        Hero actor = FindHero(turn.declaredCharID);
        if (actor == null || actor.ghost == null || turn.actions == null)
            return false;

        // Start from real actor state on BOTH machines. In particular,
        // MoveAction's constructor reads actor.ghost.BoardPosition.
        actor.ghost.UpdateGhost(actor);

        var actions = new List<SimpleAction>(turn.actions.Length);

        foreach (ActionPayload payload in turn.actions)
        {
            if (payload.actorDuelID != turn.declaredCharID ||
                (ActionKind)payload.kind == ActionKind.Unknown)
                return false;

            SimpleAction action = ActionSerializer.FromPayload(payload);
            if (action == null || !MovementPathMatches(payload, action))
                return false;

            // Advances the planning ghost before constructing the next action.
            // It also checks resources and records one snapshot per action.
            if (!actor.ghost.TryPerformAction(action, out _))
                return false;

            actions.Add(action);
        }

        prepared = new PreparedTurn
        {
            actions = actions,
            ghostStates = actor.ghost.GetGhostStates()
        };
        return true;
    }

    private static bool MovementPathMatches(
        ActionPayload payload, SimpleAction action)
    {
        List<Vector2Int> rebuilt =
            action is MoveAction move ? move.path :
            action is SprintAction sprint ? sprint.path :
            null;

        if (rebuilt == null) return true;
        if (payload.path == null || payload.path.Length != rebuilt.Count)
            return false;

        for (int i = 0; i < rebuilt.Count; i++)
            if (payload.path[i] != rebuilt[i])
                return false;

        return true;
    }


    private bool CanAcceptTurn(NetTurnLock turn, int senderTeam)
    {
        DuelManager duel = DuelManager.Instance;
        return duel != null &&
            TeamForDuelID(turn.declaredCharID) == senderTeam &&
            duel.CurrentState == DuelManager.State.Turn &&
            duel.CurrentActiveCharacter?.DuelID == turn.declaredCharID;
    }

    public void BroadcastTurnAdvanced(int nextDuelID)
    {
        if (!IsHost || Server.Instance == null) return;
        Server.Instance.Broadcast(new NetTurnAdvanced { nextDuelID = nextDuelID });
    }

    private void OnTurnAdvancedOnClient(NetMessage nm)
    {
        if (IsHost || DuelManager.Instance == null) return;
        var advanced = (NetTurnAdvanced)nm;
        DuelManager.Instance.AdvanceMirroredTurn(advanced.nextDuelID);
    }

    // ----------- Reaction lock submission & handling -----------

    public void SubmitReaction(int reactorDuelID, int reactionID, int hitBitIndex)
    {
        if (!IsConnected)
        {
            // Offline: caller should invoke Hero.DeclareReaction directly. Nothing to do here.
            return;
        }
        if (IsHost && relayHostWithoutLoopback)
        {
            var reaction = new NetReactionLock
            {
                reactorDuelID = reactorDuelID,
                reactionID = reactionID,
                hitBitIndex = hitBitIndex,
            };
            Server.Instance?.Broadcast(reaction);
            OnReactionLockOnClient(reaction);
            return;
        }
        if (Client.Instance == null) return;
        Client.Instance.SendToServer(new NetReactionLock
        {
            reactorDuelID = reactorDuelID,
            reactionID = reactionID,
            hitBitIndex = hitBitIndex,
        });
    }

    private void OnReactionLockOnServer(NetMessage nm, NetworkConnection cnn)
    {
        if (!IsHost || Server.Instance == null) return;
        NetReactionLock reaction = (NetReactionLock)nm;
        if (!Server.Instance.TryGetAssignedTeam(cnn, out int senderTeam)
            || TeamForDuelID(reaction.reactorDuelID) != senderTeam)
        {
            Debug.LogWarning($"Rejected reaction submission for hero {reaction.reactorDuelID}: sender does not own that team");
            return;
        }
        Server.Instance.Broadcast(nm);
    }

    private void OnReactionLockOnClient(NetMessage nm)
    {
        NetReactionLock rl = (NetReactionLock)nm;

        if (IsHost)
        {
            // Host: apply the reaction on local DuelManager.
            if (DuelManager.Instance == null) return;
            Hero reactor = null;
            foreach (var h in DuelManager.Instance.Heroes)
            {
                if ((int)h.DuelID == rl.reactorDuelID) { reactor = h; break; }
            }
            if (reactor == null) return;

            if (rl.reactionID >= 0)
            {
                //reactor.DeclareReaction(rl.reactionID);
            }
            DuelManager.Instance.LockInReaction(reactor);
        }
        else
        {
            Debug.Log($"NetworkSession (guest): reaction committed (char {rl.reactorDuelID}, id {rl.reactionID})");
        }
    }
}
