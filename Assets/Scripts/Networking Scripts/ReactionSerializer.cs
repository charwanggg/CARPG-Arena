using System.Collections.Generic;
using System.IO;
using UnityEngine;

// Collects reaction-owned payloads and reconstructs reactions from their source IDs.
public static class ReactionSerializer
{
    public static bool TryListToPayloads(IReadOnlyList<Reaction> reactions,
        out ReactionPayload[] payloads, out string error)
    {
        payloads = null;
        error = null;
        if (reactions == null)
        {
            error = "Cannot send a null reaction list";
            return false;
        }

        var encoded = new ReactionPayload[reactions.Count];
        for (int i = 0; i < reactions.Count; i++)
        {
            ReactionPayload? payload = reactions[i]?.ToPayload();
            if (!payload.HasValue)
            {
                error = $"Cannot send reaction {i + 1} ({reactions[i]?.GetType().Name ?? "null"}): network encoding is unavailable";
                return false;
            }
            encoded[i] = payload.Value;
        }
        payloads = encoded;
        return true;
    }

    // Reconstructs identity only. Apply the reaction to its selected hit before
    // TryApplyChoice, since movement skills can gain range from affected hits.
    public static Reaction FromPayload(ReactionPayload payload)
    {
        Hero hero = HeroByDuelID(payload.actorDuelID);
        if (hero == null || payload.data == null || hero.ToReact == null ||
            payload.hitbitIndex < 0 || payload.hitbitIndex >= hero.ToReact.Count)
            return null;

        Reaction reaction;
        if (payload.sourceIndex == -1)
        {
            if (payload.actionIndex != 1) return null;
            reaction = new DodgeReaction(hero);
        }
        else
        {
            if (payload.sourceIndex < 0 || hero.Inventory == null ||
                payload.sourceIndex >= hero.Inventory.Length)
                return null;
            IWeapon weapon = hero.Inventory[payload.sourceIndex];
            if (!IsValidWeaponReactionIndex(weapon, payload.actionIndex) ||
                !hero.Hands.TryGetValue(weapon, out int hands) || hands < 1)
                return null;
            reaction = weapon.GetReaction(payload.actionIndex);
        }

        if (reaction == null || reaction.Reactor != hero) return null;
        reaction.SelectedHitBitIndex = payload.hitbitIndex;
        return reaction;
    }

    public static bool TryApplyChoice(Reaction reaction, byte[] data, out string error)
    {
        error = null;
        if (reaction == null || data == null)
        {
            error = "Reaction or choice data is missing";
            return false;
        }
        try
        {
            using var stream = new MemoryStream(data, false);
            using var reader = new BinaryReader(stream);
            ReadChoice(reaction, reader);
            if (stream.Position != stream.Length)
                throw new InvalidDataException("Reaction choice has unread bytes");
            return true;
        }
        catch (IOException exception)
        {
            error = exception.Message;
            return false;
        }
    }

    private static void ReadChoice(Reaction reaction, BinaryReader reader)
    {
        if (reaction is not IReactionMovementChoice move) return;
        if (reaction.AffectedHitBits.Count == 0)
            throw new InvalidDataException("Apply the reaction before decoding movement");

        int count = reader.ReadInt32();
        long remaining = reader.BaseStream.Length - reader.BaseStream.Position;
        if (count < 1 || remaining != (long)count * 8 ||
            reaction.Reactor?.ghost == null || BattleField.Instance == null)
            throw new InvalidDataException("Invalid reaction movement payload");

        var path = new Vector2Int[count];
        for (int i = 0; i < count; i++)
            path[i] = new Vector2Int(reader.ReadInt32(), reader.ReadInt32());
        if (path[0] != reaction.Reactor.ghost.BoardPosition ||
            move.path == null || move.path.Count != 1 || move.path[0] != path[0] ||
            count - 1 > move.spacesLeft)
            throw new InvalidDataException("Reaction movement starts at the wrong tile or exceeds its range");

        for (int i = 1; i < count; i++)
        {
            if (!BattleField.Instance.WithinBounds(path[i]) ||
                BattleField.Distance(path[i - 1], path[i]) != 1)
                throw new InvalidDataException("Reaction movement contains an invalid step");
            move.PathTo(path[i]);
        }
        if (move.path.Count != count)
            throw new InvalidDataException("Reaction movement reconstruction changed the path length");
        for (int i = 0; i < count; i++)
            if (move.path[i] != path[i])
                throw new InvalidDataException("Reaction movement reconstruction changed a tile");

        if (count > 1)
        {
            if (!move.DeclareMove())
                throw new InvalidDataException("Reaction movement could not be declared");
            reaction.Reactor.ghost.MoveTo(move.Destination);
        }
    }

    private static bool IsValidWeaponReactionIndex(IWeapon weapon, int index) =>
        weapon != null && (index == 0 || index == 1 || index == 2 ||
            (index >= 3 && index - 3 < weapon.ReactionSkillObjs.Count));

    private static Hero HeroByDuelID(int duelID)
    {
        return DuelManager.Instance?.GetBoardEntityByDuelID(duelID) as Hero;
    }
}
