using System.IO;
using UnityEngine;

public sealed class AxialDirectionCodec : IChoiceCodec
{
    public static readonly AxialDirectionCodec Instance = new AxialDirectionCodec();

    // These byte values are part of the wire format; keep their order stable.
    private static readonly Vector2Int[] Directions =
    {
        new Vector2Int(1, 0),
        new Vector2Int(0, 1),
        new Vector2Int(-1, 1),
        new Vector2Int(-1, 0),
        new Vector2Int(0, -1),
        new Vector2Int(1, -1),
    };

    public void Write(SimpleAction action, BinaryWriter writer)
    {
        if (action is not AxialAiming aiming || !action.isInputComplete)
            throw new InvalidDataException("Direction choice requires a completed axial action");

        WriteDirection(aiming, writer);
    }

    internal static void WriteDirection(AxialAiming aiming, BinaryWriter writer)
    {
        for (byte i = 0; i < Directions.Length; i++)
        {
            if (aiming.SelectedDirection != Directions[i]) continue;
            writer.Write(i);
            return;
        }

        throw new InvalidDataException("Direction choice is not one of the six axial directions");
    }

    public void ReadInto(SimpleAction action, BinaryReader reader)
    {
        if (action is not AxialAiming aiming)
            throw new InvalidDataException("Direction choice requires an axial action");
        if (reader.BaseStream.Length - reader.BaseStream.Position != 1)
            throw new InvalidDataException("Direction choice must contain exactly one byte");

        Vector2Int direction = ReadDirection(reader);
        aiming.TargetDirection(direction);
        if (aiming.SelectedDirection != direction || !action.isInputComplete)
            throw new InvalidDataException("Action rejected axial direction");
    }

    internal static Vector2Int ReadDirection(BinaryReader reader)
    {
        byte index = reader.ReadByte();
        if (index >= Directions.Length)
            throw new InvalidDataException("Invalid axial direction index");
        return Directions[index];
    }
}
