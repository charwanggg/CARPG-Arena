using System;
using System.Collections.Generic;
using Unity.Collections;
using Unity.Networking.Transport;
using UnityEngine;

// Central message bus. Owns:
//   - Factory registration (OpCode → constructor) for inbound deserialization.
//   - Handler subscription (client and server sides) keyed by OpCode.
//   - The single dispatch entrypoint (OnData) called by Server/Client transport pumps.
//
// Adding a new message type touches exactly one file (the message class) and one line here
// (the factory registration in the static ctor).
public static class NetUtility
{
    private static readonly Dictionary<OpCode, Func<DataStreamReader, NetMessage>> factories
        = new Dictionary<OpCode, Func<DataStreamReader, NetMessage>>();
    private static readonly Dictionary<OpCode, Action<NetMessage>> clientHandlers
        = new Dictionary<OpCode, Action<NetMessage>>();
    private static readonly Dictionary<OpCode, Action<NetMessage, NetworkConnection>> serverHandlers
        = new Dictionary<OpCode, Action<NetMessage, NetworkConnection>>();

    static NetUtility()
    {
        Register(OpCode.KEEP_ALIVE, r => new NetKeepAlive(r));
        Register(OpCode.WELCOME, r => new NetWelcome(r));
        Register(OpCode.START_GAME, r => new NetStartGame(r));
        Register(OpCode.SKILL_LOADOUT, r => new NetSkillLoadout(r));
        Register(OpCode.TURN_LOCK, r => new NetTurnLock(r));
        Register(OpCode.REACTION_LOCK, r => new NetReactionLock(r));
        Register(OpCode.STATE_DELTA, r => new NetStateDelta(r));
        Register(OpCode.POSITION_DELTA, r => new NetPositionDelta(r));
        Register(OpCode.BUFF_EVENT, r => new NetBuffEvent(r));
        Register(OpCode.STATE_HASH, r => new NetStateHash(r));
        Register(OpCode.ANIMATION_TRIGGER, r => new NetAnimationTrigger(r));
        Register(OpCode.REACTION_PROMPT_V1, r => new NetReactionPrompt(r));
        Register(OpCode.TURN_ADVANCED, r => new NetTurnAdvanced(r));
        Register(OpCode.REACTION_INTRO, r => new NetReactionIntro(r));
        Register(OpCode.SUBMIT_HUSK_TEAM, r => new NetSubmitHuskTeam(r));
    }

    public static void Register(OpCode op, Func<DataStreamReader, NetMessage> factory)
    {
        factories[op] = factory;
    }

    public static void SubscribeOnClient(OpCode op, Action<NetMessage> handler)
    {
        if (clientHandlers.TryGetValue(op, out var existing))
            clientHandlers[op] = existing + handler;
        else
            clientHandlers[op] = handler;
    }

    public static void UnsubscribeOnClient(OpCode op, Action<NetMessage> handler)
    {
        if (!clientHandlers.TryGetValue(op, out var existing)) return;
        existing -= handler;
        if (existing == null) clientHandlers.Remove(op);
        else clientHandlers[op] = existing;
    }

    public static void SubscribeOnServer(OpCode op, Action<NetMessage, NetworkConnection> handler)
    {
        if (serverHandlers.TryGetValue(op, out var existing))
            serverHandlers[op] = existing + handler;
        else
            serverHandlers[op] = handler;
    }

    public static void UnsubscribeOnServer(OpCode op, Action<NetMessage, NetworkConnection> handler)
    {
        if (!serverHandlers.TryGetValue(op, out var existing)) return;
        existing -= handler;
        if (existing == null) serverHandlers.Remove(op);
        else serverHandlers[op] = existing;
    }

    public static void OnData(DataStreamReader stream, NetworkConnection cnn, Server server = null)
    {
        OpCode op = (OpCode)stream.ReadByte();
        if (!factories.TryGetValue(op, out var factory))
        {
            Debug.LogError($"NetUtility: no factory registered for OpCode {op}");
            return;
        }

        NetMessage msg = factory(stream);
        bool isServer = server != null;
        if (isServer)
        {
            if (serverHandlers.TryGetValue(op, out var sh)) sh.Invoke(msg, cnn);
        }
        else
        {
            if (clientHandlers.TryGetValue(op, out var ch)) ch.Invoke(msg);
        }
    }
}
