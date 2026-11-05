using System;
using System.Collections.Generic;

public static class ActionCodecRegistry
{
    private static readonly Dictionary<byte, IActionCodec> byID = new Dictionary<byte, IActionCodec>();
    private static readonly Dictionary<Type, IActionCodec> byType = new Dictionary<Type, IActionCodec>();

    static ActionCodecRegistry()
    {
        Register(new MoveActionCodec());
    }

    private static void Register(IActionCodec codec)
    {
        if (byID.ContainsKey(codec.TypeID) || byType.ContainsKey(codec.ActionType))
            throw new InvalidOperationException($"Duplicate action codec: {codec.TypeID}, {codec.ActionType}");
        byID.Add(codec.TypeID, codec);
        byType.Add(codec.ActionType, codec);
    }

    public static bool TryGet(byte id, out IActionCodec codec) => byID.TryGetValue(id, out codec);
    public static bool TryGet(Type type, out IActionCodec codec) => byType.TryGetValue(type, out codec);
}
