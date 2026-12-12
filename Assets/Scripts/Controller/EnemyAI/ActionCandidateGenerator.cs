using System.Collections.Generic;
using UnityEngine;

public static class ActionCandidateGenerator
{
    public static IEnumerable<SimpleAction> Generate(
        SimpleAction templateAction,
        ActionPlanningContext context)
    {
        foreach (SimpleAction candidate in GenerateUnfiltered(templateAction, context))
        {
            if (candidate != null && MeetsAreaHitRequirement(candidate, context))
            {
                yield return candidate;
            }
        }
    }

    private static IEnumerable<SimpleAction> GenerateUnfiltered(
        SimpleAction templateAction,
        ActionPlanningContext context)
    {
        if (templateAction == null)
        {
            Debug.LogWarning("Cannot generate candidates from a null action template.");
            yield break;
        }

        if (templateAction is IActionCandidateSource customSource)
        {
            IEnumerable<SimpleAction> customCandidates =
                customSource.GenerateCandidates(context);

            if (customCandidates == null)
            {
                Debug.LogWarning(
                    $"{templateAction.ActionName} returned a null candidate sequence.");
                yield break;
            }

            foreach (SimpleAction candidate in customCandidates)
            {
                yield return candidate;
            }

            yield break;
        }

        int selectionDimensionCount = CountSelectionDimensions(templateAction);
        if (selectionDimensionCount > 1)
        {
            Debug.LogWarning(
                $"{templateAction.ActionName} has {selectionDimensionCount} targeting dimensions " +
                $"and must implement {nameof(IActionCandidateSource)}.");
            yield break;
        }

        if (templateAction is MovementAim)
        {
            foreach (SimpleAction candidate in GenerateMovementCandidates(templateAction, context))
            {
                yield return candidate;
            }

            yield break;
        }

        if (templateAction is SingleTarget)
        {
            foreach (SimpleAction candidate in GenerateSingleTargetCandidates(templateAction, context))
            {
                yield return candidate;
            }

            yield break;
        }

        if (templateAction is AxialAiming)
        {
            foreach (SimpleAction candidate in GenerateAxialCandidates(templateAction, context))
            {
                yield return candidate;
            }

            yield break;
        }

        if (templateAction is SpaceTarget)
        {
            foreach (SimpleAction candidate in GenerateSpaceCandidates(templateAction, context))
            {
                yield return candidate;
            }

            yield break;
        }

        if (templateAction.isInputComplete)
        {
            yield return CopyForContext(templateAction, context);
            yield break;
        }

        Debug.LogWarning(
            $"No candidate generation strategy exists for {templateAction.ActionName}.");
    }

    private static bool MeetsAreaHitRequirement(SimpleAction candidate, ActionPlanningContext context)
    {
        if (candidate is not SpaceTarget || !candidate.isInputComplete) return true;

        bool hasAreaHit = false;
        foreach (IActionBit bit in candidate.Bits)
        {
            if (bit is not AOEHit hit) continue;

            hasAreaHit = true;
            int teamId = hit.ActionUser.TeamID;
            foreach (Vector2Int position in hit.TargetSpaces)
            {
                if (HasLivingTargetAt(position, teamId, context, hitsAllies: hit.HitsAllies))
                {
                    return true;
                }
            }
        }

        return !hasAreaHit;
    }

    internal static bool HasLivingTargetAt(
        Vector2Int position,
        int teamId,
        ActionPlanningContext context,
        bool hitsAllies = false,
        bool includeSummons = true)
    {
        Space space = BattleField.Instance.SpaceAt(position);
        if (space == null) return false;

        if (context.IsSimulated)
        {
            foreach (ActorSnapshot target in context.State.actorSnapshots)
            {
                if (target.Position == position && target.HP > 0 &&
                    (hitsAllies || target.TeamId != teamId))
                {
                    return true;
                }
            }
        }
        else if (space.onThisSpace is Actor actor && actor.HP > 0 &&
                 (hitsAllies || actor.TeamID != teamId))
        {
            return true;
        }

        return includeSummons && space.onThisSpace is Summon summon && summon.HP > 0 &&
               (hitsAllies || summon.Owner.TeamID != teamId);
    }

    internal static SimpleAction CopyForContext(SimpleAction template, ActionPlanningContext context)
    {
        SimpleAction candidate = template.Copy();
        if (candidate is Originate originate)
        {
            // Targeting may immediately build hit or movement bits.
            originate.SetOrigin(context.GetPosition(context.Actor ?? candidate.ActionUser));
        }
        return candidate;
    }

    private static int CountSelectionDimensions(SimpleAction template)
    {
        int count = 0;
        if (template is MovementAim) count++;
        if (template is SingleTarget) count++;
        if (template is AxialAiming) count++;
        if (template is SpaceTarget) count++;
        return count;
    }

