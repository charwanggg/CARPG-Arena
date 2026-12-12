using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;

// Encodes through SimpleAction.ToPayload and reconstructs from source and action indices.
public static class ActionSerializer
{
    public static SimpleAction FromPayload(ActionPayload p, SimpleAction previousAction = null)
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
                : CreateWeaponAction(actor, p.sourceIndex, p.actionIndex, p.data, previousAction);
            if (action?.ChoiceCodec == null) return null;

            using var stream = new MemoryStream(p.data, false);
            using var reader = new BinaryReader(stream);
            action.ChoiceCodec.ReadInto(action, reader);
            if (stream.Position != stream.Length)
                throw new InvalidDataException("Codec left unread choice bytes");
            return action;
        }
        catch (Exception error) when (error is IOException or InvalidDataException)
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

    private static SimpleAction CreateWeaponAction(Hero actor, int weaponIndex, int actionIndex,
        byte[] data, SimpleAction previousAction)
    {
        if (actor.Inventory == null || weaponIndex < 0 || weaponIndex >= actor.Inventory.Length ||
            actor.Inventory[weaponIndex] is not IWeapon weapon)
        {
            Debug.LogWarning($"ActionSerializer.CreateWeaponAction: invalid weapon index {weaponIndex}");
            return null;
        }

        // Negative weapon action indices are reserved for variants of the basic attack input.
        switch (actionIndex)
        {
            case ReloadAction.NetworkActionIndex:
                return weapon.WeaponInfo.weaponType == WeaponType.Ranged &&
                    ReloadAction.IsMagazineEmpty(weapon, actor.ghost, usePlanningAmmo: true)
                    ? new ReloadAction(weapon) : null;
            case ConcentratedAttack.NetworkActionIndex:
                return weapon.WeaponInfo.weaponType == WeaponType.Ranged
                    ? new ConcentratedAttack(weapon, weapon.WeaponInfo.basicAttackToken) : null;
            case FollowUpAttack.NetworkActionIndex:
                return CreateFollowUpAttack(actor, weapon, previousAction);
        }

        if (actionIndex < 0 || actionIndex > weapon.SkillObjs.Count)
        {
            Debug.LogWarning($"ActionSerializer.CreateWeaponAction: invalid action index {actionIndex} for weapon slot {weaponIndex}");
            return null;
        }
        if (actionIndex > 0 && weapon.SkillObjs[actionIndex - 1] is StormSkill storm)
            return data.Length > 0 ? storm.CreateNetworkAction(weapon, data[0]) : null;
        return weapon.GetAction(actionIndex);
    }

    private static FollowUpAttack CreateFollowUpAttack(Hero actor, IWeapon weapon, SimpleAction previousAction)
    {
        if (weapon.WeaponInfo.weaponType != WeaponType.Melee ||
            previousAction is not WeaponAction previous || previous.ActionUser != actor ||
            previous.Weapon.WeaponInfo.weaponType != WeaponType.Melee ||
            ReferenceEquals(weapon, previous.Weapon))
            return null;

        return new FollowUpAttack(actor, weapon, weapon.BasicAttack, previous.Weapon.WeaponInfo.basicAttackToken);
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
