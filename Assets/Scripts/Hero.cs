using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Unity.Mathematics;
using UnityEngine;

public class Hero : Actor
{
    /*
    Stats and Stat Set Up
    */
    [Header("Information")]
    [SerializeField] private string _name;
    [SerializeField] private PlayerStats stats;
    [SerializeField] private int teamID;
    public override int TeamID => teamID;
    public ResourceField AcField { get; private set; }
    public override int ActionCount
    {
        get => AcField.Value;
        protected set => AcField.Set(value);
    }
    private int savedAC;
    [Header("Details")]
    public ResourceField HpField { get; private set; }
    public ResourceField StmField { get; private set; }
    public ResourceField PoiseField { get; private set; }
    public float DMGnegation {get; private set;} 
    [Header("Gameplay References")]
    [SerializeField] private GameObject _charSkill;
    public ICharacterSkill CharacterSkill;
    [SerializeField] private GameObject[] GameObjectInventory;
    [Header("UI References")]

    //Bag Sstuff
    public override IWeapon[] Inventory { get; protected set; }
    public override Dictionary<IWeapon, int> Hands => _hands;
    public Dictionary<IWeapon, int> _hands;
    public override int HandSize => 2;
    public override int BagSize => END / 10;

    public int VIT => stats.Get(Stat.VIT);
    public int STR => stats.Get(Stat.STR);
    public int DEX => stats.Get(Stat.DEX);
    public int MAG => stats.Get(Stat.MAG);
    public int DFS => stats.Get(Stat.DFS);
    public int SPD => stats.Get(Stat.SPD);
    public int RES => stats.Get(Stat.RES);
    public int END => stats.Get(Stat.END);
    public int GetStat(Stat s)
    {
        return stats.Get(s);
    }
    public override int? DuelID { get; protected set; }
    public override string Name
    {
        get { return _name; }
        set { _name = value; }
    }
    public override int HP
    {
        get => HpField.Value;
        protected set => HpField.Set(value);
    }
    public override int MaxHP => HpField.Max;
    public override int STM
    {
        get => StmField.Value;
        protected set => StmField.Set(value);
    }
    public override int MaxSTM => StmField.Max;
    public override int Poise
    {
        get => PoiseField.Value;
        protected set => PoiseField.Set(value);
    }


    [Header("Model & Animations")]
    [SerializeField] private CharacterAnimator charAnimator;
    public override CharacterAnimator CharAnimator => charAnimator;
    public override int MaxPoise => PoiseField.Max;
    public int Position { get; set; }
    [SerializeField] private Transform ModelObject;
    [SerializeField] private HeroVFX heroVFX;
    public override HeroVFX VFXController => heroVFX;
    public override Transform ObjectTransform { get => ModelObject; }
    public SkinnedMeshRenderer ModelRenderer { get => modelRenderer; }
    [Header("Autofilled")]
    [SerializeField] private Sprite icon;
    public override Sprite Icon => icon;
    [SerializeField] private SkinnedMeshRenderer modelRenderer;
    [SerializeField] private Transform LeftHandTransform;
    [SerializeField] private Transform RightHandTransform;

    public ResourceField DodgeFocusField { get; private set; }
    public override int DodgeFocus
    {
        get => DodgeFocusField.Value;
        protected set => DodgeFocusField.Set(value);
    }
    public ResourceField BlockFocusField { get; private set; }
    public override int BlockFocus
    {
        get => BlockFocusField.Value;
        protected set => BlockFocusField.Set(value);
    }
    public ResourceField ParryFocusField { get; private set; }
    public override int ParryFocus
    {
        get => ParryFocusField.Value;
        protected set => ParryFocusField.Set(value);
    }
    public override bool canReact
    {
        get
        {
            // foreach (Buff b in Buffs)
            // {
            //     if (b.isType(BuffType.Dazed))
            //         return false;
            // }
            return true;
        }
    }
    public override bool canMove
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
    private DuelManager dm;
    public override Ghost ghost { get; protected set; }
    // Phase 6 authority gate. true on host for all 4 heroes; false on guest for all 4.
    // NetworkSession sets this at match-ready. Default true so offline / single-player
    // play is unaffected.
    public bool IsAuthoritative { get; set; } = true;
    private System.Func<bool> AuthGate => () => IsAuthoritative;

