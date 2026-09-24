using System.Collections.Generic;

public interface IActionCandidateSource
{
    IEnumerable<SimpleAction> GenerateCandidates(ActionPlanningContext context);
}
