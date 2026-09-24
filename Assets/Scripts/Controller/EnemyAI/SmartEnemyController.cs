using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class SmartEnemyController : MonoBehaviour, Controller
{
    public Actor AssignedCharacter;
    
    public void InitializeController()
    {
        AssignedCharacter.OnTurnPrompt += BeginThinkingTurn;
        AssignedCharacter.OnReactionPrompt += (_) => BeginThinkingReaction();
    }

    public void BeginThinkingTurn()
    {
        StartCoroutine(ThinkingTurnCoroutine());
    }

    private async Task Think()
    {
        //
    }

    private List<SimpleAction> FindBestActionSequence()
    {
        List<SimpleAction> bestSequence = new List<SimpleAction>
        {
            new SaveAction(AssignedCharacter)
        };

        GameState currentState = GameState.GetCurrentGameState();
        int bestScore = GameState.Evaluate(currentState);
        ThinkingLogPass thinkingLog = ThinkingLog.BeginPass(
            AssignedCharacter,
            bestScore);

        foreach (SimpleAction candidate in GetEligibleCandidates())
        {
            GameState nextState = GameState.FindNextGameState(currentState, candidate);
            int candidateScore = GameState.Evaluate(nextState);
            thinkingLog.LogCandidate(candidate, candidateScore);
            if (candidateScore > bestScore)
            {
                bestScore = candidateScore;
                bestSequence = new List<SimpleAction> { candidate };
            }
        }

        thinkingLog.Complete(bestSequence[0], bestScore);
        return bestSequence;
    }
    private IEnumerator ThinkingTurnCoroutine()
    {
        Debug.Log("THINKING TURN");
        yield return new WaitForSeconds(1.5f);

        while (AssignedCharacter.DeclaredActions.Count < 2 && AssignedCharacter.ghost.ActionCount > 0)
        {
            List<SimpleAction> sequence = FindBestActionSequence();
            SimpleAction selectedAction = sequence.FirstOrDefault();
            if (selectedAction == null)
            {
                break;
            }

            int declaredCountBefore = AssignedCharacter.DeclaredActions.Count;
            AddAction(selectedAction);
            if (AssignedCharacter.DeclaredActions.Count == declaredCountBefore)
            {
                break;
            }

            if (selectedAction is EndsTurn) break;
            yield return null;
        }

        if (AssignedCharacter.DeclaredActions.Count < 1)
        {
            SaveAction save = AssignedCharacter.GetBasicAction(5) as SaveAction;
            if (save != null)
            {
                AddAction(save);
            }
        }

        AssignedCharacter.SendTurnToDM();
    }



    private IEnumerable<SimpleAction> GetAllCandidates()
    {
        ActionPlanningContext context =
            new ActionPlanningContext(AssignedCharacter);

        return AssignedCharacter
            .GetAvailableActions(context)
            .SelectMany(action =>
                ActionCandidateGenerator.Generate(action, context));
    }

    private IEnumerable<SimpleAction> GetEligibleCandidates()
    {
        ActionPlanningContext context =
            new ActionPlanningContext(AssignedCharacter);

        return GetAllCandidates()
            .Where(candidate => IsEligibleCandidate(candidate, context));
    }

    private bool IsEligibleCandidate(
        SimpleAction candidate,
        ActionPlanningContext context)
    {
        if (candidate == null || !candidate.isInputComplete ||
            AssignedCharacter.ghost == null ||
            !AssignedCharacter.ghost.CanConsume(candidate.Cost))
        {
            return false;
        }

        if (candidate is WeaponAction weaponAction &&
            (weaponAction.Weapon == null ||
             !AssignedCharacter.ghost.CurrentState.Hands.TryGetValue(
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
            movement.Destination == AssignedCharacter.ghost.BoardPosition)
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
        AssignedCharacter.EndReactionDeclaration();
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

    public static GameState GetCurrentGameState()
    {
        GameState gameState = new GameState();
        IReadOnlyList<Actor> actors = DuelManager.Instance?.TurnActors;
        if (actors == null) return gameState;

        foreach (Actor actor in actors)
        {
            if (actor != null)
            {
                gameState.actorSnapshots.Add(new ActorSnapshot(actor));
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

    public static int Evaluate(GameState gameState)
    {
        if (gameState == null || DuelManager.Instance?.CurrentActiveCharacter == null)
        {
            return 0;
        }

        int allyTeamId = DuelManager.Instance.CurrentActiveCharacter.TeamID;
        int evaluation = 0;

        foreach (ActorSnapshot snapshot in gameState.actorSnapshots)
        {
            if (snapshot == null) continue;

            int actorValue = snapshot.HP * 2
                + snapshot.ActionCount * 5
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

            evaluation += snapshot.TeamId == allyTeamId
                ? actorValue
                : -actorValue;
        }

        return evaluation;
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
    public IReadOnlyDictionary<IWeapon, int> Hands { get; }

    public ActorSnapshot(Actor actor)
    {
        DuelId = actor.DuelID ?? -1;
        TeamId = actor.TeamID;

        bool usePlanningState = ReferenceEquals(
            actor,
            DuelManager.Instance?.CurrentActiveCharacter);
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
}