    public void Awake()
    {
        int maxHP = 50 + 10 * VIT;
        int maxSTM = 75 + 5 * END;
        int maxPoise = 35 + 3 * RES;

        HpField = new ResourceField(maxHP, 0, maxHP) { IsAuthoritative = AuthGate };
        StmField = new ResourceField(maxSTM, 0, maxSTM) { IsAuthoritative = AuthGate };
        PoiseField = new ResourceField(maxPoise, 0, maxPoise) { IsAuthoritative = AuthGate };
        AcField = new ResourceField(0, 0, 9) { IsAuthoritative = AuthGate };
        DodgeFocusField = new ResourceField(SPD / 5) { IsAuthoritative = AuthGate };
        BlockFocusField = new ResourceField(2 * (DFS / 5)) { IsAuthoritative = AuthGate };
        ParryFocusField = new ResourceField(RES / 5) { IsAuthoritative = AuthGate };

        // Adapt the unified ResourceField.OnChanged surface back to the existing
        // per-stat events so subscribers (UI, ghost, network listeners) keep their
        // current contracts. The deepening is internal; the external event API
        // is unchanged. Exhaust-on-zero and death are routed through here so they
        // fire for both authoritative damage and incoming network deltas on guest.
        HpField.OnChanged += (prev, curr) =>
        {
            OnHealthChanged?.Invoke(curr, prev, HpField.Max);
            if (curr <= 0) HandleDeath();
        };
        StmField.OnChanged += (prev, curr) => OnSTMChanged?.Invoke(curr - prev);
        PoiseField.OnChanged += (prev, curr) => OnPoiseChanged?.Invoke(curr - prev);
        AcField.OnChanged += (prev, curr) =>
        {
            OnActionCountChanged?.Invoke(prev, curr);
            if (curr == 0 && !Exhausted) dm.ExhaustPlayer(this);
        };
        BlockFocusField.OnChanged += (prev, curr) => OnBlockFocusChanged?.Invoke(curr);
        DodgeFocusField.OnChanged += (prev, curr) => OnDodgeFocusChanged?.Invoke(curr);
        ParryFocusField.OnChanged += (prev, curr) => OnParryFocusChanged?.Invoke(curr);

        DMGnegation = DFS * 0.01f;

        DecisionState = DecisionState.Waiting;

        dm = DuelManager.Instance;

        //LeftHandTransform = FindChildRecursive(ObjectTransform, "DEF-hand.L");
        LeftHandTransform = FindChildRecursive(ObjectTransform, "WeaponSocket_l");
        //LeftHandTransform = FindChildRecursive(ObjectTransform, "DEF-hand.r");
        RightHandTransform = FindChildRecursive(ObjectTransform, "WeaponSocket_r");

        ghost = Instantiate(TokenManager.Instance.Ghost, this.transform.GetChild(0).position, this.transform.GetChild(0).rotation, this.transform).GetComponent<Ghost>();

        modelRenderer = this.GetComponentInChildren<SkinnedMeshRenderer>();
    }

    // Phase 6 entrypoint: write authoritative state from a network delta without
    // routing through the gameplay setters (which are gated on guest).
    public void ApplyAuthoritativeDelta(StatKind kind, int newValue)
    {
        ResourceField field = FieldFor(kind);
        if (field != null) field.ApplyAuthoritativeDelta(newValue);
    }

    public ResourceField FieldFor(StatKind kind)
    {
        switch (kind)
        {
            case StatKind.HP: return HpField;
            case StatKind.STM: return StmField;
            case StatKind.Poise: return PoiseField;
            case StatKind.ActionCount: return AcField;
            case StatKind.BlockFocus: return BlockFocusField;
            case StatKind.DodgeFocus: return DodgeFocusField;
            case StatKind.ParryFocus: return ParryFocusField;
            default: return null;
        }
    }
    protected override bool CanModifyBuffs => IsAuthoritative;
    public override int MoveSpeed
    {
        get
        {
            int baseMS = (int)(SPD / 5);
            float msPercent = 1f;
            int flatMS = 0;
            

            if (DecisionState == DecisionState.Acting)
            {
                foreach (Buff b in ghost.Buffs)
                {
                    if (b.isType(BuffType.Immobilize)) return 0; 
                    flatMS += (int) b.getModifierOfType(BuffType.MoveSpeedInt);
                    msPercent += b.getModifierOfType(BuffType.MoveSpeedPercent);
                }
                
            }
            else
            {
                foreach (Buff b in Buffs)
                {
                    if (b.isType(BuffType.Immobilize)) return 0; 
                    flatMS += (int) b.getModifierOfType(BuffType.MoveSpeedInt);
                    msPercent += b.getModifierOfType(BuffType.MoveSpeedPercent);
                }
            }
            int ms = ((int) (((float)baseMS) * msPercent)) + flatMS;
            return Mathf.Max(1, ms);
        }
    }
    public override bool canAct => !deathEventQueued && !IsDead && !IsStanceBroken;
    public override bool IsDead {get; protected set;} = false;
    public override bool IsStanceBroken { get; protected set; } = false;
    public override bool Exhausted {get; protected set;} = false;
    /*BOARD*/
    public override Vector2Int BoardPosition { get; protected set; }
    public override bool IsObstacleTo(IBoardEntity b)
    {
        return true;
    }
    public override bool IsGhosted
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
    public override void Spawn(Vector2Int boardLoc)
    {
        if (BoardPosition != null && BattleField.Instance.SpaceAt(boardLoc) != null)
        {
            BattleField.Instance.SpaceAt(boardLoc).onThisSpace = null;
        }
        BoardPosition = boardLoc;
        BattleField.Instance.SpaceAt(boardLoc).onThisSpace = this;

        ObjectTransform.transform.position = BattleField.Instance.BoardToWorldSpace(boardLoc);

        
        ghost.UpdateGhost(this);
        ghost.SetGhostActive(false);
        DuelManager.Instance.OnBeginResolve += () => {
            ActionCount = ghost.ActionCount;
        };

        OnRoundStart += (a) => ResetActionCount();

        if (_charSkill != null) CharacterSkill = _charSkill.GetComponent<ICharacterSkill>();
        ObjectTransform.rotation = Quaternion.LookRotation(ClosestEnemyDir()) * Quaternion.Euler(0, -90f, 0);

        DuelManager.Instance.OnResolvable += (a) =>
        {
            FaceClosestEnemy();
        };

        DuelManager.Instance.OnResolutionEnded += (a) =>
        {
            FaceClosestEnemy();
        };

        heroVFX.Initialize(this);
        charAnimator.Initialize(this);

        declaredTurn = new List<SimpleAction>();
    }

