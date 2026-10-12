using System;
using System.Collections.Generic;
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

    private static IEnumerable<Type> SafeGetTypes(Assembly a)
    {
        try { return a.GetTypes(); }
        catch (ReflectionTypeLoadException e) { return e.Types.Where(t => t != null); }
    }
}

public sealed class NetworkBuffMirror : Buff
{
    private readonly float[] modifiers;
    private readonly ulong typeMask;
    public int InstanceID { get; }

    public NetworkBuffMirror(int instanceID, string name, bool isPositive, bool removeable,
        ulong activeTypeMask, float[] modifierSnapshot)
    {
        InstanceID = instanceID;
        Name = name;
        isRemoveable = removeable;
        typeMask = activeTypeMask;
        modifiers = modifierSnapshot ?? Array.Empty<float>();
        positive = isPositive;
    }

    private readonly bool positive;
    public override bool IsBuff => positive;
    public override bool isType(BuffType type) => (typeMask & (1UL << (int)type)) != 0;
    public override float getModifierOfType(BuffType type) => (int)type < modifiers.Length ? modifiers[(int)type] : 0f;
    public override void OnApply(Actor character) { AfflictedCharacter = character; }
}
