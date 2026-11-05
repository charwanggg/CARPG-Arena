using System.IO;
using Unity.Collections;

// Envelope: codec ID byte, actor ID int, body length int, body bytes.
// Only the selected codec interprets the body, when applying the turn.
public struct ActionPayload
{
    public byte kind;
    public int actorDuelID;
    public byte[] data;

    public void Write(ref DataStreamWriter writer)
    {
        if (data == null)
            throw new InvalidDataException("Action payload has no encoded body");
        writer.WriteByte(kind);
        writer.WriteInt(actorDuelID);
        writer.WriteInt(data.Length);
        foreach (byte value in data) writer.WriteByte(value);
    }

    public static ActionPayload Read(ref DataStreamReader reader)
    {
        var payload = new ActionPayload
        {
            kind = reader.ReadByte(),
            actorDuelID = reader.ReadInt()
        };
        int length = reader.ReadInt();
        if (length < 0 || length > reader.Length - reader.GetBytesRead())
            throw new InvalidDataException("Invalid action payload length");
        payload.data = new byte[length];
        for (int i = 0; i < length; i++) payload.data[i] = reader.ReadByte();
        return payload;
    }
}
