using System;
using Unity.Collections;
using Unity.Networking.Transport;
using Unity.Networking.Transport.Relay;
using Unity.Networking.Transport.Utilities;
using UnityEngine;

public class Client : MonoBehaviour
{
    #region Singleton Implementation
    public static Client Instance { get; private set; }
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
        foreach (Client other in FindObjectsByType<Client>(FindObjectsSortMode.None))
        {
            if (other != this) other.enabled = false;
        }
        enabled = true;
    }
    #endregion

    public NetworkDriver driver;
    private NetworkPipeline gameplayPipeline;
    private NetworkConnection connection;

    private bool isActive = false;
    public System.Action connectionDropped;

    // Set by server reply to NetWelcome. -1 until handshake completes.
    // Phase 1 NetworkSession will own this; for now Client holds it.
    public static int AssignedTeam = -1;

    public void Init(string ip, ushort port, RelayServerData? relayData = null)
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
            var rd = relayData.Value;
            gameplayPipeline = driver.CreatePipeline(typeof(FragmentationPipelineStage), typeof(ReliableSequencedPipelineStage));
            driver.Bind(NetworkEndpoint.AnyIpv4);
            connection = driver.Connect(rd.Endpoint);
            Debug.Log("Client: connecting via Unity Relay");
        }
        else
        {
            gameplayPipeline = driver.CreatePipeline(typeof(FragmentationPipelineStage), typeof(ReliableSequencedPipelineStage));
            NetworkEndpoint endpoint = NetworkEndpoint.Parse(ip, port);
            connection = driver.Connect(endpoint);
            Debug.Log("Attempting to connect to server on " + endpoint.Address);
        }

        isActive = true;

        RegisterToEvent();
    }

    public void Shutdown()
    {
        if (isActive) {
            UnregisterToEvent();
            driver.Dispose();
            isActive = false;
            connection = default(NetworkConnection);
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

        driver.ScheduleUpdate().Complete();
        CheckAlive();
        if (!isActive) return;

        UpdateMessagePump();
    }

    private void CheckAlive()
    {
        if (!connection.IsCreated && isActive)
        {
            Debug.Log("Something went wrong during connection to the server");
            connectionDropped?.Invoke();
            Shutdown();
        }
    }
    private void UpdateMessagePump()
    {
        DataStreamReader stream;
        NetworkEvent.Type cmd;
        while ((cmd = connection.PopEvent(driver, out stream)) != NetworkEvent.Type.Empty)
        {
            if (cmd == NetworkEvent.Type.Connect)
            {
                SendToServer(new NetWelcome());
                Debug.Log("Connected to server");
            }
            else if (cmd == NetworkEvent.Type.Data)
            {
                NetUtility.OnData(stream, default(NetworkConnection));
            } 
            else if (cmd == NetworkEvent.Type.Disconnect)
            {
                Debug.LogWarning($"Disconnected from server (reason byte: {(stream.Length > 0 ? stream.ReadByte() : -1)})");
                connection = default(NetworkConnection);
                Shutdown();
                connectionDropped?.Invoke();
                return;
            }
        }
    }

    public void SendToServer(NetMessage msg)
    {
        if (!isActive || !driver.IsCreated || !connection.IsCreated)
        {
            Debug.LogError("Client: cannot send " + msg.Code + ": transport is not connected");
            return;
        }
        // Heartbeats do not need to occupy the reliable gameplay window.
        var pipeline = msg.Code == OpCode.KEEP_ALIVE ? NetworkPipeline.Null : gameplayPipeline;
        int status = driver.BeginSend(pipeline, connection, out var writer);
        if (status != 0)
        {
            Debug.LogError($"Client: BeginSend {msg.Code} failed ({status})");
            return;
        }
        msg.Serialize(ref writer);
        status = driver.EndSend(writer);
        if (status < 0) Debug.LogError($"Client: EndSend {msg.Code} failed ({status})");
    }
    
    private void RegisterToEvent()
    {
        NetUtility.SubscribeOnClient(OpCode.KEEP_ALIVE, OnKeepAlive);
        NetUtility.SubscribeOnClient(OpCode.WELCOME, OnWelcomeOnClient);
    }

    private void UnregisterToEvent()
    {
        NetUtility.UnsubscribeOnClient(OpCode.KEEP_ALIVE, OnKeepAlive);
        NetUtility.UnsubscribeOnClient(OpCode.WELCOME, OnWelcomeOnClient);
    }

    private void OnKeepAlive(NetMessage nm)
    {
        SendToServer(nm);
    }

    private void OnWelcomeOnClient(NetMessage nm)
    {
        NetWelcome nw = (NetWelcome)nm;
        AssignedTeam = nw.assignedTeam;
        Debug.Log($"Client assigned to team {AssignedTeam}");
    }
}
