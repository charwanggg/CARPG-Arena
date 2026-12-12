using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using Array = System.Array;

public class SmartEnemyController : MonoBehaviour, Controller
{
    public Actor AssignedCharacter;

    [Header("Search")]
    private const float MaxThinkingSeconds = 10f;
    private int maxSearchDepth = 2;
    [SerializeField, Min(2)] private int maxTraversalDepth = 6;
    [SerializeField, Range(0.1f, 0.9f)] private float initialSearchTimeFraction = 0.6f;
    [SerializeField, Min(1)] private int topPlanCount = 4;
    [SerializeField, Min(0)] private int randomContextCount = 100;
    [SerializeField, Min(0.1f)] private float searchMillisecondsPerFrame = 8f;
    private CancellationTokenSource thinkingCancellation;
    
    public void InitializeController()
    {
        AssignedCharacter.OnTurnPrompt += BeginThinkingTurn;
        AssignedCharacter.OnReactionPrompt += (_) => BeginThinkingReaction();
    }

    public void BeginThinkingTurn()
    {
        thinkingCancellation?.Cancel();
        thinkingCancellation?.Dispose();
        thinkingCancellation = new CancellationTokenSource();
        _ = Think(thinkingCancellation.Token);
    }

    private async Task Think(CancellationToken cancellationToken)
    {
        ThinkingLogPass activeLog = null;
        try
        {
            Debug.Log("THINKING TURN");
            

            SearchPlan plan =
                await FindBestActionSequenceAsync(cancellationToken);
            activeLog = plan.ThinkingLog;
            cancellationToken.ThrowIfCancellationRequested();

            foreach (SimpleAction selectedAction in plan.Actions)
            {
                cancellationToken.ThrowIfCancellationRequested();

                int declaredCountBefore = AssignedCharacter.DeclaredActions.Count;
                AddAction(selectedAction);
                if (AssignedCharacter.DeclaredActions.Count == declaredCountBefore)
                {
                    break;
                }

                plan.ThinkingLog.LogDeclaredAction(
                    AssignedCharacter.DeclaredActions[declaredCountBefore]);

                if (selectedAction is EndsTurn) break;
            }

            if (AssignedCharacter.DeclaredActions.Count < 1)
            {
                SaveAction save = AssignedCharacter.GetBasicAction(5) as SaveAction;
                if (save != null)
                {
                    int declaredCountBefore = AssignedCharacter.DeclaredActions.Count;
                    AddAction(save);
                    if (AssignedCharacter.DeclaredActions.Count > declaredCountBefore)
                    {
                        plan.ThinkingLog.LogDeclaredAction(
                            AssignedCharacter.DeclaredActions[declaredCountBefore]);
                    }
                }
            }

            cancellationToken.ThrowIfCancellationRequested();
            plan.ThinkingLog.Complete(
                plan.Actions.FirstOrDefault(),
                plan.Score,
                plan.NodesSearched,
                plan.ReactionPlansEvaluated,
                plan.WorstReactionPlan,
                plan.WasCutOff
                    ? "Cut off by thinking limit"
                    : "Search complete");
            AssignedCharacter.SendTurnToDM();
        }
        catch (System.OperationCanceledException)
        {
            activeLog?.Abort("cancelled by a newer request or disabled controller");
            // A newer turn request or this component being disabled superseded
            // the current search.
        }
        catch (System.Exception exception)
        {
            activeLog?.Abort($"error: {exception.GetType().Name}");
            // Think is fire-and-forget from the turn event, so observe and report
            // failures here instead of leaving an unobserved task exception.
            Debug.LogException(exception, this);
        }
    }

    private readonly struct SearchResult
    {
        public int Score { get; }
        public IReadOnlyList<SimpleAction> Actions { get; }
        public int BranchesSearched { get; }
        public int ReactionPlansEvaluated { get; }
        public string WorstReactionPlan { get; }

        public SearchResult(int score, IReadOnlyList<SimpleAction> actions,
            int branchesSearched, int reactionPlansEvaluated,
            string worstReactionPlan)
        {
            Score = score;
            Actions = actions;
            BranchesSearched = branchesSearched;
            ReactionPlansEvaluated = reactionPlansEvaluated;
            WorstReactionPlan = worstReactionPlan;
        }
    }

    private sealed class TopPlans
    {
        private readonly int capacity;
        private readonly int startingActionCount;
        private readonly List<(ActionPlanningContext Context, int Score,
            int ReactionPlansEvaluated, string WorstReactionPlan)> plans = new();
        public int Count => plans.Count;
        public IEnumerable<ActionPlanningContext> Contexts =>
            plans.Select(plan => plan.Context);

        public TopPlans(int capacity, int startingActionCount)
        {
            this.capacity = System.Math.Max(1, capacity);
            this.startingActionCount = startingActionCount;
        }

        public void Consider(ActionPlanningContext context, int score,
            int reactionPlansEvaluated, string worstReactionPlan)
        {
            if (plans.Count == capacity && score <= plans[plans.Count - 1].Score)
                return;

            int index = plans.FindIndex(plan => score > plan.Score);
            if (index < 0) index = plans.Count;
            plans.Insert(index, (context, score, reactionPlansEvaluated, worstReactionPlan));
            if (plans.Count > capacity) plans.RemoveAt(capacity);
        }

        public SearchResult ChooseRandom()
        {
            var selected = plans[Random.Range(0, plans.Count)];
            return new SearchResult(selected.Score,
                selected.Context.DeclaredActions.Skip(startingActionCount).ToArray(),
                0, selected.ReactionPlansEvaluated, selected.WorstReactionPlan);
        }
    }

    private sealed class RandomContextSample
    {
        private readonly int capacity;
        private readonly List<ActionPlanningContext> contexts = new();
        private int contextsSeen;

        public RandomContextSample(int capacity)
        {
            this.capacity = System.Math.Max(0, capacity);
        }

        public void Consider(ActionPlanningContext context)
        {
            if (capacity == 0) return;

            contextsSeen++;
            if (contexts.Count < capacity)
            {
                contexts.Add(context);
                return;
            }

            // Reservoir sampling gives every visited context at this depth the
            // same chance of being retained without storing the whole frontier.
            int replacementIndex = Random.Range(0, contextsSeen);
            if (replacementIndex < capacity)
                contexts[replacementIndex] = context;
        }

        public IReadOnlyList<ActionPlanningContext> Snapshot() => contexts.ToArray();
    }

