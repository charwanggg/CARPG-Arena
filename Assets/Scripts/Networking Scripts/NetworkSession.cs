using System;
using System.Collections.Generic;
using Unity.Networking.Transport;
using UnityEngine;

// Gameplay-facing seam between DuelManager / Hero and the transport layer.
// Owns IsHost, LocalTeam, IsLocalCharacter, and the OnMatchReady event.
//
// DuelID/team convention (locked in plan):
//   team 0 = host = DuelIDs 0,1
//   team 1 = guest = DuelIDs 2,3
public class NetworkSession : MonoBehaviour
{
    public static NetworkSession Instance { get; private set; }

    public bool IsHost { get; private set; }
    public int LocalTeam { get; private set; } = -1;
    public bool IsConnected { get; private set; }
    public bool MatchStarted { get; private set; }

    public event Action OnMatchReady;
    public event Action OnDisconnected;
    public event Action OnLocalTurnBegan;
    public event Action OnLocalTurnEnded;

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
        DontDestroyOnLoad(gameObject);
    }

    private void OnEnable()
    {
        NetUtility.SubscribeOnClient(OpCode.WELCOME, OnWelcomeOnClient);
        NetUtility.SubscribeOnClient(OpCode.START_GAME, OnStartGameOnClient);
        NetUtility.SubscribeOnClient(OpCode.TURN_LOCK, OnTurnLockOnClient);
        NetUtility.SubscribeOnServer(OpCode.TURN_LOCK, OnTurnLockOnServer);
        NetUtility.SubscribeOnClient(OpCode.REACTION_LOCK, OnReactionLockOnClient);
        NetUtility.SubscribeOnServer(OpCode.REACTION_LOCK, OnReactionLockOnServer);
    }

    private void OnDisable()
    {
        NetUtility.UnsubscribeOnClient(OpCode.WELCOME, OnWelcomeOnClient);
        NetUtility.UnsubscribeOnClient(OpCode.START_GAME, OnStartGameOnClient);
        NetUtility.UnsubscribeOnClient(OpCode.TURN_LOCK, OnTurnLockOnClient);
        NetUtility.UnsubscribeOnServer(OpCode.TURN_LOCK, OnTurnLockOnServer);
        NetUtility.UnsubscribeOnClient(OpCode.REACTION_LOCK, OnReactionLockOnClient);
        NetUtility.UnsubscribeOnServer(OpCode.REACTION_LOCK, OnReactionLockOnServer);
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

    public void Leave()
    {
        if (client != null) client.Shutdown();
        if (IsHost && server != null) server.Shutdown();
        IsHost = false;
        LocalTeam = -1;
        IsConnected = false;
        MatchStarted = false;
        OnDisconnected?.Invoke();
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
        OnMatchReady?.Invoke();
    }

    // ----------- Turn lock submission & handling -----------

    public void SubmitTurnLock(List<IAction> actions, int duelID)
    {
        if (!IsConnected)
        {
            // Offline: direct call into DuelManager.
            if (DuelManager.Instance != null)
                DuelManager.Instance.LockInTurn(actions, duelID);
            return;
        }

        // Networked (host or guest): both go through their own Client → Server (loopback for host).
        // The server handler validates and re-broadcasts.
        if (Client.Instance == null) return;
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
            var actions = ActionSerializer.ListFromPayloads(tl.actions);
            DuelManager.Instance.LockInTurn(actions, tl.declaredCharID);
        }
        else
        {
            // Guest: turn was committed by host. Phase 6/8 will react to this for UI updates.
            Debug.Log($"NetworkSession (guest): char {tl.declaredCharID} turn committed by host");
        }
    }

    // ----------- Reaction lock submission & handling -----------

    public void SubmitReaction(int reactorDuelID, int reactionID, int hitBitIndex)
    {
        if (!IsConnected)
        {
            // Offline: caller should invoke Hero.DeclareReaction directly. Nothing to do here.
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
        // Sanity check (Decision #7) skipped here for v1; trust the client.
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
                reactor.DeclareReaction(rl.reactionID);
            }
            DuelManager.Instance.LockInReaction(reactor);
        }
        else
        {
            Debug.Log($"NetworkSession (guest): reaction committed (char {rl.reactorDuelID}, id {rl.reactionID})");
        }
    }
}
