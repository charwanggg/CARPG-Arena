using System.IO;
using System.Collections.Generic;
using UnityEngine;

// Encodes through SimpleAction.ToPayload and reconstructs from source and action indices.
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

        if (p.data == null || p.sourceIndex < -1) return null;
        try
        {
            SimpleAction action = p.sourceIndex == -1
                ? CreateSimpleAction(actor, p.actionIndex)
                : CreateWeaponAction(actor, p.sourceIndex, p.actionIndex, p.data);
            if (action?.ChoiceCodec == null) return null;

            using var stream = new MemoryStream(p.data, false);
            using var reader = new BinaryReader(stream);
            action.ChoiceCodec.ReadInto(action, reader);
            if (stream.Position != stream.Length)
                throw new InvalidDataException("Codec left unread choice bytes");
            return action;
        }
        catch (IOException error)
        {
            Debug.LogWarning($"Rejected action payload: {error.Message}");
            return null;
        }
    }

    private static SimpleAction CreateSimpleAction(Actor actor, int index)
    {
        if (index < 0 || index > 6)
        {
            Debug.LogWarning($"ActionSerializer.CreateSimpleAction: invalid action index {index}");
            return null;
        }
        return actor.GetBasicAction(index);
    }

    private static SimpleAction CreateWeaponAction(Actor actor, int weaponIndex, int actionIndex, byte[] data)
    {
        if (actionIndex < 0 || weaponIndex < 0)
        {
            Debug.LogWarning($"ActionSerializer.CreateWeaponAction: invalid action index {actionIndex} or weapon index {weaponIndex}");
            return null;
        }
        if (actor.Inventory == null || weaponIndex >= actor.Inventory.Length)
        {
            Debug.LogWarning($"ActionSerializer.CreateWeaponAction: invalid weapon index {weaponIndex}");
            return null;
        }
        IWeapon weapon = actor.Inventory[weaponIndex];
        if (weapon == null || actionIndex > weapon.SkillObjs.Count)
        {
            Debug.LogWarning($"ActionSerializer.CreateWeaponAction: invalid action index {actionIndex} for weapon slot {weaponIndex}");
            return null;
        }
        if (actionIndex > 0 && weapon.SkillObjs[actionIndex - 1] is StormSkill storm)
            return data.Length > 0 ? storm.CreateNetworkAction(weapon, data[0]) : null;
        return weapon.GetAction(actionIndex);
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
        return DuelManager.Instance?.GetBoardEntityByDuelID(duelID) as Hero;
    }

}
