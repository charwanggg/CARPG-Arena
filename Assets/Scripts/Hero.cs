using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Unity.Mathematics;
using UnityEngine;

public class Hero : Actor
{
    //==================================================
    // Serialized
    //==================================================
    [Header("Information")]
    [SerializeField] private string _name;
    private ICharacterSkill CharacterSkill;

    [Header("Model & Animations")]
    [SerializeField] private RiggedMiniAnimator charAnimator;
    public override MiniAnimator CharAnimator => charAnimator;
    [SerializeField] private Transform ModelObject;
    public override Transform ObjectTransform { get => ModelObject; }
    [SerializeField] private HeroVFX heroVFX;
    public override HeroVFX VFXController => heroVFX;
    [SerializeField] private SkinnedMeshRenderer modelRenderer;
    public SkinnedMeshRenderer ModelRenderer { get => modelRenderer; }
    private Sprite icon;
    public override Sprite Icon => icon;

    [Header("Autofilled")]    
    [SerializeField] private Transform LeftHandTransform;
    [SerializeField] private Transform RightHandTransform;
    public override Ghost ghost { get; protected set; }


    //==================================================
    // Core Resources
    //==================================================
    public ResourceField HpField { get; private set; }
    public ResourceField StmField { get; private set; }
    public ResourceField PoiseField { get; private set; }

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
    public override int MaxPoise => PoiseField.Max;

    public override float DMGnegation
    {
        get => DFS * 0.01f;
    }

    //==================================================
    // Inventory & Bag
    //==================================================
    public override Dictionary<IWeapon, int> Hands => _hands;
    public Dictionary<IWeapon, int> _hands;
    public override int HandSize => 2;
    public override int BagSize => END / 10;


    protected override void Awake()
    {
        base.Awake();

        int maxHP = 50 + 10 * VIT;
        int maxSTM = 75 + 5 * END;
        int maxPoise = 35 + 3 * RES;

        HpField = new ResourceField(maxHP, 0, maxHP) { IsAuthoritative = ResourceAuthorityGate };
        StmField = new ResourceField(maxSTM, 0, maxSTM) { IsAuthoritative = ResourceAuthorityGate };
        PoiseField = new ResourceField(maxPoise, 0, maxPoise) { IsAuthoritative = ResourceAuthorityGate };
        // Adapt the unified ResourceField.OnChanged surface back to the existing
        // per-stat events so subscribers (UI, ghost, network listeners) keep their
        // current contracts. The deepening is internal; the external event API
        // is unchanged. Exhaust-on-zero and death are routed through here so they
        // fire for both authoritative damage and incoming network deltas on guest.
        HpField.OnChanged += (prev, curr) =>
        {
            RaiseHealthChanged(curr, prev, HpField.Max);
            if (curr <= 0) HandleDeath();
        };
        StmField.OnChanged += (prev, curr) => RaiseSTMChanged(curr - prev);
        PoiseField.OnChanged += (prev, curr) => RaisePoiseChanged(curr - prev);

        DecisionState = DecisionState.Waiting;

        //LeftHandTransform = FindChildRecursive(ObjectTransform, "DEF-hand.L");
        LeftHandTransform = FindChildRecursive(ObjectTransform, "WeaponSocket_l");
        //LeftHandTransform = FindChildRecursive(ObjectTransform, "DEF-hand.r");
        RightHandTransform = FindChildRecursive(ObjectTransform, "WeaponSocket_r");

        ghost = Instantiate(TokenManager.Instance.Ghost, this.transform.GetChild(0).position, this.transform.GetChild(0).rotation, this.transform).GetComponent<Ghost>();

        modelRenderer = this.GetComponentInChildren<SkinnedMeshRenderer>();
    }

