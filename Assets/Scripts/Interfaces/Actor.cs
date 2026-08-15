using System.Collections.Generic;
using UnityEngine;


//Actor is a targetable entity that takes turns, react, and consumes Action Count. 
public abstract class Actor : MonoBehaviour, ITargetable
{
    private readonly List<Buff> _buffs = new List<Buff>();

    public abstract int? DuelID { get; protected set; }
    public abstract int TeamID { get; }
    public abstract int HP { get; protected set; }
    public abstract int MaxHP { get; }
    public abstract int STM { get; protected set; }
    public abstract int MaxSTM { get; }
    public abstract int Poise { get; protected set; }
    public abstract int MaxPoise { get; }
    public abstract int MoveSpeed { get; }
    public abstract string Name { get; set; }
    public abstract bool canAct { get; }
    public abstract bool canReact { get; }
    public abstract bool canMove { get; }
    public abstract int ActionCount { get; protected set; }
    public abstract bool IsDead { get; protected set; }
    public abstract bool IsStanceBroken { get; protected set; }
    public abstract bool Exhausted { get; protected set; }
    public abstract CharacterAnimator CharAnimator { get; }
    public abstract Vector2Int BoardPosition { get; protected set; }
    public abstract Transform ObjectTransform { get; }
    public abstract bool IsGhosted { get; }
    public abstract IEnumerable<SimpleAction> GetAvailableActions();
    public IReadOnlyList<Buff> Buffs => _buffs;

    protected virtual bool CanModifyBuffs => true;

    public void ReceiveBuff(Buff b)
    {
        if (!CanModifyBuffs) return;

        ApplyBuffInternal(b);
        OnBuffApplied(b);
    }

    public void RemoveBuff(Buff b)
    {
        if (!CanModifyBuffs || !b.isRemoveable) return;

        RemoveBuffInternal(b);
        OnBuffRemoved(b);
    }

    protected void ApplyBuffInternal(Buff b)
    {
        _buffs.Add(b);
        b.OnApply(this);
        DuelManager.Instance.CharacterReceivesStatus(this, b);
    }

    protected void RemoveBuffInternal(Buff b)
    {
        _buffs.Remove(b);
        b.OnRemove();
    }

    protected virtual void OnBuffApplied(Buff b) { }
    protected virtual void OnBuffRemoved(Buff b) { }

    public void RemoveAllBuffs()
    {
        Buff[] removedBuffs = _buffs.ToArray();
        _buffs.Clear();

        foreach (Buff buff in removedBuffs)
        {
            buff.OnRemove();
        }
    }
    public abstract void ReceiveHealing(float healAmount);
    public abstract void RestorePoise(int p);
    public abstract int HandleGetsHit(HitInfo hit);
    public abstract int TakeFinalDamage(float damage);
    public abstract int TakeDamageMitigated(float damage);
    public abstract int TakePoiseDamage(float poiseDamage);
    public abstract int ConsumeSTM(int amount);
    public abstract void ResetActionCount();
    public abstract void SaveActionCount();
    public abstract void ChangeActionCount(int amount);
    public virtual void StartTurn()
    {
        OnTurnStart?.Invoke();
    }
    public virtual void EndTurn()
    {
        OnTurnEnd?.Invoke();
    }
    public abstract void Exhaust();
    public virtual void StartRound(int roundNum)
    {
        OnRoundStart?.Invoke(roundNum);
    }
    public virtual void EndRound(int roundNum)
    {
        OnRoundEnd?.Invoke(roundNum);
    }
    public abstract void AssignDuelID(int id);
    public abstract void PromptTurn();
    public abstract void PromptReaction(List<IHitBit> toR, List<SimpleAction> turn);
    public abstract void Airborne();
    public abstract void Stun(int a);
    public abstract bool IsObstacleTo(IBoardEntity entity);
    public abstract void Spawn(Vector2Int boardLoc);
    public abstract void MoveTo(Vector2Int boardLoc, out string info);
    public abstract void FaceTransform(Transform t);
    public abstract void FacePosition(Vector3 pos);
    public abstract void FaceDirection(Vector2Int direction);

    public abstract Vector3 GetProjectileSpawnPoint(Vector3 targetPos);

    public abstract Vector3 GetModelCenter();
    public virtual void PlayAnimationTrigger(string triggerName)
    {
        if (string.IsNullOrEmpty(triggerName)) return;
        if (CharAnimator != null && CharAnimator.Animator != null)
            CharAnimator.Animator.SetTrigger(triggerName);
    }
    public abstract event System.Action<int, int, int> OnHealthChanged;
    public abstract event System.Action OnDeath;
    public abstract event System.Action OnStanceBreak;
    public abstract event System.Action<int, int> OnActionCountChanged;
    public abstract event System.Action<int> OnSTMChanged;
    public abstract event System.Action<int> OnPoiseChanged;
    public abstract event System.Action<int> OnTakeDamage; //Damage Taken post mitigation
    public event System.Action<int> OnRoundStart;
    public event System.Action<int> OnRoundEnd;
    public event System.Action OnTurnEnd;
    public event System.Action OnTurnStart;
    public abstract event System.Action<List<SimpleAction>> OnDeclareTurn;
    public abstract event System.Action<List<Reaction>> OnDeclareReaction;
    public event System.Action<ITargetable> OnHit;
    public event System.Action<IHitBit> OnHitFailed;
    public event System.Action<IHitBit> OnBeforeHit;
    public event System.Action<SimpleAction> OnBeforeAction;
    public event System.Action<SimpleAction> OnAfterAction;
    public abstract event System.Action<HitInfo> OnGetsHit;
    public virtual void HandleOnBeforeHit(IHitBit hb)
    {
        OnBeforeHit?.Invoke(hb);
    }
    public virtual void HandleBeforeAction(SimpleAction a)
    {
        OnBeforeAction?.Invoke(a);
    }
    public virtual void HandleAfterAction(SimpleAction a)
    {
        OnAfterAction?.Invoke(a);
    }
    public virtual void HandleOnHit(ITargetable target)
    {
        OnHit?.Invoke(target);
    }

    public virtual void HandleOnHitFailed(IHitBit hb)
    {
        OnHitFailed?.Invoke(hb);
    }
    public abstract Ghost ghost { get; protected set; }
    public abstract Sprite Icon { get; }
    public abstract int BlockFocus { get; protected set; }
    public abstract int DodgeFocus { get; protected set; }
    public abstract int ParryFocus { get; protected set; }
    public abstract event System.Action<int> OnBlockFocusChanged;
    public abstract event System.Action<int> OnDodgeFocusChanged;
    public abstract event System.Action<int> OnParryFocusChanged;
    public event System.Action OnBlock;
    public event System.Action OnDodge;
    public event System.Action OnParry;
    public virtual void HandleOnBlock()
    {
        OnBlock?.Invoke();
    }
    public virtual void HandleOnDodge()
    {
        OnDodge?.Invoke();
    }
    public virtual void HandleOnParry()
    {
        OnParry?.Invoke();
    }
}
