using System.Collections;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.Text.RegularExpressions;
using NUnit.Framework;
using Unity.Networking.Transport;
using UnityEngine;
using UnityEngine.TestTools;

public class TransportLoopbackTests
{
    [Test]
    public void SecondServer_CannotBindSamePort_UntilFirstShutsDown()
    {
        ushort port = ReserveAvailableUdpPort();
        GameObject firstObject = new GameObject("test-port-owner");
        GameObject secondObject = new GameObject("test-port-contender");
        Server first = firstObject.AddComponent<Server>();
        Server second = secondObject.AddComponent<Server>();

        try
        {
            Assert.That(first.Init(port), Is.True);
            LogAssert.Expect(LogType.Error,
                new Regex("Failed to bind UDP socket because the address is already in use.*"));
            LogAssert.Expect(LogType.Error, $"Unable to bind to port {port}");
            Assert.That(second.Init(port), Is.False,
                "Two server sockets cannot own the same UDP address/port pair.");
            first.Shutdown();
            Assert.That(second.Init(port), Is.True,
                "The port must be reusable as soon as the prior host shuts down.");
        }
        finally
        {
            first.Shutdown();
            second.Shutdown();
            Object.DestroyImmediate(firstObject);
            Object.DestroyImmediate(secondObject);
        }
    }

    [UnityTest]
    public IEnumerator HostAndGuest_CanConnectOnSameMachine()
    {
        ushort port = ReserveAvailableUdpPort();
        GameObject serverObject = new GameObject("test-local-host-server");
        GameObject hostClientObject = new GameObject("test-local-host-client");
        GameObject guestClientObject = new GameObject("test-local-guest-client");
        Server server = serverObject.AddComponent<Server>();
        Client hostClient = hostClientObject.AddComponent<Client>();
        Client guestClient = guestClientObject.AddComponent<Client>();
        var teams = new List<int>();
        System.Action<NetMessage> handler = message => teams.Add(((NetWelcome)message).assignedTeam);
        NetUtility.SubscribeOnClient(OpCode.WELCOME, handler);

        try
        {
            Assert.That(server.Init(port), Is.True);
            hostClient.Init("127.0.0.1", port);
            guestClient.Init("127.0.0.1", port);
            yield return PumpUntil(server, hostClient, guestClient, () => teams.Count >= 2);
            CollectionAssert.AreEquivalent(new[] { 0, 1 }, teams);
        }
        finally
        {
            NetUtility.UnsubscribeOnClient(OpCode.WELCOME, handler);
            hostClient.Shutdown();
            guestClient.Shutdown();
            server.Shutdown();
            Object.DestroyImmediate(hostClientObject);
            Object.DestroyImmediate(guestClientObject);
            Object.DestroyImmediate(serverObject);
        }
    }

    [UnityTest]
    public IEnumerator RepeatedLocalHostCycles_ReleasePortAndReconnect()
    {
        ushort port = ReserveAvailableUdpPort();
        GameObject serverObject = new GameObject("test-cycle-server");
        GameObject clientObject = new GameObject("test-cycle-client");
        Server server = serverObject.AddComponent<Server>();
        Client client = clientObject.AddComponent<Client>();
        int welcomes = 0;
        System.Action<NetMessage> handler = _ => welcomes++;
        NetUtility.SubscribeOnClient(OpCode.WELCOME, handler);

        try
        {
            for (int cycle = 1; cycle <= 5; cycle++)
            {
                Assert.That(server.Init(port), Is.True, $"Host cycle {cycle} could not bind.");
                client.Init("127.0.0.1", port);
                yield return PumpUntil(server, client, client, () => welcomes >= cycle);
                client.Shutdown();
                server.Shutdown();
            }
        }
        finally
        {
            NetUtility.UnsubscribeOnClient(OpCode.WELCOME, handler);
            client.Shutdown();
            server.Shutdown();
            Object.DestroyImmediate(clientObject);
            Object.DestroyImmediate(serverObject);
        }
    }

    [Test]
    public void Server_CanBeReinitializedOnSamePort()
    {
        ushort port = ReserveAvailableUdpPort();
        GameObject serverObject = new GameObject("test-server-reinitialize");
        Server server = serverObject.AddComponent<Server>();

        try
        {
            Assert.That(server.Init(port), Is.True);
            Assert.That(server.Init(port), Is.True,
                "Reinitializing must release the previous driver before binding the replacement.");
            Assert.DoesNotThrow(server.Update);
        }
        finally
        {
            server.Shutdown();
            Object.DestroyImmediate(serverObject);
        }
    }

