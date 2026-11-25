using System;
using System.IO;
using UnityEngine;

public sealed class MoveActionCodec : IActionCodec, IChoiceCodec
{
    public static readonly MoveActionCodec Instance = new MoveActionCodec();
    // Stable wire ID. Never derive IDs from registration order or type hashes.
    public byte TypeID => 1;
    public Type ActionType => typeof(MoveAction);

    // Body: int tileCount, followed by tileCount pairs of int x, int y.
    // The first tile is the starting space, not a movement step.
    public void Write(SimpleAction action, BinaryWriter writer)
    {
        if (action is not MovementAim move)
            throw new InvalidDataException("Movement choice requires a MovementAim action");
        var path = move.path;
        if (path == null || path.Count < 1)
            throw new InvalidDataException("Movement choice has no starting tile");
        writer.Write(path.Count);
        foreach (var tile in path)
        {
            writer.Write(tile.x);
            writer.Write(tile.y);
        }
    }

    public SimpleAction Read(Actor actor, BinaryReader reader)
    {
        var move = new MoveAction(actor);
        ReadInto(move, reader);
        return move;
    }

    public void ReadInto(SimpleAction action, BinaryReader reader)
    {
        if (action is not MovementAim move)
            throw new InvalidDataException("Movement choice requires a MovementAim action");

        Actor actor = action.ActionUser;
        int count = reader.ReadInt32();
        long remaining = reader.BaseStream.Length - reader.BaseStream.Position;
        if (count < 1 || count > remaining / 8 || remaining != (long)count * 8)
            throw new InvalidDataException("Invalid Move tile count or payload length");
        if (actor == null || actor.ghost == null || BattleField.Instance == null)
            throw new InvalidDataException("Movement planning context is unavailable");

        var path = new Vector2Int[count];
        for (int i = 0; i < count; i++)
            path[i] = new Vector2Int(reader.ReadInt32(), reader.ReadInt32());

        if (path[0] != actor.ghost.BoardPosition)
            throw new InvalidDataException("Move starts outside the current planning position");

        if (move.Clear() != path[0] || count - 1 > move.spacesLeft)
            throw new InvalidDataException("Move starts at the wrong tile or exceeds this action's movement budget");

        for (int i = 1; i < path.Length; i++)
        {
            if (!BattleField.Instance.WithinBounds(path[i]) ||
                BattleField.Distance(path[i - 1], path[i]) != 1)
                throw new InvalidDataException("Move contains an invalid step");
            move.PathTo(path[i]);
        }

        // Never accept a pathfinder result that drops or changes a sent tile.
        var rebuilt = move.path;
        if (rebuilt.Count != path.Length)
            throw new InvalidDataException("Move reconstruction changed the path length");
        for (int i = 0; i < path.Length; i++)
            if (rebuilt[i] != path[i])
                throw new InvalidDataException("Move reconstruction changed a tile");
    }
}