    private static IEnumerable<SimpleAction> GenerateMovementCandidates(
        SimpleAction template,
        ActionPlanningContext context)
    {
        if (template is not Movement templateMovement)
        {
            Debug.LogWarning(
                $"{template.ActionName} implements {nameof(MovementAim)} but not {nameof(Movement)}.");
            yield break;
        }

        Actor actor = context.Actor ?? template.ActionUser;
        if (actor == null || BattleField.Instance == null) yield break;

        Vector2Int origin = context.GetPosition(actor);
        int maxSpaces = templateMovement.spacesLeft;
        if (maxSpaces <= 0) yield break;

        foreach (Vector2Int offset in BattleField.Instance.GetAreaOfEffect(maxSpaces))
        {
            Vector2Int destination = origin + offset;
            if (destination == origin) continue;

            Space destinationSpace = BattleField.Instance.SpaceAt(destination);
            if (destinationSpace == null || destinationSpace.onThisSpace != null) continue;

            List<Vector2Int> path = BattleField.Instance.FindPath(
                origin,
                destination,
                true);

            int stepCount = path.Count - 1;
            if (stepCount <= 0 || stepCount > maxSpaces || path[path.Count - 1] != destination)
            {
                continue;
            }

            SimpleAction candidate = CopyForContext(template, context);
            if (candidate is not MovementAim candidateAim ||
                candidate is not Movement candidateMovement)
            {
                continue;
            }

            bool configured = true;
            for (int i = 1; i < path.Count; i++)
            {
                if (candidateAim.PathTo(path[i]) != path[i])
                {
                    configured = false;
                    break;
                }
            }

            if (configured &&
                candidateMovement.Destination == destination &&
                candidateMovement.path.Count - 1 == stepCount &&
                candidate.isInputComplete)
            {
                yield return candidate;
            }
        }
    }

    private static IEnumerable<SimpleAction> GenerateSingleTargetCandidates(
        SimpleAction template,
        ActionPlanningContext context)
    {
        Actor actor = context.Actor ?? template.ActionUser;
        if (actor == null || BattleField.Instance == null) yield break;

        SingleTarget templateTargeting = (SingleTarget)template;
        Vector2Int origin = context.GetPosition(actor);
        int range = Mathf.Max(0, template.TargetRange);

        foreach (ITargetable target in EnumerateTargets(
                     actor,
                     origin,
                     range,
                     templateTargeting.TargetType))
        {
            SimpleAction candidate = CopyForContext(template, context);
            if (candidate is not SingleTarget candidateTargeting) continue;

            candidateTargeting.TargetTargetable(target);
            if (ReferenceEquals(candidateTargeting.Target, target) && candidate.isInputComplete)
            {
                yield return candidate;
            }
        }
    }

    private static IEnumerable<SimpleAction> GenerateAxialCandidates(
        SimpleAction template,
        ActionPlanningContext context)
    {
        foreach (Vector2Int direction in BattleField.AxialDirections)
        {
            SimpleAction candidate = CopyForContext(template, context);
            if (candidate is not AxialAiming candidateAiming) continue;

            candidateAiming.TargetDirection(direction);
            if (candidate.isInputComplete)
            {
                yield return candidate;
            }
        }
    }

    private static IEnumerable<SimpleAction> GenerateSpaceCandidates(
        SimpleAction template,
        ActionPlanningContext context)
    {
        Actor actor = context.Actor ?? template.ActionUser;
        if (actor == null || BattleField.Instance == null) yield break;

        Vector2Int origin = context.GetPosition(actor);
        int range = Mathf.Max(0, template.TargetRange);

        foreach (Vector2Int offset in BattleField.Instance.GetAreaOfEffect(range))
        {
            Vector2Int position = origin + offset;
            if (BattleField.Instance.SpaceAt(position) == null) continue;

            SimpleAction candidate = CopyForContext(template, context);
            if (candidate is not SpaceTarget candidateTargeting ||
                !candidateTargeting.CanTargetSpace(position, context))
            {
                continue;
            }

            candidateTargeting.TargetSpace(position);
            if (candidate.isInputComplete)
            {
                yield return candidate;
            }
        }
    }

    internal static IEnumerable<Vector2Int> EnumerateSpaces(
        Vector2Int origin,
        int range)
    {
        if (BattleField.Instance == null) yield break;

        foreach (Vector2Int offset in BattleField.Instance.GetAreaOfEffect(Mathf.Max(0, range)))
        {
            Vector2Int position = origin + offset;
            if (BattleField.Instance.SpaceAt(position) != null)
            {
                yield return position;
            }
        }
    }

    internal static IEnumerable<ITargetable> EnumerateTargets(
        Actor actionUser,
        Vector2Int origin,
        int range,
        TargetType targetType)
    {
        if (actionUser == null || BattleField.Instance == null) yield break;

        HashSet<ITargetable> visitedTargets = new HashSet<ITargetable>();
        foreach (Vector2Int position in EnumerateSpaces(origin, range))
        {
            ITargetable target = BattleField.Instance.SpaceAt(position)?.onThisSpace as ITargetable;
            if (target == null || target.HP <= 0 || !visitedTargets.Add(target)) continue;
            if (MatchesTargetType(targetType, actionUser, target))
            {
                yield return target;
            }
        }
    }

    private static bool MatchesTargetType(
        TargetType targetType,
        Actor actionUser,
        ITargetable target)
    {
        if (targetType == TargetType.Anything) return true;

        if (!TryGetTeamId(target, out int targetTeamId)) return false;

        return targetType switch
        {
            TargetType.Ally => targetTeamId == actionUser.TeamID &&
                               !ReferenceEquals(target, actionUser),
            TargetType.AllyAndSelf => targetTeamId == actionUser.TeamID,
            _ => targetTeamId != actionUser.TeamID,
        };
    }

    private static bool TryGetTeamId(ITargetable target, out int teamId)
    {
        if (target is Actor actor)
        {
            teamId = actor.TeamID;
            return true;
        }

        if (target is Summon summon && summon.Owner != null)
        {
            teamId = summon.Owner.TeamID;
            return true;
        }

        teamId = default;
        return false;
    }
}
