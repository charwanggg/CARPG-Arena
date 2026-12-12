using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;

// Maps Buff subclasses to stable integer IDs for network serialization.
// IDs are assigned alphabetically by type name at startup so they're deterministic across builds
// (no reliance on reflection-iteration order, which is implementation-defined).
//
// Each Buff subclass that crosses the wire must be representable by:
//   - its integer typeID (from this registry)
//   - a small per-buff parameter blob (Phase 6 wires this up per concrete type)
//
// For now this only provides the typeID surface; param-blob serialization is added in Phase 6
// alongside NetBuffEvent.
public static class BuffRegistry
{
    // Checkpoint IDs are part of the wire format and are independent of the legacy type lookup.
    private enum CheckpointType : byte
    {
        Crippled = 1,
        InnerFlame = 2,
        BagActionDiscount = 3,
        LightWeapon = 4
    }

    private static Dictionary<Type, int> typeToID;
    private static List<Type> idToType;
    private static bool initialized;

    public static void EnsureInitialized()
    {
        if (initialized) return;
        initialized = true;

        var buffTypes = AppDomain.CurrentDomain.GetAssemblies()
            .SelectMany(a => SafeGetTypes(a))
            .Where(t => t != null
                        && !t.IsAbstract
                        && typeof(Buff).IsAssignableFrom(t))
            .OrderBy(t => t.FullName, StringComparer.Ordinal)
            .ToList();

        typeToID = new Dictionary<Type, int>(buffTypes.Count);
        idToType = new List<Type>(buffTypes.Count);

        for (int i = 0; i < buffTypes.Count; i++)
        {
            typeToID[buffTypes[i]] = i;
            idToType.Add(buffTypes[i]);
        }

        Debug.Log($"BuffRegistry: registered {buffTypes.Count} buff types");
    }

    public static int GetID(Type t)
    {
        EnsureInitialized();
        return typeToID.TryGetValue(t, out int id) ? id : -1;
    }

    public static int GetID(Buff b) => b == null ? -1 : GetID(b.GetType());

    public static Type GetType(int id)
    {
        EnsureInitialized();
        if (id < 0 || id >= idToType.Count) return null;
        return idToType[id];
    }

    public static int Count
    {
        get { EnsureInitialized(); return idToType.Count; }
    }

    internal static BuffSnapshot Capture(Buff buff, IReadOnlyList<IWeapon> inventory)
    {
        using var payload = new MemoryStream();
        using var writer = new BinaryWriter(payload);
        CheckpointType type;
        switch (buff)
        {
            case Crippled _:
                type = CheckpointType.Crippled;
                break;
            case InnerFlameBuff innerFlame:
                type = CheckpointType.InnerFlame;
                writer.Write(innerFlame.MaxHealthDamage);
                writer.Write(innerFlame.getModifierOfType(BuffType.DamageBonus));
                writer.Write(innerFlame.DamageBonusIncrease);
                break;
            case Actor.BagActionDiscount _:
                type = CheckpointType.BagActionDiscount;
                break;
            case BasicWeapon.LightBuff light:
                type = CheckpointType.LightWeapon;
                writer.Write(FindWeaponSlot(inventory, light.SourceWeapon));
                break;
            default:
                throw new InvalidDataException($"No checkpoint codec for buff {buff.GetType().Name}.");
        }

        return new BuffSnapshot((byte)type, buff.ApplicationOrder, buff.Duration, payload.ToArray());
    }

    internal static int GetCheckpointPayloadSize(byte typeId) => (CheckpointType)typeId switch
    {
        CheckpointType.Crippled or CheckpointType.BagActionDiscount => 0,
        CheckpointType.InnerFlame => 3 * sizeof(float),
        CheckpointType.LightWeapon => sizeof(int),
        _ => throw new InvalidDataException($"Unknown checkpoint buff type {typeId}.")
    };

    internal static int? ValidateCheckpointPayload(BuffSnapshot snapshot)
    {
        if (snapshot.EffectData.Length != GetCheckpointPayloadSize(snapshot.TypeId))
            throw new InvalidDataException($"Invalid payload size for checkpoint buff {snapshot.TypeId}.");

        var type = (CheckpointType)snapshot.TypeId;
        DurationType expectedDuration = type switch
        {
            CheckpointType.Crippled => DurationType.Turns,
            CheckpointType.InnerFlame => DurationType.Rounds,
            _ => DurationType.Permanent
        };
        if (snapshot.Duration.Unit != expectedDuration || snapshot.Duration.IsExpired)
            throw new InvalidDataException($"Invalid duration for checkpoint buff {snapshot.TypeId}.");

        using var reader = new BinaryReader(new MemoryStream(snapshot.EffectData, writable: false));
        if (type == CheckpointType.LightWeapon)
            return reader.ReadInt32();
        if (type == CheckpointType.InnerFlame)
        {
            for (int i = 0; i < 3; i++)
            {
                float value = reader.ReadSingle();
                if (float.IsNaN(value) || float.IsInfinity(value))
                    throw new InvalidDataException("Inner Flame values must be finite.");
            }
        }
        return null;
    }

    public static Buff CreateFromSnapshot(BuffSnapshot snapshot, IReadOnlyList<IWeapon> inventory)
    {
        int? weaponSlot = ValidateCheckpointPayload(snapshot);
        if (weaponSlot is int slot &&
            (slot < 0 || slot >= inventory.Count || inventory[slot] == null))
            throw new InvalidDataException($"Light buff references missing weapon slot {slot}.");

        using var reader = new BinaryReader(new MemoryStream(snapshot.EffectData, writable: false));
        Buff buff = (CheckpointType)snapshot.TypeId switch
        {
            CheckpointType.Crippled => new Crippled(),
            CheckpointType.InnerFlame => new InnerFlameBuff(reader.ReadSingle(), reader.ReadSingle(),
                reader.ReadSingle(), snapshot.Duration.Remaining),
            CheckpointType.BagActionDiscount => new Actor.BagActionDiscount(),
            CheckpointType.LightWeapon => new BasicWeapon.LightBuff(inventory[weaponSlot.Value]),
            _ => throw new InvalidDataException($"Unknown checkpoint buff type {snapshot.TypeId}.")
        };
        buff.RestoreSnapshotMetadata(snapshot.Duration, snapshot.ApplicationOrder);
        return buff;
    }

    private static int FindWeaponSlot(IReadOnlyList<IWeapon> inventory, IWeapon weapon)
    {
        for (int slot = 0; slot < inventory.Count; slot++)
        {
            if (ReferenceEquals(inventory[slot], weapon)) return slot;
        }
        throw new InvalidDataException("Light buff's weapon is missing from the captured inventory.");
    }

    private static IEnumerable<Type> SafeGetTypes(Assembly a)
    {
        try { return a.GetTypes(); }
        catch (ReflectionTypeLoadException e) { return e.Types.Where(t => t != null); }
    }
}

public sealed class BuffSnapshot
{
    public byte TypeId { get; }
    public int ApplicationOrder { get; }
    public BattleDuration Duration { get; }
    internal byte[] EffectData { get; }

    internal BuffSnapshot(byte typeId, int applicationOrder, BattleDuration duration, byte[] effectData)
    {
        TypeId = typeId;
        ApplicationOrder = applicationOrder;
        Duration = duration;
        EffectData = effectData;
    }
}