    [UnityTest]
    public IEnumerator ServerAndTwoPlayers_HandshakeAndExchangeOwnedTurnsOverUdp()
    {
        ushort port = ReserveAvailableUdpPort();
        GameObject serverObject = new GameObject("test-server");
        GameObject firstClientObject = new GameObject("test-client-0");
        GameObject secondClientObject = new GameObject("test-client-1");
        Server server = serverObject.AddComponent<Server>();
        Client firstClient = firstClientObject.AddComponent<Client>();
        Client secondClient = secondClientObject.AddComponent<Client>();

        var welcomedTeams = new List<int>();
        var acceptedTurns = new List<int>();
        int deliveredTurnCopies = 0;
        System.Action<NetMessage> welcomeHandler = message => welcomedTeams.Add(((NetWelcome)message).assignedTeam);
        System.Action<NetMessage> turnClientHandler = _ => deliveredTurnCopies++;
        System.Action<NetMessage, NetworkConnection> turnServerHandler = (message, connection) =>
        {
            NetTurnLock turn = (NetTurnLock)message;
            if (server.TryGetAssignedTeam(connection, out int team)
                && NetworkProtocol.TeamOwnsDuelID(team, turn.declaredCharID)
                && NetworkProtocol.TryValidateTurn(turn.declaredCharID, turn.actions, out _))
            {
                acceptedTurns.Add(turn.declaredCharID);
                server.Broadcast(turn);
            }
        };

        NetUtility.SubscribeOnClient(OpCode.WELCOME, welcomeHandler);
        NetUtility.SubscribeOnClient(OpCode.TURN_LOCK, turnClientHandler);
        NetUtility.SubscribeOnServer(OpCode.TURN_LOCK, turnServerHandler);
        try
        {
            server.Init(port);
            firstClient.Init("127.0.0.1", port);
            secondClient.Init("127.0.0.1", port);

            yield return PumpUntil(server, firstClient, secondClient, () => welcomedTeams.Count >= 2);
            CollectionAssert.AreEquivalent(new[] { 0, 1 }, welcomedTeams);

            firstClient.SendToServer(TurnFor(0));
            secondClient.SendToServer(TurnFor(2));
            yield return PumpUntil(server, firstClient, secondClient,
                () => acceptedTurns.Count >= 2 && deliveredTurnCopies >= 4);

            CollectionAssert.AreEquivalent(new[] { 0, 2 }, acceptedTurns);
            Assert.That(deliveredTurnCopies, Is.EqualTo(4),
                "Each accepted turn must be broadcast to both connected players.");
        }
        finally
        {
            NetUtility.UnsubscribeOnClient(OpCode.WELCOME, welcomeHandler);
            NetUtility.UnsubscribeOnClient(OpCode.TURN_LOCK, turnClientHandler);
            NetUtility.UnsubscribeOnServer(OpCode.TURN_LOCK, turnServerHandler);
            firstClient.Shutdown();
            secondClient.Shutdown();
            server.Shutdown();
            Object.DestroyImmediate(firstClientObject);
            Object.DestroyImmediate(secondClientObject);
            Object.DestroyImmediate(serverObject);
        }
    }

    private static NetTurnLock TurnFor(int duelID)
    {
        return new NetTurnLock
        {
            declaredCharID = duelID,
            actions = new[] { ActionPayload.Empty(ActionKind.Save, duelID) }
        };
    }

    private static IEnumerator PumpUntil(Server server, Client first, Client second,
        System.Func<bool> completed)
    {
        for (int frame = 0; frame < 300 && !completed(); frame++)
        {
            server.Update();
            first.Update();
            second.Update();
            yield return null;
        }
        Assert.That(completed(), Is.True, "Transport operation timed out.");
    }

    private static ushort ReserveAvailableUdpPort()
    {
        using var socket = new UdpClient(new IPEndPoint(IPAddress.Loopback, 0));
        return (ushort)((IPEndPoint)socket.Client.LocalEndPoint).Port;
    }
}
