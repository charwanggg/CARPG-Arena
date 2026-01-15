using System.Collections.Generic;
using UnityEngine;


public interface ICharacter : IBoardEntity
{
    int? DuelID { get; }
    int HP { get; }
    int MaxHealth { get; }
    int STM { get; }
    int MaxSTM { get; }
    int Poise { get; }
    int MaxPoise { get; }
    int Position { get; set; }
    string Name { get; set; }
    int TeamID { get; }
    IReadOnlyList<IBuff> Buffs { get; }
    void ReceiveBuff(IBuff b);
    void RemoveBuff(IBuff b);
    Transform ObjectTransform { get; }
    bool canReact { get; }
    CharacterAnimator CharAnimator { get; }
    IEnumerable<IAction> GetAvailableActions();
    void ReceiveHealing(int healAmount);
    void RestorePoise(int p);
    int TakeDamage(int damage);
    int TakeDamage(int damage, float negationPenetration);
    int TakeDamageMitigated(int damage);
    int TakePoiseDamage(int poiseDamage);
    int TakeTrueDamage(int damage);
    int ConsumeSTM(int amount);
    void ResetActionCount();
    void SaveActionCount();
    void StartTurn();
    void EndTurn();
    void StartRound(int roundNum);
    void EndRound(int roundNum);
    void AssignDuelID(int id);
    void PromptTurn();
    void PromptReaction(List<HitBit> toR, List<IAction> turn);
    void RemoveAllDeclaredReactions();
    event System.Action<int, int, int> OnHealthChanged; // (current, prev, max)
    event System.Action<int> OnSTMChanged;
    event System.Action<int> OnPoiseChanged;
    event System.Action<int> OnRoundStart;
    event System.Action<int> OnRoundEnd;
    event System.Action OnTurnEnd;
    event System.Action OnTurnStart;
    event System.Action<List<IAction>> OnDeclareTurn;
    event System.Action<List<IReaction>> OnDeclareReaction;
    event System.Action OnHit;
    void HandleOnHit();
    Ghost ghost { get; }
    Sprite Icon {get; }
}