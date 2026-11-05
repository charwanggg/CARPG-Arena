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
        // A network peer must keep pumping transport and combat when unfocused.
        Application.runInBackground = true;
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
        NetUtility.SubscribeOnClient(OpCode.REACTION_PROMPT_V1, OnReactionPromptOnClient);
        NetUtility.SubscribeOnClient(OpCode.SKILL_LOADOUT, CacheSkillLoadoutOnClient);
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
        NetUtility.UnsubscribeOnClient(OpCode.REACTION_PROMPT_V1, OnReactionPromptOnClient);
        NetUtility.UnsubscribeOnClient(OpCode.SKILL_LOADOUT, CacheSkillLoadoutOnClient);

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
        pendingSubmission = null;
        pendingAcceptedTurns.Clear();
        OnMatchReady?.Invoke();
    }

    public void BroadcastReactionPrompt(int reactorDuelID, int timerMs)
    {
        if (!IsHost || Server.Instance == null) return;
        Server.Instance.Broadcast(new NetReactionPrompt { reactorDuelID = reactorDuelID, timerMs = timerMs });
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

    private Hero FindHero(int duelID)
    {
        if (DuelManager.Instance == null) return null;
        foreach (var h in DuelManager.Instance.Heroes)
        {
            if (h != null && h.DuelID.HasValue && (int)h.DuelID == duelID) return h;
        }
        return null;
    }

    // ----------- Turn lock submission & handling -----------
    private int nextTurnSequence = 1;
    private int lastAppliedTurnSequence;
    private NetTurnLock pendingSubmission;
    private int pendingSubmissionTeam;
    private readonly Queue<NetTurnLock> pendingAcceptedTurns = new Queue<NetTurnLock>();

    private void Update()
    {
        if (!IsConnected || !MatchStarted) return;
        var duel = DuelManager.Instance;
        if (duel == null || duel.CurrentState != DuelManager.State.Turn) return;

        if (IsHost && pendingSubmission != null)
        {
            var submission = pendingSubmission;
            pendingSubmission = null;
            AcceptSubmittedTurn(submission, pendingSubmissionTeam);
        }
        else if (!IsHost && pendingAcceptedTurns.Count > 0)
        {
            ApplyAcceptedTurn(pendingAcceptedTurns.Dequeue());
        }
    }
    public bool SubmitTurnLock(List<SimpleAction> actions, List<GhostState> ghostStates, int duelID)
    {
        if (!IsConnected)
        {
            // Offline: direct call into DuelManager.
            if (DuelManager.Instance != null)
                DuelManager.Instance.LockInTurn(actions, ghostStates, duelID);
            return true;
        }

        if (!ActionSerializer.TryListToPayloads(actions, out var payloads, out string error))
        {
            Debug.LogWarning(error);
            FindHero(duelID)?.HandleOnMessage(error);
            return false;
        }

        var submission = new NetTurnLock
        {
            declaredCharID = duelID,
            // For submissions this is the expected next accepted sequence.
            turnSequence = lastAppliedTurnSequence + 1,
            actions = payloads
        };

        if (IsHost)
        {
            AcceptSubmittedTurn(submission, LocalTeam);
        }
        else
        {
            if (Client.Instance == null) return false;
            Client.Instance.SendToServer(submission);
        }
        return true;
    }

    private void AcceptSubmittedTurn(NetTurnLock turn, int senderTeam)
    {
        if (!IsHost || Server.Instance == null)
            return;

        if (turn.declaredCharID < 0 || turn.declaredCharID > 3 ||
            TeamForDuelID(turn.declaredCharID) != senderTeam ||
            turn.turnSequence != nextTurnSequence)
        {
            Debug.LogWarning($"Rejected turn: hero={turn.declaredCharID}, team={senderTeam}, sequence={turn.turnSequence}, expected={nextTurnSequence}");
            return;
        }

        var duel = DuelManager.Instance;
        if (duel == null || duel.CurrentState != DuelManager.State.Turn)
        {
            // The guest can finish its animation before the host does.
            if (pendingSubmission == null)
            {
                pendingSubmission = turn;
                pendingSubmissionTeam = senderTeam;
                Debug.Log($"Queued turn submission {turn.turnSequence} until host is ready");
            }
            return;
        }

        if (!CanAcceptTurn(turn, senderTeam))
        {
            Debug.LogWarning($"Rejected turn for hero {turn.declaredCharID}: host active hero={duel.CurrentActiveCharacter?.DuelID}, state={duel.CurrentState}");
            return;
        }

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
        var turn = (NetTurnLock)message;
        if (turn.turnSequence <= lastAppliedTurnSequence) return;
        pendingAcceptedTurns.Enqueue(turn);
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
        {
            Debug.LogError($"Cannot apply turn {turn.turnSequence} for hero {turn.declaredCharID}: local active hero={duel?.CurrentActiveCharacter?.DuelID}, state={duel?.CurrentState}");
            return;
        }

        // The host already prepared the payload while validating it. The guest
        // prepares the identical payload on receipt.
        if (prepared == null && !TryPrepareTurn(turn, out prepared))
        {
            Debug.LogError("Could not reconstruct accepted turn");
            return;
        }

        lastAppliedTurnSequence = turn.turnSequence;
        Hero actor = FindHero(turn.declaredCharID);
        actor.EndDeclaration(prepared.actions);
        actor.ghost.SetGhostActive(false);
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
        if (actor == null || !actor.TryRebuildNetworkTurn(turn.actions,
            out var actions, out var ghostStates))
            return false;

        prepared = new PreparedTurn
        {
            actions = actions,
            ghostStates = ghostStates
        };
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
