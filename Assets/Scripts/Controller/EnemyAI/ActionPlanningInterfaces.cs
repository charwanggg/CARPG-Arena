using System.Collections.Generic;

public interface IActionCandidateSource
{
    IEnumerable<SimpleAction> GenerateCandidates(ActionPlanningContext context);
}

public interface IAIHeuristicValue
{
    int GetEstimatedValue(GameState state, int casterDuelId);
}

internal interface ISimulatedActionEffect
{
    void ApplyToSimulation(GameState state, ActorSnapshot actionUser);
}
