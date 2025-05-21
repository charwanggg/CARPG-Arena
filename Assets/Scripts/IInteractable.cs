using System.Collections.Generic;
using UnityEngine;


public interface IInteractable
{
    int ActionCount { get; }
    bool isAttack { get; }
    Vector3 WorldPosition { get; set; }
    IEnumerable<IAction> GetAvailableActions();
    bool Move(int movement);
    void StartTurn();
    void EndTurn();
    void ResetActionCount();
    event System.Action<int, int> OnHealthChanged; // (current, max)
    event System.Action OnTurnEnded;
}
