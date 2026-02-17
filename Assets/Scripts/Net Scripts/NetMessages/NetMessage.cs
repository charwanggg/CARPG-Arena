using Unity.Collections;

public class NetMessage
{
    public virtual void Serialize(ref DataStreamWriter writer)
    {
    }

    public virtual void Deserialize(ref DataStreamReader reader)
    {
    }
}