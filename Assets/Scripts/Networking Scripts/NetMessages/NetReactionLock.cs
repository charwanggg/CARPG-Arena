using Unity.Collections;
using Unity.Networking.Transport;

// Client -> host: complete ordered reaction plan for one defender.
// Host -> clients: accepted plan; an empty array means pass or timeout.
public class NetReactionLock : NetMessage
{
    public int reactorDuelID;
    public int turnSequence;
    public bool accepted;
    public ReactionPayload[] reactions;

    public NetReactionLock()
    {
        Code = OpCode.REACTION_LOCK;
    }

    public NetReactionLock(DataStreamReader reader)
    {
        Code = OpCode.REACTION_LOCK;
        Deserialize(reader);
    }

    public override void Serialize(ref DataStreamWriter writer)
    {
        writer.WriteByte((byte)Code);
        writer.WriteInt(reactorDuelID);
        writer.WriteInt(turnSequence);
        writer.WriteByte(accepted ? (byte)1 : (byte)0);
        int count = reactions?.Length ?? 0;
        writer.WriteInt(count);
        for (int i = 0; i < count; i++) reactions[i].Write(ref writer);
    }

    public override void Deserialize(DataStreamReader reader)
    {
        reactorDuelID = reader.ReadInt();
        turnSequence = reader.ReadInt();
        accepted = reader.ReadByte() != 0;
        int count = reader.ReadInt();
        if (count < 0 || count > 256)
            throw new System.IO.InvalidDataException("Invalid reaction count");
        reactions = new ReactionPayload[count];
        for (int i = 0; i < count; i++) reactions[i] = ReactionPayload.Read(ref reader);
    }

}

public class NetReactionPrompt : NetMessage
{
    public int reactorDuelID;
    public int timerMs;

    public NetReactionPrompt()
    {
        Code = OpCode.REACTION_PROMPT_V1;
    }

    public NetReactionPrompt(DataStreamReader reader) : this()
    {
        Deserialize(reader);
    }

    public override void Serialize(ref DataStreamWriter writer)
    {
        base.Serialize(ref writer);
        writer.WriteInt(reactorDuelID);
        writer.WriteInt(timerMs);
    }

    public override void Deserialize(DataStreamReader reader)
    {
        reactorDuelID = reader.ReadInt();
        timerMs = reader.ReadInt();
    }
}

// Host -> clients: starts the presentation-only pause before reaction input opens.
// Cameras remain client-owned; only the reactors and shot duration are synchronized.
public class NetReactionIntro : NetMessage
{
    public int reactorsFocusMs;
    public int[] reactorDuelIDs;

    public NetReactionIntro()
    {
        Code = OpCode.REACTION_INTRO;
    }

    public NetReactionIntro(DataStreamReader reader) : this()
    {
        Deserialize(reader);
    }

    public override void Serialize(ref DataStreamWriter writer)
    {
        base.Serialize(ref writer);
        writer.WriteInt(reactorsFocusMs);

        int count = reactorDuelIDs?.Length ?? 0;
        writer.WriteInt(count);
        for (int i = 0; i < count; i++)
        {
            writer.WriteInt(reactorDuelIDs[i]);
        }
    }

    public override void Deserialize(DataStreamReader reader)
    {
        reactorsFocusMs = reader.ReadInt();

        int count = reader.ReadInt();
        reactorDuelIDs = new int[count];
        for (int i = 0; i < count; i++)
        {
            reactorDuelIDs[i] = reader.ReadInt();
        }
    }
}
