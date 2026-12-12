using UnityEngine;

internal abstract class BuffSkillAction<TBuff> : SkillAction, IAIHeuristicValue, ISimulatedActionEffect
    where TBuff : Buff
{
    private const float ActionsAtFullOpportunity = 9f;

    public int GetEstimatedValue(GameState state, int casterDuelId)
    {
        ActorSnapshot recipient = FindRecipient(state, state.FindSnapshot(casterDuelId));
        if (recipient == null || recipient.HasBuff<TBuff>()) return 0;

        ResourceCost cost = Cost;
        int remainingActions = recipient.ActionCount;
        if (recipient.DuelId == casterDuelId)
            remainingActions = this is EndsTurn ? 0 : remainingActions - cost.ActionCount;

        float opportunity = Mathf.Lerp(0.5f, 1.5f, remainingActions / ActionsAtFullOpportunity);
        int excessBuffs = Mathf.Max(0, recipient.ActiveBuffCount - 2);
        float diminishingReturns = Mathf.Pow(0.6f, excessBuffs);
        return (int)(NonDamagingActionEvaluation.Evaluate(cost) * opportunity * diminishingReturns);
    }

    public void ApplyToSimulation(GameState state, ActorSnapshot actionUser)
    {
        FindRecipient(state, actionUser)?.AddSimulatedBuff<TBuff>();
    }

    private ActorSnapshot FindRecipient(GameState state, ActorSnapshot caster)
    {
        if (caster == null || caster.HP <= 0) return null;
        if (this is not SingleTarget targeting) return caster;
        if (targeting.Target is not Actor target || target.DuelID is not int targetId) return null;

        ActorSnapshot recipient = state.FindSnapshot(targetId);
        if (recipient == null || recipient.HP <= 0 || recipient.TeamId != caster.TeamId ||
            !BattleField.InRange(TargetRange, caster.Position, recipient.Position))
        {
            return null;
        }

        return recipient;
    }
}