    private readonly struct SearchPlan
    {
        public IReadOnlyList<SimpleAction> Actions { get; }
        public ThinkingLogPass ThinkingLog { get; }
        public int Score { get; }
        public int NodesSearched { get; }
        public int ReactionPlansEvaluated { get; }
        public string WorstReactionPlan { get; }
        public bool WasCutOff { get; }
        public IReadOnlyList<ActionPlanningContext> RandomContexts { get; }

        public SearchPlan(SearchResult result, ThinkingLogPass thinkingLog,
            int nodesSearched, bool wasCutOff,
            IReadOnlyList<ActionPlanningContext> randomContexts)
        {
            Actions = result.Actions;
            ThinkingLog = thinkingLog;
            Score = result.Score;
            NodesSearched = nodesSearched;
            ReactionPlansEvaluated = result.ReactionPlansEvaluated;
            WorstReactionPlan = result.WorstReactionPlan;
            WasCutOff = wasCutOff;
            RandomContexts = randomContexts;
        }
    }

    private sealed class SearchBudget
    {
        public int NodesSearched { get; set; }
        public bool WasCutOff { get; set; }
        public bool IsExpired => totalStopwatch.Elapsed.TotalSeconds >= deadlineSeconds;
        private readonly double maxThinkingSeconds;
        private readonly double millisecondsPerFrame;
        private readonly System.Diagnostics.Stopwatch totalStopwatch;
        private readonly System.Diagnostics.Stopwatch frameStopwatch;
        private double deadlineSeconds;

        public SearchBudget(float maxThinkingSeconds, float millisecondsPerFrame)
        {
            this.maxThinkingSeconds = System.Math.Max(0.1, maxThinkingSeconds);
            this.millisecondsPerFrame = System.Math.Max(
                0.1,
                millisecondsPerFrame);
            totalStopwatch = System.Diagnostics.Stopwatch.StartNew();
            frameStopwatch = System.Diagnostics.Stopwatch.StartNew();
            deadlineSeconds = this.maxThinkingSeconds;
        }

        public void SetDeadline(float seconds)
        {
            // The stopwatch keeps running when the search changes phases.
            deadlineSeconds = System.Math.Min(maxThinkingSeconds,
                System.Math.Max(0.1, seconds));
        }

        public async Task WaitForFrameBudgetAsync(
            CancellationToken cancellationToken)
        {
            if (IsExpired) return;

            if (frameStopwatch.Elapsed.TotalMilliseconds >= millisecondsPerFrame)
            {
                // Task.Yield can resume again in the same Unity frame.
                await Awaitable.NextFrameAsync(cancellationToken);
                cancellationToken.ThrowIfCancellationRequested();
                frameStopwatch.Restart();
            }
        }
    }

    private async Task<SearchPlan> FindBestActionSequenceAsync(
        CancellationToken cancellationToken)
    {
        SearchBudget budget = new SearchBudget(
            MaxThinkingSeconds,
            searchMillisecondsPerFrame);
        if (maxTraversalDepth > maxSearchDepth)
            budget.SetDeadline(MaxThinkingSeconds * initialSearchTimeFraction);

        ActionPlanningContext root =
            ActionPlanningContext.CreateSearchRoot(AssignedCharacter);

        int baseStatTotal = AssignedCharacter.BaseStats.TotalStatPoints;
        float outgoingHpWeight = 3f * Mathf.Clamp(
            (float)ActorStats.StartingStatPoints / Mathf.Max(1, baseStatTotal),
            0.5f,
            2f);

        int baselineScore = GameState.Evaluate(
            root.State, AssignedCharacter.TeamID, outgoingHpWeight);

        ThinkingLogPass thinkingLog = ThinkingLog.BeginPass(
            AssignedCharacter,
            baselineScore);

        TopPlans topPlans = new TopPlans(topPlanCount, root.DeclaredActions.Count);
        RandomContextSample randomContexts =
            new RandomContextSample(randomContextCount);

        try
        {
            SearchResult result = await SearchAsync(
                root,
                budget,
                cancellationToken,
                topPlans,
                randomContexts,
                thinkingLog,
                0,
                root.State,
                root.DeclaredActions.Count);

            budget.SetDeadline(MaxThinkingSeconds);
            if (maxTraversalDepth > maxSearchDepth)
            {
                await TraverseSavedContextsAsync(root, topPlans,
                    randomContexts.Snapshot(), budget,
                    cancellationToken);
            }

            return new SearchPlan(topPlans.Count > 0 ? topPlans.ChooseRandom() : result,
                thinkingLog, budget.NodesSearched,
                budget.WasCutOff,
                randomContexts.Snapshot());
        }
        catch (System.OperationCanceledException)
        {
            thinkingLog.Abort("cancelled by a newer request or disabled controller");
            throw;
        }
        catch (System.Exception exception)
        {
            thinkingLog.Abort($"error: {exception.GetType().Name}");
            throw;
        }
    }

    private async Task TraverseSavedContextsAsync(ActionPlanningContext root,
        TopPlans topPlans, IReadOnlyList<ActionPlanningContext> savedContexts,
        SearchBudget budget, CancellationToken cancellationToken)
    {
        int startingActionCount = root.DeclaredActions.Count;
        HashSet<GameState> expanded = new HashSet<GameState>();
        List<ActionPlanningContext> frontier = BuildFrontier(
            savedContexts, topPlans.Contexts, expanded, startingActionCount);

        while (frontier.Count > 0 && !budget.IsExpired)
        {
            RandomContextSample nextSample =
                new RandomContextSample(randomContextCount);

            foreach (ActionPlanningContext context in frontier)
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (budget.IsExpired)
                {
                    budget.WasCutOff = true;
                    break;
                }

                expanded.Add(context.State);
                using IEnumerator<SimpleAction> candidates =
                    GetEligibleCandidates(context).GetEnumerator();
                while (!budget.IsExpired && candidates.MoveNext())
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    await budget.WaitForFrameBudgetAsync(cancellationToken);
                    if (budget.IsExpired) break;

                    ActionPlanningContext child;
                    try
                    {
                        child = context.After(candidates.Current);
                    }
                    catch (System.ArgumentException)
                    {
                        continue;
                    }

                    budget.NodesSearched++;
                    (int score, int plansEvaluated, string worstPlan) evaluation =
                        await EvaluateWorstCaseReactionsAsync(root.State,
                            child.DeclaredActions.Skip(startingActionCount).ToList(),
                            budget, cancellationToken);
                    if (evaluation.plansEvaluated == 0) continue;

                    topPlans.Consider(child, evaluation.score,
                        evaluation.plansEvaluated, evaluation.worstPlan);
                    if (CanSearchDeeper(child, startingActionCount))
                        nextSample.Consider(child);
                }

                if (budget.IsExpired)
                {
                    budget.WasCutOff = true;
                    break;
                }
            }

