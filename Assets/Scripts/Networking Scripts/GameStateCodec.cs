using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Unity.Collections;
using UnityEngine;

public readonly struct WeaponSlotSnapshot
{
    public int Slot { get; }
    public int Hands { get; }
    public int Ammo { get; }

    internal WeaponSlotSnapshot(int slot, int hands, int ammo)
    {
        Slot = slot;
        Hands = hands;
        Ammo = ammo;
    }
}

public static class GameStateCodec
{
    private const byte Version = 1;
    private const int MaxPayloadBytes = NetSkillLoadout.PacketCapacity - sizeof(byte);
    private const byte StanceBroken = 1;
    private const byte Exhausted = 2;
    private const byte RemovedFromPlay = 4;

    public static void Write(ref DataStreamWriter writer, GameState state)
    {
        byte[] payload = Encode(state);
        if (!writer.WriteBytes(payload))
            throw new InvalidDataException("The send buffer cannot hold the game state checkpoint.");
    }

    // The checkpoint occupies the rest of the message after its opcode.
    public static GameState Read(ref DataStreamReader reader)
    {
        int length = reader.Length - reader.GetBytesRead();
        ValidatePayloadLength(length);
        byte[] payload = new byte[length];
        reader.ReadBytes(payload);
        if (reader.HasFailedReads)
            throw new InvalidDataException("Could not read the game state checkpoint.");
        return Decode(payload);
    }

    public static byte[] Encode(GameState state)
    {
        Validate(state);
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        writer.Write(Version);
        writer.Write(state.CheckpointId.Value);
        writer.Write(state.LastResolvedTurn);
        writer.Write(state.RoundNumber);
        writer.Write(state.WinningTeam ?? -1);
        writer.Write(state.LastBuffApplicationOrder);
        WriteOrder(writer, state.RoundActorOrder);
        WriteOrder(writer, state.RemainingTurnOrder);
        WriteOrder(writer, state.NextRoundOrder);

        writer.Write(state.actorSnapshots.Count);
        foreach (ActorSnapshot actor in state.actorSnapshots.OrderBy(actor => actor.DuelId))
            WriteActor(writer, actor);

        ValidatePayloadLength(stream.Length);
        return stream.ToArray();
    }

    public static GameState Decode(byte[] payload)
    {
        ValidatePayloadLength(payload.Length);
        using var stream = new MemoryStream(payload, writable: false);
        using var reader = new BinaryReader(stream);
        try
        {
            if (reader.ReadByte() != Version)
                throw new InvalidDataException("Unsupported game state checkpoint version.");

            var state = new GameState
            {
                CheckpointId = reader.ReadInt32(),
                LastResolvedTurn = reader.ReadInt32(),
                RoundNumber = reader.ReadInt32(),
                WinningTeam = ReadWinningTeam(reader),
                LastBuffApplicationOrder = reader.ReadInt32(),
                RoundActorOrder = ReadOrder(reader),
                RemainingTurnOrder = ReadOrder(reader),
                NextRoundOrder = ReadOrder(reader)
            };

            int actorCount = ReadCount(reader, minimumEntrySize: 15 * sizeof(int) + sizeof(byte));
            for (int i = 0; i < actorCount; i++)
                state.actorSnapshots.Add(ReadActor(reader));

            if (stream.Position != stream.Length)
                throw new InvalidDataException("Game state checkpoint has trailing bytes.");

            Validate(state);
            return state;
        }
        catch (EndOfStreamException exception)
        {
            throw new InvalidDataException("Truncated game state checkpoint.", exception);
        }
    }

