using System.Collections.Generic;
using UnityEngine;


public interface IAction
{
    int ActionCost { get; }
    int STMCost { get; }
    bool isAttack { get; }
    Vector3 WorldPosition { get; set; }
    void Execute(ICharacter performer, IInteractable target);
}
