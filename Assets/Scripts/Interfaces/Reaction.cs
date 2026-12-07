using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
public abstract class Reaction
{
    public string Name { get; protected set;}
    public virtual string Description => null;
    public string ResolutionInfo { get; protected set; }
    public Actor Reactor { get; protected set;}
    public int ActionCost { get; protected set; }
    public int FocusCost {get; protected set; } = 1;
    public int STMCost { get; protected set; } = 0;
    public float TrueMultiplier { get; protected set; } = 1f;
    public float BonusNegation { get; protected set; } = 0f;
    public int FlatReduction { get; protected set; } = 0;
    public FocusType ReactionType { get; protected set; }
    public abstract GameObject Token { get; }
    public int SelectedHitBitIndex { get; internal set; } = -1;
    public IWeapon SourceWeapon { get; internal set; }
    public int SourceActionIndex { get; internal set; } = -1;
    public List<IHitBit> AffectedHitBits = new List<IHitBit>();
    public abstract ReactionPayload? ToPayload();

    protected ReactionPayload? BuildPayload(byte[] data)
    {
        if (Reactor is not Hero hero || !hero.DuelID.HasValue || data == null ||
            hero.ToReact == null || SelectedHitBitIndex < 0 ||
            SelectedHitBitIndex >= hero.ToReact.Count)
            return null;

        int sourceIndex = -1;
        int actionIndex = 1; // Basic Dodge.
        if (SourceWeapon == null)
        {
            if (this is not DodgeReaction) return null;
        }
        else
        {
            if (hero.Inventory == null) return null;
            sourceIndex = Array.FindIndex(hero.Inventory,
                weapon => ReferenceEquals(weapon, SourceWeapon));
            actionIndex = SourceActionIndex;
            if (sourceIndex < 0 || actionIndex < 0 ||
                (actionIndex > 2 && actionIndex - 3 >= SourceWeapon.ReactionSkillObjs.Count))
                return null;
        }

        return new ReactionPayload
        {
            actorDuelID = hero.DuelID.Value,
            sourceIndex = sourceIndex,
            actionIndex = actionIndex,
            hitbitIndex = SelectedHitBitIndex,
            data = data
        };
    }

    protected ReactionPayload? BuildMovementPayload(IReactionMovementChoice move)
    {
        var path = move.path;
        if (path == null || path.Count < 1) return null;
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        writer.Write(path.Count);
        foreach (Vector2Int tile in path)
        {
            writer.Write(tile.x);
            writer.Write(tile.y);
        }
        writer.Flush();
        return BuildPayload(stream.ToArray());
    }

    public abstract List<IHitBit> GetListOfAffectedBits(IHitBit currHB, List<SimpleAction> actions, List<IHitBit> bits);
    public virtual void ApplyReactionToHits(IHitBit currHB, List<SimpleAction> actions, List<IHitBit> bits)
    {
        currHB.SetReaction(this);
        AffectedHitBits.Add(currHB);

    }
    public void CancelReaction()
    {
        Debug.Log("Cancel Reaction called " + AffectedHitBits.Count);
        foreach (IHitBit hb in AffectedHitBits)
        {
            hb.RemoveReaction(Reactor);
            Debug.Log("Removing reaction " + Name + " from hitbit");
        }
    }
    public abstract IEnumerator ReactionResolveCoroutine { get; }
}

public interface IReactionMovementChoice : Movement
{
    Vector2Int PathTo(Vector2Int destination);
    bool DeclareMove();
}

public readonly struct ReactionResources
{
    public int ActionCount { get; }
    public int Stamina { get; }
    public int BlockFocus { get; }
    public int DodgeFocus { get; }
    public int ParryFocus { get; }

    public ReactionResources(int actionCount, int stamina, int blockFocus,
        int dodgeFocus, int parryFocus)
    {
        ActionCount = actionCount;
        Stamina = stamina;
        BlockFocus = blockFocus;
        DodgeFocus = dodgeFocus;
        ParryFocus = parryFocus;
    }

    public static ReactionResources FromActor(Actor actor) => new ReactionResources(
        actor.ActionCount, actor.STM, actor.BlockFocus, actor.DodgeFocus,
        actor.ParryFocus);

    public static ReactionResources FromGhost(Ghost ghost) => new ReactionResources(
        ghost.ActionCount, ghost.STM, ghost.CurrentState.BlockFocus,
        ghost.CurrentState.DodgeFocus, ghost.CurrentState.ParryFocus);

    public static ReactionResources FromSnapshot(ActorSnapshot snapshot) =>
        new ReactionResources(snapshot.ActionCount, snapshot.Stamina,
            snapshot.BlockFocus, snapshot.DodgeFocus, snapshot.ParryFocus);

    public bool CanConsume(ResourceCost cost) =>
        ActionCount >= cost.ActionCount && Stamina >= cost.Stamina &&
        BlockFocus >= cost.BlockFocus && DodgeFocus >= cost.DodgeFocus &&
        ParryFocus >= cost.ParryFocus;

    public ReactionResources AfterSpending(ResourceCost cost) =>
        new ReactionResources(ActionCount - cost.ActionCount,
            Stamina - cost.Stamina, BlockFocus - cost.BlockFocus,
            DodgeFocus - cost.DodgeFocus, ParryFocus - cost.ParryFocus);
}

