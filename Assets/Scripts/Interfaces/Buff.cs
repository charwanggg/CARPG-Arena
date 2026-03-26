 using UnityEngine;

public abstract class Buff
{
    GameObject Icon { get; }
    public virtual bool isRemoveable => true;
    public virtual bool isType(BuffType t)
    {
        return false;
    }
    public virtual float getModifierOfType(BuffType t)
    {
        return 0f;
    }
    public virtual bool IsBuff => true;
    public virtual void OnApply(ICharacter c)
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

public abstract class ActionCountReductionBuff : Buff
{
    public abstract bool AffectsAction(IAction a);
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