            frontier = BuildFrontier(nextSample.Snapshot(), topPlans.Contexts,
                expanded, startingActionCount);
        }

        if (frontier.Count > 0 && budget.IsExpired)
            budget.WasCutOff = true;
    }

    private List<ActionPlanningContext> BuildFrontier(
        IEnumerable<ActionPlanningContext> randomContexts,
        IEnumerable<ActionPlanningContext> topContexts,
        HashSet<GameState> expanded, int startingActionCount)
    {
        List<ActionPlanningContext> frontier = new List<ActionPlanningContext>();
        HashSet<GameState> added = new HashSet<GameState>();
        foreach (ActionPlanningContext context in topContexts.Concat(randomContexts))
        {
            if (!CanSearchDeeper(context, startingActionCount) ||
                expanded.Contains(context.State) || !added.Add(context.State))
                continue;
            frontier.Add(context);
        }
        return frontier;
    }

    private bool CanSearchDeeper(ActionPlanningContext context,
        int startingActionCount)
    {
        return context.DeclaredActions.Count - startingActionCount < maxTraversalDepth &&
            context.ActionCount > 0 && !LastActionEndsTurn(context);
    }

    private async Task<SearchResult> SearchAsync(
        ActionPlanningContext context,
        SearchBudget budget,
        CancellationToken cancellationToken,
        TopPlans topPlans,
        RandomContextSample randomContexts,
        ThinkingLogPass thinkingLog = null,
        int depth = 0,
        GameState turnStartState = null,
        int startingActionCount = 0)
    {
        cancellationToken.ThrowIfCancellationRequested();
        await budget.WaitForFrameBudgetAsync(cancellationToken);

        budget.NodesSearched++;
        (int score, int plansEvaluated, string worstPlan) evaluation = depth == 0
            ? (GameState.Evaluate(context.State, AssignedCharacter.TeamID),
                0, "No selected actions")
            : await EvaluateWorstCaseReactionsAsync(
                turnStartState,
                context.DeclaredActions.Skip(startingActionCount).ToList(),
                budget,
                cancellationToken);


        // Stopping now must always be an option.
        SearchResult best = new SearchResult(
            evaluation.score,
            System.Array.Empty<SimpleAction>(),
            0,
            evaluation.plansEvaluated,
            evaluation.worstPlan);

        if (depth > 0 && evaluation.plansEvaluated > 0)
            topPlans.Consider(context, evaluation.score,
                evaluation.plansEvaluated, evaluation.worstPlan);

        if (depth == 2 && evaluation.plansEvaluated > 0 &&
            CanSearchDeeper(context, startingActionCount))
            randomContexts.Consider(context);

        if (depth >= maxSearchDepth)
        {
            return best;
        }

        if (context.ActionCount <= 0 || LastActionEndsTurn(context))
        {
            return best;
        }

        if (budget.IsExpired)
        {
            budget.WasCutOff = true;
            return best;
        }

        // Keep this lazy. Materializing the sequence here can run every path
        // search and targeting calculation in one uninterrupted frame.
        int branchesSearched = 0;
        bool candidatesExhausted = false;
        using IEnumerator<SimpleAction> candidates =
            GetEligibleCandidates(context, prioritizeSkills: depth == 0).GetEnumerator();
        while (!budget.IsExpired)
        {
            if (!candidates.MoveNext())
            {
                candidatesExhausted = true;
                break;
            }
            if (budget.IsExpired)
            {
                budget.WasCutOff = true;
                break;
            }
            cancellationToken.ThrowIfCancellationRequested();
            SimpleAction candidate = candidates.Current;

            ActionPlanningContext child;

            try
            {
                child = context.After(candidate);
            }
            catch (System.ArgumentException)
            {
                continue;
            }

            SearchResult continuation = await SearchAsync(
                child,
                budget,
                cancellationToken,
                topPlans,
                randomContexts,
                depth: depth + 1,
                turnStartState: turnStartState,
                startingActionCount: startingActionCount);
            branchesSearched++;

            // Only the root pass is logged. Its candidate score includes the
            // best continuation found by the recursive search.
            thinkingLog?.LogCandidate(candidate, continuation.Score, continuation.BranchesSearched);

            if (continuation.Score <= best.Score)
                continue;

            List<SimpleAction> sequence =
                new List<SimpleAction>(continuation.Actions.Count + 1)
                {
                    candidate
                };

            sequence.AddRange(continuation.Actions);

            best = new SearchResult(continuation.Score, sequence, 0,
                continuation.ReactionPlansEvaluated,
                continuation.WorstReactionPlan);
        }

        if (!candidatesExhausted && budget.IsExpired)
            budget.WasCutOff = true;

        return new SearchResult(best.Score, best.Actions, branchesSearched,
            best.ReactionPlansEvaluated, best.WorstReactionPlan);
    }

    private async Task<(int Score, int PlansEvaluated, string WorstPlan)>
        EvaluateWorstCaseReactionsAsync(
        GameState turnStartState, List<SimpleAction> actions,
        SearchBudget budget, CancellationToken cancellationToken)
    {
        //Gets the threatened targets
        Dictionary<Actor, List<IHitBit>> incoming =
            ReactionPlanning.CollectIncomingHits(actions, AssignedCharacter,
                DuelManager.Instance.TurnActors, turnStartState);

        List<KeyValuePair<Actor, List<IHitBit>>> defenders = incoming.ToList();
        List<(Actor Defender, IHitBit Hit, ReactionOption Option)> selected =
            new List<(Actor Defender, IHitBit Hit, ReactionOption Option)>();

        int worstScore = int.MaxValue;
        int plansEvaluated = 0;
        string worstPlan = "No reactions available";

        //This task recursively scores all possible plans for defenders
        async Task ScorePlans(int defenderIndex)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (budget.IsExpired && plansEvaluated > 0)
            {
                budget.WasCutOff = true;
                return;
            }
            await budget.WaitForFrameBudgetAsync(cancellationToken);

            // If all defenders have chosen reactions, evaluate game state;
            if (defenderIndex == defenders.Count)
            {
                GameState result = turnStartState.Copy();
                foreach ((Actor reactingActor, IHitBit _, ReactionOption option) in selected)
                {
                    if (option.Reaction is ParryReaction)
                    {
                        result.FindSnapshot(reactingActor.DuelID.Value).Consume(new ResourceCost(ac: -1));
                    }
                    result.FindSnapshot(reactingActor.DuelID.Value).Consume(option.Cost);
                }

                int heuristicScore = 0;
                foreach (SimpleAction action in actions)
                {
                    result = GameState.FindNextGameState(result, action, out int actionValue);
                    heuristicScore += actionValue;
                }

                int score = GameState.Evaluate(result, AssignedCharacter.TeamID) + heuristicScore;
                plansEvaluated++;
                if (score < worstScore)
                {
                    worstScore = score;
                    worstPlan = defenders.Count == 0
                        ? "No reactions available"
                        : string.Join("; ", defenders.Select(entry =>
                        {
                            string choices = string.Join(", ", selected
                                .Where(choice => ReferenceEquals(choice.Defender, entry.Key))
                                .Select(choice => $"hit {entry.Value.IndexOf(choice.Hit) + 1}: {choice.Option.Reaction.Name}"));
                            return $"{entry.Key.name} (ID {entry.Key.DuelID}): " +
                                (choices.Length == 0 ? "No reaction" : choices);
                        }));
                    worstPlan += " | Result HP: " + string.Join(", ",
                        result.actorSnapshots.Select(actor =>
                            $"ID {actor.DuelId}={actor.HP}"));
                }
                return;
            }

            Actor defender = defenders[defenderIndex].Key;
            List<IHitBit> hits = defenders[defenderIndex].Value;
            ActorSnapshot snapshot = defender.DuelID.HasValue
                ? turnStartState.FindSnapshot(defender.DuelID.Value)
                : null;
            if (snapshot == null)
            {
                await ScorePlans(defenderIndex + 1);
                return;
            }


            //Iterates through all reaction plans
            foreach (IReadOnlyList<(IHitBit Hit, ReactionOption Option)> plan in
                     ReactionPlanning.EnumerateReactions(defender, hits, actions,
                         ReactionResources.FromSnapshot(snapshot), defender.Buffs))
            {
                // AOE hits can have a different reaction for each defender.
                // Restore only this plan's attachments before trying the next one.
                List<(IHitBit Hit, Reaction Previous)> changed =
                    new List<(IHitBit Hit, Reaction Previous)>();
                int selectedCountBefore = selected.Count;
                try
                {
                    foreach ((IHitBit hit, ReactionOption option) in plan)
                    {
                        foreach (IHitBit affected in option.Reaction.GetListOfAffectedBits(
                                     hit, actions, hits))
                            changed.Add((affected, affected.GetReactionFor(defender)));

                        option.Reaction.ApplyReactionToHits(hit, actions, hits);
                        selected.Add((defender, hit, option));
                    }

                    //Given a plan, if it involves AOE hits:
                    //Recurse to other defender in case of AOE bit. If not, simply evaluates
                    await ScorePlans(defenderIndex + 1);
                }
                finally
                {
                    //Removes all declared reactions so actions are clean when declared.
                    selected.RemoveRange(selectedCountBefore,
                        selected.Count - selectedCountBefore);
                    for (int i = changed.Count - 1; i >= 0; i--)
                    {
                        (IHitBit hit, Reaction previous) = changed[i];
                        if (ReferenceEquals(hit.GetReactionFor(defender), previous))
                            continue;
                        hit.RemoveReaction(defender);
                        if (previous != null) hit.SetReaction(previous);
                    }
                }

                if (budget.IsExpired && plansEvaluated > 0)
                {
                    budget.WasCutOff = true;
                    break;
                }
            }
        }

        await ScorePlans(0);
        return (worstScore, plansEvaluated, worstPlan);
    }

    private static bool LastActionEndsTurn(ActionPlanningContext context)
    {
        return context.DeclaredActions.Count > 0 &&
            context.DeclaredActions[context.DeclaredActions.Count - 1]
                is EndsTurn;
    }
    private IEnumerable<SimpleAction> GetAllCandidates(
        ActionPlanningContext context, bool prioritizeSkills)
    {
        List<SimpleAction> actions = AssignedCharacter
            .GetAvailableActions(context)
            .ToList();


        // Pruning Movement so that each destination is only evaluated once.

        // Sort only the basic movement templates. Keep every other action in
        // its original slot so pruning does not reorder unrelated branches.
        SimpleAction[] movementActions = actions
            .Where(action => MovementPriority(action) < int.MaxValue)
            .OrderBy(MovementPriority)
            .ToArray();
        int movementIndex = 0;

        IEnumerable<SimpleAction> orderedActions = prioritizeSkills
            ? actions.OrderByDescending(action => action is SkillAction)
            : actions;
        foreach (SimpleAction action in orderedActions)
        {
            SimpleAction template = MovementPriority(action) < int.MaxValue
                ? movementActions[movementIndex++]
                : action;

            foreach (SimpleAction candidate in
                     ActionCandidateGenerator.Generate(template, context))
            {
                yield return candidate;
            }
        }
    }

    private IEnumerable<SimpleAction> GetEligibleCandidates(
        ActionPlanningContext context, bool prioritizeSkills = false)
    {
        HashSet<Vector2Int> visitedDestinations = new HashSet<Vector2Int>();

        foreach (SimpleAction candidate in GetAllCandidates(context, prioritizeSkills))
        {
            if (!IsEligibleCandidate(candidate, context)) continue;

            if (MovementPriority(candidate) < int.MaxValue &&
                candidate is Movement movement &&
                !visitedDestinations.Add(movement.Destination))
            {
                continue;
            }

            yield return candidate;
        }
    }

    private static int MovementPriority(SimpleAction action)
    {
        return action switch
        {
            MoveAction => 0,
            SprintAction => 1,
            JumpMoveAction => 2,
            JumpSprintAction => 3,
            _ => int.MaxValue,
        };
    }

    private bool IsEligibleCandidate(
        SimpleAction candidate,
        ActionPlanningContext context)
    {
        if (candidate == null || !candidate.isInputComplete ||
            !context.CanConsume(candidate))
        {
            return false;
        }

        if (candidate is WeaponAction weaponAction &&
            (weaponAction.Weapon == null ||
             !context.Hands.TryGetValue(
                 weaponAction.Weapon,
                 out int equippedHands) ||
             equippedHands < weaponAction.Weapon.RequiredHands))
        {
            return false;
        }

        IReadOnlyList<SimpleAction> declaredActions = context.DeclaredActions;
        if (declaredActions != null && declaredActions.Count > 0)
        {
            if (declaredActions[declaredActions.Count - 1] is EndsTurn)
            {
                return false;
            }

            if (candidate is NoRepeat && declaredActions.Any(
                    declared => declared != null &&
                                declared.GetType() == candidate.GetType()))
            {
                return false;
            }
        }

        if (candidate is Movement movement &&
            movement.Destination == context.Position)
        {
            return false;
        }

        if (candidate is SingleTarget singleTarget && singleTarget.Target == null)
        {
            return false;
        }

        return true;
    }

    public void BeginThinkingReaction()
    {
        thinkingCancellation?.Cancel();
        thinkingCancellation?.Dispose();
        thinkingCancellation = new CancellationTokenSource();
        _ = ThinkReactions(thinkingCancellation.Token);
    }

    private async Task ThinkReactions(CancellationToken cancellationToken)
    {
        int plansEvaluated = 0;
        string selectedReaction = "No reaction";
        SearchBudget reactionBudget = null;
        bool logged = false;
        try
        {
            Debug.Log("THINKING REACTION");
            await Task.Delay(500, cancellationToken);
            cancellationToken.ThrowIfCancellationRequested();

            if (AssignedCharacter.ToReact != null && AssignedCharacter.ToReactTurn != null &&
                AssignedCharacter.DuelID.HasValue && AssignedCharacter.ghost != null)
            {
                List<IHitBit> incomingHits = AssignedCharacter.ToReact.ToList();
                List<SimpleAction> incomingTurn = AssignedCharacter.ToReactTurn.ToList();
                GameState startState = GameState.GetCurrentGameState(AssignedCharacter);
                ActorSnapshot defenderSnapshot =
                    startState.FindSnapshot(AssignedCharacter.DuelID.Value);
                if (defenderSnapshot != null)
                {
                    int bestScore = int.MinValue;
                    IReadOnlyList<(IHitBit Hit, ReactionOption Option)> bestPlan = null;
                    List<Vector2Int> bestDodgePath = null;
                    SearchBudget budget = new SearchBudget(
                        MaxThinkingSeconds, searchMillisecondsPerFrame);
                    reactionBudget = budget;

                    using IEnumerator<IReadOnlyList<(IHitBit Hit, ReactionOption Option)>>
                        plans = ReactionPlanning.EnumerateReactions(
                            AssignedCharacter, incomingHits, incomingTurn,
                            ReactionResources.FromGhost(AssignedCharacter.ghost),
                            AssignedCharacter.ghost.Buffs).GetEnumerator();
                    while (true)
                    {
                        if (bestPlan != null && budget.IsExpired)
                        {
                            budget.WasCutOff = true;
                            break;
                        }
                        if (!plans.MoveNext()) break;
                        cancellationToken.ThrowIfCancellationRequested();
                        await budget.WaitForFrameBudgetAsync(cancellationToken);
                        IReadOnlyList<(IHitBit Hit, ReactionOption Option)> plan =
                            plans.Current;

                        List<(IHitBit Hit, Reaction Previous)> changed =
                            new List<(IHitBit Hit, Reaction Previous)>();
                        GameState result = startState.Copy();
                        ActorSnapshot reactor =
                            result.FindSnapshot(AssignedCharacter.DuelID.Value);
                        try
                        {
                            foreach ((IHitBit hit, ReactionOption option) in plan)
                            {
                                // The simulator reads the real hit bits. Leave
                                // reaction-specific Apply work for declaration.
                                foreach (IHitBit affected in option.Reaction.GetListOfAffectedBits(
                                             hit, incomingTurn, incomingHits))
                                {
                                    changed.Add((affected,
                                        affected.GetReactionFor(AssignedCharacter)));
                                    affected.SetReaction(option.Reaction);
                                }

                                reactor.Consume(option.Cost);
                            }

                            foreach (SimpleAction action in incomingTurn)
                                result = GameState.FindNextGameState(result, action);
                        }
                        finally
                        {
                            for (int i = changed.Count - 1; i >= 0; i--)
                            {
                                (IHitBit hit, Reaction previous) = changed[i];
                                if (ReferenceEquals(
                                        hit.GetReactionFor(AssignedCharacter), previous))
                                    continue;
                                hit.RemoveReaction(AssignedCharacter);
                                if (previous != null) hit.SetReaction(previous);
                            }
                        }

                        int score = GameState.Evaluate(result, AssignedCharacter.TeamID);
                        List<Vector2Int> dodgePath = null;
                        DodgeReaction plannedDodge = plan.Select(choice =>
                                choice.Option.Reaction).OfType<DodgeReaction>()
                            .FirstOrDefault();
                        ActorSnapshot postAttack =
                            result.FindSnapshot(AssignedCharacter.DuelID.Value);
                        if (plannedDodge != null && postAttack.HP > 0 &&
                            BattleField.Instance != null)
                        {
                            Vector2Int origin = postAttack.Position;
                            Queue<Vector2Int> frontier = new Queue<Vector2Int>();
                            Dictionary<Vector2Int, Vector2Int> previous =
                                new Dictionary<Vector2Int, Vector2Int> { [origin] = origin };
                            Dictionary<Vector2Int, int> distance =
                                new Dictionary<Vector2Int, int> { [origin] = 0 };
                            frontier.Enqueue(origin);

                            while (frontier.Count > 0 && !budget.IsExpired)
                            {
                                Vector2Int current = frontier.Dequeue();
                                if (distance[current] >= plannedDodge.spacesLeft)
                                    continue;

                                foreach (Vector2Int direction in BattleField.AxialDirections)
                                {
                                    Vector2Int destination = current + direction;
                                    if (previous.ContainsKey(destination)) continue;
                                    Space space = BattleField.Instance.SpaceAt(destination);
                                    if (space == null ||
                                        (space.onThisSpace != null &&
                                         space.onThisSpace is not Actor) ||
                                        result.actorSnapshots.Any(actor =>
                                            actor.HP > 0 &&
                                            actor.DuelId != postAttack.DuelId &&
                                            actor.Position == destination))
                                        continue;

                                    previous[destination] = current;
                                    distance[destination] = distance[current] + 1;
                                    frontier.Enqueue(destination);

                                    postAttack.MoveTo(destination);
                                    int destinationScore;
                                    try
                                    {
                                        destinationScore = GameState.Evaluate(
                                            result, AssignedCharacter.TeamID);
                                    }
                                    finally
                                    {
                                        postAttack.MoveTo(origin);
                                    }
                                    if (destinationScore > score)
                                    {
                                        score = destinationScore;
                                        dodgePath = new List<Vector2Int> { destination };
                                        Vector2Int step = destination;
                                        while (step != origin)
                                        {
                                            step = previous[step];
                                            dodgePath.Add(step);
                                        }
                                        dodgePath.Reverse();
                                    }

                                    await budget.WaitForFrameBudgetAsync(cancellationToken);
                                    if (budget.IsExpired)
                                    {
                                        budget.WasCutOff = true;
                                        break;
                                    }
                                }
                            }
                        }

                        plansEvaluated++;
                        if (score > bestScore)
                        {
                            bestScore = score;
                            bestPlan = plan.ToArray();
                            bestDodgePath = dodgePath;
                        }
                    }

                    cancellationToken.ThrowIfCancellationRequested();
                    if (bestPlan != null)
                    {
                        List<string> declaredChoices = new List<string>();
                        foreach ((IHitBit hit, ReactionOption option) in bestPlan)
                        {
                            cancellationToken.ThrowIfCancellationRequested();
                            Reaction declared;
                            if (AssignedCharacter is Hero hero)
                                hero.DeclareReaction(hit, option.Reaction, out declared);
                            else
                                declared = AssignedCharacter.ghost.TryPerformReaction(
                                    option.Reaction, hit, incomingHits, incomingTurn);
                            if (declared == null) continue;
                            declaredChoices.Add(
                                $"hit {incomingHits.IndexOf(hit) + 1}: {declared.Name}");

                            if (declared is DodgeReaction dodge)
                            {
                                if (bestDodgePath == null) continue;
                                for (int i = 1; i < bestDodgePath.Count; i++)
                                    dodge.PathTo(bestDodgePath[i]);

                                if (dodge.DeclareMove())
                                {
                                    AssignedCharacter.ghost.MoveTo(dodge.Destination);
                                    declaredChoices[declaredChoices.Count - 1] +=
                                        $" to {dodge.Destination}";
                                }
                            }
                        }
                        if (declaredChoices.Count > 0)
                            selectedReaction = string.Join(", ", declaredChoices);
                    }
                }
            }

            cancellationToken.ThrowIfCancellationRequested();
            DuelManager.Instance.LockInReaction(AssignedCharacter);
            ThinkingLog.LogReactionPass(AssignedCharacter, plansEvaluated,
                selectedReaction, reactionBudget?.WasCutOff == true
                    ? $"Cut off — {MaxThinkingSeconds:0.#}s thinking limit"
                    : "Complete");
            logged = true;
        }
        catch (System.OperationCanceledException)
        {
            if (!logged)
                ThinkingLog.LogReactionPass(AssignedCharacter, plansEvaluated,
                    selectedReaction, "Cut off — cancelled by a newer request or disabled controller");
            // A newer request or this component being disabled superseded the plan.
        }
        catch (System.Exception exception)
        {
            if (!logged)
                ThinkingLog.LogReactionPass(AssignedCharacter, plansEvaluated,
                    selectedReaction, $"Cut off — error: {exception.GetType().Name}");
            Debug.LogException(exception, this);
        }
    }

    public void AddAction(SimpleAction simpleAction)
    {
        AssignedCharacter.DeclareAction(simpleAction);
    }
    public void EndTurn() {

    }

    public void AddReaction(Reaction reaction)
    {
        
    }
    public void SetCurrReactingTo(IHitBit hb)
    {
        
    }
    public void CommitReactions()
    {
        
    }

    public static void BuildSnapShot()
    {
        
    }

    private void OnDisable()
    {
        thinkingCancellation?.Cancel();
        thinkingCancellation?.Dispose();
        thinkingCancellation = null;
    }
}

