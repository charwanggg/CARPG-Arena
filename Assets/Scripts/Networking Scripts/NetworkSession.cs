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
    private const string ArenaSceneName = "Arena v0.6";
    private const string LobbySceneName = "Networking stuff";
    private NetSkillLoadout pendingSkillLoadout;
    private List<SimpleAction> pendingHostActions;
    private List<GhostState> pendingHostGhostStates;
    private int pendingHostDuelID = -1;
    private bool relayHostWithoutLoopback;
    private int nextBuffInstanceID = 1;
    private readonly Dictionary<Buff, int> buffInstanceIDs = new Dictionary<Buff, int>();
    public static NetworkSession Instance { get; private set; }

    public bool IsHost { get; private set; }
    public int LocalTeam { get; private set; } = -1;
    public bool IsConnected { get; private set; }
    public bool MatchStarted { get; private set; }
    public string LastDisconnectReason { get; private set; } = string.Empty;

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
        NetUtility.SubscribeOnClient(OpCode.TURN_ORDER, OnTurnOrderOnClient);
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
        NetUtility.UnsubscribeOnClient(OpCode.TURN_ORDER, OnTurnOrderOnClient);

        UnhookHostBroadcasters();
    }

    public bool StartHost(ushort port)
    {
        if (server == null) server = Server.Instance;
        if (client == null) client = Client.Instance;
        // A player may switch from Connect to Host while its previous connection
        // attempt still owns a transport driver. Make the role transition explicit.
        client?.Shutdown();
        IsHost = true;
        if (!server.Init(port))
        {
            IsHost = false;
            return false;
        }
        client.Init("127.0.0.1", port);
        return true;
    }

    public void JoinHost(string ip, ushort port)
    {
        if (server == null) server = Server.Instance;
        if (client == null) client = Client.Instance;
        // Joining after hosting must release this process's listening socket first.
        server?.Shutdown();
        IsHost = false;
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
        if (!server.Init(0, hostRelayData, hasLocalHost: true))
            throw new InvalidOperationException("Unable to start the Relay host transport.");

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
        LastDisconnectReason = "You left the match.";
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
        LastDisconnectReason = "The other player disconnected. You can start or join a new match.";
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

    public static int TeamForDuelID(int duelID) => NetworkProtocol.TeamForDuelID(duelID);

    private void OnWelcomeOnClient(NetMessage nm)
    {
        NetWelcome nw = (NetWelcome)nm;
        LocalTeam = nw.assignedTeam;
        IsConnected = true;
        LastDisconnectReason = string.Empty;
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

    public void BroadcastBuffEvent(int duelID, bool isApply, int buffID, Buff buff)
    {
        if (!IsHost || Server.Instance == null) return;
        int instanceID;
        if (isApply)
        {
            instanceID = nextBuffInstanceID++;
            buffInstanceIDs[buff] = instanceID;
        }
        else if (!buffInstanceIDs.TryGetValue(buff, out instanceID)) return;

        int modifierCount = System.Enum.GetValues(typeof(BuffType)).Length;
        var modifiers = new float[modifierCount];
        ulong typeMask = 0;
        for (int i = 0; i < modifierCount; i++)
        {
            modifiers[i] = buff.getModifierOfType((BuffType)i);
            if (buff.isType((BuffType)i)) typeMask |= 1UL << i;
        }
        Server.Instance.Broadcast(new NetBuffEvent
        {
            duelID = duelID,
            op = isApply ? NetBuffEvent.OpApply : NetBuffEvent.OpRemove,
            buffID = buffID,
            instanceID = instanceID,
            buffName = buff.Name ?? string.Empty,
            isPositive = buff.IsBuff,
            isRemoveable = buff.isRemoveable,
            typeMask = typeMask,
            modifiers = modifiers,
        });
        if (!isApply) buffInstanceIDs.Remove(buff);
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

    public void BroadcastReactionPrompt(int reactorDuelID, int timerMs, List<SimpleAction> actions)
    {
        if (!IsHost || Server.Instance == null) return;
        Server.Instance.Broadcast(new NetReactionPrompt
        {
            reactorDuelID = reactorDuelID,
            timerMs = timerMs,
            actions = ActionSerializer.ListToPayloads(actions)
        });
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
        DuelManager.Instance?.PromptMirroredReaction(prompt.reactorDuelID,
            ActionSerializer.ListFromPayloads(prompt.actions), prompt.timerMs);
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
        if (d.op == NetBuffEvent.OpApply)
            hero.ApplyAuthoritativeBuffApply(d.instanceID, d.buffName.ToString(), d.isPositive,
                d.isRemoveable, d.typeMask, d.modifiers);
        else hero.ApplyAuthoritativeBuffRemove(d.instanceID);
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

    public void SubmitTurnLock(List<SimpleAction> actions, List<GhostState> ghostStates, int duelID)
    {
        if (!IsConnected)
        {
            // Offline: direct call into DuelManager.
            if (DuelManager.Instance != null)
                DuelManager.Instance.LockInTurn(actions, ghostStates, duelID);
            return;
        }

        if (IsHost && relayHostWithoutLoopback)
        {
            var turn = new NetTurnLock
            {
                declaredCharID = duelID,
                actions = ActionSerializer.ListToPayloads(actions)
            };
            Server.Instance?.Broadcast(turn);
            DuelManager.Instance?.LockInTurn(actions, ghostStates, duelID);
            return;
        }

        // LAN host and all guests go through Client → Server.
        if (Client.Instance == null) return;
        if (IsHost)
        {
            pendingHostActions = actions;
            pendingHostGhostStates = ghostStates;
            pendingHostDuelID = duelID;
        }
        Client.Instance.SendToServer(new NetTurnLock
        {
            declaredCharID = duelID,
            actions = ActionSerializer.ListToPayloads(actions)
        });
    }

    // Server-side: a client submitted a turn. Validate and re-broadcast.
    // Per Plan B, host's DuelManager is authoritative. Validation is sanity-only (Decision #7):
    //   - sender authorized for this duelID (its assigned team owns the char)
    //   - DuelManager state allows turn submission
    private void OnTurnLockOnServer(NetMessage nm, NetworkConnection cnn)
    {
        // Server-side handlers are only meaningful on the host.
        if (!IsHost || Server.Instance == null) return;

        NetTurnLock tl = (NetTurnLock)nm;

        if (!Server.Instance.TryGetAssignedTeam(cnn, out int senderTeam)
            || !NetworkProtocol.TeamOwnsDuelID(senderTeam, tl.declaredCharID))
        {
            Debug.LogWarning($"Rejected turn submission for hero {tl.declaredCharID}: sender does not own that team");
            return;
        }
        if (!NetworkProtocol.TryValidateTurn(tl.declaredCharID, tl.actions, out string payloadError))
        {
            Debug.LogWarning($"Rejected invalid turn submission for hero {tl.declaredCharID}: {payloadError}");
            return;
        }
        if (DuelManager.Instance == null
            || DuelManager.Instance.CurrentState != DuelManager.State.Turn
            || DuelManager.Instance.CurrentActiveCharacter == null
            || (int)DuelManager.Instance.CurrentActiveCharacter.DuelID != tl.declaredCharID)
        {
            Debug.LogWarning($"Rejected out-of-phase turn submission for hero {tl.declaredCharID}");
            return;
        }

        // Re-broadcast to all clients (host's loopback + guest) so both ends see the commit.
        // Host's DuelManager will run LockInTurn from C_TURN_LOCK below — single code path.
        Server.Instance.Broadcast(tl);
    }

    // Client-side broadcast receipt. On host: drives host's DuelManager.LockInTurn.
    // On guest: just acknowledges (state changes flow as deltas in Phase 6).
    private void OnTurnLockOnClient(NetMessage nm)
    {
        NetTurnLock tl = (NetTurnLock)nm;

        if (IsHost)
        {
            if (DuelManager.Instance == null) return;
            List<SimpleAction> actions;
            List<GhostState> ghostStates = null;
            if (pendingHostDuelID == tl.declaredCharID && pendingHostActions != null)
            {
                actions = pendingHostActions;
                ghostStates = pendingHostGhostStates;
                pendingHostActions = null;
                pendingHostGhostStates = null;
                pendingHostDuelID = -1;
            }
            else
            {
                actions = ActionSerializer.ListFromPayloads(tl.actions);
            }
            DuelManager.Instance.LockInTurn(actions, ghostStates, tl.declaredCharID);
        }
        else
        {
            DuelManager.Instance?.PlayMirroredEndTurnShot(tl.declaredCharID);
            // Guest: turn was committed by host. Phase 6/8 will react to this for UI updates.
            Debug.Log($"NetworkSession (guest): char {tl.declaredCharID} turn committed by host");
        }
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

    public void BroadcastTurnOrder(NetTurnOrder order)
    {
        if (IsHost && Server.Instance != null && order != null) Server.Instance.Broadcast(order);
    }

    private void OnTurnOrderOnClient(NetMessage nm)
    {
        if (!IsHost) DuelManager.Instance?.ApplyMirroredTurnOrder((NetTurnOrder)nm);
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
                commit = false,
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
            commit = false,
        });
    }

    public void SubmitReactions(Hero reactor)
    {
        if (reactor == null || !reactor.DuelID.HasValue || Client.Instance == null) return;
        foreach (NetReactionSelection selection in reactor.GetDeclaredNetworkReactions())
            SubmitReaction((int)reactor.DuelID, selection.reactionID, selection.hitBitIndex);
        Client.Instance.SendToServer(new NetReactionLock
        {
            reactorDuelID = (int)reactor.DuelID,
            reactionID = -1,
            hitBitIndex = -1,
            commit = true
        });
    }

    private void OnReactionLockOnServer(NetMessage nm, NetworkConnection cnn)
    {
        if (!IsHost || Server.Instance == null) return;
        NetReactionLock reaction = (NetReactionLock)nm;
        if (!Server.Instance.TryGetAssignedTeam(cnn, out int senderTeam)
            || !NetworkProtocol.TeamOwnsDuelID(senderTeam, reaction.reactorDuelID))
        {
            Debug.LogWarning($"Rejected reaction submission for hero {reaction.reactorDuelID}: sender does not own that team");
            return;
        }
        if (!NetworkProtocol.TryValidateReaction(reaction.reactorDuelID, reaction.reactionID,
                reaction.hitBitIndex, out string reactionError)
            || DuelManager.Instance == null
            || !DuelManager.Instance.IsAwaitingReaction(reaction.reactorDuelID))
        {
            Debug.LogWarning($"Rejected invalid or out-of-phase reaction for hero {reaction.reactorDuelID}: {reactionError}");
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
                reactor.TryDeclareNetworkReaction(rl.reactionID, rl.hitBitIndex);
            }
            if (rl.commit)
            {
                reactor.EndReactionDeclaration();
                DuelManager.Instance.LockInReaction(reactor);
            }
        }
        else
        {
            if (rl.commit) DuelManager.Instance?.CompleteMirroredReaction(rl.reactorDuelID);
            Debug.Log($"NetworkSession (guest): reaction message (char {rl.reactorDuelID}, id {rl.reactionID}, commit {rl.commit})");
        }
    }
}