    private static void WriteActor(BinaryWriter writer, ActorSnapshot actor)
    {
        writer.Write(actor.DuelId);
        writer.Write(actor.TeamId);
        writer.Write(actor.MaxPoise);
        writer.Write(actor.Position.x);
        writer.Write(actor.Position.y);
        writer.Write(actor.HP);
        writer.Write(actor.Stamina);
        writer.Write(actor.Poise);
        writer.Write(actor.ActionCount);
        writer.Write(actor.SavedActionCount);
        writer.Write(actor.BlockFocus);
        writer.Write(actor.DodgeFocus);
        writer.Write(actor.ParryFocus);
        byte flags = 0;
        if (actor.IsStanceBroken) flags |= StanceBroken;
        if (actor.Exhausted) flags |= Exhausted;
        if (actor.RemovedFromPlay) flags |= RemovedFromPlay;
        writer.Write(flags);

        writer.Write(actor.WeaponSlots.Count);
        foreach (WeaponSlotSnapshot weapon in actor.WeaponSlots)
        {
            writer.Write(weapon.Slot);
            writer.Write(weapon.Hands);
            writer.Write(weapon.Ammo);
        }

        writer.Write(actor.Buffs.Count);
        foreach (BuffSnapshot buff in actor.Buffs)
        {
            writer.Write(buff.TypeId);
            writer.Write(buff.ApplicationOrder);
            writer.Write((byte)buff.Duration.Unit);
            writer.Write(buff.Duration.Remaining);
            writer.Write(buff.EffectData);
        }
    }

    private static ActorSnapshot ReadActor(BinaryReader reader)
    {
        var actor = new ActorSnapshot(reader.ReadInt32(), reader.ReadInt32(), reader.ReadInt32())
        {
            Position = new Vector2Int(reader.ReadInt32(), reader.ReadInt32()),
            HP = reader.ReadInt32(),
            Stamina = reader.ReadInt32(),
            Poise = reader.ReadInt32(),
            ActionCount = reader.ReadInt32(),
            SavedActionCount = reader.ReadInt32(),
            BlockFocus = reader.ReadInt32(),
            DodgeFocus = reader.ReadInt32(),
            ParryFocus = reader.ReadInt32()
        };
        byte flags = reader.ReadByte();
        if ((flags & ~(StanceBroken | Exhausted | RemovedFromPlay)) != 0)
            throw new InvalidDataException("Unknown actor checkpoint flags.");
        actor.IsStanceBroken = (flags & StanceBroken) != 0;
        actor.Exhausted = (flags & Exhausted) != 0;
        actor.RemovedFromPlay = (flags & RemovedFromPlay) != 0;

        var slots = new WeaponSlotSnapshot[ReadCount(reader, minimumEntrySize: 3 * sizeof(int))];
        for (int i = 0; i < slots.Length; i++)
            slots[i] = new WeaponSlotSnapshot(reader.ReadInt32(), reader.ReadInt32(), reader.ReadInt32());
        actor.WeaponSlots = Array.AsReadOnly(slots);

        var buffs = new BuffSnapshot[ReadCount(reader, minimumEntrySize: 2 * (sizeof(int) + sizeof(byte)))];
        for (int i = 0; i < buffs.Length; i++)
        {
            byte typeId = reader.ReadByte();
            int applicationOrder = reader.ReadInt32();
            BattleDuration duration = ReadDuration(reader);
            int payloadSize = BuffRegistry.GetCheckpointPayloadSize(typeId);
            byte[] effectData = reader.ReadBytes(payloadSize);
            if (effectData.Length != payloadSize)
                throw new EndOfStreamException();
            buffs[i] = new BuffSnapshot(typeId, applicationOrder, duration, effectData);
        }
        actor.Buffs = Array.AsReadOnly(buffs);
        return actor;
    }

    private static BattleDuration ReadDuration(BinaryReader reader)
    {
        var unit = (DurationType)reader.ReadByte();
        int remaining = reader.ReadInt32();
        return unit switch
        {
            DurationType.Permanent when remaining == 0 => BattleDuration.Permanent,
            DurationType.Turns when remaining > 0 => BattleDuration.Turns(remaining),
            DurationType.Rounds when remaining > 0 => BattleDuration.Rounds(remaining),
            _ => throw new InvalidDataException("Invalid checkpoint buff duration.")
        };
    }

