using System.IO;
using UnityEngine;

// Body: direction byte, then board-space x and y as signed integers.
public sealed class AxialSpaceCodec : IChoiceCodec
{
    public static readonly AxialSpaceCodec DirectionFirst = new AxialSpaceCodec(true);
    public static readonly AxialSpaceCodec SpaceFirst = new AxialSpaceCodec(false);

    private readonly bool directionFirst;

    private AxialSpaceCodec(bool directionFirst)
    {
        this.directionFirst = directionFirst;
    }

    public void Write(SimpleAction action, BinaryWriter writer)
    {
        if (!action.isInputComplete)
            throw new InvalidDataException("Axial space choice is incomplete");
        WriteFields(action, writer);
    }

    internal static void WriteFields(SimpleAction action, BinaryWriter writer)
    {
        if (action is not AxialSpaceAiming aiming)
            throw new InvalidDataException("Axial space choice requires an axial space action");

        AxialDirectionCodec.WriteDirection(aiming, writer);
        Vector2Int space = aiming.TargetedSpace;
        writer.Write(space.x);
        writer.Write(space.y);
    }

    public void ReadInto(SimpleAction action, BinaryReader reader)
    {
        ReadFields(action, reader, directionFirst, 9);
        if (!action.isInputComplete)
            throw new InvalidDataException("Axial space action is incomplete after decoding");
    }

    internal static void ReadFields(SimpleAction action, BinaryReader reader,
        bool directionFirst, int expectedBytes)
    {
        if (action is not AxialSpaceAiming aiming || action.ActionUser == null)
            throw new InvalidDataException("Axial space choice requires an actor and axial space action");
        if (reader.BaseStream.Length - reader.BaseStream.Position != expectedBytes)
            throw new InvalidDataException("Invalid axial space choice length");

        Vector2Int direction = AxialDirectionCodec.ReadDirection(reader);
        Vector2Int space = new Vector2Int(reader.ReadInt32(), reader.ReadInt32());
        if (directionFirst)
            aiming.TargetDirection(direction);

        if (!aiming.CanTargetSpace(space, new ActionPlanningContext(action.ActionUser)))
            throw new InvalidDataException("Axial space choice is outside the legal target area");
        aiming.TargetSpace(space);

        if (!directionFirst)
            aiming.TargetDirection(direction);
        if (aiming.SelectedDirection != direction || aiming.TargetedSpace != space)
            throw new InvalidDataException("Action rejected axial direction or board space");
    }
}