public sealed class GameState
{
    public List<ActorSnapshot> actorSnapshots;
    public int? CheckpointId { get; internal set; }
    public int LastResolvedTurn { get; internal set; }
    public int RoundNumber { get; internal set; }
    public int? WinningTeam { get; internal set; }
    public int LastBuffApplicationOrder { get; internal set; }
    public IReadOnlyList<int> RoundActorOrder { get; internal set; } = Array.Empty<int>();
    public IReadOnlyList<int> RemainingTurnOrder { get; internal set; } = Array.Empty<int>();
    public IReadOnlyList<int> NextRoundOrder { get; internal set; } = Array.Empty<int>();

    public GameState()
    {
        actorSnapshots = new List<ActorSnapshot>();
    }

    private GameState(GameState source)
    {
        CheckpointId = source.CheckpointId;
        LastResolvedTurn = source.LastResolvedTurn;
        RoundNumber = source.RoundNumber;
        WinningTeam = source.WinningTeam;
        LastBuffApplicationOrder = source.LastBuffApplicationOrder;
        RoundActorOrder = source.RoundActorOrder;
        RemainingTurnOrder = source.RemainingTurnOrder;
        NextRoundOrder = source.NextRoundOrder;
        actorSnapshots = source.actorSnapshots
            .Select(snapshot => snapshot.Copy())
            .ToList();
    }

