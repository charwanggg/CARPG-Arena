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

public class SmartEnemyController : MonoBehaviour, Controller
{
    public Actor AssignedCharacter;

    [Header("Search")]
    private int maxSearchDepth = 2;
    private int maxSearchNodes = 500000;
    [SerializeField, Min(0.1f)] private float searchMillisecondsPerFrame = 8f;
    private float initialThinkingDelaySeconds = 1.5f;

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
        try
        {
            Debug.Log("THINKING TURN");

            int delayMilliseconds = Mathf.RoundToInt(
                initialThinkingDelaySeconds * 1000f);
            if (delayMilliseconds > 0)
            {
                await Task.Delay(delayMilliseconds, cancellationToken);
            }

            SearchPlan plan =
                await FindBestActionSequenceAsync(cancellationToken);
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
                plan.NodesSearched);
            AssignedCharacter.SendTurnToDM();
        }
        catch (System.OperationCanceledException)
        {
            // A newer turn request or this component being disabled superseded
            // the current search.
        }
        catch (System.Exception exception)
        {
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

        public SearchResult(int score, IReadOnlyList<SimpleAction> actions, int branchesSearched)
        {
            Score = score;
            Actions = actions;
            BranchesSearched = branchesSearched;
        }
    }

    private readonly struct SearchPlan
    {
        public IReadOnlyList<SimpleAction> Actions { get; }
        public ThinkingLogPass ThinkingLog { get; }
        public int Score { get; }
        public int NodesSearched { get; }

        public SearchPlan(SearchResult result, ThinkingLogPass thinkingLog, int nodesSearched)
        {
            Actions = result.Actions;
            ThinkingLog = thinkingLog;
            Score = result.Score;
            NodesSearched = nodesSearched;
        }
    }

    private sealed class SearchBudget
    {
        public int RemainingNodes { get; set; }
        public int NodesSearched { get; set; }
        private readonly double millisecondsPerFrame;
        private readonly System.Diagnostics.Stopwatch frameStopwatch;

        public SearchBudget(int maxNodes, float millisecondsPerFrame)
        {
            RemainingNodes = maxNodes;
            this.millisecondsPerFrame = System.Math.Max(
                0.1,
                millisecondsPerFrame);
            frameStopwatch = System.Diagnostics.Stopwatch.StartNew();
        }

        public async Task WaitForFrameBudgetAsync(
            CancellationToken cancellationToken)
        {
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
        ActionPlanningContext root =
            ActionPlanningContext.CreateSearchRoot(AssignedCharacter);

        int baselineScore = GameState.Evaluate(
            root.State,
            AssignedCharacter.TeamID);
        ThinkingLogPass thinkingLog = ThinkingLog.BeginPass(
            AssignedCharacter,
            baselineScore);

        SearchBudget budget = new SearchBudget(
            maxSearchNodes,
            searchMillisecondsPerFrame);

        SearchResult result = await SearchAsync(
            root,
            budget,
            cancellationToken,
            thinkingLog,
            0);

        return new SearchPlan(result, thinkingLog, budget.NodesSearched);
    }

    private async Task<SearchResult> SearchAsync(
        ActionPlanningContext context,
        SearchBudget budget,
        CancellationToken cancellationToken,
        ThinkingLogPass thinkingLog = null,
        int depth = 0)
    {
        cancellationToken.ThrowIfCancellationRequested();
        await budget.WaitForFrameBudgetAsync(cancellationToken);

        budget.NodesSearched++;
        int currentScore = GameState.Evaluate(
            context.State,
            AssignedCharacter.TeamID);

        // Stopping now must always be an option.
        SearchResult best = new SearchResult(
            currentScore,
            System.Array.Empty<SimpleAction>(),
            0);

        if (depth >= maxSearchDepth || budget.RemainingNodes <= 0)
        {
            return best;
        }

        budget.RemainingNodes--;

        if (context.ActionCount <= 0 || LastActionEndsTurn(context))
        {
            return best;
        }

        // Keep this lazy. Materializing the sequence here can run every path
        // search and targeting calculation in one uninterrupted frame.
        int branchesSearched = 0;
        foreach (SimpleAction candidate in GetEligibleCandidates(context))
        {
            if (budget.RemainingNodes <= 0) break;
            cancellationToken.ThrowIfCancellationRequested();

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
                depth: depth + 1);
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

            best = new SearchResult(continuation.Score, sequence, 0);
        }

        return new SearchResult(best.Score, best.Actions, branchesSearched);
    }

    private static bool LastActionEndsTurn(ActionPlanningContext context)
    {
        return context.DeclaredActions.Count > 0 &&
            context.DeclaredActions[context.DeclaredActions.Count - 1]
                is EndsTurn;
    }
    private IEnumerable<SimpleAction> GetAllCandidates(ActionPlanningContext context)
    {
        return AssignedCharacter
            .GetAvailableActions(context)
            .SelectMany(action =>
                ActionCandidateGenerator.Generate(action, context));
    }

    private IEnumerable<SimpleAction> GetEligibleCandidates(ActionPlanningContext context)
    {
        return GetAllCandidates(context)
            .Where(candidate => IsEligibleCandidate(candidate, context));
    }

    private bool IsEligibleCandidate(
        SimpleAction candidate,
        ActionPlanningContext context)
    {
        if (candidate == null || !candidate.isInputComplete ||
            !context.CanConsume(candidate.Cost))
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
        StartCoroutine(ThinkingReactionsCoroutine());
    }

    private IEnumerator ThinkingReactionsCoroutine()
    {
        Debug.Log("THINKING REACTION");
        yield return new WaitForSeconds(0.5f);

        if (AssignedCharacter.ToReact != null && AssignedCharacter.ToReactTurn != null)
        {
            List<IHitBit> incomingHits = AssignedCharacter.ToReact.ToList();
            List<SimpleAction> incomingTurn = AssignedCharacter.ToReactTurn.ToList();

            if (incomingHits.Count >= 4 && AssignedCharacter.DodgeFocus > 0)
            {
                DodgeReaction dodge = new DodgeReaction(AssignedCharacter);
                Reaction declaredDodge = AssignedCharacter.ghost.TryPerformReaction(
                    dodge,
                    incomingHits[0],
                    incomingHits,
                    incomingTurn);

                if (declaredDodge is DodgeReaction successfulDodge)
                {
                    Actor closestEnemy = AssignedCharacter.ClosestEnemy();
                    if (closestEnemy != null)
                    {
                        List<Vector2Int> path = BattleField.Instance.FindPath(
                            AssignedCharacter.ghost.BoardPosition,
                            closestEnemy.BoardPosition,
                            true);

                        for (int i = 1; i < path.Count; i++)
                        {
                            successfulDodge.PathTo(path[i]);
                        }

                        if (successfulDodge.DeclareMove())
                        {
                            AssignedCharacter.ghost.MoveTo(successfulDodge.Destination);
                        }
                    }
                }
            }
            else
            {
                IWeapon weapon = AssignedCharacter.Hands.Keys.FirstOrDefault();
                if (weapon != null)
                {
                    foreach (IHitBit hit in incomingHits)
                    {
                        int choice = Random.Range(0, 3);
                        Reaction reaction = choice switch
                        {
                            0 => weapon.GetReaction(0),
                            1 => weapon.GetReaction(2),
                            _ => null,
                        };

                        if (reaction != null)
                        {
                            AssignedCharacter.ghost.TryPerformReaction(
                                reaction,
                                hit,
                                incomingHits,
                                incomingTurn);
                        }
                    }
                }
            }
        }

        DuelManager.Instance.LockInReaction(AssignedCharacter);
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

    public GameState()
    {
        actorSnapshots = new List<ActorSnapshot>();
    }

    private GameState(GameState source)
    {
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

    public static GameState GetCurrentGameState(Actor planningActor = null)
    {
        GameState gameState = new GameState();
        IReadOnlyList<Actor> actors = DuelManager.Instance?.TurnActors;
        if (actors == null) return gameState;

        foreach (Actor actor in actors)
        {
            if (actor != null)
            {
                gameState.actorSnapshots.Add(planningActor == null
                    ? new ActorSnapshot(actor)
                    : new ActorSnapshot(actor, ReferenceEquals(actor, planningActor)));
            }
        }

        return gameState;
    }

    public static GameState FindNextGameState(GameState gms, SimpleAction simpleAction)
    {
        //create a gms copy and manipulate its actor snapshots based on the following
        //Iterate through all bits of the simple action
        //FindNextGameStateBit(copy)
        if (gms == null) return null;

        GameState copy = gms.Copy();
        if (simpleAction == null) return copy;

        ActorSnapshot actionUser = FindSnapshot(copy, simpleAction.ActionUser);
        if (actionUser == null || !actionUser.CanConsume(simpleAction.Cost))
        {
            return copy;
        }

        actionUser.Consume(simpleAction.Cost);
        if (simpleAction is BagAction bagAction)
        {
            actionUser.RearrangeBag(bagAction.WeaponHands);
        }

        foreach (IActionBit bit in simpleAction.Bits)
        {
            copy = FindNextGameStateBit(copy, bit);
        }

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
        targetSnapshot.ApplyDamage(IHitBit.GetHitDamageOnActor(hitInfo, targetActor));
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
            targetSnapshot.ApplyDamage(IHitBit.GetHitDamageOnActor(hitInfo, targetActor));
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

    public static int Evaluate(GameState gameState, int allyTeamId)
    {
        int evaluation = 0;

        foreach (ActorSnapshot snapshot in gameState.actorSnapshots)
        {
            if (snapshot == null) continue;

            if (snapshot.TeamId != allyTeamId && snapshot.HP <= 0)
            {
                evaluation += 100;
            }

            int actorValue = snapshot.HP * 3
                + EvaluateActionCount(snapshot.ActionCount)
                + snapshot.Stamina * 0
                + snapshot.BlockFocus * 25
                + snapshot.DodgeFocus * 50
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
        int result = actionCount * 5;
        if (actionCount >= 3) return result + 15;
        if (actionCount == 2) return result + 10;
        if (actionCount == 1) return result + 5;
        return 0;
    }
}


public sealed class ActorSnapshot
{
    public int DuelId { get; }
    public int TeamId { get; }
    public Vector2Int Position { get; private set;}

    public int HP { get; private set; }
    public int Stamina { get; private set; }
    public int ActionCount { get; private set; }
    public int BlockFocus { get; private set; }
    public int DodgeFocus { get; private set; }
    public int ParryFocus { get; private set; }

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

        Inventory = actor.Inventory.ToArray();
        Hands = new Dictionary<IWeapon, int>(
            planningGhost?.CurrentState.Hands ?? actor.Hands);
    }

    private ActorSnapshot(ActorSnapshot source)
    {
        DuelId = source.DuelId;
        TeamId = source.TeamId;
        Position = source.Position;

        HP = source.HP;
        Stamina = source.Stamina;
        ActionCount = source.ActionCount;
        BlockFocus = source.BlockFocus;
        DodgeFocus = source.DodgeFocus;
        ParryFocus = source.ParryFocus;

        Inventory = source.Inventory.ToArray();
        Hands = source.Hands.ToDictionary(entry => entry.Key, entry => entry.Value);
    }

    internal void ApplyDamage(int damage)
    {
        HP = Mathf.Max(0, HP - damage);
    }

    public ActorSnapshot Copy()
    {
        return new ActorSnapshot(this);
    }

    public void MoveTo(Vector2Int destination)
    {
        Position = destination;
    }

    public bool CanConsume(ResourceCost cost)
    {
        return ActionCount >= cost.ActionCount
            && Stamina >= cost.Stamina
            && BlockFocus >= cost.BlockFocus
            && DodgeFocus >= cost.DodgeFocus
            && ParryFocus >= cost.ParryFocus;
    }

    public void Consume(ResourceCost cost)
    {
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
