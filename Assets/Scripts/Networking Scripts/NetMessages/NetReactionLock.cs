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
    public bool commit;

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
        writer.WriteByte(commit ? (byte)1 : (byte)0);
    }

    public override void Deserialize(DataStreamReader reader)
    {
        reactorDuelID = reader.ReadInt();
        reactionID = reader.ReadInt();
        hitBitIndex = reader.ReadInt();
        commit = reader.ReadByte() != 0;
    }

}

public class NetReactionPrompt : NetMessage
{
    public int reactorDuelID;
    public int timerMs;
    public ActionPayload[] actions;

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
        int count = actions == null ? 0 : actions.Length;
        writer.WriteInt(count);
        for (int i = 0; i < count; i++) actions[i].Write(ref writer);
    }

    public override void Deserialize(DataStreamReader reader)
    {
        reactorDuelID = reader.ReadInt();
        timerMs = reader.ReadInt();
        int count = reader.ReadInt();
        if (count < 0 || count > NetworkProtocol.MaxActionsPerTurn)
            throw new System.InvalidOperationException($"Invalid reaction prompt action count {count}");
        actions = new ActionPayload[count];
        for (int i = 0; i < count; i++) actions[i] = ActionPayload.Read(reader);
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

public struct NetReactionSelection
{
    public int reactionID;
    public int hitBitIndex;
}