    public GameState Copy()
    {
        return new GameState(this);
    }

    public ActorSnapshot FindSnapshot(int duelId)
    {
        return actorSnapshots.FirstOrDefault(snapshot => snapshot.DuelId == duelId);
    }

    public static GameState GetCurrentGameState(Actor planningActor = null, int? checkpointId = null,
        int lastResolvedTurn = 0)
    {
        GameState gameState = new GameState { CheckpointId = checkpointId };
        DuelManager duel = DuelManager.Instance;
        IReadOnlyList<Actor> actors = duel?.TurnActors;
        if (actors == null) return gameState;

        if (checkpointId.HasValue)
        {
            Round round = duel.CurrentRound;
            gameState.LastResolvedTurn = lastResolvedTurn;
            gameState.RoundNumber = duel.RoundNumber;
            gameState.WinningTeam = duel.WinningTeam;
            gameState.LastBuffApplicationOrder = duel.LastBuffApplicationOrder;
            gameState.RoundActorOrder = Array.AsReadOnly(
                round.GetCharacters().Select(actor => actor.DuelID.Value).ToArray());
            gameState.RemainingTurnOrder = Array.AsReadOnly(round.asList().Cast<CharacterTurn>()
                .Select(turn => turn.character.DuelID.Value).ToArray());
            gameState.NextRoundOrder = Array.AsReadOnly(
                round.NextRoundInitalOrder().Select(actor => actor.DuelID.Value).ToArray());
        }

        // A checkpoint captures the live board even while a hero is planning.
        Actor actorWithPlanningState = checkpointId.HasValue
            ? null
            : planningActor ?? duel.CurrentActiveCharacter;
        foreach (Actor actor in actors)
        {
            if (actor != null)
            {
                var snapshot = new ActorSnapshot(actor, ReferenceEquals(actor, actorWithPlanningState));
                if (checkpointId.HasValue) snapshot.CaptureCheckpointState(actor);
                gameState.actorSnapshots.Add(snapshot);
            }
        }

        return gameState;
    }

