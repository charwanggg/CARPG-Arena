using System.Collections.Generic;
using UnityEngine;

public enum DecisionState
{
    Waiting,
    Acting,
    Reacting,
    Resolving,
    Dead
}

public readonly struct ActionPlanningContext
{
    public Actor Actor { get; }
    public IReadOnlyList<SimpleAction> DeclaredActions { get; }

    public ActionPlanningContext(
        Actor actor,
        IReadOnlyList<SimpleAction> declaredActions = null)
    {
        Actor = actor;
        DeclaredActions = declaredActions ?? actor?.DeclaredActions;
    }
}

public readonly struct ReactionPlanningContext
{
    public Actor Actor { get; }
    public IReadOnlyList<IHitBit> IncomingHits { get; }
    public IReadOnlyList<SimpleAction> IncomingTurn { get; }

    public ReactionPlanningContext(
        Actor actor,
        IReadOnlyList<IHitBit> incomingHits,
        IReadOnlyList<SimpleAction> incomingTurn)
    {
        Actor = actor;
        IncomingHits = incomingHits;
        IncomingTurn = incomingTurn;
    }
}


//Actor is a targetable entity that takes turns, react, and consumes Action Count. 
public abstract class Actor : MonoBehaviour, ITargetable
{
    public abstract int? DuelID { get; protected set; }
    public abstract int TeamID { get; }
    public abstract string Name { get; set; }
    public abstract Sprite Icon { get; }
    public abstract Transform ObjectTransform { get; }
    public abstract CharacterAnimator CharAnimator { get; }
    public abstract HeroVFX VFXController { get; }
    public abstract Ghost ghost { get; protected set; }
    public abstract Vector2Int BoardPosition { get; protected set; }

    //==================================================
    // Resources
    //==================================================
    public abstract int HP { get; protected set; }
    public abstract int MaxHP { get; }
    public abstract int STM { get; protected set; }
    public abstract int MaxSTM { get; }
    public abstract int Poise { get; protected set; }
    public abstract int MaxPoise { get; }
    public abstract int MoveSpeed { get; }
    public abstract int ActionCount { get; protected set; }
    public abstract int BlockFocus { get; protected set; }
    public abstract int DodgeFocus { get; protected set; }
    public abstract int ParryFocus { get; protected set; }

    //==================================================
    // Decision/Action
    //==================================================
    public abstract bool canAct { get; }
    public abstract bool canReact { get; }
    public abstract bool canMove { get; }
    public abstract bool IsDead { get; protected set; }
    public abstract bool IsStanceBroken { get; protected set; }
    public abstract bool Exhausted { get; protected set; }
    public abstract bool IsGhosted { get; }
    public abstract DecisionState DecisionState { get; protected set; }

    public abstract IWeapon[] Inventory { get; protected set; }
    public virtual int HandSize {get;}
    public abstract IReadOnlyList<IWeapon> Hands {get; }
    public virtual int BagSize {get; } 
    public abstract IReadOnlyList<IWeapon> Bag {get; }


    public abstract IReadOnlyList<SimpleAction> DeclaredActions { get; }
    public abstract IReadOnlyList<Reaction> DeclaredReactions { get; }
    public IReadOnlyList<Buff> Buffs => _buffs;
    private readonly List<Buff> _buffs = new List<Buff>();
    protected virtual bool CanModifyBuffs => true;

    //==================================================
    // Events
    //==================================================
    public abstract event System.Action<int, int, int> OnHealthChanged;
    public abstract event System.Action OnDeath;
    public abstract event System.Action OnStanceBreak;
    public abstract event System.Action<int, int> OnActionCountChanged;
    public abstract event System.Action<int> OnSTMChanged;
    public abstract event System.Action<int> OnPoiseChanged;
    public abstract event System.Action<int> OnTakeDamage; //Damage Taken post mitigation
    public abstract event System.Action<HitInfo> OnGetsHit;
    public abstract event System.Action<int> OnBlockFocusChanged;
    public abstract event System.Action<int> OnDodgeFocusChanged;
    public abstract event System.Action<int> OnParryFocusChanged;
    public event System.Action<int> OnRoundStart;
    public event System.Action<int> OnRoundEnd;
    public event System.Action OnTurnStart;
    public event System.Action OnTurnEnd;
    public abstract event System.Action<List<SimpleAction>> OnDeclareTurn;
    public abstract event System.Action<List<Reaction>> OnDeclareReaction;
    public event System.Action<IHitBit> OnBeforeHit;
    public event System.Action<ITargetable> OnHit;
    public event System.Action<IHitBit> OnHitFailed;
    public event System.Action<SimpleAction> OnBeforeAction;
    public event System.Action<SimpleAction> OnAfterAction;
    public event System.Action OnBlock;
    public event System.Action OnDodge;
    public event System.Action OnParry;

    public IEnumerable<SimpleAction> GetAvailableActions()
    {
        return GetAvailableActions(new ActionPlanningContext(this));
    }
    public abstract IEnumerable<SimpleAction> GetAvailableActions(ActionPlanningContext context);
    public IEnumerable<Reaction> GetAvailableReactions()
    {
        return GetAvailableReactions(new ReactionPlanningContext(this, null, null));
    }
    public abstract IEnumerable<Reaction> GetAvailableReactions(ReactionPlanningContext context);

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

    //==================================================
    // Combat Core
    //==================================================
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
    public abstract void Exhaust();

    public virtual void StartTurn()
    {
        OnTurnStart?.Invoke();
    }
    public virtual void EndTurn()
    {
        OnTurnEnd?.Invoke();
    }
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


    //==================================================
    // Presentation
    //==================================================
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
}