public readonly struct ReactionOption
{
    public Reaction Reaction { get; }
    public ResourceCost Cost { get; }
    public IReadOnlyList<ReactionActionCountAffectingBuff> BuffsToTrigger { get; }

    public ReactionOption(Reaction reaction, ResourceCost cost,
        IReadOnlyList<ReactionActionCountAffectingBuff> buffsToTrigger)
    {
        Reaction = reaction;
        Cost = cost;
        BuffsToTrigger = buffsToTrigger;
    }
}

public static class ReactionPlanning
{
    // Matches the live turn-lock reaction prompt, preserving hit order for each actor.
    // Projected positions are optional so search branches can find AOE defenders
    // after movement without changing the live board.
    public static Dictionary<Actor, List<IHitBit>> CollectIncomingHits(
        IReadOnlyList<SimpleAction> actions, Actor attacker,
        IReadOnlyList<Actor> actors, GameState projectedPositions = null)
    {
        Dictionary<Actor, List<IHitBit>> incoming =
            new Dictionary<Actor, List<IHitBit>>();
        if (actions == null || attacker == null || actors == null) return incoming;

        foreach (SimpleAction action in actions)
        {
            if (action == null) continue;
            foreach (IActionBit bit in action.Bits)
            {
                if (bit is SingleTargetHit singleHit &&
                    singleHit.Target is Actor target)
                {
                    AddHit(incoming, target, singleHit);
                }
                else if (bit is AOEHit areaHit)
                {
                    if (projectedPositions == null)
                    {
                        List<ITargetable> threatened = areaHit.GetAllThreatenedTargets();
                        foreach (Actor actor in actors)
                        {
                            if (actor == null || actor.TeamID == attacker.TeamID ||
                                !threatened.Contains(actor)) continue;
                            AddHit(incoming, actor, areaHit);
                        }
                    }
                    else
                    {
                        foreach (Actor actor in actors)
                        {
                            if (actor == null || actor.TeamID == attacker.TeamID ||
                                !actor.DuelID.HasValue) continue;
                            ActorSnapshot snapshot =
                                projectedPositions.FindSnapshot(actor.DuelID.Value);
                            if (snapshot != null &&
                                areaHit.TargetSpaces.Contains(snapshot.Position))
                            {
                                AddHit(incoming, actor, areaHit);
                            }
                        }
                    }
                }
            }
        }

        incoming.Remove(attacker);
        foreach (Actor actor in incoming.Keys.ToArray())
        {
            if (!actor.canReact || actor.Exhausted || actor.IsDead)
                incoming.Remove(actor);
        }
        return incoming;
    }

    private static void AddHit(Dictionary<Actor, List<IHitBit>> incoming,
        Actor actor, IHitBit hit)
    {
        if (!incoming.TryGetValue(actor, out List<IHitBit> hits))
        {
            hits = new List<IHitBit>();
            incoming.Add(actor, hits);
        }
        hits.Add(hit);
    }

    // Null Reaction means the defender elects to do nothing on this hit.
    public static IEnumerable<ReactionOption> GetReactionOptions(
        Actor defender, int hitIndex, List<IHitBit> incomingHits,
        List<SimpleAction> incomingTurn, ReactionResources resources,
        IReadOnlyList<Buff> buffs)
    {
        if (incomingHits == null || incomingTurn == null ||
            hitIndex < 0 || hitIndex >= incomingHits.Count) yield break;

        yield return new ReactionOption(null, default,
            Array.Empty<ReactionActionCountAffectingBuff>());

        IHitBit hit = incomingHits[hitIndex];
        if (hit == null) yield break;

        ReactionPlanningContext context = new ReactionPlanningContext(
            defender, incomingHits, incomingTurn);
        foreach (Reaction reaction in defender.GetAvailableReactions(context))
        {
            if (reaction == null ||
                (reaction.ReactionType == FocusType.Dodge && hitIndex != 0))
                continue;

            if (TryGetOption(reaction, hit, incomingHits, incomingTurn,
                    resources, buffs, out ReactionOption option))
            {
                yield return option;
            }
        }
    }