    public override void AssignDuelID(int id)
    {
        DuelID = id;
    }
    public void AssignTeamID(int id)
    {
        teamID = id;
    }
    public HuskData HuskData => _huskData;
    private HuskData _huskData;
    public void AssignHuskData(HuskData huskData)
    {
        _huskData = huskData;
        _name = huskData.name;
        ModelRenderer.material = huskData.material;
        icon = huskData.Icon;
        CharacterAnimator.SetIdle(ghost.GhostAnimator, huskData.idlePose);
        charAnimator.SetIdle(huskData.idlePose);
    }

    public override void MoveTo(Vector2Int boardLoc, out string info)
    {
        if (!IsAuthoritative)
        {
            // Guest path — position arrives via NetPositionDelta → ApplyAuthoritativePosition.
            info = "skip";
            return;
        }
        if (!canMove)
        {
            info = "fail";
            return;
        }

        if (BattleField.Instance.WithinBounds(boardLoc))
        {
            WritePosition(boardLoc);
            BroadcastPositionIfHost(boardLoc);
            info = "success";
            return;
        }
        info = "fail";
    }

    private void BroadcastPositionIfHost(Vector2Int pos)
    {
        if (NetworkSession.Instance == null || !NetworkSession.Instance.IsHost) return;
        if (!DuelID.HasValue) return;
        NetworkSession.Instance.BroadcastPosition((int)DuelID, pos);
    }

    // Network-side entry: write position without the gameplay gate / movement checks.
    // Called by NetworkSession when a NetPositionDelta arrives on guest.
    public void ApplyAuthoritativePosition(Vector2Int boardLoc)
    {
        if (!BattleField.Instance.WithinBounds(boardLoc)) return;
        WritePosition(boardLoc);
        // Guests do not run the authoritative movement coroutine, so network
        // position deltas must update their visual separately from board state.
        ObjectTransform.position = BattleField.Instance.BoardToWorldSpace(boardLoc);
    }

    private void WritePosition(Vector2Int boardLoc)
    {
        if (ReferenceEquals(BattleField.Instance.SpaceAt(BoardPosition).onThisSpace, this))
        {
            BattleField.Instance.SpaceAt(BoardPosition).onThisSpace = null;
        }
        BoardPosition = boardLoc;
        if (BattleField.Instance.SpaceAt(boardLoc).onThisSpace == null)
        {
            BattleField.Instance.SpaceAt(boardLoc).onThisSpace = this;
        }
    }
    public enum Direction
    {
        Left,
        Right,
        Forward,
        Back
    }

    /*EVENTS*/

    //Gameplay
    public override event System.Action<int, int, int> OnHealthChanged; // (current, max)
    public override event System.Action<int, int> OnActionCountChanged; // (before, after)
    public override event System.Action<int> OnSTMChanged;
    public override event System.Action<int> OnTakeDamage;
    public override event System.Action<int> OnPoiseChanged;
    public override event System.Action<HitInfo> OnGetsHit;
    public override event System.Action OnDeath;
    public override event System.Action OnStanceBreak;
    public override event System.Action<int> OnBlockFocusChanged; //returns focus post
    public override event System.Action<int> OnDodgeFocusChanged;
    public override event System.Action<int> OnParryFocusChanged;

    //Player Input
    public override event System.Action<List<SimpleAction>> OnDeclareTurn;
    public override event System.Action<List<Reaction>> OnDeclareReaction;
    public event System.Action OnTurnPrompt;
    public event System.Action<List<SimpleAction>> OnReactionPrompt;
    public event System.Action<SimpleAction> OnAddAction;
    public event System.Action<SimpleAction> OnRemoveAction;

    public override void StartTurn()
    {
        ghost.SetGhostActive(true);
        ghost.UpdateGhost(this);
        base.StartTurn();
    }
    public override void EndTurn()
    {
        base.EndTurn();
    }
    public void EndDeclaration(List<SimpleAction> l)
    {
        OnDeclareTurn?.Invoke(l);
        DecisionState = DecisionState.Waiting;
    }
    public void EndReactionDeclaration()
    {
        // Reaction selection spends resources on the ghost so the player can
        // preview and undo choices. Commit that preview when the declaration
        // is locked; otherwise only Action Count is copied by OnBeginResolve
        // and reaction Focus or stamina is never consumed.
        ActionCount = ghost.ActionCount;
        STM = ghost.STM;
        BlockFocus = ghost.CurrentState.BlockFocus;
        DodgeFocus = ghost.CurrentState.DodgeFocus;
        ParryFocus = ghost.CurrentState.ParryFocus;

        OnDeclareReaction?.Invoke(null);
        DecisionState = DecisionState.Waiting;
        ghost.SetGhostActive(false);
    }
    public override void StartRound(int roundNum)
    {
        Exhausted = false;
        base.StartRound(roundNum);
        if (IsStanceBroken)
        {
            DuelManager.Instance.AddRoundStartResolvable(new HeroStanceBreakRecovery(this));
        }
    }