    public override ResourceField FieldFor(StatKind kind)
    {
        switch (kind)
        {
            case StatKind.HP: return HpField;
            case StatKind.STM: return StmField;
            case StatKind.Poise: return PoiseField;
            default: return base.FieldFor(kind);
        }
    }
    /*BOARD*/
    public override void Spawn(Vector2Int boardLoc)
    {
        base.Spawn(boardLoc);

        ghost.UpdateGhost(this);
        ghost.SetGhostActive(false);
        DuelManager.Instance.OnBeginResolve += () => {
            ActionCount = ghost.ActionCount;
        };
        ObjectTransform.rotation = Quaternion.LookRotation(ClosestEnemyDir()) * FacingRotationOffset;

        DuelManager.Instance.OnResolvableEnd += (a) =>
        {
            if (a is Movement)
            {
                FaceClosestEnemy();
            }
        };

        // DuelManager.Instance.OnResolutionEnded += (a) =>
        // {
        //     FaceClosestEnemy();
        // };

        heroVFX.Initialize(this);
        charAnimator.Initialize(this);

        declaredTurn = new List<SimpleAction>();
    }
    public HuskData HuskData => _huskData;
    private HuskData _huskData;
    public void AssignHuskData(HuskData huskData)
    {
        _huskData = huskData;
        _name = huskData.name;
        ModelRenderer.material = huskData.material;
        icon = huskData.Icon;
        MiniAnimator.SetIdle(ghost.GhostAnimator, huskData.idlePose);
        charAnimator.SetIdle(huskData.idlePose);
    }

    /*EVENTS*/

    //Player Input
    public override event System.Action<List<SimpleAction>> OnDeclareTurn;
    public override event System.Action<List<Reaction>> OnDeclareReaction;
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
    public override void EndReactionDeclaration()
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

    protected override void HandleStanceBreak()
    {
        base.HandleStanceBreak();
        heroVFX.PlayStanceBreakVFX();
        charAnimator.NextHitNoShakeAndDelay();
        DuelManager.Instance.TimePulse(0.2f, 2f, 0.1f);
        DuelManager.Instance.AddFillerTime(1f);
        StartCoroutine(WaitStanceBreakText());
        DuelManager.Instance.DispatchCoroutine(new HeroStanceBreak(this).ResolveCoroutine);
    }

    public IEnumerator WaitStanceBreakText()
    {
        yield return new WaitForSecondsRealtime(0.7f);
        DuelManager.Instance.CharacterSpecialStatus(this, "Stance Break");
    }
    protected override void HandleDeath()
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

        duelManager.InsertActionAt(new ActorDeath(this), deathIndex);
    }

    

    /*ACTIONS*/
    private List<SimpleAction> declaredTurn = new List<SimpleAction>();
    public override IReadOnlyList<SimpleAction> DeclaredActions => declaredTurn;
    private List<IHitBit> toReact;
    private List<SimpleAction> toReactTurn;
    private List<Reaction> declaredReactions = new List<Reaction>();
    public override IReadOnlyList<Reaction> DeclaredReactions => declaredReactions;
    public override void PromptTurn()
    {
        base.PromptTurn();
        declaredTurn = new List<SimpleAction>();
    }
    public override void DeclareAction(SimpleAction action)
    {
        if (DecisionState == DecisionState.Acting)
        {
            int i = DeclaredActions.Count - 1;
            if (i >= 0 && DeclaredActions[DeclaredActions.Count - 1] is EndsTurn)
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

        // if (CharacterSkill != null)
        // {
        //     for (int skillIndex = 0; skillIndex < CharacterSkill.NumberOfActions; skillIndex++)
        //     {
        //         actions.Add(CharacterSkill.GetSkillAction(skillIndex, this));
        //     }
        // }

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
    public override void SendTurnToDM()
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
            DuelManager.Instance.LockInTurn(sentTurn, ghost.GetGhostStates(), (int)DuelID);
        }
        ghost.SetGhostActive(false);
    }

    //REACTIONS
    public override void PromptReaction(List<IHitBit> toR, List<SimpleAction> turn)
    {
        base.PromptReaction(toR, turn);
        heroVFX.PlaySpideySense();
        declaredReactions = new List<Reaction>();
        ghost.SetGhostActive(true);
        ghost.UpdateGhost(this);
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

            weaponHands.Key.EquipToHero(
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
            weapon.EquipToHero(this, handIndex == 0 ? LeftHandTransform : RightHandTransform, handIndex);
            handIndex++;
        }
    }

    public override void Airborne()
    {
        if (toReact != null)
        {
            foreach (IHitBit hitBit in toReact)
            {
                hitBit.RemoveReaction(this);
            }
        }
        base.Airborne();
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
                
                hero.RaiseStanceBreak();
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
