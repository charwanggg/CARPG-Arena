using System;
using Unity.Collections;
using Unity.Networking.Transport;

public class NetTurnOrder : NetMessage
{
    public int roundNumber;
    public int currentDuelID = -1;
    public int[] queuedDuelIDs;
    public int[] nextRoundDuelIDs;

    public NetTurnOrder() { Code = OpCode.TURN_ORDER; }
    public NetTurnOrder(DataStreamReader reader) : this() { Deserialize(reader); }

    public override void Serialize(ref DataStreamWriter writer)
    {
        base.Serialize(ref writer);
        writer.WriteInt(roundNumber);
        writer.WriteInt(currentDuelID);
        WriteIDs(ref writer, queuedDuelIDs);
        WriteIDs(ref writer, nextRoundDuelIDs);
    }

    public override void Deserialize(DataStreamReader reader)
    {
        roundNumber = reader.ReadInt();
        currentDuelID = reader.ReadInt();
        queuedDuelIDs = ReadIDs(reader);
        nextRoundDuelIDs = ReadIDs(reader);
    }

    private static void WriteIDs(ref DataStreamWriter writer, int[] ids)
    {
        int count = ids == null ? 0 : ids.Length;
        writer.WriteInt(count);
        for (int i = 0; i < count; i++) writer.WriteInt(ids[i]);
    }

    private static int[] ReadIDs(DataStreamReader reader)
    {
        int count = reader.ReadInt();
        if (count < 0 || count > NetworkProtocol.HeroCount)
            throw new InvalidOperationException($"Invalid turn-order count {count}");
        var ids = new int[count];
        for (int i = 0; i < count; i++)
        {
            ids[i] = reader.ReadInt();
            if (!NetworkProtocol.IsValidDuelID(ids[i]))
                throw new InvalidOperationException($"Invalid turn-order DuelID {ids[i]}");
        }
        return ids;
    }
}
