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
    [SerializeField] private CharacterAnimator charAnimator;
    [SerializeField] private RiggedMiniAnimator riggedMiniAnimator;
    [SerializeField] private List<WeaponStance> AnimationStances;
    public AnimationClip CurrentPose { get; private set; }
    public override CharacterAnimator CharAnimator => charAnimator;
    public override RiggedMiniAnimator RiggedMiniAnimator => riggedMiniAnimator;
    [SerializeField] private Transform ModelObject;
    public override Transform ObjectTransform { get => ModelObject; }
    [SerializeField] private Transform WeaponBag;
    public Transform BagTransform { get => WeaponBag; }
    [SerializeField] private HeroVFX heroVFX;
    public override HeroVFX VFXController => heroVFX;
    [SerializeField] private SkinnedMeshRenderer modelRenderer;
    public SkinnedMeshRenderer ModelRenderer { get => modelRenderer; }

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

        DecisionState = DecisionState.Waiting;

        //LeftHandTransform = FindChildRecursive(ObjectTransform, "DEF-hand.L");
        LeftHandTransform = FindChildRecursive(ObjectTransform, "WeaponSocket_l");
        //LeftHandTransform = FindChildRecursive(ObjectTransform, "DEF-hand.r");
        RightHandTransform = FindChildRecursive(ObjectTransform, "WeaponSocket_r");

        GameObject g = Instantiate(GeneralInfoManager.Instance.Ghost, this.transform.GetChild(0).position, this.transform.GetChild(0).rotation, this.transform);
        ghost = g.GetComponent<Ghost>();
        InitializeInventory(new List<IWeapon>());

        modelRenderer = this.GetComponentInChildren<SkinnedMeshRenderer>();
    }

    protected override void InitialStatSetUp()
    {
        int maxHP = 80 + 8 * VIT;
        int maxSTM = 75 + 5 * END;
        int maxPoise = 50 + 2 * RES;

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
        // DuelManager.Instance.OnBeginResolve += () => {
        //     ActionCount = ghost.ActionCount;
        // };
        ObjectTransform.rotation = Quaternion.LookRotation(ClosestEnemyDir()) * FacingRotationOffset;

        DuelManager.Instance.OnResolvableEnd += (a) =>
        {
            if (a is Movement)
            {
                FaceClosestEnemy();
            }
        };

        DuelManager.Instance.OnRoundStart += (roundNum) =>
        {
            
        };

        // DuelManager.Instance.OnResolutionEnded += (a) =>
        // {
        //     FaceClosestEnemy();
        // };

        heroVFX.Initialize(this);
        charAnimator.Initialize(this);

        declaredTurn = new List<SimpleAction>();        
    }
    public override void AssignActorData(ActorData actorData)
    {
        this.actorData = actorData;
        ModelRenderer.material = actorData.material;
        riggedMiniAnimator.SetMaterial(actorData.material);
        UpdateWeaponStance();
    }

    /*EVENTS*/

    //Player Input
    public override event System.Action<List<SimpleAction>> OnDeclareTurn;
    public override event System.Action<List<Reaction>> OnCommitsReaction;
    public event System.Action<SimpleAction> OnAddAction;
    public event System.Action<SimpleAction> OnRemoveAction;
    public event System.Action<string> OnMessage;

    public void HandleOnMessage(string message)
    {
        OnMessage?.Invoke(message);
    }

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

        OnCommitsReaction?.Invoke(null);
        DecisionState = DecisionState.Waiting;
        ghost.SetGhostActive(false);
    }
    public override void StartRound(int roundNum)
    {
        Exhausted = false;
        base.StartRound(roundNum);
        if (IsStanceBroken)
        {
            DuelManager.Instance.AddRoundStartResolvable(new ActorStanceBreakRecovery(this));
        }
    }

    public override void EndRound(int roundNum)
    {
        base.EndRound(roundNum);
    }

    protected override void HandleStanceBreak()
    {
        base.HandleStanceBreak();
        RiggedMiniAnimator.PlayStanceBreak();
        DuelManager.Instance.DispatchCoroutine(new HeroStanceBreak(this).ResolveCoroutine);
    }

    public override IResolvable DeathResovable => new ActorDeath(this);
    /*ACTIONS*/
    private List<SimpleAction> declaredTurn = new List<SimpleAction>();
    public override IReadOnlyList<SimpleAction> DeclaredActions => declaredTurn;
    private List<Reaction> declaredReactions = new List<Reaction>();
    public override IReadOnlyList<Reaction> DeclaredReactions => declaredReactions;
    public override void PromptTurn()
    {
        declaredTurn = new List<SimpleAction>();
        base.PromptTurn();
    }
    public override void DeclareAction(SimpleAction action)
    {
        TryDeclareAction(action, out _);
    }

    public bool TryDeclareAction(SimpleAction action, out ActionFailure failure)
    {
        failure = ActionFailure.NotActing;
        if (DecisionState == DecisionState.Acting)
        {
            int i = DeclaredActions.Count - 1;
            if (i >= 0 && DeclaredActions[DeclaredActions.Count - 1] is EndsTurn)
            {
                HandleOnMessage("Previous Action Ends Turn.\nCannot Declare More Actions.");
                failure = ActionFailure.TurnEnded;
                return false;
            }

            bool success = ghost.TryPerformAction(action, out failure);

            if (success)
            {
                OnAddAction?.Invoke(action);
                declaredTurn.Add(action);
            }
            return success;
        }
        return false;
    }
    protected override void OnBuffApplied(Buff b) => BroadcastBuffIfHost(b, isApply: true);
    protected override void OnBuffRemoved(Buff b) => BroadcastBuffIfHost(b, isApply: false);

    private void BroadcastBuffIfHost(Buff b, bool isApply)
    {
        if (NetworkSession.Instance == null || !NetworkSession.Instance.IsHost) return;
        if (!DuelID.HasValue) return;
        int buffID = BuffRegistry.GetID(b);
        if (buffID < 0) return;
        NetworkSession.Instance.BroadcastBuffEvent((int)DuelID, isApply, buffID, b);
    }

    // Network-side entries: bypass the gameplay gate. Used by NetworkSession on guest
    // when a NetBuffEvent arrives. buffID is the BuffRegistry stable ID.
    private readonly Dictionary<int, Buff> networkBuffs = new Dictionary<int, Buff>();

    public void ApplyAuthoritativeBuffApply(int instanceID, string name, bool isPositive,
        bool removeable, ulong typeMask, float[] modifiers)
    {
        if (networkBuffs.ContainsKey(instanceID)) return;
        var buff = new NetworkBuffMirror(instanceID, name, isPositive, removeable, typeMask, modifiers);
        networkBuffs[instanceID] = buff;
        ApplyBuffInternal(buff);
    }

    public void ApplyAuthoritativeBuffRemove(int instanceID)
    {
        if (!networkBuffs.TryGetValue(instanceID, out Buff buff)) return;
        networkBuffs.Remove(instanceID);
        RemoveBuffInternal(buff);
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
        if (ID == 1) return new DodgeReaction(this) { NetworkID = ID };
        int skillID = ID % 10;
        int wID = ID / 10 - 1;
        if (wID < 0 || wID >= Inventory.Length || Inventory[wID] == null) return null;
        IWeapon weapon = Inventory[wID];
        Reaction reaction = weapon.GetReaction(skillID);
        reaction.NetworkID = ID;
        return reaction;
    }

    public int GetReactionNetworkID(IWeapon weapon, int skillID)
    {
        for (int i = 0; i < Inventory.Length; i++)
            if (ReferenceEquals(Inventory[i], weapon)) return (i + 1) * 10 + skillID;
        return -1;
    }

    public IReadOnlyList<NetReactionSelection> GetDeclaredNetworkReactions()
    {
        var selections = new List<NetReactionSelection>();
        if (declaredReactions == null || toReact == null) return selections;
        foreach (Reaction reaction in declaredReactions)
        {
            int hitIndex = reaction.AffectedHitBits.Count > 0 ? toReact.IndexOf(reaction.AffectedHitBits[0]) : -1;
            if (reaction.NetworkID >= 0 && hitIndex >= 0)
                selections.Add(new NetReactionSelection { reactionID = reaction.NetworkID, hitBitIndex = hitIndex });
        }
        return selections;
    }

    public bool TryDeclareNetworkReaction(int reactionID, int hitBitIndex)
    {
        if (toReact == null || hitBitIndex < 0 || hitBitIndex >= toReact.Count) return false;
        Reaction reaction = GetReactionByID(reactionID);
        if (reaction == null) return false;
        DeclareReaction(toReact[hitBitIndex], reaction, out Reaction declared);
        return declared != null;
    }
    public override SimpleAction GetBasicAction(int ID)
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
        actions.Add(GetBasicAction(6));

        foreach (IWeapon weapon in context.Hands
                     .Where(weaponHands => weaponHands.Value >= 1)
                     .Select(weaponHands => weaponHands.Key))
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

        foreach (KeyValuePair<IWeapon, int> weaponHands in _hands)
        {
            if (weaponHands.Value < 1)
            {
                BasicWeapon baggedWeapon = (BasicWeapon) weaponHands.Key;
                baggedWeapon.transform.SetParent(WeaponBag);
                baggedWeapon.gameObject.SetActive(false);
                continue;
            }

            weaponHands.Key.EquipTo(this);
        }

        UpdateWeaponStance();
    }

    public void UnequipWeapon(IWeapon weapon)
    {
        if (!Hands.TryGetValue(weapon, out int hands) || hands < 1) return;

        _hands[weapon] = 0;
        weapon.Unequip();
        UpdateWeaponStance();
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
            ((BasicWeapon) weapon).transform.SetParent(WeaponBag);
        }

        _hands = newInHand;

        foreach (KeyValuePair<IWeapon, int> weaponHands in _hands)
        {
            if (weaponHands.Value < 1)
            {
                continue;
            }

            IWeapon weapon = weaponHands.Key;
            weapon.EquipTo(this);
        }

        UpdateWeaponStance();
    }

    public override void Airborne()
    {
        RemovePendingReactions();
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


    public void UpdateWeaponStance()
    {
        GetEquippedWeaponSlots(out IWeapon weapon1, out IWeapon weapon2);

        if (IsNamedPair(weapon1, weapon2, "Shield", "Pike"))
        {
            SetUpShieldSpearStance(weapon1, weapon2);
        }
        else if ((IsWeaponNamed(weapon1, "Shield") && IsNonShieldMelee(weapon2)) ||
                 (IsWeaponNamed(weapon2, "Shield") && IsNonShieldMelee(weapon1)))
        {
            SetUpShieldMeleeStance(weapon1, weapon2);
        }
        else if (BothHandsHold(weapon1, weapon2, "Claymore"))
        {
            SetUpClaymoreStance(weapon1);
        }
        else if (BothHandsHold(weapon1, weapon2, "Crossbow"))
        {
            SetUpCrossbowStance(weapon1);
        }
        else if (BothHandsHold(weapon1, weapon2, "Rifle"))
        {
            SetUpRifleStance(weapon1);
        }
        else if (BothHandsHold(weapon1, weapon2, "Longbow") ||
                 BothHandsHold(weapon1, weapon2, "Sling"))
        {
            SetUpBowSlingStance(weapon1);
        }
        else if (IsTypeAndNamedPair(weapon1, weapon2, WeaponType.Magic, "Ring"))
        {
            SetUpRingMagicStance(weapon1, weapon2);
        }
        else if (IsTypeAndNamedPair(weapon1, weapon2, WeaponType.Magic, "Wand") ||
                 IsTypeAndNamedPair(weapon1, weapon2, WeaponType.Magic, "Staff"))
        {
            SetUpWandMagicStance(weapon1, weapon2);
        }
        else if (IsWeaponNamed(weapon1, "Handgun") || IsWeaponNamed(weapon2, "Handgun"))
        {
            SetUpGunOtherStance(weapon1, weapon2);
        }
        else if (IsNonShieldMelee(weapon1) && IsNonShieldMelee(weapon2))
        {
            SetUpMeleeMeleeStance(weapon1, weapon2);
        }
        else
        {
            SetUpDefaultStance(weapon1, weapon2);
        }
    }

    public void SetUpShieldSpearStance(IWeapon weapon1, IWeapon weapon2)
    {
        SetUpNamedWeaponRightStance("Shield Spear", weapon1, weapon2, "Shield");
    }

    public void SetUpShieldMeleeStance(IWeapon weapon1, IWeapon weapon2)
    {
        SetUpNamedWeaponRightStance("Shield Melee", weapon1, weapon2, "Shield");
    }

    public void SetUpClaymoreStance(IWeapon claymore)
    {
        SetUpStance("Claymore", claymore, null);
    }

    public void SetUpBowSlingStance(IWeapon bow)
    {
        SetUpStance("Bow Sling", bow, null);
    }

    public void SetUpCrossbowStance(IWeapon crossbow)
    {
        SetUpStance("Crossbow", crossbow, null);
    }

    public void SetUpRifleStance(IWeapon rifle)
    {
        SetUpStance("Rifle", rifle, null);
    }

    public void SetUpGunOtherStance(IWeapon weapon1, IWeapon weapon2)
    {
        SetUpNamedWeaponRightStance("Gun Other", weapon1, weapon2, "Handgun");
    }

    public void SetUpRingMagicStance(IWeapon weapon1, IWeapon weapon2)
    {
        SetUpNamedWeaponRightStance("Ring Magic", weapon1, weapon2, "Ring");
    }

    public void SetUpWandMagicStance(IWeapon weapon1, IWeapon weapon2)
    {
        if (IsWeaponNamed(weapon1, "Wand") || IsWeaponNamed(weapon1, "Staff"))
        {
            SetUpStance("Wand Magic", weapon2, weapon1);
            return;
        }

        SetUpStance("Wand Magic", weapon1, weapon2);
    }

    public void SetUpMeleeMeleeStance(IWeapon weapon1, IWeapon weapon2)
    {
        SetUpStance("Melee Melee", weapon1, weapon2);
    }

    public void SetUpDefaultStance(IWeapon weapon1, IWeapon weapon2)
    {
        SetUpStance("Default", weapon1, weapon2);
    }

    private void SetUpNamedWeaponLeftStance(
        string stanceName,
        IWeapon weapon1,
        IWeapon weapon2,
        string leftWeaponName)
    {
        if (IsWeaponNamed(weapon1, leftWeaponName))
        {
            SetUpStance(stanceName, weapon1, weapon2);
            return;
        }

        SetUpStance(stanceName, weapon2, weapon1);
    }

    private void SetUpNamedWeaponRightStance(
        string stanceName,
        IWeapon weapon1,
        IWeapon weapon2,
        string rightWeaponName)
    {
        if (IsWeaponNamed(weapon2, rightWeaponName))
        {
            SetUpStance(stanceName, weapon1, weapon2);
            return;
        }

        SetUpStance(stanceName, weapon2, weapon1);
    }

    private void SetUpStance(string stanceName, IWeapon leftWeapon, IWeapon rightWeapon)
    {
        WeaponStance stance = AnimationStances != null
            ? AnimationStances.FirstOrDefault(candidate =>
                string.Equals(candidate.Name, stanceName, StringComparison.OrdinalIgnoreCase))
            : default;

        CurrentPose = stance.idle;
        riggedMiniAnimator?.SetIdle(CurrentPose);

        leftWeapon?.FollowHand(LeftHandTransform, 0);
        if (rightWeapon != null && !ReferenceEquals(rightWeapon, leftWeapon))
        {
            rightWeapon.FollowHand(RightHandTransform, 1);
        }

        VFXController.WeaponStanceVFX.Play();
    }

    private void GetEquippedWeaponSlots(out IWeapon firstWeapon, out IWeapon secondWeapon)
    {
        firstWeapon = null;
        secondWeapon = null;

        if (_hands == null) return;

        foreach (KeyValuePair<IWeapon, int> weaponHands in _hands)
        {
            if (weaponHands.Key == null || weaponHands.Value < 1) continue;

            if (firstWeapon == null)
            {
                firstWeapon = weaponHands.Key;
                if (weaponHands.Value >= 2)
                {
                    secondWeapon = weaponHands.Key;
                    return;
                }
            }
            else
            {
                secondWeapon = weaponHands.Key;
                return;
            }
        }
    }

    private static bool IsNamedPair(
        IWeapon firstWeapon,
        IWeapon secondWeapon,
        string firstName,
        string secondName)
    {
        return (IsWeaponNamed(firstWeapon, firstName) && IsWeaponNamed(secondWeapon, secondName)) ||
               (IsWeaponNamed(firstWeapon, secondName) && IsWeaponNamed(secondWeapon, firstName));
    }

    private static bool IsTypeAndNamedPair(
        IWeapon firstWeapon,
        IWeapon secondWeapon,
        WeaponType otherType,
        string namedWeapon)
    {
        return !ReferenceEquals(firstWeapon, secondWeapon) &&
               ((IsWeaponType(firstWeapon, otherType) && IsWeaponNamed(secondWeapon, namedWeapon)) ||
                (IsWeaponType(secondWeapon, otherType) && IsWeaponNamed(firstWeapon, namedWeapon)));
    }

    private static bool BothHandsHold(IWeapon firstWeapon, IWeapon secondWeapon, string weaponName)
    {
        return ReferenceEquals(firstWeapon, secondWeapon) &&
               IsWeaponNamed(firstWeapon, weaponName);
    }

    private static bool IsNonShieldMelee(IWeapon weapon)
    {
        return IsWeaponType(weapon, WeaponType.Melee) &&
               !IsWeaponNamed(weapon, "Shield");
    }

    private static bool IsWeaponType(IWeapon weapon, WeaponType weaponType)
    {
        return weapon != null && weapon.WeaponInfo != null &&
               weapon.WeaponInfo.weaponType == weaponType;
    }

    private static bool IsWeaponNamed(IWeapon weapon, string weaponName)
    {
        if (weapon == null || weapon.WeaponInfo == null)
        {
            return false;
        }

        return string.Equals(weapon.WeaponName, weaponName, StringComparison.OrdinalIgnoreCase) ||
               string.Equals(weapon.WeaponInfo.DisplayName, weaponName, StringComparison.OrdinalIgnoreCase);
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


[System.Serializable]
public struct WeaponStance
{
    public string Name;
    public AnimationClip idle;
}
