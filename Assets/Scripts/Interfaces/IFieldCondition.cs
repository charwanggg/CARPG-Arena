using UnityEngine;

public interface IFieldCondition
{
    GameObject FieldConditionObject { get; }
    void HandleApply(Space on);
    void HandleEnter(IBoardEntity unit, Space from);
    void HandleExit(IBoardEntity unit, Space to);
    void HandleRemove();
}

