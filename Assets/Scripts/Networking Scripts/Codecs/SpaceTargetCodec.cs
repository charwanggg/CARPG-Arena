using System.IO;
using UnityEngine;

// Body: one board space as signed x and y coordinates.
public sealed class SpaceTargetCodec : IChoiceCodec
{
    public static readonly SpaceTargetCodec Instance = new SpaceTargetCodec();

    public void Write(SimpleAction action, BinaryWriter writer)
    {
        if (!action.isInputComplete)
            throw new InvalidDataException("Space target choice is incomplete");
        WriteSpace(action, writer);
    }

    internal static void WriteSpace(SimpleAction action, BinaryWriter writer)
    {
        if (action is not SpaceTarget target)
            throw new InvalidDataException("Space target choice requires a SpaceTarget action");

        Vector2Int space = target.TargetedSpace;
        writer.Write(space.x);
        writer.Write(space.y);
    }

    public void ReadInto(SimpleAction action, BinaryReader reader)
    {
        ReadSpace(action, reader, 8);
        if (!action.isInputComplete)
            throw new InvalidDataException("Space target action is incomplete after decoding");
    }

    internal static void ReadSpace(SimpleAction action, BinaryReader reader, int expectedBytes)
    {
        if (action is not SpaceTarget target || action.ActionUser == null)
            throw new InvalidDataException("Space target choice requires an actor and SpaceTarget action");
        if (reader.BaseStream.Length - reader.BaseStream.Position != expectedBytes)
            throw new InvalidDataException("Invalid space target choice length");

        Vector2Int space = new Vector2Int(reader.ReadInt32(), reader.ReadInt32());
        if (!target.CanTargetSpace(space, new ActionPlanningContext(action.ActionUser)))
            throw new InvalidDataException("Space target choice is outside the legal target area");

        target.TargetSpace(space);
        if (target.TargetedSpace != space)
            throw new InvalidDataException("Action rejected the board space");
    }
}
