using Unity.Collections;
using Unity.Networking.Transport;

// Host → guest: a Hero moved on the board. Guest applies the new position
// without re-running movement logic (no collision/animation side effects;
// animation is driven separately by NetAnimationTrigger).
public class NetPositionDelta : NetMessage
{
    public int duelID;
    public int x;
    public int y;

    public NetPositionDelta()
    {
        Code = OpCode.POSITION_DELTA;
    }

    public NetPositionDelta(DataStreamReader reader)
    {
        Code = OpCode.POSITION_DELTA;
        Deserialize(reader);
    }

    public override void Serialize(ref DataStreamWriter writer)
    {
        writer.WriteByte((byte)Code);
        writer.WriteInt(duelID);
        writer.WriteInt(x);
        writer.WriteInt(y);
    }

    public override void Deserialize(DataStreamReader reader)
    {
        duelID = reader.ReadInt();
        x = reader.ReadInt();
        y = reader.ReadInt();
    }
}