    public override void EndRound(int roundNum)
    {
        base.EndRound(roundNum);
    }

    public override void Exhaust()
    {
        Exhausted = true;
    }

    public override void ReceiveHealing(float healAmount)
    {
        if (IsDead) return;
        float healingMultiplier = 1f;
        foreach (Buff b in Buffs)
        {
            if (b.isType(BuffType.HealingModifier))
            {
                healingMultiplier += b.getModifierOfType(BuffType.HealingModifier);
            }
        }

        healingMultiplier = Mathf.Max(0f, healingMultiplier);
        int finalHeal = Mathf.RoundToInt(healAmount * healingMultiplier);
        if (finalHeal > 0)
        {
            HP += finalHeal;
        }
    }

    public override void RestorePoise(int p)
    {
        Poise += p;
    }

    public override int HandleGetsHit(HitInfo hit)
    {
        int prevHP = HP;
        float TrueDamage = hit.Damage * hit.TrueStrike;
        float NormalDamage = hit.Damage * (1 - hit.TrueStrike);

        float DMGMult = (hit.Reaction != null) ? hit.Reaction.TrueMultiplier : 1f;
        float finalNegation = Mathf.Clamp01(((hit.Reaction != null ? hit.Reaction.BonusNegation : 0f) + DMGnegation) * (1 - hit.NegationPen));
        float flatReduction = (hit.Reaction != null) ? hit.Reaction.FlatReduction : 0f;

        OnGetsHit?.Invoke(hit);

        int finalDamage = Mathf.Max((int) (Mathf.Max(NormalDamage - flatReduction, 0) * DMGMult * (1 - finalNegation) + TrueDamage), 0);

        TakePoiseDamage(finalDamage);
        TakeFinalDamage(finalDamage);

        float percentMaxHPTaken = (float) finalDamage / MaxHP;
        float getsHitStrength = Mathf.Clamp01(Mathf.InverseLerp(0.05f, 0.5f, percentMaxHPTaken));
        if (hit.Reaction == null)
        {
            charAnimator.PlayGetsHit(ObjectTransform, hit.DamageOrigin, getsHitStrength);
        }
        return finalDamage;
    }
    private bool deathEventQueued = false;
    public override int TakeFinalDamage(float damage)
    {
        int damageAsInt = (int) (damage + 0.001f);
        HP -= damageAsInt;
        DuelManager.Instance.CharacterTakesDamage(this, damageAsInt);
        OnTakeDamage?.Invoke(damageAsInt);

        if (HP <= 0)
        {
            HandleDeath();
        }
        // Death is triggered by HpField.OnChanged -> HandleDeath when curr <= 0, so both
        // authoritative damage and an incoming NetStateDelta(HP=0) on guest converge to
        // the same death path.
        return damageAsInt;
    }

    public override int TakeDamageMitigated(float damage)
    {
        float postMit = damage * (1 - DMGnegation);
        return TakeFinalDamage(postMit);;
    }
    public override int TakePoiseDamage(float postMit)
    {
        Poise -= (int)postMit;

        if (Poise <= 0 && !IsStanceBroken)
        {
            IsStanceBroken = true;
            heroVFX.PlayStanceBreakVFX();
            charAnimator.NextHitNoShakeAndDelay();
            DuelManager.Instance.TimePulse(0.2f, 2f, 0.1f);
            DuelManager.Instance.AddFillerTime(1f);
            StartCoroutine(WaitStanceBreakText());
            DuelManager.Instance.DispatchCoroutine(new HeroStanceBreak(this).ResolveCoroutine);
            
        }
        return (int) postMit;
    }

    public IEnumerator WaitStanceBreakText()
    {
        yield return new WaitForSecondsRealtime(0.7f);
        DuelManager.Instance.CharacterSpecialStatus(this, "Stance Break");
    }
    public override int ConsumeSTM(int amount)
    {
        STM -= amount;
        return STM;
    }
    private void HandleDeath()
    {
        if (IsDead || deathEventQueued) return;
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

        duelManager.InsertActionAt(new HeroDeath(this), deathIndex);
    }

    public void Die()
    {
        BattleField.Instance.SpaceAt(BoardPosition).onThisSpace = null;
        IsDead = true;
        DecisionState = DecisionState.Dead;
    }

