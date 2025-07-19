using System.Collections;
using System.Collections.Generic;
using UnityEngine;


public interface IAction
{
    string name { get; }
    string description { get; }
    int ActionCost { get; }
    int STMCost { get; }
    bool isAttack { get; }
    GameObject token { get; }
    List<IActionBit> bits { get; }
    IEnumerator ResolveCoroutine { get; }
    IAction Copy();
    // void Execute(ICharacter performer, IInteractable target);
}
