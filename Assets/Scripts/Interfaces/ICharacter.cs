using System.Collections.Generic;
using UnityEngine;


public interface ICharacter : IBoardEntity, ITargetable
{
    int? DuelID { get; }
    int TeamID { get; }
    int STM { get; }
    int MaxSTM { get; }
    int Poise { get; }
    int MaxPoise { get; }
    string Name { get; set; }
    bool canReact { get; }
    int ActionCount { get;}
    CharacterAnimator CharAnimator { get; }
    IEnumerable<IAction> GetAvailableActions();
    IReadOnlyList<Buff> Buffs { get; }
    void ReceiveBuff(Buff b);
    void RemoveBuff(Buff b);
    void ReceiveHealing(int healAmount);
    void RestorePoise(int p);
    int TakeDamage(int damage);
    int TakeDamageMitigated(int damage);
    int TakePoiseDamage(int poiseDamage);
    int ConsumeSTM(int amount);
    void ResetActionCount();
    void SaveActionCount();
    void ChangeActionCount(int amount);
    void StartTurn();
    void EndTurn();
    void StartRound(int roundNum);
    void EndRound(int roundNum);
    void AssignDuelID(int id);
    void PromptTurn();
    void PromptReaction(List<IHitBit> toR, List<IAction> turn);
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
    event System.Action<ITargetable> OnHit;
    event System.Action<int> OnTakeDamage; //Damage Taken post mitigation
    void HandleOnHit(ITargetable target);
    Ghost ghost { get; }
    Sprite Icon {get; }
}