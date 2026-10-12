using Unity.Collections;
using Unity.Networking.Transport;

// Host → guest: a Buff was applied to or removed from a Hero.
// buffID references BuffRegistry's stable type ID.
// Phase 6 carries the type only; per-buff parameter blobs (stack count, duration,
// custom fields) are deferred to a Phase 6.1 follow-up — they need a small
// serialization protocol per Buff subclass which we add as concrete buffs cross
// the wire in playtest.
public class NetBuffEvent : NetMessage
{
    public const byte OpApply = 0;
    public const byte OpRemove = 1;

    public int duelID;
    public byte op;       // 0 = apply, 1 = remove
    public int buffID;    // BuffRegistry stable ID
    public int instanceID;
    public FixedString128Bytes buffName;
    public bool isPositive;
    public bool isRemoveable;
    public ulong typeMask;
    public float[] modifiers;

    public NetBuffEvent()
    {
        Code = OpCode.BUFF_EVENT;
    }

    public NetBuffEvent(DataStreamReader reader)
    {
        Code = OpCode.BUFF_EVENT;
        Deserialize(reader);
    }

    public override void Serialize(ref DataStreamWriter writer)
    {
        writer.WriteByte((byte)Code);
        writer.WriteInt(duelID);
        writer.WriteByte(op);
        writer.WriteInt(buffID);
        writer.WriteInt(instanceID);
        writer.WriteFixedString128(buffName);
        writer.WriteByte(isPositive ? (byte)1 : (byte)0);
        writer.WriteByte(isRemoveable ? (byte)1 : (byte)0);
        writer.WriteULong(typeMask);
        int count = modifiers == null ? 0 : modifiers.Length;
        writer.WriteInt(count);
        for (int i = 0; i < count; i++) writer.WriteFloat(modifiers[i]);
    }

    public override void Deserialize(DataStreamReader reader)
    {
        duelID = reader.ReadInt();
        op = reader.ReadByte();
        buffID = reader.ReadInt();
        instanceID = reader.ReadInt();
        buffName = reader.ReadFixedString128();
        isPositive = reader.ReadByte() != 0;
        isRemoveable = reader.ReadByte() != 0;
        typeMask = reader.ReadULong();
        int count = reader.ReadInt();
        if (count < 0 || count > System.Enum.GetValues(typeof(BuffType)).Length)
            throw new System.InvalidOperationException($"Invalid buff modifier count {count}");
        modifiers = new float[count];
        for (int i = 0; i < count; i++) modifiers[i] = reader.ReadFloat();
    }
}