    // Each result is one complete plan for a single defender. Hits absent from
    // the result receive no reaction (or are covered by an earlier reaction).
    // No reactions are attached to hit bits while enumerating.
    public static IEnumerable<IReadOnlyList<(IHitBit Hit, ReactionOption Option)>>
        EnumerateReactions(Actor defender, List<IHitBit> incomingHits,
            List<SimpleAction> incomingTurn, ReactionResources resources,
            IReadOnlyList<Buff> buffs)
    {
        if (incomingHits == null || incomingTurn == null)
            yield break;

        foreach (IReadOnlyList<(IHitBit Hit, ReactionOption Option)> plan in
                 EnumerateReactionsAt(defender, incomingHits, incomingTurn,
                     resources, buffs, 0, new bool[incomingHits.Count],
                     new List<(IHitBit Hit, ReactionOption Option)>()))
        {
            yield return plan;
        }
    }


    //Recursively enumerates all possible reaction plans.
    private static IEnumerable<IReadOnlyList<(IHitBit Hit, ReactionOption Option)>> EnumerateReactionsAt(
        Actor defender, List<IHitBit> incomingHits,
            List<SimpleAction> incomingTurn, ReactionResources resources,
            IReadOnlyList<Buff> buffs, int hitIndex, bool[] covered,
            List<(IHitBit Hit, ReactionOption Option)> selected)
    {
        while (hitIndex < incomingHits.Count && covered[hitIndex]) hitIndex++;
        if (hitIndex == incomingHits.Count)
        {
            yield return selected.ToArray();
            yield break;
        }

        foreach (ReactionOption option in GetReactionOptions(defender, hitIndex,
                     incomingHits, incomingTurn, resources, buffs))
        {
            if (option.Reaction == null)
            {
                foreach (IReadOnlyList<(IHitBit Hit, ReactionOption Option)> plan in
                         EnumerateReactionsAt(defender, incomingHits, incomingTurn,
                             resources, buffs, hitIndex + 1, covered, selected))
                    yield return plan;
                continue;
            }

            List<IHitBit> affected = option.Reaction.GetListOfAffectedBits(
                incomingHits[hitIndex], incomingTurn, incomingHits);
            bool[] nextCovered = (bool[])covered.Clone();
            bool overlaps = false;
            foreach (IHitBit hit in affected)
            {
                int affectedIndex = incomingHits.IndexOf(hit);
                if (affectedIndex < hitIndex || covered[affectedIndex])
                {
                    overlaps = true;
                    break;
                }
                nextCovered[affectedIndex] = true;
            }
            if (overlaps) continue;

            List<(IHitBit Hit, ReactionOption Option)> nextSelected =
                new List<(IHitBit Hit, ReactionOption Option)>(selected)
                {
                    (incomingHits[hitIndex], option)
                };
            foreach (IReadOnlyList<(IHitBit Hit, ReactionOption Option)> plan in
                     EnumerateReactionsAt(defender, incomingHits, incomingTurn,
                         resources.AfterSpending(option.Cost), buffs,
                         hitIndex + 1, nextCovered, nextSelected))
                yield return plan;
        }
    }

    // Shared with Ghost.TryPerformReaction, so prediction and live declaration
    // use the same effective costs and eligibility rules.
    public static bool TryGetOption(Reaction reaction, IHitBit hit,
        List<IHitBit> incomingHits, List<SimpleAction> incomingTurn,
        ReactionResources resources, IReadOnlyList<Buff> buffs,
        out ReactionOption option)
    {
        option = default;
        if (reaction == null || hit == null || incomingHits == null ||
            incomingTurn == null) return false;

        int actionCost = reaction.ActionCost;
        int focusCost = reaction.FocusCost;
        List<ReactionActionCountAffectingBuff> buffsToTrigger =
            new List<ReactionActionCountAffectingBuff>();
        bool dazed = false;

        if (buffs != null)
        {
            for (int i = buffs.Count - 1; i >= 0; i--)
            {
                Buff buff = buffs[i];
                if (buff is ReactionActionCountAffectingBuff costBuff &&
                    costBuff.AffectsReaction(reaction))
                {
                    actionCost = Mathf.Max(0, reaction.ActionCost -
                        (int)buff.getModifierOfType(BuffType.ActionCountReduction));
                    buffsToTrigger.Add(costBuff);
                }
                if (buff.isType(BuffType.Dazed) && !dazed)
                {
                    dazed = true;
                    focusCost++;
                }
            }
        }

        List<IHitBit> affectedHits = reaction.GetListOfAffectedBits(
            hit, incomingTurn, incomingHits);
        if (affectedHits == null || affectedHits.Count == 0) return false;
        foreach (IHitBit affectedHit in affectedHits)
        {
            if (affectedHit.IsDeft) focusCost++;
        }
        focusCost = Mathf.Min(3, focusCost);

        
        ResourceCost cost = new ResourceCost(
            ac: actionCost,
            stm: reaction.STMCost,
            bf: reaction.ReactionType == FocusType.Block ? focusCost : 0,
            df: reaction.ReactionType == FocusType.Dodge ? focusCost : 0,
            pf: reaction.ReactionType == FocusType.Parry ? focusCost : 0);
        if (!resources.CanConsume(cost)) return false;

        option = new ReactionOption(reaction, cost, buffsToTrigger);
        return true;
    }
}

