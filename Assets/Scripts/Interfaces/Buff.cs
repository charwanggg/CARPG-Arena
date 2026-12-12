using System;
using UnityEngine;


public abstract class Buff : IDuration
{
    GameObject Icon { get; }
    public string Name { get; protected set; } //If name is null, it will not display a popup.
    public BattleDuration Duration { get; protected set; } = BattleDuration.Permanent;
    internal int ApplicationOrder { get; set; }
    public Actor AfflictedCharacter {get; protected set; }
    public bool isRemoveable {get; protected set;} = true;
    public virtual bool IsUnique => false;
    public System.Action<Actor> OnApplied;
    public System.Action OnRemoved;
    public void TickDuration(DurationType clock)
    {
        Duration = Duration.Tick(clock);
    }

    internal void RestoreSnapshotMetadata(BattleDuration duration, int applicationOrder)
    {
        Duration = duration;
        ApplicationOrder = applicationOrder;
    }
    public virtual bool isType(BuffType t)
    {
        return false;
    }
    public virtual float getModifierOfType(BuffType t)
    {
        return 0f;
    }
    public virtual bool IsBuff => true;
    public virtual void OnApply(Actor c)
    {
        
    }
    public virtual void OnApplyGhost(Ghost g)
    {
        
    }
    public virtual void OnTrigger()
    {
        
    }
    public virtual void OnRemove()
    {
        
    }
}

public abstract class ActionAffectingBuff : Buff
{
    public abstract bool AffectsAction(SimpleAction a);
}

public abstract class ReactionActionCountAffectingBuff : Buff
{
    public abstract bool AffectsReaction(Reaction r);
}

public enum BuffType
{
    DamageBonus,
    DamageMultiplier,
    DamageNegation,
    HealingModifier,
    MoveSpeedPercent,
    MoveSpeedInt,
    AttackRange,
    ActionCountReduction,
    RangeInt,
    RangeSet,
    Immobilize,
    Ghost,
    Dazed,
    Other,
}