    private static void WriteOrder(BinaryWriter writer, IReadOnlyList<int> actorIds)
    {
        writer.Write(actorIds.Count);
        foreach (int id in actorIds) writer.Write(id);
    }

    private static IReadOnlyList<int> ReadOrder(BinaryReader reader)
    {
        var actorIds = new int[ReadCount(reader, minimumEntrySize: sizeof(int))];
        for (int i = 0; i < actorIds.Length; i++) actorIds[i] = reader.ReadInt32();
        return Array.AsReadOnly(actorIds);
    }

    private static int ReadCount(BinaryReader reader, int minimumEntrySize)
    {
        int count = reader.ReadInt32();
        long remaining = reader.BaseStream.Length - reader.BaseStream.Position;
        if (count < 0 || count > remaining / minimumEntrySize)
            throw new InvalidDataException("Invalid game state checkpoint entry count.");
        return count;
    }

    private static int? ReadWinningTeam(BinaryReader reader)
    {
        int team = reader.ReadInt32();
        return team == -1 ? null : team;
    }

    private static void ValidatePayloadLength(long length)
    {
        if (length <= 0 || length > MaxPayloadBytes)
            throw new InvalidDataException("Invalid game state checkpoint size.");
    }

    private static void Validate(GameState state)
    {
        if (!state.CheckpointId.HasValue || state.CheckpointId.Value < 0 || state.LastResolvedTurn < 0 ||
            state.RoundNumber < 1 || state.LastBuffApplicationOrder < 0 || state.actorSnapshots.Count == 0)
            throw new InvalidDataException("Invalid game state checkpoint header.");

        var actorIds = new HashSet<int>();
        var buffOrders = new HashSet<int>();
        foreach (ActorSnapshot actor in state.actorSnapshots)
        {
            if (actor.DuelId < 0 || !actorIds.Add(actor.DuelId) || actor.TeamId < 0)
                throw new InvalidDataException("Invalid or duplicate checkpoint actor ID.");
            ValidateActor(actor, state.LastBuffApplicationOrder, buffOrders);
        }

        ValidateOrder(state.RoundActorOrder, actorIds);
        ValidateOrder(state.RemainingTurnOrder, actorIds);
        ValidateOrder(state.NextRoundOrder, actorIds);
        if (state.WinningTeam is int winningTeam && !state.actorSnapshots.Any(actor => actor.TeamId == winningTeam))
            throw new InvalidDataException("Unknown checkpoint winning team.");
    }

    private static void ValidateActor(ActorSnapshot actor, int lastBuffOrder, HashSet<int> buffOrders)
    {
        int previousSlot = -1;
        foreach (WeaponSlotSnapshot weapon in actor.WeaponSlots)
        {
            if (weapon.Slot <= previousSlot || weapon.Hands < 0 || weapon.Ammo < 0)
                throw new InvalidDataException($"Invalid weapon slot data for actor {actor.DuelId}.");
            previousSlot = weapon.Slot;
        }

        int previousBuffOrder = 0;
        foreach (BuffSnapshot buff in actor.Buffs)
        {
            if (buff.ApplicationOrder <= previousBuffOrder || buff.ApplicationOrder > lastBuffOrder ||
                !buffOrders.Add(buff.ApplicationOrder) || buff.Duration.IsExpired)
                throw new InvalidDataException($"Invalid active buff data for actor {actor.DuelId}.");
            if (BuffRegistry.ValidateCheckpointPayload(buff) is int slot &&
                !actor.WeaponSlots.Any(weapon => weapon.Slot == slot))
                throw new InvalidDataException($"Buff references missing weapon slot {slot} for actor {actor.DuelId}.");
            previousBuffOrder = buff.ApplicationOrder;
        }
    }

    private static void ValidateOrder(IReadOnlyList<int> order, HashSet<int> actorIds)
    {
        foreach (int id in order)
        {
            if (!actorIds.Contains(id))
                throw new InvalidDataException($"Turn order references unknown actor {id}.");
        }
    }
}
