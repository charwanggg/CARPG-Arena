using System;
using NUnit.Framework;
using Unity.Collections;
using Unity.Networking.Transport;
using UnityEngine;

public class NetMessageRoundtripTests
{
    [Test]
    public void TurnLock_RoundTripPreservesEveryActionField()
    {
        ActionPayload action = ActionPayload.Empty(ActionKind.Move, 2);
        action.weaponSlot = 1;
        action.skillID = 17;
        action.targetDuelID = 0;
        action.targetSpace = new Vector2Int(-3, 4);
        action.direction = new Vector2Int(1, -1);
        action.path = new[] { new Vector2Int(0, 0), new Vector2Int(-1, 1), new Vector2Int(-2, 1) };

        NetTurnLock copy = RoundTrip(new NetTurnLock { declaredCharID = 2, actions = new[] { action } },
            reader => new NetTurnLock(reader));

        Assert.That(copy.declaredCharID, Is.EqualTo(2));
        Assert.That(copy.actions, Has.Length.EqualTo(1));
        ActionPayload actual = copy.actions[0];
        Assert.That(actual.kind, Is.EqualTo((byte)ActionKind.Move));
        Assert.That(actual.actorDuelID, Is.EqualTo(2));
        Assert.That(actual.weaponSlot, Is.EqualTo(1));
        Assert.That(actual.skillID, Is.EqualTo(17));
        Assert.That(actual.targetDuelID, Is.EqualTo(0));
        Assert.That(actual.targetSpace, Is.EqualTo(new Vector2Int(-3, 4)));
        Assert.That(actual.direction, Is.EqualTo(new Vector2Int(1, -1)));
        Assert.That(actual.path, Is.EqualTo(action.path));
    }

    [Test]
    public void StateAndPositionDeltas_RoundTripWithoutPrecisionLoss()
    {
        NetStateDelta state = RoundTrip(new NetStateDelta
        {
            duelID = 3,
            kind = (byte)StatKind.STM,
            value = -41
        }, reader => new NetStateDelta(reader));
        Assert.That((state.duelID, state.kind, state.value), Is.EqualTo((3, (byte)StatKind.STM, -41)));

        NetPositionDelta position = RoundTrip(new NetPositionDelta
        {
            duelID = 1,
            x = -7,
            y = 9
        }, reader => new NetPositionDelta(reader));
        Assert.That((position.duelID, position.x, position.y), Is.EqualTo((1, -7, 9)));
    }

    [Test]
    public void ReactionPromptAndLock_RoundTrip()
    {
        NetReactionPrompt prompt = RoundTrip(new NetReactionPrompt { reactorDuelID = 2, timerMs = 30000 },
            reader => new NetReactionPrompt(reader));
        Assert.That((prompt.reactorDuelID, prompt.timerMs), Is.EqualTo((2, 30000)));

        NetReactionLock reaction = RoundTrip(new NetReactionLock
        {
            reactorDuelID = 2,
            reactionID = 13,
            hitBitIndex = 4
        }, reader => new NetReactionLock(reader));
        Assert.That((reaction.reactorDuelID, reaction.reactionID, reaction.hitBitIndex), Is.EqualTo((2, 13, 4)));
    }

    [Test]
    public void TurnAdvancedAndStateHash_RoundTrip()
    {
        NetTurnAdvanced turn = RoundTrip(new NetTurnAdvanced { nextDuelID = 3 }, reader => new NetTurnAdvanced(reader));
        Assert.That(turn.nextDuelID, Is.EqualTo(3));

        NetStateHash hash = RoundTrip(new NetStateHash { hash = unchecked((long)0xFEDCBA9876543210) },
            reader => new NetStateHash(reader));
        Assert.That(hash.hash, Is.EqualTo(unchecked((long)0xFEDCBA9876543210)));
    }

    [Test]
    public void DecoderRejectsOversizedActionAndPathCountsBeforeAllocating()
    {
        {
            var writer = new DataStreamWriter(32, Allocator.Temp);
            writer.WriteInt(0);
            writer.WriteInt(NetworkProtocol.MaxActionsPerTurn + 1);
            var reader = new DataStreamReader(writer.AsNativeArray());
            Assert.Throws<InvalidOperationException>(() => new NetTurnLock(reader));
        }

        {
            var writer = new DataStreamWriter(128, Allocator.Temp);
            writer.WriteByte((byte)ActionKind.Move);
            for (int i = 0; i < 8; i++) writer.WriteInt(0);
            writer.WriteInt(NetworkProtocol.MaxPathSpaces + 1);
            var reader = new DataStreamReader(writer.AsNativeArray());
            Assert.Throws<InvalidOperationException>(() => ActionPayload.Read(reader));
        }
    }

    [Test]
    public void NetUtilityDispatchesOneDecodedMessageToTheSubscribedClient()
    {
        NetMessage received = null;
        Action<NetMessage> handler = message => received = message;
        NetUtility.SubscribeOnClient(OpCode.TURN_ADVANCED, handler);
        try
        {
            var writer = new DataStreamWriter(16, Allocator.Temp);
            new NetTurnAdvanced { nextDuelID = 2 }.Serialize(ref writer);
            NetUtility.OnData(new DataStreamReader(writer.AsNativeArray()), default);
            Assert.That(received, Is.TypeOf<NetTurnAdvanced>());
            Assert.That(((NetTurnAdvanced)received).nextDuelID, Is.EqualTo(2));
        }
        finally
        {
            NetUtility.UnsubscribeOnClient(OpCode.TURN_ADVANCED, handler);
        }
    }

    private static T RoundTrip<T>(NetMessage source, Func<DataStreamReader, T> deserialize)
    {
        var writer = new DataStreamWriter(4096, Allocator.Temp);
        source.Serialize(ref writer);
        var reader = new DataStreamReader(writer.AsNativeArray());
        Assert.That((OpCode)reader.ReadByte(), Is.EqualTo(source.Code));
        return deserialize(reader);
    }
}
