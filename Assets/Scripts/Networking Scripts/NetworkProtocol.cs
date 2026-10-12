using System;

public static class NetworkProtocol
{
    public const int PlayerCount = 2;
    public const int HeroesPerTeam = 2;
    public const int HeroCount = PlayerCount * HeroesPerTeam;
    public const int MaxActionsPerTurn = 6;
    public const int MaxPathSpaces = 32;

    public static bool IsValidDuelID(int duelID) => duelID >= 0 && duelID < HeroCount;

    public static int TeamForDuelID(int duelID)
    {
        return IsValidDuelID(duelID) ? duelID / HeroesPerTeam : -1;
    }

    public static bool TeamOwnsDuelID(int team, int duelID)
    {
        return team >= 0 && team < PlayerCount && TeamForDuelID(duelID) == team;
    }

    public static bool TryValidateTurn(int declaredDuelID, ActionPayload[] actions, out string error)
    {
        if (!IsValidDuelID(declaredDuelID))
        {
            error = $"invalid DuelID {declaredDuelID}";
            return false;
        }
        if (actions == null || actions.Length == 0 || actions.Length > MaxActionsPerTurn)
        {
            error = $"action count must be between 1 and {MaxActionsPerTurn}";
            return false;
        }

        for (int i = 0; i < actions.Length; i++)
        {
            ActionPayload action = actions[i];
            if (action.actorDuelID != declaredDuelID)
            {
                error = $"action {i} belongs to hero {action.actorDuelID}, not {declaredDuelID}";
                return false;
            }
            if (!IsSupportedActionKind((ActionKind)action.kind))
            {
                error = $"action {i} has unsupported kind {action.kind}";
                return false;
            }
            if (action.path != null && action.path.Length > MaxPathSpaces)
            {
                error = $"action {i} path exceeds {MaxPathSpaces} spaces";
                return false;
            }
            if ((ActionKind)action.kind == ActionKind.Skill
                && (action.weaponSlot < 0 || action.skillID <= 0))
            {
                error = $"action {i} has an invalid weapon skill reference";
                return false;
            }
        }

        error = null;
        return true;
    }

    public static bool IsSupportedActionKind(ActionKind kind)
    {
        switch (kind)
        {
            case ActionKind.Move:
            case ActionKind.Sprint:
            case ActionKind.Jump:
            case ActionKind.JumpMove:
            case ActionKind.JumpSprint:
            case ActionKind.Save:
            case ActionKind.BasicAttack:
            case ActionKind.Skill:
                return true;
            default:
                return false;
        }
    }

    public static bool TryValidateReaction(int reactorDuelID, int reactionID, int hitBitIndex, out string error)
    {
        if (!IsValidDuelID(reactorDuelID))
        {
            error = $"invalid DuelID {reactorDuelID}";
            return false;
        }
        if (reactionID < -1)
        {
            error = $"invalid reaction ID {reactionID}";
            return false;
        }
        if (reactionID >= 0 && hitBitIndex < 0)
        {
            error = "a selected reaction requires a hit index";
            return false;
        }
        error = null;
        return true;
    }
}