    public static GameState FindNextGameState(GameState gms, SimpleAction simpleAction)
    {
        return FindNextGameState(gms, simpleAction, out _);
    }

    internal static GameState FindNextGameState(GameState gms, SimpleAction simpleAction,
        out int heuristicValue)
    {
        heuristicValue = 0;
        //create a gms copy and manipulate its actor snapshots based on the following
        //Iterate through all bits of the simple action
        //FindNextGameStateBit(copy)
        if (gms == null) return null;

        GameState copy = gms.Copy();
        if (simpleAction == null) return copy;

        ActorSnapshot actionUser = FindSnapshot(copy, simpleAction.ActionUser);
        if (actionUser == null || !actionUser.CanConsume(simpleAction))
        {
            return copy;
        }

        if (simpleAction is IAIHeuristicValue heuristic)
            heuristicValue = heuristic.GetEstimatedValue(copy, actionUser.DuelId);

        actionUser.Consume(simpleAction.Cost, (simpleAction as WeaponAction)?.Weapon);
        if (simpleAction is BagAction bagAction)
        {
            actionUser.RearrangeBag(bagAction.WeaponHands);
        }

        foreach (IActionBit bit in simpleAction.Bits)
        {
            copy = FindNextGameStateBit(copy, bit);
        }

        if (simpleAction is ISimulatedActionEffect effect)
            effect.ApplyToSimulation(copy, actionUser);

        return copy;
    }

