using System.Collections;
using System.Collections.Generic;
using UnityEngine;


public interface IAction : IHandlesInput, IResolvable
{
    string name { get; }
    string description { get; }
    int ActionCost { get; }
    int STMCost { get; }
    bool IsAttack { get; }
    GameObject Token { get; }
    List<IActionBit> bits { get; }
    IAction Copy();
    // void Execute(ICharacter performer, IInteractable target);
}

public interface IResolvable
{
    IEnumerator ResolveCoroutine { get; }
}
