using System.Collections.Generic;
using UnityEngine;

// Bridges runtime IAction <-> ActionPayload for network replication.
//
// Phase 4 scope: MoveAction and BasicAttack handled explicitly. Other actions log a warning
// and are dropped from the turn — fill in coverage incrementally as you discover which
// ones get used in playtest.
//
// Skill coverage strategy (when extending): each ISkillObj has GetSkillAction(IWeapon) that
// produces the inner IAction. To reconstruct on the receiving end, identify the skill by its
// SkillRegistry ID and the actor's weaponSlot, then call weapon.GetAction(skillIndex) where
// skillIndex = 1 + (position of skill in weapon's skill list).
public static class ActionSerializer
{
    public static ActionPayload ToPayload(SimpleAction action)
    {
        if (action == null) return ActionPayload.Empty(ActionKind.Unknown, -1);

        int actorID = ActorDuelID(action.ActionUser);

        switch (action)
        {
            case MoveAction m:
            {
                ActionPayload p = ActionPayload.Empty(ActionKind.Move, actorID);
                p.path = m.path != null ? m.path.ToArray() : new Vector2Int[0];
                return p;
            }
            case SprintAction sprint:
            {
                ActionPayload p = ActionPayload.Empty(ActionKind.Sprint, actorID);
                p.path = sprint.path != null ? sprint.path.ToArray() : new Vector2Int[0];
                return p;
            }
            case JumpMoveAction jumpMove:
            {
                ActionPayload p = ActionPayload.Empty(ActionKind.JumpMove, actorID);
                p.targetSpace = jumpMove.Destination;
                return p;
            }
            case JumpSprintAction jumpSprint:
            {
                ActionPayload p = ActionPayload.Empty(ActionKind.JumpSprint, actorID);
                p.targetSpace = jumpSprint.Destination;
                return p;
            }
            case JumpAction:
                return ActionPayload.Empty(ActionKind.Jump, actorID);
            case SaveAction:
                return ActionPayload.Empty(ActionKind.Save, actorID);
            case BasicAttack b:
            {
                ActionPayload p = ActionPayload.Empty(ActionKind.BasicAttack, actorID);
                p.weaponSlot = FindWeaponSlot(b.ActionUser as Hero, b);
                p.targetDuelID = TargetDuelID(b.Target);
                return p;
            }
            default:
                Debug.LogWarning($"ActionSerializer.ToPayload: unhandled action type {action.GetType().Name}; will be dropped on the wire");
                return ActionPayload.Empty(ActionKind.Unknown, actorID);
        }
    }

    public static SimpleAction FromPayload(ActionPayload p)
    {
        Hero actor = HeroByDuelID(p.actorDuelID);
        if (actor == null)
        {
            Debug.LogError($"ActionSerializer.FromPayload: no Hero with DuelID {p.actorDuelID}");
            return null;
        }

        switch ((ActionKind)p.kind)
        {
            case ActionKind.Move:
            {
                MoveAction m = new MoveAction(actor);
                if (p.path != null)
                {
                    for (int i = 1; i < p.path.Length; i++) // skip starting space
                    {
                        m.PathTo(p.path[i]);
                    }
                }
                return m;
            }
            case ActionKind.Sprint:
            {
                SprintAction sprint = new SprintAction(actor);
                if (p.path != null)
                {
                    for (int i = 1; i < p.path.Length; i++) sprint.PathTo(p.path[i]);
                }
                return sprint;
            }
            case ActionKind.Jump:
                return new JumpAction(actor);
            case ActionKind.JumpMove:
            {
                JumpMoveAction jumpMove = new JumpMoveAction(actor);
                jumpMove.TargetSpace(p.targetSpace);
                return jumpMove;
            }
            case ActionKind.JumpSprint:
            {
                JumpSprintAction jumpSprint = new JumpSprintAction(actor);
                jumpSprint.TargetSpace(p.targetSpace);
                return jumpSprint;
            }
            case ActionKind.Save:
                return new SaveAction(actor);
            case ActionKind.BasicAttack:
            {
                if (p.weaponSlot < 0 || p.weaponSlot >= actor.Inventory.Length) return null;
                IWeapon weapon = actor.Inventory[p.weaponSlot];
                SimpleAction ba = weapon.GetAction(0);
                if (ba is BasicAttack bAttack)
                {
                    Hero target = HeroByDuelID(p.targetDuelID);
                    if (target != null) bAttack.TargetTargetable(target);
                }
                return ba;
            }
            case ActionKind.Unknown:
                Debug.LogWarning("ActionSerializer.FromPayload: Unknown action kind dropped");
                return null;
            default:
                Debug.LogWarning($"ActionSerializer.FromPayload: unhandled kind {(ActionKind)p.kind}");
                return null;
        }
    }

    public static List<SimpleAction> ListFromPayloads(ActionPayload[] payloads)
    {
        var list = new List<SimpleAction>();
        if (payloads == null) return list;
        foreach (var p in payloads)
        {
            SimpleAction a = FromPayload(p);
            if (a != null) list.Add(a);
        }
        return list;
    }

    public static ActionPayload[] ListToPayloads(List<SimpleAction> actions)
    {
        if (actions == null) return new ActionPayload[0];
        ActionPayload[] arr = new ActionPayload[actions.Count];
        for (int i = 0; i < actions.Count; i++) arr[i] = ToPayload(actions[i]);
        return arr;
    }

    private static int ActorDuelID(Actor c) => c is Hero h ? (int)h.DuelID : -1;

    private static int TargetDuelID(ITargetable t) => t is Hero h ? (int)h.DuelID : -1;

    private static Hero HeroByDuelID(int duelID)
    {
        if (DuelManager.Instance == null) return null;
        foreach (var h in DuelManager.Instance.Heroes)
        {
            if ((int)h.DuelID == duelID) return h;
        }
        return null;
    }

    private static int FindWeaponSlot(Hero actor, BasicAttack ba)
    {
        if (actor == null || actor.Inventory == null) return -1;
        // BasicAttack stores weaponData; match against each weapon's WeaponInfo.
        for (int i = 0; i < actor.Inventory.Length; i++)
        {
            if (actor.Inventory[i] != null && actor.Inventory[i].WeaponInfo == ba.weaponData)
                return i;
        }
        return -1;
    }
}

