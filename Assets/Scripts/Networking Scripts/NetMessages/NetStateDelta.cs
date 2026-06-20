using Unity.Collections;
using Unity.Networking.Transport;

// Host → guest: one of a Hero's resource pools changed.
// Guest applies via Hero.ApplyAuthoritativeDelta(kind, value), bypassing the gameplay gate.
public class NetStateDelta : NetMessage
{
    public int duelID;
    public byte kind;   // StatKind cast to byte
    public int value;

    public NetStateDelta()
    {
        Code = OpCode.STATE_DELTA;
    }

    public NetStateDelta(DataStreamReader reader)
    {
        Code = OpCode.STATE_DELTA;
        Deserialize(reader);
    }

    public override void Serialize(ref DataStreamWriter writer)
    {
        writer.WriteByte((byte)Code);
        writer.WriteInt(duelID);
        writer.WriteByte(kind);
        writer.WriteInt(value);
    }

    public override void Deserialize(DataStreamReader reader)
    {
        duelID = reader.ReadInt();
        kind = reader.ReadByte();
        value = reader.ReadInt();
    }
}
