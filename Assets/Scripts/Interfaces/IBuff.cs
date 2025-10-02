using UnityEngine;

public interface IBuff
{
    GameObject Icon { get; }
    BuffType buffType { get; }
    bool IsBuff { get; }
    void OnApply(ICharacter c);
    void OnTrigger();
    void Remove();
    float Modifier{ get; }
}

public enum BuffType
{
    DamagePercent,
    DamageMult,
    DamageNegation,
    MoveSpeedPercent,
    MoveSpeedInt,
    AttackRange,
    AttackActionReduction,
    Other,
}
