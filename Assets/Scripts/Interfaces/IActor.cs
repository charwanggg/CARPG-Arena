using System.Collections.Generic;
using UnityEngine;


//Actor is a targetable entity that takes turns, react, and consumes Action Count. 
public interface IActor : ITargetable
{
    int? DuelID { get; }
    int TeamID { get; }
    int STM { get; }
    int MaxSTM { get; }
    int Poise { get; }
    int MaxPoise { get; }
    int MoveSpeed { get; }
    string Name { get; set; }
    bool canReact { get; }
    int ActionCount { get;}
    bool IsDead {get;}
    bool HasEndedRound { get; }
    CharacterAnimator CharAnimator { get; }
    IEnumerable<SimpleAction> GetAvailableActions();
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
    void Exhaust();
    void StartRound(int roundNum);
    void EndRound(int roundNum);
    void AssignDuelID(int id);
    void PromptTurn();
    void PromptReaction(List<IHitBit> toR, List<SimpleAction> turn);
    void Airborne();
    void Stun(int a);
    event System.Action<int, int> OnActionCountChanged;
    event System.Action<int> OnSTMChanged;
    event System.Action<int> OnPoiseChanged;
    event System.Action<int> OnTakeDamage; //Damage Taken post mitigation

    event System.Action<int> OnRoundStart;
    event System.Action<int> OnRoundEnd;
    event System.Action OnTurnEnd;
    event System.Action OnTurnStart;
    event System.Action<List<SimpleAction>> OnDeclareTurn;
    event System.Action<List<Reaction>> OnDeclareReaction;
    event System.Action<ITargetable> OnHit;
    event System.Action<IHitBit> OnBeforeHit;
    event System.Action<SimpleAction> OnBeforeAction;
    event System.Action<SimpleAction> OnAfterAction;
    event System.Action<HitInfo> OnGetsHit;
    void HandleOnBeforeHit(IHitBit hb);
    void HandleBeforeAction(SimpleAction a);
    void HandleAfterAction(SimpleAction a);
    void HandleOnHit(ITargetable target);
    Ghost ghost { get; }
    Sprite Icon {get; }
    void Highlight(bool b);
    int BlockFocus { get; }
    int DodgeFocus { get; }
    int ParryFocus { get; }
    event System.Action<int> OnBlockFocusChanged;
    event System.Action<int> OnDodgeFocusChanged;
    event System.Action<int> OnParryFocusChanged;
    void HandleOnBlock();
    void HandleOnDodge();
    void HandleOnParry();
}

// Marker interface used by DuelManager turn-order containers. Identical surface
// to IActor today; introduced so the networking branch's ICharacter references
// resolve without churning every Queue<ICharacter> / Dictionary<ICharacter,...>.
public interface ICharacter : IActor { }
