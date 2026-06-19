using Unity.Collections;
using Unity.Networking.Transport;

// Host → guest: snapshot fingerprint of all Hero state at end of resolve.
// Guest compares to its mirror and logs a loud desync warning on mismatch.
// This is a testing aid (Decision #7) — not a hard fail in v1.
public class NetStateHash : NetMessage
{
    public long hash;

    public NetStateHash()
    {
        Code = OpCode.STATE_HASH;
    }

    public NetStateHash(DataStreamReader reader)
    {
        Code = OpCode.STATE_HASH;
        Deserialize(reader);
    }

    public override void Serialize(ref DataStreamWriter writer)
    {
        writer.WriteByte((byte)Code);
        writer.WriteLong(hash);
    }

    public override void Deserialize(DataStreamReader reader)
    {
        hash = reader.ReadLong();
    }
}
