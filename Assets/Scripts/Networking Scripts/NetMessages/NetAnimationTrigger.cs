using Unity.Collections;
using Unity.Networking.Transport;

// Host → guest: play an Animator trigger on a specific Hero's CharacterAnimator.
// Host emits this at the same call sites where it calls SetTrigger locally during
// resolve coroutines, so guest's animations stay in sync with host's resolve flow.
//
// triggerName uses Unity's Animator string-trigger surface (e.g. "HitLight",
// "Block", "Attack"). Hash-based variants can be layered on later if profiling
// shows string allocation is a problem.
public class NetAnimationTrigger : NetMessage
{
    public int duelID;
    public string triggerName;

    public NetAnimationTrigger()
    {
        Code = OpCode.ANIMATION_TRIGGER;
    }

    public NetAnimationTrigger(DataStreamReader reader)
    {
        Code = OpCode.ANIMATION_TRIGGER;
        Deserialize(reader);
    }

    public override void Serialize(ref DataStreamWriter writer)
    {
        writer.WriteByte((byte)Code);
        writer.WriteInt(duelID);
        WriteString(ref writer, triggerName);
    }

    public override void Deserialize(DataStreamReader reader)
    {
        duelID = reader.ReadInt();
        triggerName = ReadString(reader);
    }

    private static void WriteString(ref DataStreamWriter writer, string s)
    {
        if (s == null)
        {
            writer.WriteInt(0);
            return;
        }
        var bytes = System.Text.Encoding.UTF8.GetBytes(s);
        writer.WriteInt(bytes.Length);
        for (int i = 0; i < bytes.Length; i++) writer.WriteByte(bytes[i]);
    }

    private static string ReadString(DataStreamReader reader)
    {
        int len = reader.ReadInt();
        if (len <= 0) return "";
        var bytes = new byte[len];
        for (int i = 0; i < len; i++) bytes[i] = reader.ReadByte();
        return System.Text.Encoding.UTF8.GetString(bytes);
    }
}