    private static GameState FindNextGameStateBit(GameState gms, IActionBit bit)
    {
        //Manipulates the passed in gms and also returns it.
        //Casework bit by type
        //Move -> check if destination is occupied, if not move there.
        //SingleTargetHit -> IHitBit.GetHitDamage -> apply damage 
        //AOEhit -> same deal -> apply damage to all enemies threatened.
        if (gms == null || bit == null) return gms;

        switch (bit)
        {
            case MoveBit moveBit:
                ApplyMoveBit(gms, moveBit);
                break;
            case SingleTargetHit singleTargetHit:
                ApplySingleTargetHit(gms, singleTargetHit);
                break;
            case AOEHit areaHit:
                ApplyAreaHit(gms, areaHit);
                break;
        }

        return gms;
    }

    private static void ApplyMoveBit(GameState gameState, MoveBit moveBit)
    {
        if (moveBit.ActingEntity is not Actor actingActor) return;

        ActorSnapshot movingSnapshot = FindSnapshot(gameState, actingActor);
        if (movingSnapshot == null || movingSnapshot.HP <= 0) return;
        if (moveBit.Starting.HasValue && moveBit.Starting.Value != movingSnapshot.Position) return;

        bool destinationOccupied = gameState.actorSnapshots.Any(snapshot =>
            !ReferenceEquals(snapshot, movingSnapshot) &&
            snapshot.HP > 0 &&
            snapshot.Position == moveBit.destination);
        if (destinationOccupied) return;

        movingSnapshot.MoveTo(moveBit.destination);
    }

    private static void ApplySingleTargetHit(
        GameState gameState,
        SingleTargetHit hit)
    {
        if (hit.Target is not Actor targetActor) return;

        ActorSnapshot sourceSnapshot = FindSnapshot(gameState, hit.ActionUser);
        ActorSnapshot targetSnapshot = FindSnapshot(gameState, targetActor);
        if (sourceSnapshot == null || targetSnapshot == null || targetSnapshot.HP <= 0) return;
        if (!BattleField.InRange(hit.Range, sourceSnapshot.Position, targetSnapshot.Position)) return;

        HitInfo hitInfo = CreateSimulationHitInfo(
            hit,
            hit.GetReactionFor(targetActor));
        targetSnapshot.ApplyHit(
            HitDamageCalculator.Calculate(hitInfo, targetActor.BaseDamageNegation));
    }

    private static void ApplyAreaHit(GameState gameState, AOEHit hit)
    {
        ActorSnapshot sourceSnapshot = FindSnapshot(gameState, hit.ActionUser);
        if (sourceSnapshot == null) return;

        HashSet<Vector2Int> threatenedSpaces = new HashSet<Vector2Int>(hit.TargetSpaces);
        foreach (ActorSnapshot targetSnapshot in gameState.actorSnapshots)
        {
            if (targetSnapshot.HP <= 0 ||
                targetSnapshot.TeamId == sourceSnapshot.TeamId ||
                !threatenedSpaces.Contains(targetSnapshot.Position))
            {
                continue;
            }

            Actor targetActor = FindActor(targetSnapshot.DuelId);
            if (targetActor == null) continue;

            HitInfo hitInfo = CreateSimulationHitInfo(
                hit,
                hit.GetReactionFor(targetActor));
            targetSnapshot.ApplyHit(
                HitDamageCalculator.Calculate(hitInfo, targetActor.BaseDamageNegation));
        }
    }

    private static HitInfo CreateSimulationHitInfo(IHitBit hit, Reaction reaction)
    {
        float uniqueMultiplier = 1f;
        float damageBonus = 1f + hit.DamageBonus;

        foreach (Buff buff in hit.ActionUser.Buffs)
        {
            damageBonus += buff.getModifierOfType(BuffType.DamageBonus);
            if (buff.isType(BuffType.DamageMultiplier))
            {
                uniqueMultiplier *= buff.getModifierOfType(BuffType.DamageMultiplier);
            }
        }

        return new HitInfo
        {
            Source = hit.ActionUser,
            Reaction = reaction,
            DamageOrigin = hit.ActionUser.ObjectTransform.position,
            Damage = (int)(uniqueMultiplier * damageBonus * hit.Damage),
            TrueStrike = hit.TrueStrike,
            NegationPen = hit.NegationPen,
            DamageBonus = hit.DamageBonus,
            LifeSteal = hit.LifeSteal,
        };
    }

    private static ActorSnapshot FindSnapshot(GameState gameState, Actor actor)
    {
        if (actor == null || !actor.DuelID.HasValue) return null;
        int duelId = actor.DuelID.Value;
        return gameState.actorSnapshots.FirstOrDefault(snapshot => snapshot.DuelId == duelId);
    }

    private static Actor FindActor(int duelId)
    {
        IReadOnlyList<Actor> actors = DuelManager.Instance?.TurnActors;
        if (actors == null) return null;

        return actors.FirstOrDefault(actor =>
            actor != null && actor.DuelID.HasValue && actor.DuelID.Value == duelId);
    }

    public static int Evaluate(GameState gameState, int allyTeamId, float outgoingDamageWeight = 3f)
    {
        int evaluation = 0;

        foreach (ActorSnapshot snapshot in gameState.actorSnapshots)
        {
            if (snapshot == null) continue;

            if (snapshot.TeamId != allyTeamId && snapshot.HP <= 0)
            {
                evaluation += 250;
            }
            if (snapshot.TeamId != allyTeamId && snapshot.Poise <= 0)
            {
                evaluation += 100;
            }
            
            float hpValue = snapshot.HP * (
            snapshot.TeamId == allyTeamId ? 3f : outgoingDamageWeight);
            int actorValue = snapshot.HP * 3
                + EvaluateActionCount(snapshot.ActionCount)
                + snapshot.Stamina * 1
                + snapshot.Poise * 2
                + snapshot.BlockFocus * 50
                + snapshot.DodgeFocus * 100
                + snapshot.ParryFocus * 60;

            foreach (KeyValuePair<IWeapon, int> heldWeapon in snapshot.Hands)
            {
                IWeapon weapon = heldWeapon.Key;
                if (snapshot.HP <= 0 || weapon == null ||
                    heldWeapon.Value < weapon.RequiredHands)
                {
                    continue;
                }

                foreach (ActorSnapshot potentialTarget in gameState.actorSnapshots)
                {
                    if (potentialTarget == null || potentialTarget.HP <= 0 ||
                        potentialTarget.TeamId == snapshot.TeamId)
                    {
                        continue;
                    }

                    if (BattleField.InRange(
                            weapon.Range,
                            snapshot.Position,
                            potentialTarget.Position))
                    {
                        actorValue += 20;
                    }
                }
            }

            evaluation += snapshot.TeamId == allyTeamId ? actorValue : -actorValue;
        }

        return evaluation;
    }

    private static int EvaluateActionCount(int actionCount)
    {
        int result = actionCount * 25;
        if (actionCount >= 3) return result + 15;
        if (actionCount == 2) return result + 10;
        if (actionCount == 1) return result + 5;
        return 0;
    }
}


