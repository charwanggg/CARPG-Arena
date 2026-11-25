using System.IO;
using Unity.Collections;

// Envelope: actor ID, choice body length, source index, action index, hit bit index, choice body.
public struct ReactionPayload
{
    public int actorDuelID;
    public int sourceIndex;
    public int actionIndex;
    public int hitbitIndex;
    public byte[] data;

    public void Write(ref DataStreamWriter writer)
    {
        if (data == null)
            throw new InvalidDataException("Reaction payload has no encoded body");
        writer.WriteInt(actorDuelID);
        writer.WriteInt(data.Length);
        writer.WriteInt(sourceIndex);
        writer.WriteInt(actionIndex);
        writer.WriteInt(hitbitIndex);
        foreach (byte value in data) writer.WriteByte(value);
    }

    public static ReactionPayload Read(ref DataStreamReader reader)
    {
        var payload = new ReactionPayload
        {
            actorDuelID = reader.ReadInt()
        };
        int length = reader.ReadInt();
        if (reader.Length - reader.GetBytesRead() < sizeof(int) * 3)
            throw new InvalidDataException("Reaction payload is missing source, action, or hit bit index");
        payload.sourceIndex = reader.ReadInt();
        payload.actionIndex = reader.ReadInt();
        payload.hitbitIndex = reader.ReadInt();
        if (length < 0 || length > reader.Length - reader.GetBytesRead())
            throw new InvalidDataException("Invalid reaction payload length");
        payload.data = new byte[length];
        for (int i = 0; i < length; i++) payload.data[i] = reader.ReadByte();
        return payload;
    }
}
