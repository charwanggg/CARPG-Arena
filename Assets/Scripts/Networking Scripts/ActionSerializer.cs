using System.IO;
using System.Collections.Generic;
using UnityEngine;

// Encodes through SimpleAction.ToPayload and reconstructs through registered codecs.
// Currently only MoveAction has network support.
public static class ActionSerializer
{
    public static SimpleAction FromPayload(ActionPayload p)
    {
        Hero actor = HeroByDuelID(p.actorDuelID);
        if (actor == null)
        {
            Debug.LogError($"ActionSerializer.FromPayload: no Hero with DuelID {p.actorDuelID}");
            return null;
        }

        if (ActionCodecRegistry.TryGet(p.kind, out var codec))
        {
            if (p.data == null) return null;
            try
            {
                using var stream = new MemoryStream(p.data, false);
                using var reader = new BinaryReader(stream);
                SimpleAction action = codec.Read(actor, reader);
                if (stream.Position != stream.Length)
                    throw new InvalidDataException("Codec left unread action bytes");
                return action;
            }
            catch (System.Exception error) when (error is IOException || error is InvalidDataException)
            {
                Debug.LogWarning($"Rejected action codec {p.kind}: {error.Message}");
                return null;
            }
        }

        Debug.LogWarning($"ActionSerializer.FromPayload: unknown action codec {p.kind}");
        return null;
    }

    public static bool TryListToPayloads(IReadOnlyList<SimpleAction> actions,
        out ActionPayload[] payloads, out string error)
    {
        payloads = null;
        error = null;
        if (actions == null)
        {
            error = "Cannot send a null action list";
            return false;
        }
        var encoded = new ActionPayload[actions.Count];
        for (int i = 0; i < actions.Count; i++)
        {
            ActionPayload? payload = actions[i]?.ToPayload();
            if (!payload.HasValue)
            {
                error = $"Cannot send action {i + 1} ({actions[i]?.GetType().Name ?? "null"}): network encoding is unavailable";
                return false;
            }
            encoded[i] = payload.Value;
        }
        payloads = encoded;
        return true;
    }

    private static Hero HeroByDuelID(int duelID)
    {
        if (DuelManager.Instance == null) return null;
        foreach (var h in DuelManager.Instance.Heroes)
        {
            if ((int)h.DuelID == duelID) return h;
        }
        return null;
    }

}
