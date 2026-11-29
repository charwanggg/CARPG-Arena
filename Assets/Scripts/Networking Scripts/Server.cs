using System;
using System.Collections.Generic;
using Unity.Collections;
using Unity.Networking.Transport;
using Unity.Networking.Transport.Relay;
using Unity.Networking.Transport.Utilities;
using UnityEngine;

public class Server : MonoBehaviour
{
    #region Singleton Implementation
    public static Server Instance { get; private set; }
    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            enabled = false;
            return;
        }
        Instance = this;
    }

    public void ActivateAsSessionTransport()
    {
        Instance = this;
        foreach (Server other in FindObjectsByType<Server>(FindObjectsSortMode.None))
        {
            if (other != this) other.enabled = false;
        }
        enabled = true;
    }
    #endregion

    public const int MaxConnections = 4;
    public const int RequiredPlayersForStart = 2;

    public NetworkDriver driver;
    private NetworkPipeline gameplayPipeline;
    private NativeList<NetworkConnection> connections;

    private bool isActive = false;
    private const float keepAliveIntervalSeconds = 1.0f;
    private float lastKeepAlive;
    private int welcomedCount = 0;
    private readonly Dictionary<NetworkConnection, int> assignedTeams = new Dictionary<NetworkConnection, int>();

    public System.Action connectionDropped;
    public System.Action allPlayersWelcomed;

    public void Init(ushort port, RelayServerData? relayData = null, bool hasLocalHost = false)
    {
        var settings = new NetworkSettings();
        settings.WithFragmentationStageParameters(NetSkillLoadout.PacketCapacity);
        if (relayData.HasValue)
        {
            var rd = relayData.Value;
            settings.WithRelayParameters(ref rd);
        }
        driver = NetworkDriver.Create(settings);
        settings.Dispose();
        if (relayData.HasValue)
        {
            gameplayPipeline = driver.CreatePipeline(typeof(FragmentationPipelineStage), typeof(ReliableSequencedPipelineStage));
            if (driver.Bind(NetworkEndpoint.AnyIpv4) != 0)
            {
                Debug.LogError("Server: failed to bind to Relay endpoint");
                return;
            }
            driver.Listen();
            Debug.Log("Server: listening via Unity Relay");
        }
        else
        {
            gameplayPipeline = driver.CreatePipeline(typeof(FragmentationPipelineStage), typeof(ReliableSequencedPipelineStage));
            NetworkEndpoint endpoint = NetworkEndpoint.AnyIpv4;
            endpoint.Port = port;
            if (driver.Bind(endpoint) != 0)
            {
                Debug.Log("Unable to bind to port " + endpoint.Port);
                return;
            }
            driver.Listen();
            Debug.Log("Currently listening on port " + endpoint.Port);
        }

        connections = new NativeList<NetworkConnection>(MaxConnections, Allocator.Persistent);
        // Relay hosts run in this process and do not join their own allocation.
        // Reserve team 0 so the first transport connection is the remote guest.
        welcomedCount = hasLocalHost ? 1 : 0;
        isActive = true;

        NetUtility.SubscribeOnServer(OpCode.WELCOME, OnWelcomeOnServer);
    }

    public void Shutdown()
    {
        if (isActive) {
            NetUtility.UnsubscribeOnServer(OpCode.WELCOME, OnWelcomeOnServer);
            driver.Dispose();
            connections.Dispose();
            isActive = false;
            welcomedCount = 0;
            assignedTeams.Clear();
        }
    }

    public void OnDestroy()
    {
        Shutdown();
        if (Instance == this) Instance = null;
    }

    public void Update()
    {
        if (!isActive)
            return;

        KeepAlive();

        driver.ScheduleUpdate().Complete();

        CleanupConnections();
        AcceptNewConnections();
        UpdateMessagePump();
    }

    private void KeepAlive()
    {
        if (Time.realtimeSinceStartup - lastKeepAlive > keepAliveIntervalSeconds)
        {
            lastKeepAlive = Time.realtimeSinceStartup;
            Broadcast(new NetKeepAlive());
        }
    }

    private void CleanupConnections()
    {
        for (int i = 0; i < connections.Length; i++)
        {
            if (!connections[i].IsCreated)
            {
                connections.RemoveAtSwapBack(i);
                --i;
            }
        }
    }

    private void AcceptNewConnections()
    {
        NetworkConnection c;
        while ((c = driver.Accept()) != default(NetworkConnection))
        {
            connections.Add(c);
        }
    }

    private void UpdateMessagePump()
    {
        DataStreamReader stream;
        for (int i = 0; i < connections.Length; i++)
        {
            NetworkEvent.Type cmd;
            while ((cmd = driver.PopEventForConnection(connections[i], out stream)) != NetworkEvent.Type.Empty)
            {
                if (cmd == NetworkEvent.Type.Data)
                {
                    NetUtility.OnData(stream, connections[i], this);
                }
                else if (cmd == NetworkEvent.Type.Disconnect)
                {
                    Debug.LogWarning($"Client disconnected from server (slot {i}, reason byte: {(stream.Length > 0 ? stream.ReadByte() : -1)})");
                    assignedTeams.Remove(connections[i]);
                    connections[i] = default(NetworkConnection);
                    connectionDropped?.Invoke();
                    return;
                }
            }
        }
    }

    public void Broadcast(NetMessage msg)
    {
        if (!isActive || !connections.IsCreated) return;
        for (int i = 0; i < connections.Length; i++)
        {
            if (connections[i].IsCreated)
            {
                // Debug.Log($"Sending message to {connections[i].InternalId}");
                SendToClient(connections[i], msg);
            }
        }
    }

    public void SendToClient(NetworkConnection connection, NetMessage msg)
    {
        if (!isActive || !driver.IsCreated || !connection.IsCreated)
        {
            Debug.LogError("Server: cannot send " + msg.Code + ": transport is not connected");
            return;
        }
        // Heartbeats do not need to occupy the reliable gameplay window.
        var pipeline = msg.Code == OpCode.KEEP_ALIVE ? NetworkPipeline.Null : gameplayPipeline;
        int status = driver.BeginSend(pipeline, connection, out var writer);
        if (status != 0)
        {
            Debug.LogError($"Server: BeginSend {msg.Code} failed ({status})");
            return;
        }
        msg.Serialize(ref writer);
        status = driver.EndSend(writer);
        if (status < 0) Debug.LogError($"Server: EndSend {msg.Code} failed ({status})");
    }

    // Slot 0 = host's own loopback client (first to connect), slot 1 = guest.
    // Convention defined in plan: team 0 = DuelIDs 0,1 ; team 1 = DuelIDs 2,3.
    private void OnWelcomeOnServer(NetMessage msg, NetworkConnection cnn)
    {
        bool alreadyWelcomed = assignedTeams.TryGetValue(cnn, out int existingTeam);
        int team = alreadyWelcomed ? existingTeam : welcomedCount;
        assignedTeams[cnn] = team;

        NetWelcome reply = new NetWelcome { assignedTeam = team };
        SendToClient(cnn, reply);
        Debug.Log($"Server assigned team {team} to incoming connection");

        if (alreadyWelcomed) return;
        welcomedCount++;
        if (welcomedCount == RequiredPlayersForStart)
        {
            Debug.Log($"All {RequiredPlayersForStart} players welcomed; broadcasting NetStartGame");
            Broadcast(new NetStartGame());
            allPlayersWelcomed?.Invoke();
        }
    }


    public bool TryGetAssignedTeam(NetworkConnection connection, out int team)
    {
        return assignedTeams.TryGetValue(connection, out team);
    }
}
