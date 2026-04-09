using Unity.Networking.Transport;
using Unity.Collections;

public enum OpCode : byte
{ 
    KEEP_ALIVE = 1,
    WELCOME = 2,
    START_GAME = 3,
    MAKE_MOVE = 4,
    REMATCH = 5
}

public class NetMessage
{
    public OpCode Code { get; protected set; }

    public virtual void Serialize(ref DataStreamWriter writer)
    {
        writer.WriteByte((byte)Code);
    }

    public virtual void Deserialize(DataStreamReader reader)
    {
        
    }

    public virtual void ReceivedOnClient()
    {
        
    }

    public virtual void ReceivedOnServer(NetworkConnection cnn)
    {
        
    }
}