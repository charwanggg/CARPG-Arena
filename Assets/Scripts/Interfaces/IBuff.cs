using UnityEngine;

public interface IBuff
{
    GameObject Icon { get; }
    BuffType buffType { get; }
    bool IsBuff { get; }
    void Apply(ICharacter c);
    void Trigger();
    void Remove();
}

public enum BuffType
{
    DamagePercent,
    DamageMult,
    DamageNegation,
    MoveSpeedPercent,
    MoveSpeedInt,
    AttackRange,
    Other,
}
