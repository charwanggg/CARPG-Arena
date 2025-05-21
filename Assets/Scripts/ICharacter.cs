using System.Collections.Generic;
using UnityEngine;


public interface ICharacter
{
    int Health { get; set; }
    int MaxHealth { get; }
    int STM { get; set; }
    int MaxSTM { get; }
    int Position { get; set; }
    Vector3 WorldPosition { get; set; }
    IEnumerable<IAction> GetAvailableActions();
    bool Move(int movement);
    void Declare(IAction action);
    void StartTurn();
    void EndTurn();
    void ResetActionCount();
    event System.Action<int, int, int> OnHealthChanged; // (current, max)
    event System.Action OnTurnEnded;
}