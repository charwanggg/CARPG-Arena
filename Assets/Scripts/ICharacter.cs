using System.Collections.Generic;
using UnityEngine;


public interface ICharacter
{
    int? DuelID { get; }
    int Health { get; }
    int MaxHealth { get; }
    int STM { get; }
    int MaxSTM { get; }
    int Poise { get; }
    int MaxPoise { get; }
    int Position { get; set; }
    string name { get; set; }
    Vector3 WorldPosition { get; set; }
    IEnumerable<IAction> GetAvailableActions();
    bool Move(int movement);
    //IAction DeclareAction(IAction action);
    void TakeDamage(int damage);
    void ResetActionCount();
    void StartTurn();
    void EndTurn();
    void StartRound(int roundNum);
    void EndRound(int roundNum);
    void AssignDuelID(int id);
    event System.Action<int, int, int> OnHealthChanged; // (current, prev, max)
    event System.Action<int> OnSTMChanged;
    event System.Action<int> OnPoiseChanged;
    event System.Action<int> OnRoundStart;
    event System.Action<int> OnRoundEnd;
    event System.Action OnTurnEnd;
    event System.Action OnTurnStart;
    event System.Action<List<IAction>>  OnDeclareTurn;
    event System.Action<List<IReaction>> OnDeclareReaction;
}