    /*ACTIONS*/
    public override DecisionState DecisionState { get; protected set; }
    private List<IHitBit> toReact;
    private List<SimpleAction> toReactTurn;
    private List<SimpleAction> declaredTurn = new List<SimpleAction>();
    public override IReadOnlyList<SimpleAction> DeclaredActions => declaredTurn;
    private List<Reaction> declaredReactions = new List<Reaction>();
    public override IReadOnlyList<Reaction> DeclaredReactions => declaredReactions;
    public override void PromptTurn()
    {
        OnTurnPrompt?.Invoke();
        DecisionState = DecisionState.Acting;
        declaredTurn = new List<SimpleAction>();
    }
    public void DeclareAction(SimpleAction action)
    {
        if (DecisionState == DecisionState.Acting)
        {
            int i = DeclaredActions.Count - 1;
            if (i >= 0 && DeclaredActions.ElementAt(DeclaredActions.Count - 1) is EndsTurn)
            {
                Debug.Log("Previous Action forces Turn End");
                return;
            }

            bool success = ghost.TryPerformAction(action);

            if (success)
            {
                OnAddAction?.Invoke(action);
                declaredTurn.Add(action);
            }
            else
            {
                Debug.Log("Action Count or STM insufficient");
            }
        }
    }
    protected override void OnBuffApplied(Buff b) => BroadcastBuffIfHost(b, isApply: true);
    protected override void OnBuffRemoved(Buff b) => BroadcastBuffIfHost(b, isApply: false);

    private void BroadcastBuffIfHost(Buff b, bool isApply)
    {
        if (NetworkSession.Instance == null || !NetworkSession.Instance.IsHost) return;
        if (!DuelID.HasValue) return;
        int buffID = BuffRegistry.GetID(b);
        if (buffID < 0) return;
        NetworkSession.Instance.BroadcastBuffEvent((int)DuelID, isApply, buffID);
    }

    // Network-side entries: bypass the gameplay gate. Used by NetworkSession on guest
    // when a NetBuffEvent arrives. buffID is the BuffRegistry stable ID.
    public void ApplyAuthoritativeBuffApply(int buffID)
    {
        var t = BuffRegistry.GetType(buffID);
        if (t == null) return;
        var buff = System.Activator.CreateInstance(t) as Buff;
        if (buff != null) ApplyBuffInternal(buff);
    }

    public void ApplyAuthoritativeBuffRemove(int buffID)
    {
        var t = BuffRegistry.GetType(buffID);
        if (t == null) return;
        // Remove first matching instance by runtime type.
        for (int i = 0; i < Buffs.Count; i++)
        {
            if (Buffs[i].GetType() == t)
            {
                RemoveBuffInternal(Buffs[i]);
                return;
            }
        }
    }
    public void RefundAction(int i)
    {
        if (i < declaredTurn.Count && i >= 0)
        {

            SimpleAction action = declaredTurn.ElementAt(i);
            declaredTurn.RemoveAt(i);
            OnRemoveAction.Invoke(action);
            ghost.RestoreToLast();

            if (action is InstantResolution ir)
            {
                ir.Undo();
            }

            Debug.Log("REFUND CALLED " + declaredTurn.Count + " actions remain.");

        }
    }

    public Reaction RefundReaction() {
        if (declaredReactions.Count > 0)
        {
            Reaction reaction = declaredReactions.Last();
            reaction.CancelReaction();
            Debug.Log("Refunding " + reaction.Name);
            declaredReactions.RemoveAt(declaredReactions.Count - 1);
            ghost.RestoreToLast();

            if (reaction is InstantResolution ir)
            {
                ir.Undo();
            }

            return reaction;
        }
        return null;
    }
    public SimpleAction GetCharacterSkillAction(int ID)
    {
        return CharacterSkill.GetSkillAction(ID, this);
    }

    public Reaction GetReactionByID(int ID)
    {
        int skillID = ID % 10;
        int wID = ID / 10 - 1;
        IWeapon weapon = Inventory[wID];
        return weapon.GetReaction(skillID);
    }
    public SimpleAction GetBasicAction(int ID)
    {
        SimpleAction ret;
        switch (ID)
        {
            case 0: ret = new MoveAction(this); break; // MOVE ACTION
            case 1: ret = new SprintAction(this); break; // SPRINT ACTION
            case 2: ret = new JumpAction(this); break;
            case 3: ret = new JumpMoveAction(this); break;
            case 4: ret = new JumpSprintAction(this); break;
            case 5: ret = new SaveAction(this); break;
            case 6: ret = new BagAction(this); break;
            default: ret = new SaveAction(this); break;
        }
        return ret;
    }

    public override IEnumerable<SimpleAction> GetAvailableActions(ActionPlanningContext context)
    {
        List<SimpleAction> actions = new List<SimpleAction>();

        if (!canAct || Exhausted ||
            (context.Actor != null && !ReferenceEquals(context.Actor, this)))
        {
            return actions;
        }

        if (canMove)
        {
            for (int actionID = 0; actionID <= 4; actionID++)
            {
                actions.Add(GetBasicAction(actionID));
            }
        }
        actions.Add(GetBasicAction(5));

        foreach (IWeapon weapon in Hands.Where(weaponHands => weaponHands.Value >= 1).Select(weaponHands => weaponHands.Key))
        {
            actions.Add(weapon.GetAction(0));
            for (int skillIndex = 1; skillIndex <= weapon.SkillObjs.Count; skillIndex++)
            {
                actions.Add(weapon.GetAction(skillIndex));
            }
        }

        if (CharacterSkill != null)
        {
            for (int skillIndex = 0; skillIndex < CharacterSkill.NumberOfActions; skillIndex++)
            {
                actions.Add(CharacterSkill.GetSkillAction(skillIndex, this));
            }
        }

        return actions;
    }

