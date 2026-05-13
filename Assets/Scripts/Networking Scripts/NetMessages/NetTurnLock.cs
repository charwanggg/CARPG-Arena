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
        actions = new ActionPayload[n];
        for (int i = 0; i < n; i++)
        {
            actions[i] = ActionPayload.Read(reader);
        }
    }

    public override void ReceivedOnClient()
    {
        NetUtility.C_TURN_LOCK?.Invoke(this);
    }

    public override void ReceivedOnServer(NetworkConnection cnn)
    {
        NetUtility.S_TURN_LOCK?.Invoke(this, cnn);
    }
}
