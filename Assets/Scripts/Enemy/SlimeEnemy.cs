using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class SlimeEnemy : Actor
{
    //==================================================
    // Serialized
    //==================================================
    [SerializeField] private Ghost actorGhost;
    [SerializeField] private CharacterAnimator charAnimator;
    [SerializeField] private List<BasicWeapon> weapons;
    public override CharacterAnimator CharAnimator => charAnimator;
    [SerializeField] private Transform ModelObject;
    public override Transform ObjectTransform { get => ModelObject; }
    [SerializeField] private HeroVFX heroVFX;
    public override HeroVFX VFXController => heroVFX;
    [SerializeField] private SlimeVFX slimeVFX;
    [SerializeField] private SkinnedMeshRenderer modelRenderer;
    public SkinnedMeshRenderer ModelRenderer { get => modelRenderer; }
    //==================================================
    // Core Resources
    //==================================================
    public ResourceField HpField { get; private set; }
    public ResourceField StmField { get; private set; }
    public ResourceField PoiseField { get; private set; }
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

    public override Ghost ghost
    {
        get => actorGhost;
        protected set => actorGhost = value;
    }

    //==================================================
    // Bag/Inventory
    //==================================================
    public override IWeapon[] Inventory { 
        get
        {
            return weapons.ToArray();
        }
        protected set
        {
            
        }
    }

    protected override void Awake()
    {
        base.Awake();

        int maxHP = 100 + 10 * VIT;
        int maxSTM = 50;
        int maxPoise = 60 + 3 * RES;    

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

        //ghost = Instantiate(TokenManager.Instance.Ghost, this.transform.GetChild(0).position, this.transform.GetChild(0).rotation, this.transform).GetComponent<Ghost>();
    }

    protected override void SetInitialFocus()
    {
        DodgeFocusField = new ResourceField(1) { IsAuthoritative = ResourceAuthorityGate };
        BlockFocusField = new ResourceField(2) { IsAuthoritative = ResourceAuthorityGate };
        ParryFocusField = new ResourceField(1) { IsAuthoritative = ResourceAuthorityGate };
    }
    public override void StartTurn()
    {
        ghost.UpdateGhost(this);
        base.StartTurn();
    }

    public override void StartRound(int roundNum)
    {
        base.StartRound(roundNum);
        if (IsStanceBroken)
        {
            DuelManager.Instance.AddRoundStartResolvable(
                new ActorStanceBreakRecovery(this));
        }
    }

    public override void Spawn(Vector2Int boardLoc)
    {
        base.Spawn(boardLoc);

        ghost.UpdateGhost(this);
        ghost.SetGhostActive(false);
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

        foreach (IWeapon weapon in weapons)
        {
            Hands.Add(weapon, 1);
            weapon.AssignPlayer(this);
        }

        Debug.Log("DF" + DodgeFocus);
        heroVFX.Initialize(this);
        charAnimator.Initialize(this);

        declaredTurn = new List<SimpleAction>();
    }

    public override void AssignActorData(ActorData actorData)
    {
        this.actorData = actorData;
    }


    public override event System.Action<List<SimpleAction>> OnDeclareTurn;
    public override event System.Action<List<Reaction>> OnCommitsReaction;
    public event System.Action<SimpleAction> OnAddAction;
    public event System.Action<SimpleAction> OnRemoveAction;


    private List<SimpleAction> declaredTurn = new List<SimpleAction>();
    public override IReadOnlyList<SimpleAction> DeclaredActions => declaredTurn;
    private List<Reaction> declaredReactions = new List<Reaction>();
    public override IReadOnlyList<Reaction> DeclaredReactions => declaredReactions;

    public override SimpleAction GetBasicAction(int ID)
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

    public override IEnumerable<SimpleAction> GetAvailableActions(ActionPlanningContext context)
    {
        List<SimpleAction> availableActions = new List<SimpleAction>();
        if (canMove)
        {
            for (int actionID = 0; actionID <= 4; actionID++)
            {
                availableActions.Add(GetBasicAction(actionID));
            }
        }
        return availableActions;
    }

    public override IEnumerable<Reaction> GetAvailableReactions(ReactionPlanningContext context)
    {
        yield break;
    }

    public override void PromptTurn()
    {
        base.PromptTurn();
        declaredTurn = new List<SimpleAction>();
    }

    public override void PromptReaction(List<IHitBit> toR, List<SimpleAction> turn)
    {
        base.PromptReaction(toR, turn);
        heroVFX.PlaySpideySense();
        declaredReactions = new List<Reaction>();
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

    public void EndDeclaration(List<SimpleAction> l)
    {
        OnDeclareTurn?.Invoke(l);
        DecisionState = DecisionState.Waiting;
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
    }

    protected override void HandleStanceBreak()
    {
        heroVFX.PlayStanceBreakVFX();
        charAnimator.NextHitNoShakeAndDelay();
        DuelManager.Instance.TimePulse(0.2f, 2f, 0.1f);
        DuelManager.Instance.AddFillerTime(1f);
        StartCoroutine(WaitStanceBreakText());
        DuelManager.Instance.DispatchCoroutine(new ActorStanceBreak(this).ResolveCoroutine);
    }
    
    public class ActorStanceBreak : EventOnActor
    {
        private Actor actor;
        public Actor ActionUser => actor;
        public ActorStanceBreak(Actor a)
        {
            actor = a;
        }
        public IEnumerator ResolveCoroutine
        {
            get {
                actor.VFXController.StunnedParticles.gameObject.SetActive(true);
                yield return new WaitForSeconds(0.75f);
                actor.ChangeActionCount(-1 * actor.ActionCount);
                DuelManager.Instance.ExhaustPlayerImmediate(actor);
                
                actor.RaiseStanceBreak();
                yield return new WaitForSeconds(0.5f);
            }   
        }
    }

    public override IResolvable DeathResovable => new SlimeDeath(this, slimeVFX);
    public class SlimeDeath : EventOnActor
    {
        private Actor actor;
        public Actor ActionUser => actor;
        private SlimeVFX slimeVFX;
        public SlimeDeath(Actor a, SlimeVFX svfx)
        {
            actor = a;
            slimeVFX = svfx;
        }
        public IEnumerator ResolveCoroutine
        {
            get {
                ActionUser.RemoveAllBuffs();
                slimeVFX.DeathPulse.Play();
                yield return new WaitForSeconds(1.5f);
                Instantiate(slimeVFX.DeathExplosion, actor.GetModelCenter(), Quaternion.identity);
                ActionUser.Die();
                DuelManager.Instance.RemoveCharacterFromPlay(ActionUser);
                ActionUser.ObjectTransform.gameObject.SetActive(false);
            }
        }
    }
    protected override float ModelCenterHeight => 0.8f;
    protected override float ProjectileSpawnForwardOffset => 1f;
}