    public override IEnumerable<Reaction> GetAvailableReactions(ReactionPlanningContext context)
    {
        List<Reaction> reactions = new List<Reaction>();

        if (!canReact || IsDead || Exhausted ||
            (context.Actor != null && !ReferenceEquals(context.Actor, this)))
        {
            return reactions;
        }

        reactions.Add(new DodgeReaction(this));
        foreach (IWeapon weapon in Hands.Where(weaponHands => weaponHands.Value >= 1).Select(weaponHands => weaponHands.Key))
        {
            reactions.Add(weapon.GetReaction(0));
            reactions.Add(weapon.GetReaction(2));
            for (int skillIndex = 0; skillIndex < weapon.ReactionSkillObjs.Count; skillIndex++)
            {
                reactions.Add(weapon.GetReaction(skillIndex + 3));
            }
        }

        return reactions;
    }
    public void SendTurnToDM()
    {
        List<SimpleAction> sentTurn = new List<SimpleAction>();
        foreach (SimpleAction a in declaredTurn)
        {
            sentTurn.Add(a);
        }
        List<GhostState> sentGhostStates = ghost.GetGhostStates();
        declaredTurn = new List<SimpleAction>();
        EndDeclaration(sentTurn);
        // Route through NetworkSession when networked. Offline call falls through to DuelManager directly.
        if (NetworkSession.Instance != null && NetworkSession.Instance.IsConnected)
        {
            NetworkSession.Instance.SubmitTurnLock(sentTurn, sentGhostStates, (int)DuelID);
        }
        else
        {
            dm.LockInTurn(sentTurn, ghost.GetGhostStates(), (int)DuelID);
        }
        ghost.SetGhostActive(false);
    }

    //REACTIONS
    public override void PromptReaction(List<IHitBit> toR, List<SimpleAction> turn)
    {
        heroVFX.PlaySpideySense();
        OnReactionPrompt?.Invoke(turn);
        // Debug.Log(Name + " is Reacting to " + toR.Count + " Bits.");
        toReact = toR;
        toReactTurn = turn;
        declaredReactions = new List<Reaction>();
        ghost.SetGhostActive(true);
        ghost.UpdateGhost(this);
        DecisionState = DecisionState.Reacting;
    }

    public void DeclareReaction(IHitBit currHB, Reaction reaction, out Reaction declared)
    {
        Reaction prevReaction = currHB.GetReactionFor(this);
        declared = null;
        if (prevReaction != null)
        {
            return;
        }
        declared = ghost.TryPerformReaction(reaction, currHB, toReact, toReactTurn);
        if (declared != null)
        {
            declaredReactions.Add(declared);
        }
    }

    //==================================================
    // Bag/Inventory
    //==================================================
    public void InitializeInventory(List<IWeapon> weapons)
    {
        Inventory = new IWeapon[BagSize + HandSize];
        for (int i = 0; i < Mathf.Min(HandSize + BagSize, weapons.Count); i++)
        {
            Inventory[i] = weapons[i];
        }
        _hands = new Dictionary<IWeapon, int>();
        foreach (IWeapon weapon in Inventory)
        {
            if (weapon != null)
            {
                _hands[weapon] = 0;
            }
        }

        for (int i = 0; i < HandSize; i++)
        {
            IWeapon weapon = Inventory[i];
            if (weapon != null)
            {
                _hands[weapon] = _hands.TryGetValue(weapon, out int hands) ? hands + 1 : 1;
            }
        }

        int handIndex = 0;
        foreach (KeyValuePair<IWeapon, int> weaponHands in _hands)
        {
            if (weaponHands.Value < 1) continue;

            weaponHands.Key.EquipTo(
                this,
                handIndex == 0 ? LeftHandTransform : RightHandTransform,
                handIndex);
            handIndex++;
        }
    }


    public void UnequipWeapon(IWeapon weapon)
    {
        if (!Hands.TryGetValue(weapon, out int hands) || hands < 1) return;

        _hands[weapon] = 0;
        weapon.Unequip();
    }

    public bool IsLegalBagRearrangement(Dictionary<IWeapon, int> weaponHandDictionary)
    {
        if (weaponHandDictionary == null || Inventory == null)
        {
            return false;
        }

        int inventoryWeaponCount = 0;
        int handsUsed = 0;

        foreach (IWeapon weapon in Inventory)
        {
            if (weapon == null) continue;

            inventoryWeaponCount++;
            if (weaponHandDictionary.TryGetValue(weapon, out int handsOnThisWeapon))
            {
                if (handsOnThisWeapon < 0)
                {
                    return false;
                }

                handsUsed += handsOnThisWeapon;
                if (handsUsed > HandSize)
                {
                    return false;
                }
            }
            else
            {
                return false;
            }
        }

        return weaponHandDictionary.Count == inventoryWeaponCount && handsUsed <= HandSize;
    }

