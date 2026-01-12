using UnityEngine;

public interface IFieldCondition
{
    GameObject FieldConditionObject { get; }
    void HandleApply(Space on);
    void HandleEnter(IUnit unit, Space from);
    void HandleExit(IUnit unit, Space to);
    void HandleRemove();
}

