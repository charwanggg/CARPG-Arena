using System;
using Unity.Collections;
using Unity.Networking.Transport;

// Sent by guest → host when guest commits a turn for one of their characters.
// Re-broadcast by host → guest after validation, as a "turn committed" notification.
public class NetTurnLock : NetMessage
{
    public int declaredCharID;
    public ActionPayload[] actions;

    public NetTurnLock()
    {
        Code = OpCode.TURN_LOCK;
    }

    public NetTurnLock(DataStreamReader reader)
    {
        Code = OpCode.TURN_LOCK;
        Deserialize(reader);
    }

    public override void Serialize(ref DataStreamWriter writer)
    {
        writer.WriteByte((byte)Code);
        writer.WriteInt(declaredCharID);
        int n = actions == null ? 0 : actions.Length;
        writer.WriteInt(n);
        for (int i = 0; i < n; i++)
        {
            actions[i].Write(ref writer);
        }
    }

    public override void Deserialize(DataStreamReader reader)
    {
        declaredCharID = reader.ReadInt();
        int n = reader.ReadInt();
        if (n < 0 || n > NetworkProtocol.MaxActionsPerTurn)
            throw new InvalidOperationException($"Invalid network action count {n}");
        actions = new ActionPayload[n];
        for (int i = 0; i < n; i++)
        {
            actions[i] = ActionPayload.Read(reader);
        }
    }

}

// Host -> guest after authoritative resolution and turn-end processing.
// The guest advances its mirrored round queue without resolving the actions itself.
public class NetTurnAdvanced : NetMessage
{
    public int nextDuelID;

    public NetTurnAdvanced()
    {
        Code = OpCode.TURN_ADVANCED;
    }

    public NetTurnAdvanced(DataStreamReader reader)
    {
        Code = OpCode.TURN_ADVANCED;
        Deserialize(reader);
    }

    public override void Serialize(ref DataStreamWriter writer)
    {
        writer.WriteByte((byte)Code);
        writer.WriteInt(nextDuelID);
    }

    public override void Deserialize(DataStreamReader reader)
    {
        nextDuelID = reader.ReadInt();
    }
}
