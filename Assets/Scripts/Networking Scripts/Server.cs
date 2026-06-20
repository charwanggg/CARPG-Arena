using System;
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
    #endregion

    public const int MaxConnections = 4;
    public const int RequiredPlayersForStart = 2;

    public NetworkDriver driver;
    private NativeList<NetworkConnection> connections;

    private bool isActive = false;
    private const float keepAliveTickRate = 20.0f;
    private float lastKeepAlive;
    private int welcomedCount = 0;

    public System.Action connectionDropped;

    public void Init(ushort port, RelayServerData? relayData = null)
    {
        if (relayData.HasValue)
        {
            var rd = relayData.Value;
            var settings = new NetworkSettings();
            settings.WithRelayParameters(ref rd);
            driver = NetworkDriver.Create(settings);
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
            driver = NetworkDriver.Create();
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
        }
    }

    public void OnDestroy()
    {
        Shutdown();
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
        int team = -1;
        for (int i = 0; i < connections.Length; i++)
        {
            if (connections[i] == cnn)
            {
                team = i;
                break;
            }
        }

        NetWelcome reply = new NetWelcome { assignedTeam = team };
        SendToClient(cnn, reply);
        Debug.Log($"Server assigned team {team} to incoming connection");

        welcomedCount++;
        if (welcomedCount == RequiredPlayersForStart)
        {
            Debug.Log($"All {RequiredPlayersForStart} players welcomed; broadcasting NetStartGame");
            Broadcast(new NetStartGame());
        }
    }
}