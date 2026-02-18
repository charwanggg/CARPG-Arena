 using UnityEngine;

public interface IBuff
{
    GameObject Icon { get; }
    //BuffType buffType { get; }
    bool isType(BuffType t);
    float getModifierOfType(BuffType t);
    bool IsBuff { get; }
    void OnApply(ICharacter c);
    void OnTrigger();
    void OnRemove();
    // float Modifier{ get; }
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
    AttackActionReduction,
    Immobilize,
    Ghost,
    Other,
}
