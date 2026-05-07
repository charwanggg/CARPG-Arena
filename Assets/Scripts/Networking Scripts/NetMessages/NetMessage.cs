using Unity.Networking.Transport;
using Unity.Collections;

public enum OpCode : byte
{
    KEEP_ALIVE = 1,
    WELCOME = 2,
    START_GAME = 3,
    MAKE_MOVE = 4,
    REMATCH = 5,
    SKILL_LOADOUT = 6,
    TURN_LOCK = 7,
    REACTION_PROMPT = 8,
    REACTION_LOCK = 9,
    STATE_DELTA = 10,
    POSITION_DELTA = 11,
    BUFF_EVENT = 12,
    STATE_HASH = 13,
    ANIMATION_TRIGGER = 14,
    TURN_ORDER = 15,
    OPPONENT_LEFT = 16,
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