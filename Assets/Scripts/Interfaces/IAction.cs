using System.Collections;
using System.Collections.Generic;
using UnityEngine;


public interface IAction : IHandlesInput
{
    string name { get; }
    string description { get; }
    int ActionCost { get; }
    int STMCost { get; }
    bool IsAttack { get; }
    GameObject Token { get; }
    List<IActionBit> bits { get; }
    IEnumerator ResolveCoroutine { get; }
    IAction Copy();
    // void Execute(ICharacter performer, IInteractable target);
}
