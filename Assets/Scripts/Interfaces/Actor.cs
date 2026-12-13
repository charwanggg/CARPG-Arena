using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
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
    public GameState State { get; }
    public bool IsSimulated => State != null;

    private ActorSnapshot PlanningActor => GetSnapshot(Actor);

    public Vector2Int Position => IsSimulated
        ? PlanningActor.Position
        : Actor.ghost?.BoardPosition ?? Actor.BoardPosition;
    public int ActionCount => IsSimulated
        ? PlanningActor.ActionCount
        : Actor.ghost?.ActionCount ?? Actor.ActionCount;
    public int Stamina => IsSimulated
        ? PlanningActor.Stamina
        : Actor.ghost?.STM ?? Actor.STM;
    public IReadOnlyDictionary<IWeapon, int> Hands => IsSimulated
        ? PlanningActor.Hands
        : Actor.ghost?.CurrentState.Hands ?? Actor.Hands;

    public ActionPlanningContext(
        Actor actor,
        IReadOnlyList<SimpleAction> declaredActions = null)
    {
        Actor = actor;
        DeclaredActions = declaredActions ?? actor?.DeclaredActions;
        State = null;
    }

    private ActionPlanningContext(
        Actor actor,
        GameState state,
        IReadOnlyList<SimpleAction> declaredActions)
    {
        Actor = actor ?? throw new ArgumentNullException(nameof(actor));
        State = state ?? throw new ArgumentNullException(nameof(state));
        DeclaredActions = declaredActions ?? Array.Empty<SimpleAction>();
        // A search branch must never silently consult a live actor when its
        // snapshot is absent.
        if (GetSnapshot(actor) == null)
            throw new ArgumentException("Planning actor is missing from the game state.", nameof(state));
    }

    public static ActionPlanningContext CreateSearchRoot(Actor actor)
    {
        if (actor == null) throw new ArgumentNullException(nameof(actor));
        return new ActionPlanningContext(
            actor,
            GameState.GetCurrentGameState(actor),
            Array.AsReadOnly(actor.DeclaredActions?.ToArray() ?? Array.Empty<SimpleAction>()));
    }

    public ActionPlanningContext After(SimpleAction candidate)
    {
        if (!IsSimulated)
            throw new InvalidOperationException("Create a search root before advancing a planning context.");
        if (candidate == null || !ReferenceEquals(candidate.ActionUser, Actor) ||
            !candidate.isInputComplete || !CanConsume(candidate))
            throw new ArgumentException("The candidate cannot be applied to this context.", nameof(candidate));
        if (DeclaredActions.Count > 0 && DeclaredActions[DeclaredActions.Count - 1] is EndsTurn)
            throw new InvalidOperationException("The turn has already ended.");

        SimpleAction[] history = new SimpleAction[DeclaredActions.Count + 1];
        for (int i = 0; i < DeclaredActions.Count; i++) history[i] = DeclaredActions[i];
        history[history.Length - 1] = candidate;
        return new ActionPlanningContext(
            Actor, GameState.FindNextGameState(State, candidate), Array.AsReadOnly(history));
    }

    public ActorSnapshot GetSnapshot(Actor actor)
    {
        if (!IsSimulated || actor == null || !actor.DuelID.HasValue) return null;
        return State.FindSnapshot(actor.DuelID.Value);
    }

    public Vector2Int GetPosition(Actor actor)
    {
        if (!IsSimulated) return actor.ghost?.BoardPosition ?? actor.BoardPosition;
        return GetSnapshot(actor)?.Position
            ?? throw new ArgumentException("Actor is missing from the game state.", nameof(actor));
    }

    public int GetHP(Actor actor)
    {
        if (!IsSimulated) return actor.HP;
        return GetSnapshot(actor)?.HP
            ?? throw new ArgumentException("Actor is missing from the game state.", nameof(actor));
    }

    public bool CanConsume(SimpleAction action)
    {
        if (IsSimulated) return PlanningActor.CanConsume(action);
        return Actor.ghost != null && Actor.ghost.CanConsume(action);
    }

    public bool IsOccupied(Vector2Int position)
    {
        if (IsSimulated && State.actorSnapshots.Any(snapshot =>
                snapshot.HP > 0 && snapshot.Position == position)) return true;

        Space space = BattleField.Instance?.SpaceAt(position);
        if (space == null) return false;
        // Actors on the live board may have moved in this simulated branch.
        return space.onThisSpace != null &&
            (!IsSimulated || space.onThisSpace is not global::Actor);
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

public struct ResourceCost
{
    public int ActionCount;
    public int Stamina;
    public int BlockFocus;
    public int DodgeFocus;
    public int ParryFocus;
    public int Ammo;
    public ResourceCost(int ac = 1, int stm = 0, int bf = 0, int df = 0, int pf = 0, int ammo = 0)
    {
        ActionCount = ac;
        Stamina = stm;
        BlockFocus = bf;
        DodgeFocus = df;
        ParryFocus = pf;
        Ammo = ammo;
    }
}

public sealed class WeaponAmmo
{
    private readonly Dictionary<IWeapon, int> remaining;

    public WeaponAmmo(IEnumerable<IWeapon> inventory)
    {
        remaining = new Dictionary<IWeapon, int>();
        foreach (IWeapon weapon in inventory)
            if (weapon != null) remaining[weapon] = weapon.CurrentAmmo;
    }

    public WeaponAmmo(WeaponAmmo source) => remaining = new Dictionary<IWeapon, int>(source.remaining);

    public int GetRemaining(IWeapon weapon) => remaining[weapon];

    public void Reload(IWeapon weapon) => remaining[weapon] = weapon.WeaponInfo.magazineSize;

    public bool TryGetRemaining(IWeapon weapon, out int rounds)
    {
        rounds = 0;
        return weapon != null && remaining.TryGetValue(weapon, out rounds);
    }

    public bool CanSpend(IWeapon weapon, int amount) =>
        amount == 0 || (amount > 0 && TryGetRemaining(weapon, out int rounds) &&
            (weapon.WeaponInfo.magazineSize == 0 || rounds >= amount));

    public void Spend(IWeapon weapon, int amount)
    {
        if (amount == 0) return;
        if (!CanSpend(weapon, amount))
            throw new InvalidOperationException("Cannot pay the action's ammo cost.");
        if (weapon.WeaponInfo.magazineSize > 0)
            remaining[weapon] -= amount;
    }
}

//Actor is a targetable entity that takes turns, react, and consumes Action Count. 
public abstract class Actor : MonoBehaviour, ITargetable
{
    [Header("Stats")]
    [SerializeField] private ActorStats stats;
    public ActorStats BaseStats => stats;
    protected void SetBaseStats(ActorStats value) => stats = value;

    public int VIT => stats.VIT;
    public int STR => stats.STR;
    public int DEX => stats.DEX;
    public int MAG => stats.MAG;
    public int DFS => stats.DFS;
    public int SPD => stats.SPD;
    public int RES => stats.RES;
    public int END => stats.END;

    public int GetStat(Stat stat)
    {
        return stats.Get(stat);
    }

    public virtual int? DuelID { get; protected set; }
    public virtual int TeamID { get; protected set; }
    public void AssignDuelID(int id)
    {
        DuelID = id;
    }
    public void AssignTeamID(int id)
    {
        TeamID = id;
    }
    public abstract Transform ObjectTransform { get; }
    public abstract Ghost ghost { get; protected set; }
    public virtual Vector2Int BoardPosition { get; protected set; }

    //==================================================
    // Resources
    //==================================================
    public abstract int HP { get; protected set; }
    public abstract int MaxHP { get; }
    public abstract int STM { get; protected set; }
    public abstract int MaxSTM { get; }
    public abstract int Poise { get; protected set; }
    public abstract int MaxPoise { get; }
    public ResourceField AcField { get; private set; }
    public int ActionCount
    {
        get => AcField.Value;
        protected set => AcField.Set(value);
    }
    private int savedAC;
    internal int SavedActionCount => savedAC;

    public ResourceField DodgeFocusField { get; protected set; }
    public int DodgeFocus
    {
        get => DodgeFocusField.Value;
        protected set => DodgeFocusField.Set(value);
    }
    public ResourceField BlockFocusField { get; protected set; }
    public int BlockFocus
    {
        get => BlockFocusField.Value;
        protected set => BlockFocusField.Set(value);
    }
    public ResourceField ParryFocusField { get; protected set; }
    public int ParryFocus
    {
        get => ParryFocusField.Value;
        protected set => ParryFocusField.Set(value);
    }

    public int MoveSpeed
    {
        get
        {
            int baseMoveSpeed = SPD / 5;
            float moveSpeedPercent = 1f;
            int flatMoveSpeed = 0;
            IEnumerable<Buff> activeBuffs = DecisionState == DecisionState.Acting ? ghost.Buffs : Buffs;

            foreach (Buff buff in activeBuffs)
            {
                if (buff.isType(BuffType.Immobilize)) return 0;
                
                flatMoveSpeed += (int)buff.getModifierOfType(BuffType.MoveSpeedInt);
                moveSpeedPercent += buff.getModifierOfType(BuffType.MoveSpeedPercent);
            }

            int moveSpeed = (int)(baseMoveSpeed * moveSpeedPercent) + flatMoveSpeed;
            return Mathf.Max(1, moveSpeed);
        }
    }
    public abstract float BaseDamageNegation { get; } 

    public float GetDamageNegation(HitInfo? hitInfo)
    {
        float finalDamageNegation = BaseDamageNegation;

        foreach (Buff buff in Buffs)
        {
            if (hitInfo != null && buff is DamageNegationBuff dnb)
            {
                finalDamageNegation += dnb.GetNegationBuff((HitInfo) hitInfo);
            }
            if (buff.isType(BuffType.DamageNegation))
            {
                finalDamageNegation += buff.getModifierOfType(BuffType.DamageNegation);
            }
        }
        
        return finalDamageNegation;
    }



    //==================================================
    // Decision/Action
    //==================================================
    public virtual bool canAct => !deathEventQueued && !IsDead && !IsStanceBroken;
    public virtual bool canReact
    {
        get
        {
            return true;
        }
    }
    public virtual bool canMove
    {
        get
        {
            foreach (Buff b in Buffs)
            {
                if (b.isType(BuffType.Immobilize))
                {
                    return false;
                }
            }
            return true;
        }
    }
    protected bool deathEventQueued;
    // Reaching zero HP prevents further actions immediately, while actual death
    // is deferred until the death presentation and removal have completed.
    public bool IsDead => HP <= 0;
    public bool IsActuallyDead { get; private set; }
    public virtual bool IsStanceBroken { get; protected set; }
    public virtual bool Exhausted { get; protected set; }

    public virtual bool IsDazed {
        get
        {
            foreach (Buff b in Buffs)
            {
                if (b.isType(BuffType.Dazed))
                {
                    return true;
                }
            }
            return false;
        }
    }
    public virtual bool IsGhosted
    {
        get
        {
            foreach (Buff b in Buffs)
            {
                if (b.isType(BuffType.Ghost))
                {
                    return true;
                }
            }
            return false;
        }
    }

    public virtual DecisionState DecisionState { get; protected set; }
    public virtual IWeapon[] Inventory { get; protected set; }
    public virtual int HandSize {get;}
    public virtual Dictionary<IWeapon, int> Hands {get; } = new Dictionary<IWeapon, int>();
    public virtual int BagSize {get; }
    public int GetHandsOnWeapon(IWeapon weapon)
    {
        return weapon != null && Hands.TryGetValue(weapon, out int hands) ? hands : 0;
    }
    public abstract IReadOnlyList<SimpleAction> DeclaredActions { get; }
    public abstract IReadOnlyList<Reaction> DeclaredReactions { get; }
    public IReadOnlyList<Buff> Buffs => _buffs;
    private readonly List<Buff> _buffs = new List<Buff>();

    //==================================================
    // Events
    //==================================================
    public event System.Action<int, int, int> OnHealthChanged;
    public event System.Action OnDeath;
    public event System.Action OnStanceBreak;
    public event System.Action<int, int> OnActionCountChanged;
    public event System.Action<int> OnSTMChanged;
    public event System.Action<int> OnPoiseChanged;
    public event System.Action<int> OnTakeDamage; //Damage Taken post mitigation
    public event System.Action<HitInfo> OnGetsHit;
    public event System.Action<int> OnBlockFocusChanged;
    public event System.Action<int> OnDodgeFocusChanged;
    public event System.Action<int> OnParryFocusChanged;
    public event System.Action<int> OnRoundStart;
    public event System.Action<int> OnRoundEnd;
    public event System.Action OnTurnStart;
    public event System.Action OnTurnEnd;
    public event System.Action<Buff> OnBuffApplied;
    public event System.Action<Buff> OnBuffRemoved;
    public abstract event System.Action<List<SimpleAction>> OnDeclareTurn;
    public abstract event System.Action<List<Reaction>> OnCommitsReaction;
    public event System.Action<IHitBit> OnBeforeHit;
    public event System.Action<IHitBit, ITargetable> OnHit;
    public event System.Action<IHitBit> OnHitFailed;
    public event System.Action<SimpleAction> OnBeforeAction;
    public event System.Action<SimpleAction> OnAfterAction;
    public event System.Action OnBlock;
    public event System.Action OnDodge;
    public event System.Action OnParry;

    protected void RaiseHealthChanged(int current, int previous, int maximum) =>
        OnHealthChanged?.Invoke(current, previous, maximum);
    protected void RaiseDeath() => OnDeath?.Invoke();
    public void RaiseStanceBreak() => OnStanceBreak?.Invoke();
    protected void RaiseSTMChanged(int change) => OnSTMChanged?.Invoke(change);
    protected void RaisePoiseChanged(int change) => OnPoiseChanged?.Invoke(change);
    protected void RaiseTakeDamage(int damage) => OnTakeDamage?.Invoke(damage);

    protected virtual void Awake()
    {
        AcField = new ResourceField(0, 0, 9);
        
        SetInitialFocus();
        AcField.OnChanged += (previous, current) =>
        {
            OnActionCountChanged?.Invoke(previous, current);
            if (current == 0 && !Exhausted)
                DuelManager.Instance.ExhaustPlayer(this);
        };
        BlockFocusField.OnChanged += (previous, current) => OnBlockFocusChanged?.Invoke(current);
        DodgeFocusField.OnChanged += (previous, current) => OnDodgeFocusChanged?.Invoke(current);
        ParryFocusField.OnChanged += (previous, current) => OnParryFocusChanged?.Invoke(current);

        OnRoundStart += roundNumber => ResetActionCount();
        OnRoundStart += roundNumber => {ReceiveBuff(new BagActionDiscount());};
        InitialStatSetUp();
    }

    protected abstract void InitialStatSetUp();

    protected virtual void SetInitialFocus()
    {
        DodgeFocusField = new ResourceField(SPD / 5);
        BlockFocusField = new ResourceField(2 * (DFS / 5));
        ParryFocusField = new ResourceField(RES / 5);
    }
    public virtual ResourceField FieldFor(StatKind kind)
    {
        switch (kind)
        {
            case StatKind.ActionCount: return AcField;
            case StatKind.BlockFocus: return BlockFocusField;
            case StatKind.DodgeFocus: return DodgeFocusField;
            case StatKind.ParryFocus: return ParryFocusField;
            default: return null;
        }
    }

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

    public void Consume(ResourceCost cost)
    {
        ActionCount -= cost.ActionCount;
        //Debug.Log(name + " spends " + cost.ActionCount + " Action Count | AC Remaining" + ActionCount);
        STM -= cost.Stamina;
        BlockFocus -= cost.BlockFocus;
        DodgeFocus -= cost.DodgeFocus;
        ParryFocus -= cost.ParryFocus;
    }

    public void PrePerformActions(List<SimpleAction> PerformedActions)
    {
        foreach (SimpleAction sa in PerformedActions)
        {
            ResourceCost cost = sa.Cost;
            if (cost.Ammo != 0)
            {
                if (sa is not WeaponAction attack || attack.Weapon == null)
                    throw new InvalidOperationException("Ammo spending requires a weapon.");
                attack.Weapon.ConsumeAmmo(cost.Ammo);
            }
            Consume(cost);
        }
    }

    public void ReceiveBuff(Buff b)
    {
        
        ApplyBuffInternal(b);
        OnBuffApplied?.Invoke(b);
        HandleBuffApplied(b);
    }

    public void RemoveBuff(Buff b)
    {
        RemoveBuffCore(b, expired: false);
    }

    private void ExpireBuff(Buff b)
    {
        RemoveBuffCore(b, expired: true);
    }

    private void RemoveBuffCore(Buff b, bool expired)
    {
        if (b == null || !_buffs.Contains(b)) return;
        if (!expired && !b.isRemoveable) return;

        RemoveBuffInternal(b);
        OnBuffRemoved?.Invoke(b);
        HandleBuffRemoved(b);
    }

    public void TickBuffDurations(DurationType clock, IReadOnlyList<Buff> candidates = null)
    {
        if (clock == DurationType.Permanent) return;

        // End events can remove buffs or add new ones. Only tick the captured set.
        candidates ??= _buffs.ToArray();
        foreach (Buff buff in candidates)
        {
            if (!_buffs.Contains(buff) || buff.Duration.Unit != clock) continue;

            buff.TickDuration(clock);
            if (buff.Duration.IsExpired) ExpireBuff(buff);
        }
    }

    protected void ApplyBuffInternal(Buff b)
    {
        if (b.IsUnique)
        {
            Type buffType = b.GetType();
            Buff[] existingBuffs = _buffs.Where(existing => existing.GetType() == buffType).ToArray();

            foreach (Buff existing in existingBuffs)
            {
                RemoveBuffInternal(existing);
                HandleBuffRemoved(existing);
            }
        }

        b.ApplicationOrder = DuelManager.Instance.NextBuffApplicationOrder();
        _buffs.Add(b);
        b.OnApply(this);
        if (_buffs.Contains(b)) b.OnApplied?.Invoke(this);
        DuelManager.Instance.CharacterReceivesStatus(this, b);
    }

    protected void RemoveBuffInternal(Buff b)
    {
        if (!_buffs.Remove(b)) return;
        b.OnRemove();
        b.OnRemoved?.Invoke();
    }

    protected virtual void HandleBuffApplied(Buff b) { }
    protected virtual void HandleBuffRemoved(Buff b) { }

    public void RemoveAllBuffs()
    {
        Buff[] removedBuffs = _buffs.ToArray();
        _buffs.Clear();

        foreach (Buff buff in removedBuffs)
        {
            buff.OnRemove();
            buff.OnRemoved?.Invoke();
        }
    }

    //==================================================
    // Combat Core
    //==================================================
    public virtual void ReceiveHealing(float healAmount)
    {
        if (IsDead) return;

        float healingMultiplier = 1f;
        foreach (Buff buff in Buffs)
        {
            if (buff.isType(BuffType.HealingModifier))
                healingMultiplier += buff.getModifierOfType(BuffType.HealingModifier);
        }

        int finalHeal = Mathf.RoundToInt(
            healAmount * Mathf.Max(0f, healingMultiplier));
        DuelManager.Instance.ReportDamageFeedback(
                            this,
                            "+" + ((int) finalHeal).ToString(),
                            DamageFeedbackType.Healing);
        if (finalHeal > 0) HP += finalHeal;
    }

    public virtual void RestorePoise(int amount)
    {
        Poise += amount;
    }

    public virtual void RoundStartPoiseHeal()
    {
        int amount = (int) ((MaxPoise - Poise) * 0.5f);
        if (amount <= 0) return;

        RestorePoise(amount);
        DuelManager.Instance.CharacterPoiseHealed(this);
        DuelManager.Instance.CharacterSpecialStatus(this, "Recovered Poise");
    }

    public virtual int TakeFinalDamage(float damage)
    {
        int damageAsInt = (int)(damage + 0.001f);
        HP -= damageAsInt;
        DuelManager.Instance.CharacterTakesDamage(this, damageAsInt);
        RaiseTakeDamage(damageAsInt);

        if (HP <= 0) HandleDeath();
        return damageAsInt;
    }

    public virtual int TakeDamageMitigated(float damage)
    {
        return TakeFinalDamage(damage * (1 - BaseDamageNegation));
    }

    public virtual int TakePoiseDamage(float poiseDamage)
    {
        int damageAsInt = (int)poiseDamage;
        Poise -= damageAsInt;

        if (Poise <= 0 && !IsStanceBroken)
        {
            RemovePendingReactions();
            HandleStanceBreak();
        }

        return damageAsInt;
    }

    public void Die()
    {
        BattleField.Instance.SpaceAt(BoardPosition).onThisSpace = null;
        IsActuallyDead = true;
        RaiseDeath();
        DecisionState = DecisionState.Dead;
    }

    public virtual int ConsumeSTM(int amount)
    {
        STM -= amount;
        return STM;
    }

    protected virtual void HandleDeath()
    {
        if (!IsDead || IsActuallyDead || deathEventQueued) return;
        deathEventQueued = true;

        DuelManager duelManager = DuelManager.Instance;
        int deathIndex = duelManager.CurrResolveIndex + 1;

        for (int i = duelManager.CurrResolveIndex; i < duelManager.CurrentQueue.Count; i++)
        {
            if (duelManager.CurrentQueue[i] is SimpleAction action &&
                action.Bits.Any(bit => bit is SingleTargetHit hit && ReferenceEquals(hit.Target, this)))
            {
                deathIndex = i + 1;
            }
        }
        
        DecisionState = DecisionState.Dead;

        duelManager.InsertActionAt(DeathResovable, deathIndex);
        RemoveAllBuffs();
        RaiseDeath();
    }

    public abstract IResolvable DeathResovable { get; }

    public void StanceBreakNoVisuals()
    {
        IsStanceBroken = true;
        RaiseStanceBreak();
    }

    public virtual void HandleStanceBreak()
    {
        StanceBreakNoVisuals();
        VFXController.PlayStanceBreakVFX();
        CharAnimator.NextHitNoShakeAndDelay();
        DuelManager.Instance.TimePulse(0.2f, 2f, 0.1f);
        DuelManager.Instance.AddFillerTime(1f);
        DuelManager.Instance.DispatchCoroutine(StanceBreakCoroutine());
    }

    public virtual IEnumerator StanceBreakCoroutine()
    {
        VFXController.StunnedParticles.gameObject.SetActive(true);
        float gameTime = 0f;
        float realTime = 0f;
        bool textShown = false;
        bool actionCountRemoved = false;

        while (!textShown || !actionCountRemoved)
        {
            yield return null;
            gameTime += Time.deltaTime;
            realTime += Time.unscaledDeltaTime;

            if (!textShown && realTime >= 0.7f)
            {
                DuelManager.Instance.CharacterSpecialStatus(this, "Stance Break");
                textShown = true;
            }

            if (!actionCountRemoved && gameTime >= 0.75f)
            {
                ChangeActionCount(-ActionCount);
                DuelManager.Instance.ExhaustPlayerImmediate(this);
                actionCountRemoved = true;
            }
        }

        yield return new WaitForSeconds(0.5f);
    }

    public virtual int GetHitDamage(HitInfo hit, out int PoiseDamage)
    {
        HitDamageResult damage = HitDamageCalculator.Calculate(hit, BaseDamageNegation);
        OnGetsHit?.Invoke(hit);
        PoiseDamage = damage.PoiseDamage;
        return damage.HealthDamage;
    }

    public virtual int HandleGetsHit(HitInfo hit)
    {
        OnGetsHit?.Invoke(hit);
        int finalDamage = GetHitDamage(hit, out int poiseDamage);

        TakePoiseDamage(poiseDamage);
        TakeFinalDamage(finalDamage);

        if (hit.LifeSteal > 0) {
            hit.Source?.ReceiveHealing(finalDamage * hit.LifeSteal);
        }

        float percentMaxHPTaken = (float) finalDamage / MaxHP;
        float getsHitStrength = Mathf.Clamp01(Mathf.InverseLerp(0.05f, 0.5f, percentMaxHPTaken));
        if (hit.Reaction == null)
        {
            CharAnimator.PlayGetsHit(ObjectTransform, hit.DamageOrigin, getsHitStrength);
        }
        return finalDamage;
    }


    public void ResetActionCount()
    {
        ActionCount = Mathf.Clamp(savedAC + 6, 0, 9);
        savedAC = 0;
        ghost.UpdateGhost(this);
    }

    public void SaveActionCount()
    {
        savedAC = Mathf.Clamp(ActionCount, 0, 3);
        ActionCount = 0;
        ghost.UpdateGhost(this);
    }

    public void ChangeActionCount(int amount)
    {
        if (Exhausted) return;
        ActionCount += amount;
        DuelManager.Instance.CharacterActionCountChange(this, amount);
    }
    public virtual void Exhaust()
    {
        Exhausted = true;
    }

    public virtual void StartTurn()
    {
        OnTurnStart?.Invoke();
    }
    public virtual void EndTurn()
    {
        Buff[] candidates = _buffs.ToArray();
        OnTurnEnd?.Invoke();
        TickBuffDurations(DurationType.Turns, candidates);
    }
    public virtual void StartRound(int roundNum)
    {
        OnRoundStart?.Invoke(roundNum);
        Exhausted = false;
    }
    public virtual void EndRound(int roundNum)
    {
        OnRoundEnd?.Invoke(roundNum);
    }

    public event System.Action OnTurnPrompt;
    protected List<IHitBit> toReact;
    public IReadOnlyList<IHitBit> ToReact => toReact;
    protected List<SimpleAction> toReactTurn;
    public IReadOnlyList<SimpleAction> ToReactTurn => toReactTurn;

    public event System.Action<List<SimpleAction>> OnReactionPrompt;

    public virtual void PromptTurn()
    {
        DecisionState = DecisionState.Acting;
        OnTurnPrompt?.Invoke();
    }
    public virtual void PromptReaction(List<IHitBit> toR, List<SimpleAction> turn)
    {
        OnReactionPrompt?.Invoke(turn);
        toReact = toR;
        toReactTurn = turn;
        DecisionState = DecisionState.Reacting;
    }

    public abstract void EndReactionDeclaration();

    protected void RemovePendingReactions()
    {
        if (toReact == null) return;

        foreach (IHitBit hitBit in toReact)
        {
            hitBit.RemoveReaction(this);
        }
    }

    public abstract void SendTurnToDM();

    public virtual void DeclareAction(SimpleAction simpleAction)
    {
        
    }
    private Coroutine airborneCoroutine;

    public virtual void Airborne()
    {
        if (airborneCoroutine != null)
            StopCoroutine(airborneCoroutine);

        airborneCoroutine = StartCoroutine(AirborneCoroutine());
    }

    protected virtual IEnumerator AirborneCoroutine()
    {
        yield return null;

        float elapsed = 0f;
        float arcHeight = 1f;
        float duration = 1f;
        Vector3 start = ObjectTransform.position;

        while (elapsed < duration * 0.5f)
        {
            float normalizedTime = elapsed / duration;
            float verticalOffset = arcHeight * 4f *
                (normalizedTime - normalizedTime * normalizedTime);
            ObjectTransform.position = start + Vector3.up * verticalOffset;

            elapsed += Time.deltaTime;
            yield return null;
        }

        ObjectTransform.position = start + Vector3.up * arcHeight;

        Vector3 end = BattleField.Instance.BoardToWorldSpace(BoardPosition);
        start = ObjectTransform.position;
        float gravity = Physics.gravity.y;
        float fallDistance = start.y - end.y;

        if (gravity >= 0f || fallDistance <= 0f)
        {
            ObjectTransform.position = end;
            airborneCoroutine = null;
            yield break;
        }

        float fallTime = Mathf.Sqrt(2f * fallDistance / -gravity);
        Vector3 horizontalVelocity = new Vector3(
            end.x - start.x,
            0f,
            end.z - start.z) / fallTime;

        elapsed = 0f;
        while (elapsed < fallTime)
        {
            elapsed = Mathf.Min(elapsed + Time.deltaTime, fallTime);
            Vector3 position = start + horizontalVelocity * elapsed;
            position.y = start.y + 0.5f * gravity * elapsed * elapsed;
            ObjectTransform.position = position;
            yield return null;
        }

        ObjectTransform.position = end;
        yield return new WaitForSeconds(0.5f);
        airborneCoroutine = null;
    }

    public virtual void Stun(int amount)
    {
        ChangeActionCount(-amount);
    }

    public virtual bool IsObstacleTo(IBoardEntity entity)
    {
        return true;
    }
    public virtual void Spawn(Vector2Int boardLoc)
    {
        if (BoardPosition != null && BattleField.Instance.SpaceAt(boardLoc) != null)
        {
            BattleField.Instance.SpaceAt(boardLoc).onThisSpace = null;
        }
        BoardPosition = boardLoc;
        BattleField.Instance.SpaceAt(boardLoc).onThisSpace = this;

        ObjectTransform.transform.position = BattleField.Instance.BoardToWorldSpace(boardLoc);
    }
    public virtual void VisuallySpawn()
    {
        ObjectTransform.gameObject.SetActive(true);
    }

    public virtual void MoveTo(Vector2Int boardLoc, out string info)
    {
        if (!canMove || !BattleField.Instance.WithinBounds(boardLoc))
        {
            info = "fail";
            return;
        }

        WritePosition(boardLoc);
        info = "success";
    }

    protected void WritePosition(Vector2Int boardLoc)
    {
        if (ReferenceEquals(BattleField.Instance.SpaceAt(BoardPosition).onThisSpace, this))
            BattleField.Instance.SpaceAt(BoardPosition).onThisSpace = null;

        BoardPosition = boardLoc;
        if (BattleField.Instance.SpaceAt(boardLoc).onThisSpace == null)
            BattleField.Instance.SpaceAt(boardLoc).onThisSpace = this;
    }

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
    public virtual void HandleOnHit(IHitBit hitBit, ITargetable target)
    {
        OnHit?.Invoke(hitBit, target);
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

    private string buildName;
    public string Name => string.IsNullOrWhiteSpace(buildName) ? ActorData.Name : buildName;
    private int selectedIconID;
    public Sprite Icon => actorData == null ? null : actorData.GetIcon(selectedIconID);
    public abstract CharacterAnimator CharAnimator { get; }
    public abstract RiggedMiniAnimator RiggedMiniAnimator { get; }
    public abstract HeroVFX VFXController { get; }

    private Coroutine rotationCoroutine;
    protected virtual float RotationSpeed => 540f;
    protected virtual Quaternion FacingRotationOffset => Quaternion.Euler(0f, -90f, 0f);
    protected virtual float ModelCenterHeight => 1.6f;
    protected virtual float ProjectileSpawnForwardOffset => 1.5f;

    public ActorData ActorData => actorData;
    protected ActorData actorData;
    public virtual void AssignActorData(ActorData actorData, HuskBuild build = null)
    {
        this.actorData = actorData;
        buildName = build?.displayName;
        selectedIconID = build?.iconID ?? 0;
    }

    public virtual void FaceTransform(Transform target)
    {
        if (target == null) return;
        FacePosition(target.position);
    }

    public virtual void FacePosition(Vector3 position)
    {
        Vector3 direction = position - ObjectTransform.position;
        direction.y = 0f;
        BeginFacingDirection(direction);
    }
    public virtual void FacePosition(Vector2Int boardPosition)
    {
        Vector3 worldPosition = BattleField.Instance.BoardToWorldSpace(boardPosition);
        FacePosition(worldPosition);
    }

    public virtual void FaceDirection(Vector2Int direction)
    {
        BeginFacingDirection(BattleField.Instance.BoardToWorldDirection(direction));
    }

    public void FaceClosestEnemy()
    {
        Vector3 dir = ClosestEnemyDir();
        BeginFacingDirection(dir);
    }

    public void FaceClosestEnemyInstant()
    {
        Vector3 dir = ClosestEnemyDir();
        ObjectTransform.rotation = Quaternion.LookRotation(dir) * FacingRotationOffset;
    }

    public Actor ClosestEnemy()
    {
        Actor closest = null;
        float minDistSq = float.MaxValue;
        float minRotation = float.MaxValue;

        foreach (Actor actor in DuelManager.Instance.ActiveActorsList())
        {
            if (actor.TeamID != TeamID)
            {
                Vector3 direction = actor.ObjectTransform.position - ObjectTransform.position;
                float distSq = direction.sqrMagnitude;
                direction.y = 0f;

                Quaternion targetRotation = Quaternion.LookRotation(direction) * FacingRotationOffset;
                float rotation = Quaternion.Angle(ObjectTransform.rotation, targetRotation);
                bool sameDistance = Mathf.Approximately(distSq, minDistSq);

                if (closest == null ||
                    (!sameDistance && distSq < minDistSq) ||
                    (sameDistance && rotation < minRotation))
                {
                    minDistSq = distSq;
                    minRotation = rotation;
                    closest = actor;
                }
            }
        }
        return closest;
    }

    protected Vector3 ClosestEnemyDir()
    {
        Actor closest = ClosestEnemy();
        if (closest == null)
        {
            return ObjectTransform.forward;
        }

        Vector3 dir = closest.ObjectTransform.position - ObjectTransform.position;
        dir.y = 0f;
        return dir;
    }

    protected void BeginFacingDirection(Vector3 direction)
    {
        if (direction.sqrMagnitude <= Mathf.Epsilon) return;
        if (rotationCoroutine != null)
            StopCoroutine(rotationCoroutine);

        rotationCoroutine = StartCoroutine(RotateTowardsDirection(direction));
    }

    protected virtual IEnumerator RotateTowardsDirection(Vector3 direction)
    {
        Quaternion targetRotation =
            Quaternion.LookRotation(direction) * FacingRotationOffset;

        while (Quaternion.Angle(ObjectTransform.rotation, targetRotation) > 0.1f)
        {
            ObjectTransform.rotation = Quaternion.RotateTowards(
                ObjectTransform.rotation,
                targetRotation,
                RotationSpeed * Time.deltaTime);
            yield return null;
        }

        ObjectTransform.rotation = targetRotation;
        rotationCoroutine = null;
    }

    public virtual SimpleAction GetBasicAction(int ID)
    {
        SimpleAction ret;
        switch (ID)
        {
            case 0: ret = new MoveAction(this); break; // MOVE ACTION
            case 2: ret = new JumpAction(this); break;
            case 3: ret = new JumpMoveAction(this); break;
            case 5: ret = new SaveAction(this); break;
            default: ret = new SaveAction(this); break;
        }
        return ret;
    }

    public virtual Reaction GetBasicReaction(int ID)
    {
        Reaction ret;
        switch (ID)
        {
            case 1: ret = new DodgeReaction(this); break;
            default: ret = new DodgeReaction(this); break;
        }
        return ret;
    }

    public virtual Vector3 GetProjectileSpawnPoint(Vector3 targetPosition)
    {
        Vector3 direction = targetPosition - ObjectTransform.position;
        return GetModelCenter() +
            direction.normalized * ProjectileSpawnForwardOffset;
    }

    public virtual Vector3 GetModelCenter()
    {
        return ObjectTransform.position + Vector3.up * ModelCenterHeight;
    }

    public virtual void PlayAnimationTrigger(string triggerName)
    {
        if (string.IsNullOrEmpty(triggerName)) return;
        if (CharAnimator != null && CharAnimator.Animator != null)
            CharAnimator.Animator.SetTrigger(triggerName);
    }

    public class ActorStanceBreakRecovery : EventOnActor
    {
        protected readonly Actor actor;
        public Actor ActionUser => actor;

        public ActorStanceBreakRecovery(Actor actor)
        {
            this.actor = actor;
        }
        public virtual IEnumerator ResolveCoroutine
        {
            get
            {
                yield return new WaitForSeconds(0.2f);
                if (actor.RiggedMiniAnimator != null) actor.RiggedMiniAnimator.PlayRecovery();
                yield return new WaitForSeconds(0.3f);
                actor.VFXController.StunnedParticles.gameObject.SetActive(false);
                actor.RestorePoise(actor.MaxPoise);
                actor.IsStanceBroken = false;
                DuelManager.Instance.CharacterSpecialStatus(actor, "Recovered Stance");
                yield return new WaitForSeconds(1f);
            }
        }
    }

    internal class BagActionDiscount : ActionAffectingBuff
    {
        public override bool IsUnique => true;
        public GameObject Icon { get; }
        public override bool IsBuff => true;
        public override bool isType(BuffType t)
        {
            return t == BuffType.Other;
        }
        public override float getModifierOfType(BuffType t)
        {
            if (t == BuffType.ActionCountReduction)
            {
                return 1f;
            }
            return 0f;
        }

        public override bool AffectsAction(SimpleAction a)
        {
            return a is BagAction;
        }
        public Ghost buffedCharacterGhost;
        public BagActionDiscount()
        {
            Name = "";
        }

        public override void OnApply(Actor actor)
        {
            AfflictedCharacter = actor;
            actor.OnDeclareTurn += ConsumeOnDeclaredTurn;
        }

        public override void OnRemove()
        {
            AfflictedCharacter.OnDeclareTurn -= ConsumeOnDeclaredTurn;
        }

        public override void OnTrigger()
        {
            AfflictedCharacter.ghost.RemoveBuff(this);
        }

        private void ConsumeOnDeclaredTurn(List<SimpleAction> actions)
        {
            if (actions.Any(AffectsAction))
            {
                AfflictedCharacter.RemoveBuff(this);
            }
        }
    }
}

public class ActorDeath : EventOnActor
{
    private Actor actor;
    public Actor ActionUser => actor;
    public ActorDeath(Actor a)
    {
        actor = a;
    }
    public IEnumerator ResolveCoroutine
    {
        get {
            ActionUser.RemoveAllBuffs();
            yield return new WaitForSeconds(1f);
            ActionUser.CharAnimator.PlayDeath();
            yield return new WaitForSeconds(1.8f);
            ActionUser.VFXController.Dissolve(2f);           
            yield return new WaitForSeconds(2f);
            DuelManager.Instance.RemoveCharacterFromPlay(ActionUser);
        }
    }
}
