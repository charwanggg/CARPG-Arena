using Unity.Collections;
using Unity.Networking.Transport;

// Sent by guest → host when guest's character chooses a reaction (Block/Dodge/Parry/Pass).
// Re-broadcast by host → guest after host commits the reaction.
//
// reactionID semantics match Hero.GetReactionByID convention:
//   0 = Block, 1 = Dodge, 2 = Parry, 3+ = reaction skills (Riposte, etc.)
//   -1 = Pass (no reaction)
public class NetReactionLock : NetMessage
{
    public int reactorDuelID;
    public int reactionID;
    public int hitBitIndex;  // which incoming hit this reacts to (currReacting on Hero)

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
        writer.WriteInt(reactionID);
        writer.WriteInt(hitBitIndex);
    }

    public override void Deserialize(DataStreamReader reader)
    {
        reactorDuelID = reader.ReadInt();
        reactionID = reader.ReadInt();
        hitBitIndex = reader.ReadInt();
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