    public void RearrangeBag(Dictionary<IWeapon, int> weaponHandDictionary)
    {
        if (!IsLegalBagRearrangement(weaponHandDictionary))
        {
            return;
        }

        Dictionary<IWeapon, int> newInHand = new Dictionary<IWeapon, int>(weaponHandDictionary);

        List<IWeapon> unequippedWeapons = new List<IWeapon>();
        foreach (KeyValuePair<IWeapon, int> weaponHands in _hands)
        {
            IWeapon weapon = weaponHands.Key;
            if (weaponHands.Value < 1 ||
                newInHand.TryGetValue(weapon, out int newHands) && newHands >= 1 ||
                unequippedWeapons.Exists(oldWeapon => ReferenceEquals(oldWeapon, weapon)))
            {
                continue;
            }

            weapon.Unequip();
            unequippedWeapons.Add(weapon);
        }

        _hands = newInHand;

        int handIndex = 0;
        foreach (KeyValuePair<IWeapon, int> weaponHands in _hands)
        {
            if (weaponHands.Value < 1) continue;

            IWeapon weapon = weaponHands.Key;
            weapon.EquipTo(this, handIndex == 0 ? LeftHandTransform : RightHandTransform, handIndex);
            handIndex++;
        }
    }

    private Coroutine airborneCo;
    public override void Airborne()
    {
        Debug.Log("Airborne!");
        if (toReact != null)
        {
            foreach (IHitBit hitBit in toReact)
            {
                hitBit.RemoveReaction(this);
            }
        }
        if (airborneCo != null)
        {
            StopCoroutine(airborneCo);
        }
        airborneCo = StartCoroutine(AirborneCoroutine());
    }

    private IEnumerator AirborneCoroutine()
    {
        yield return new WaitForSeconds(0.0f);

        //UP
        float elapsed = 0f;
        float arcHeight = 1f;
        float time = 1f;
        Vector3 start = ObjectTransform.position;

        while (elapsed < time * 0.5f)
        {
            float t = elapsed / time;
            float yOffset = arcHeight * 4f * (t - t * t);
            ObjectTransform.position = start + Vector3.up * yOffset;

            elapsed += Time.deltaTime;
            yield return null;
        }

        ObjectTransform.position = start + Vector3.up * arcHeight;

        //DOWN
        Vector3 end = BattleField.Instance.BoardToWorldSpace(BoardPosition);
        start = ObjectTransform.position;
        
        float gravity = Physics.gravity.y;
        float fallDistance = start.y - end.y;

        if (gravity >= 0f || fallDistance <= 0f)
        {
            ObjectTransform.position = end;
            yield break;
        }

        float fallTime = Mathf.Sqrt(2f * fallDistance / -gravity);
        Vector3 horizontalVelocity = new Vector3(
            end.x - start.x,
            0f,
            end.z - start.z
        ) / fallTime;
        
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
        airborneCo = null;
    }

    public override void ChangeActionCount(int a)
    {
        if (Exhausted) return;
        ActionCount += a;
        DuelManager.Instance.CharacterActionCountChange(this, a);
    }

    public override void Stun(int a) {
        ChangeActionCount(-a);
    }

    public override void ResetActionCount()
    {
        ActionCount = Mathf.Clamp(savedAC + 6, 0, 9);
        ghost.UpdateGhost(this);
    }

    public override void SaveActionCount()
    {
        savedAC = Mathf.Clamp(ActionCount, 0, 3);
        ActionCount = 0;
        ghost.UpdateGhost(this);
    }

    // Network-side entry: invoked on guest when a NetAnimationTrigger arrives, so the
    // guest's animator plays the same trigger host did in its resolve coroutine.
    public void ApplyAuthoritativeAnimationTrigger(string triggerName)
    {
        if (string.IsNullOrEmpty(triggerName)) return;
        if (charAnimator != null && charAnimator.Animator != null)
            charAnimator.Animator.SetTrigger(triggerName);
    }

    // Resolve-coroutine helper: fire an Animator trigger locally AND broadcast it to
    // guest. Use this in place of charAnimator.Animator.SetTrigger(name) in any
    // resolve-phase animation call that the guest needs to see (attacks, blocks,
    // hit reactions, etc.).
    public override void PlayAnimationTrigger(string triggerName)
    {
        if (string.IsNullOrEmpty(triggerName)) return;
        if (charAnimator != null && charAnimator.Animator != null)
            charAnimator.Animator.SetTrigger(triggerName);
        if (NetworkSession.Instance != null && NetworkSession.Instance.IsHost && DuelID.HasValue)
            NetworkSession.Instance.BroadcastAnimationTrigger((int)DuelID, triggerName);
    }

