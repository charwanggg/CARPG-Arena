using System;
using System.Collections.Generic;
using Unity.Collections;
using Unity.Networking.Transport;
using Unity.Networking.Transport.Relay;
using UnityEngine;

public class Server : MonoBehaviour
{
    #region Singleton Implementation
    public static Server Instance { get; private set; }
    private void Awake()
    {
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

    public const int MaxConnections = NetworkProtocol.PlayerCount;
    public const int RequiredPlayersForStart = 2;

    public NetworkDriver driver;
    private NativeList<NetworkConnection> connections;

    private bool isActive = false;
    private const float keepAliveTickRate = 20.0f;
    private float lastKeepAlive;
    private int welcomedCount = 0;
    private readonly Dictionary<NetworkConnection, int> assignedTeams = new Dictionary<NetworkConnection, int>();

    public System.Action connectionDropped;
    public System.Action allPlayersWelcomed;

    public bool Init(ushort port, RelayServerData? relayData = null, bool hasLocalHost = false)
    {
        // Init may be reached again when the host button is retried. Release the
        // previous socket before replacing the driver, otherwise its port remains
        // bound and the replacement driver is immediately disposed on bind failure.
        Shutdown();

        if (relayData.HasValue)
        {
            var rd = relayData.Value;
            var settings = new NetworkSettings();
            settings.WithRelayParameters(ref rd);
            driver = NetworkDriver.Create(settings);
            if (driver.Bind(NetworkEndpoint.AnyIpv4) != 0)
            {
                Debug.LogError("Server: failed to bind to Relay endpoint");
                driver.Dispose();
                return false;
            }
            driver.Listen();
            Debug.Log("Server: listening via Unity Relay");
        }
        else
        {
            driver = NetworkDriver.Create();
            NetworkEndpoint endpoint = NetworkEndpoint.AnyIpv4;
            endpoint.Port = port;
            if (driver.Bind(endpoint) != 0)
            {
                Debug.LogError("Unable to bind to port " + endpoint.Port);
                driver.Dispose();
                return false;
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
        return true;
    }

    public void Shutdown()
    {
        if (isActive)
        {
            NetUtility.UnsubscribeOnServer(OpCode.WELCOME, OnWelcomeOnServer);
        }

        // Clear the state first so Update cannot schedule a driver while teardown
        // callbacks or scene lifecycle events are running.
        isActive = false;
        if (driver.IsCreated)
            driver.Dispose();
        if (connections.IsCreated)
            connections.Dispose();
        welcomedCount = 0;
        assignedTeams.Clear();
    }

    public void OnDestroy()
    {
        Shutdown();
    }

    public void Update()
    {
        if (!isActive)
            return;

        if (!driver.IsCreated)
        {
            Debug.LogError("Server transport became inactive unexpectedly; shutting it down instead of scheduling a disposed NetworkDriver.");
            Shutdown();
            return;
        }

        KeepAlive();

        driver.ScheduleUpdate().Complete();

        CleanupConnections();
        AcceptNewConnections();
        UpdateMessagePump();
    }

    private void KeepAlive()
    {
        if (Time.time - lastKeepAlive > 1.0f / keepAliveTickRate)
        {
            lastKeepAlive = Time.time;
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
                    Debug.Log($"Client disconnected from server (slot {i})");
                    assignedTeams.Remove(connections[i]);
                    connections[i] = default(NetworkConnection);
                    connectionDropped?.Invoke();
                }
            }
        }
    }

    public void Broadcast(NetMessage msg)
    {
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
        DataStreamWriter writer;
        driver.BeginSend(connection, out writer);
        msg.Serialize(ref writer);
        driver.EndSend(writer);
    }

    // Slot 0 = host's own loopback client (first to connect), slot 1 = guest.
    // Convention defined in plan: team 0 = DuelIDs 0,1 ; team 1 = DuelIDs 2,3.
    private void OnWelcomeOnServer(NetMessage msg, NetworkConnection cnn)
    {
        if (assignedTeams.TryGetValue(cnn, out int existingTeam))
        {
            SendToClient(cnn, new NetWelcome { assignedTeam = existingTeam });
            return;
        }
        if (welcomedCount >= RequiredPlayersForStart)
        {
            Debug.LogWarning("Server rejected an extra player: this is a two-player match");
            cnn.Disconnect(driver);
            return;
        }

        int team = welcomedCount;
        assignedTeams[cnn] = team;

        NetWelcome reply = new NetWelcome { assignedTeam = team };
        SendToClient(cnn, reply);
        Debug.Log($"Server assigned team {team} to incoming connection");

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