public sealed class ActorSnapshot
{
    private readonly WeaponAmmo ammo;
    private (System.Type Type, bool IsBeneficial)[] activeBuffs = Array.Empty<(System.Type, bool)>();
    internal int ActiveBuffCount => activeBuffs.Count(buff => buff.IsBeneficial);
    public int DuelId { get; }
    public int TeamId { get; }
    public Vector2Int Position { get; internal set; }

    public int HP { get; internal set; }
    public int Stamina { get; internal set; }
    public int Poise { get; internal set; }
    public int MaxPoise { get; }
    public bool IsStanceBroken { get; internal set; }
    public int ActionCount { get; internal set; }
    public int SavedActionCount { get; internal set; }
    public int BlockFocus { get; internal set; }
    public int DodgeFocus { get; internal set; }
    public int ParryFocus { get; internal set; }
    public bool Exhausted { get; internal set; }
    public bool RemovedFromPlay { get; internal set; }
    public IReadOnlyList<WeaponSlotSnapshot> WeaponSlots { get; internal set; } = Array.Empty<WeaponSlotSnapshot>();
    public IReadOnlyList<BuffSnapshot> Buffs { get; internal set; } = Array.Empty<BuffSnapshot>();

    public IReadOnlyList<IWeapon> Inventory { get; }
    public IReadOnlyDictionary<IWeapon, int> Hands { get; private set; }

    public ActorSnapshot(Actor actor)
        : this(actor, ReferenceEquals(actor, DuelManager.Instance?.CurrentActiveCharacter))
    {
    }

    public ActorSnapshot(Actor actor, bool usePlanningState)
    {
        DuelId = actor.DuelID ?? -1;
        TeamId = actor.TeamID;

        Ghost planningGhost = usePlanningState ? actor.ghost : null;

        Position = planningGhost?.BoardPosition ?? actor.BoardPosition;

        HP = actor.HP;
        Stamina = planningGhost?.STM ?? actor.STM;
        ActionCount = planningGhost?.ActionCount ?? actor.ActionCount;
        BlockFocus = planningGhost?.CurrentState.BlockFocus ?? actor.BlockFocus;
        DodgeFocus = planningGhost?.CurrentState.DodgeFocus ?? actor.DodgeFocus;
        ParryFocus = planningGhost?.CurrentState.ParryFocus ?? actor.ParryFocus;
        Poise = actor.Poise;
        MaxPoise = actor.MaxPoise;
        IsStanceBroken = actor.IsStanceBroken;
        activeBuffs = actor.Buffs.Select(buff => (buff.GetType(), buff.IsBuff)).ToArray();

        Inventory = actor.Inventory.ToArray();
        ammo = planningGhost?.CurrentState.Ammo is WeaponAmmo plannedAmmo
            ? new WeaponAmmo(plannedAmmo)
            : new WeaponAmmo(Inventory);
        Hands = new Dictionary<IWeapon, int>(
            planningGhost?.CurrentState.Hands ?? actor.Hands);
    }

    internal ActorSnapshot(int duelId, int teamId, int maxPoise)
    {
        DuelId = duelId;
        TeamId = teamId;
        MaxPoise = maxPoise;
        Inventory = Array.Empty<IWeapon>();
        Hands = new Dictionary<IWeapon, int>();
        ammo = new WeaponAmmo(Inventory);
    }

    internal void CaptureCheckpointState(Actor actor)
    {
        SavedActionCount = actor.SavedActionCount;
        Exhausted = actor.Exhausted;
        RemovedFromPlay = actor.IsActuallyDead;

        var slots = new List<WeaponSlotSnapshot>();
        for (int slot = 0; slot < Inventory.Count; slot++)
        {
            IWeapon weapon = Inventory[slot];
            if (weapon == null) continue;
            Hands.TryGetValue(weapon, out int hands);
            slots.Add(new WeaponSlotSnapshot(slot, hands, ammo.GetRemaining(weapon)));
        }

        WeaponSlots = slots.AsReadOnly();
        Buffs = Array.AsReadOnly(actor.Buffs.Select(buff => BuffRegistry.Capture(buff, Inventory)).ToArray());
    }

    private ActorSnapshot(ActorSnapshot source)
    {
        ammo = new WeaponAmmo(source.ammo);
        DuelId = source.DuelId;
        TeamId = source.TeamId;
        Position = source.Position;

        HP = source.HP;
        Stamina = source.Stamina;
        Poise = source.Poise;
        MaxPoise = source.MaxPoise;
        IsStanceBroken = source.IsStanceBroken;
        ActionCount = source.ActionCount;
        SavedActionCount = source.SavedActionCount;
        BlockFocus = source.BlockFocus;
        DodgeFocus = source.DodgeFocus;
        ParryFocus = source.ParryFocus;
        Exhausted = source.Exhausted;
        RemovedFromPlay = source.RemovedFromPlay;
        WeaponSlots = source.WeaponSlots;
        Buffs = source.Buffs;
        activeBuffs = source.activeBuffs;

        Inventory = source.Inventory.ToArray();
        Hands = source.Hands.ToDictionary(entry => entry.Key, entry => entry.Value);
    }

    internal bool HasBuff<TBuff>() where TBuff : Buff
    {
        return activeBuffs.Any(buff => buff.Type == typeof(TBuff));
    }

    internal void AddSimulatedBuff<TBuff>() where TBuff : Buff
    {
        if (!HasBuff<TBuff>())
            activeBuffs = activeBuffs.Append((typeof(TBuff), true)).ToArray();
    }

    internal void ApplyHit(HitDamageResult damage)
    {
        Poise = Mathf.Max(0, Poise - damage.PoiseDamage);
        if (Poise <= 0) IsStanceBroken = true;
        HP = Mathf.Max(0, HP - damage.HealthDamage);
    }

    public ActorSnapshot Copy()
    {
        return new ActorSnapshot(this);
    }

    public void MoveTo(Vector2Int destination)
    {
        Position = destination;
    }

    public bool CanConsume(SimpleAction action)
    {
        ResourceCost cost = action.Cost;
        return ActionCount >= cost.ActionCount
            && Stamina >= cost.Stamina
            && BlockFocus >= cost.BlockFocus
            && DodgeFocus >= cost.DodgeFocus
            && ParryFocus >= cost.ParryFocus
            && ammo.CanSpend((action as WeaponAction)?.Weapon, cost.Ammo);
    }

    public void Consume(ResourceCost cost, IWeapon weapon = null)
    {
        ammo.Spend(weapon, cost.Ammo);
        ActionCount -= cost.ActionCount;
        Stamina -= cost.Stamina;
        BlockFocus -= cost.BlockFocus;
        DodgeFocus -= cost.DodgeFocus;
        ParryFocus -= cost.ParryFocus;
    }

    public void RearrangeBag(IReadOnlyDictionary<IWeapon, int> weaponHands)
    {
        if (weaponHands == null) return;
        Hands = new Dictionary<IWeapon, int>(weaponHands);
    }
}