    private Vector3 ClosestEnemyDir()
    {
        Hero closest = null;
        float minDistSq = float.MaxValue;

        foreach (Hero hero in DuelManager.Instance.ActiveActorsList())
        {
            if (hero.TeamID != TeamID)
            {
                float distSq = (hero.ObjectTransform.position - this.ObjectTransform.position).sqrMagnitude;
                if (distSq < minDistSq)
                {
                    minDistSq = distSq;
                    closest = hero;
                }
            }
        }
        if (closest == null)
        {
            return ObjectTransform.forward;
        }

        Vector3 dir = closest.ObjectTransform.position - ObjectTransform.position;
        dir.y = 0f;
        return dir;
    }
    private Coroutine currRotation;
    public void FaceClosestEnemy()
    {
        Vector3 dir = ClosestEnemyDir();
        if (currRotation != null)
        {
            StopCoroutine(currRotation);
        }
        currRotation = StartCoroutine(RotateTowardsDirection(dir));
    }

    public override void FaceTransform(Transform t)
    {
        Vector3 dir = t.position - ObjectTransform.position;
        dir.y = 0f;
        if (currRotation != null)
        {
            StopCoroutine(currRotation);
        }
        currRotation = StartCoroutine(RotateTowardsDirection(dir));
    }

    public override void FaceDirection(Vector2Int direction)
    {
        Vector3 dir = BattleField.Instance.BoardToWorldDirection(direction);
        if (currRotation != null)
        {
            StopCoroutine(currRotation);
        }
        currRotation = StartCoroutine(RotateTowardsDirection(dir));
    }

    public override Vector3 GetProjectileSpawnPoint(Vector3 targetPos)
    {
        Vector3 dir = targetPos - ObjectTransform.position;
        return GetModelCenter() + dir.normalized * 1.5f;
    }

    public override Vector3 GetModelCenter()
    {
        return ObjectTransform.position + Vector3.up * 1.6f;
    }

    public override void FacePosition(Vector3 position)
    {
        Vector3 dir = position - ObjectTransform.position;
        dir.y = 0f;
        if (currRotation != null)
        {
            StopCoroutine(currRotation);
        }
        currRotation = StartCoroutine(RotateTowardsDirection(dir));
    }

    public void FaceClosestEnemyInstant()
    {
        Vector3 dir = ClosestEnemyDir();
        ObjectTransform.rotation = Quaternion.LookRotation(dir) * Quaternion.Euler(0, -90f, 0);
    }

    private float rotateSpeed = 360f;
    private IEnumerator RotateTowardsDirection(Vector3 direction)
    {
        Quaternion targetRot = Quaternion.LookRotation(direction) * Quaternion.Euler(0, -90f, 0);

        while (Quaternion.Angle(ObjectTransform.rotation, targetRot) > 0.1f)
        {
            ObjectTransform.rotation = Quaternion.RotateTowards(
                ObjectTransform.rotation,
                targetRot,
                rotateSpeed * Time.deltaTime
            );

            yield return null;
        }

        ObjectTransform.rotation = targetRot;
    }

    public class HeroStanceBreak : EventOnActor
    {
        private Hero hero;
        public Actor ActionUser => hero;
        public HeroStanceBreak(Hero h)
        {
            hero = h;
        }
        public IEnumerator ResolveCoroutine
        {
            get {
                hero.VFXController.StunnedParticles.gameObject.SetActive(true);
                yield return new WaitForSeconds(0.75f);
                hero.ChangeActionCount(-1 * hero.ActionCount);
                DuelManager.Instance.ExhaustPlayerImmediate(hero);
                
                hero.OnStanceBreak?.Invoke();
                yield return new WaitForSeconds(0.5f);
            }   
        }
    }

    public class HeroStanceBreakRecovery : EventOnActor
    {
        private Hero hero;
        public Actor ActionUser => hero;
        public HeroStanceBreakRecovery(Hero h)
        {
            hero = h;
        }

        public IEnumerator ResolveCoroutine
        {
            get {
                Debug.Log("Recovered from Stance Break");
                hero.VFXController.StunnedParticles.gameObject.SetActive(false);
                hero.RestorePoise(hero.MaxPoise);
                hero.IsStanceBroken = false;
                yield return new WaitForSeconds(1f);
            }   
        }
    }

    public class HeroDeath : EventOnActor
    {
        private Hero hero;
        public Actor ActionUser => hero;
        public HeroDeath(Hero h)
        {
            hero = h;
        }
        public IEnumerator ResolveCoroutine
        {
            get {
                hero.RemoveAllBuffs();
                yield return new WaitForSeconds(1f);
                hero.CharAnimator.PlayDeath();
                yield return new WaitForSeconds(1.8f);
                hero.VFXController.Dissolve(2f);           
                yield return new WaitForSeconds(2f);
                hero.Die();
                DuelManager.Instance.RemoveCharacterFromPlay(hero);
                hero.OnDeath.Invoke();
                hero.ObjectTransform.gameObject.SetActive(false);
            }
        }
    }

    public static Transform FindChildRecursive(Transform parent, string targetName)
    {
        foreach (Transform child in parent)
        {
            if (child.name == targetName)
                return child;

            Transform found = FindChildRecursive(child, targetName);

            if (found != null)
                return found;
        }

        return null;
    }
}


public class Hand
{
    public IWeapon inThisHand {get; private set; }
    public Transform handTransform;
    public Hand()
    {
        
    }
}


public enum FocusType
{
    Block,
    Dodge,
    Parry
}
