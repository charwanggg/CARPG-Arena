using System.IO;
using Unity.Collections;

// Envelope: actor ID, choice body length, source index, action index, choice body.
public struct ActionPayload
{
    public int actorDuelID;
    public int sourceIndex;
    public int actionIndex;
    public byte[] data;

    public void Write(ref DataStreamWriter writer)
    {
        if (data == null)
            throw new InvalidDataException("Action payload has no encoded body");
        writer.WriteInt(actorDuelID);
        writer.WriteInt(data.Length);
        writer.WriteInt(sourceIndex);
        writer.WriteInt(actionIndex);
        foreach (byte value in data) writer.WriteByte(value);
    }

    public static ActionPayload Read(ref DataStreamReader reader)
    {
        var payload = new ActionPayload
        {
            actorDuelID = reader.ReadInt()
        };
        int length = reader.ReadInt();
        if (reader.Length - reader.GetBytesRead() < sizeof(int) * 2)
            throw new InvalidDataException("Action payload is missing source or action index");
        payload.sourceIndex = reader.ReadInt();
        payload.actionIndex = reader.ReadInt();
        if (length < 0 || length > reader.Length - reader.GetBytesRead())
            throw new InvalidDataException("Invalid action payload length");
        payload.data = new byte[length];
        for (int i = 0; i < length; i++) payload.data[i] = reader.ReadByte();
        return payload;
    }
}
