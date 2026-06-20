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
    private int _ac;
    public override int ActionCount
    {
        get => _ac;
        protected set
        {
            value = Mathf.Clamp(value, 0, 9);
            OnActionCountChanged?.Invoke(_ac, value);
            _ac = value;
            if (_ac == 0 && !Exhausted)
            {
                dm.ExhaustPlayer(this);
            }
        }
    }
    private int savedAC;
    [Header("Details")]
    [SerializeField] private int currHP;
    private int maxHP;
    [SerializeField] private int currSTM;
    private int maxSTM;
    [SerializeField] private int currPoise;
    private int maxPoise;
    public float DMGnegation;
    public int BagSize => END / 5 + 2;
    [Header("Gameplay References")]
    [SerializeField] private GameObject _charSkill;
    public ICharacterSkill CharacterSkill;
    [SerializeField] private GameObject[] GameObjectInventory;
    [Header("UI References")]
    public IWeapon[] Inventory { get; private set; }
    public List<IWeapon> _hands;
    public IReadOnlyList<IWeapon> Hands => _hands;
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
        get { return currHP; }
        protected set
        {
            int prevHP = currHP;
            int newVal = Mathf.Clamp(value, 0, maxHP);
            currHP = newVal;
            OnHealthChanged?.Invoke(currHP, prevHP, maxHP);
        }
    }
    public override int MaxHP => maxHP;
    public override int STM
    {
        get { return currSTM; }
        protected set
        {
            int newVal = Mathf.Clamp(value, 0, maxSTM);
            int change = newVal - currSTM;
            currSTM = newVal;
            OnSTMChanged?.Invoke(change);
        }
    }
    public override int MaxSTM => maxSTM;
    public override int Poise
    {
        get => currPoise;
        protected set
        {
            int newVal = Mathf.Clamp(value, 0, maxPoise);
            currPoise = newVal;
            OnPoiseChanged?.Invoke(newVal - currPoise);
        }
    }


    [Header("Model & Animations")]
    [SerializeField] private CharacterAnimator charAnimator;
    public override CharacterAnimator CharAnimator => charAnimator;
    public override int MaxPoise => maxPoise;
    public int Position { get; set; }
    [SerializeField] private Transform ModelObject;
    [SerializeField] private HeroVFX heroVFX;
    public HeroVFX VFXController => heroVFX;
    public override Transform ObjectTransform { get => ModelObject; }
    public SkinnedMeshRenderer ModelRenderer { get => modelRenderer; }
    [Header("Autofilled")]
    [SerializeField] private Sprite icon;
    public override Sprite Icon => icon;
    [SerializeField] private SkinnedMeshRenderer modelRenderer;
    [SerializeField] private Transform LeftHandTransform;
    [SerializeField] private Transform RightHandTransform;
    
    private int _df;    
    public override int DodgeFocus
    {
        get => _df;
        protected set
        {
            _df = Mathf.Max(0, value);
            OnDodgeFocusChanged?.Invoke(_df);
        }
    }
    private int _bf;    
    public override int BlockFocus
    {
        get => _bf;
        protected set
        {
            _bf = Mathf.Max(0, value);
            OnBlockFocusChanged?.Invoke(_bf);
        }
    }
    private int _pf;    
    public override int ParryFocus
    {
        get => _pf;
        protected set
        {
            _pf = Mathf.Max(0, value);
            OnParryFocusChanged?.Invoke(_pf);
        }
    }
    public override bool canReact
    {
        get
        {
            foreach (Buff b in Buffs)
            {
                if (b.isType(BuffType.Dazed))
                    return false;
            }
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
    public void Awake()
    {
        maxHP = 50 + 10 * VIT;
        currHP = maxHP;

        maxSTM = 75 + 5 * END;
        currSTM = maxSTM;

        maxPoise = 35 + 3 * RES;
        currPoise = maxPoise;

        DodgeFocus = (int)(SPD / 5);
        BlockFocus = (int)2 * (DFS / 5);
        ParryFocus = (int)(RES / 5);

        DMGnegation = DFS * 0.01f;

        CurrState = PCState.Waiting;

        dm = DuelManager.Instance;

        _buffs = new List<Buff>();

        LeftHandTransform = FindChildRecursive(ObjectTransform, "DEF-hand.L");
        RightHandTransform = FindChildRecursive(ObjectTransform, "DEF-hand.R");

        modelRenderer = this.GetComponentInChildren<SkinnedMeshRenderer>();
    }
    private List<Buff> _buffs;
    public override IReadOnlyList<Buff> Buffs => _buffs;
    public override int MoveSpeed
    {
        get
        {
            int baseMS = (int)(SPD / 5);
            float msPercent = 1f;
            int flatMS = 0;
            foreach (Buff b in Buffs)
            {
                flatMS += (int) b.getModifierOfType(BuffType.MoveSpeedInt);
                msPercent += b.getModifierOfType(BuffType.MoveSpeedPercent);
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

        ghost = Instantiate(TokenManager.Instance.Ghost, this.transform.GetChild(0).position, this.transform.GetChild(0).rotation, this.transform).GetComponent<Ghost>();
        ghost.UpdateGhost(this);
        ghost.SetGhostActive(false);
        DuelManager.Instance.OnBeginResolve += () => {
            ActionCount = ghost.ActionCount; 
            BlockFocus = ghost.CurrentState.BlockFocus;
            DodgeFocus = ghost.CurrentState.DodgeFocus;
            ParryFocus = ghost.CurrentState.ParryFocus;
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

        this.GetComponentInChildren<TokenCircle>().Initialize(TeamID);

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
    public void AssignHuskData(HuskData huskData)
    {
        _name = huskData.name;
        ModelRenderer.material = huskData.material;
        icon = huskData.Icon;
    }

    public override void MoveTo(Vector2Int boardLoc, out string info)
    {
        if (!canMove)
        {
            info = "fail";
            return;
        }
        
        if (BattleField.Instance.WithinBounds(boardLoc))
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
            info = "success";
            return;
        }
        info = "fail";
    }
    public enum Direction
    {
        Left,
        Right,
        Forward,
        Back
    }

    public Vector2Int GetDirection(Direction d)
    {
        if ((this.transform.eulerAngles.y + 360) % 360 == 180)
        {
            switch (d)
            {
                case (Direction.Forward): return new Vector2Int(0, -1);
                case (Direction.Back): return new Vector2Int(0, 1);
                case (Direction.Left): return new Vector2Int(-1, 0);
                case (Direction.Right): return new Vector2Int(1, 0);
            }
        }
        if ((this.transform.eulerAngles.y + 360) % 360 == 0)
        {
            switch (d)
            {
                case (Direction.Forward): return new Vector2Int(0, 1);
                case (Direction.Back): return new Vector2Int(0, -1);
                case (Direction.Left): return new Vector2Int(1, 0);
                case (Direction.Right): return new Vector2Int(-1, 0);
            }
        }
        return new Vector2Int(0, 0);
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
        base.StartTurn();
    }
    public override void EndTurn()
    {
        base.EndTurn();
    }
    public void EndDeclaration(List<SimpleAction> l)
    {
        OnDeclareTurn?.Invoke(l);
        CurrState = PCState.Waiting; 
    }
    public void EndReactionDeclaration()
    {
        OnDeclareReaction?.Invoke(null);
        CurrState = PCState.Waiting;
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

    public override void ReceiveHealing(int healAmount)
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

        DamagePopUpManager.Instance.DisplayPopUp("+" + finalHeal, 1f, ObjectTransform.position + Vector3.up * 3f);
    }

    public override void RestorePoise(int p)
    {
        Poise += p;
    }
    
    public override int HandleGetsHit(HitInfo hit)
    {
        float TrueDamage = hit.Damage * hit.TrueStrike;
        float NormalDamage = hit.Damage * (1 - hit.TrueStrike);

        float DMGMult = (hit.Reaction != null) ? hit.Reaction.TrueMultiplier : 1f;
        float finalNegation = ((hit.Reaction != null ? hit.Reaction.BonusNegation : 0f) + DMGnegation) * (1 - hit.NegationPen);
        float flatReduction = (hit.Reaction != null) ? hit.Reaction.FlatReduction : 0f;

        OnGetsHit?.Invoke(hit);

        int finalDamage = (int) (Mathf.Max(NormalDamage - flatReduction, 0) * DMGMult * (1 - finalNegation) + TrueDamage);

        TakePoiseDamage(finalDamage);
        TakeFinalDamage(finalDamage);

        float percentMaxHPTaken = (float) finalDamage / MaxHP;
        if (hit.Reaction == null)
        {
            if (percentMaxHPTaken > 0.25f)
            {
                charAnimator.Animator.SetTrigger("HitLight");
            } 
            else if (percentMaxHPTaken > 0.01f)
            {
                charAnimator.Animator.SetTrigger("HitHeavy");
            }
        }
        return finalDamage;
    }
    private bool deathEventQueued = false;
    public override int TakeFinalDamage(int damage)
    {
        HP -= damage;
        DuelManager.Instance.CharacterTakesDamage(this, damage);
        OnTakeDamage?.Invoke(damage);

        if (HP <= 0 && !deathEventQueued)
        {
            deathEventQueued = true;
            DuelManager.Instance.AddEventQueue(new HeroDeath(this));
        }
        return damage;
    }

    public override int TakeDamageMitigated(int damage)
    {
        float fdmg = damage;
        float postMit = fdmg * (1 - DMGnegation);
        TakeFinalDamage((int)postMit);
        return (int)postMit;
    }

    public void Die()
    {
        IsDead = true;
    }
    public override int TakePoiseDamage(int postMit)
    {
        Poise -= (int)postMit;

        if (Poise <= 0 && !IsStanceBroken)
        {
            IsStanceBroken = true;
            DuelManager.Instance.InsertActionFront(new HeroStanceBreak(this));
        }
        return postMit;
    }
    public override int ConsumeSTM(int amount)
    {
        STM -= amount;
        return STM;
    }

    /*ACTIONS*/
    public PCState CurrState { get; private set; }
    private List<IHitBit> toReact;
    private List<SimpleAction> toReactTurn;
    private List<SimpleAction> declaredTurn;
    public IReadOnlyList<SimpleAction> DeclaredTurn => declaredTurn;
    private List<Reaction> declaredReactions;
    public IReadOnlyList<Reaction> DeclaredReactions => declaredReactions;
    public override void PromptTurn()
    {
        OnTurnPrompt?.Invoke();
        CurrState = PCState.Acting;
        declaredTurn = new List<SimpleAction>();
        ghost.SetGhostActive(true);
        ghost.UpdateGhost(this);
    }

    public void DeclareAction(SimpleAction action)
    {
        if (CurrState == PCState.Acting)
        {
            int i = DeclaredTurn.Count - 1;
            if (i >= 0 && DeclaredTurn.ElementAt(DeclaredTurn.Count - 1) is EndsTurn)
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

    public override void ReceiveBuff(Buff b)
    {
        _buffs.Add(b);
        b.OnApply(this);
        DuelManager.Instance.CharacterReceivesStatus(this, b);
    }

    public override void RemoveBuff(Buff b)
    {
        if (b.isRemoveable)
        {
            _buffs.Remove(b);
            b.OnRemove();
        }
    }

    public void RemoveAllBuffs()
    {
        foreach (Buff b in Buffs)
        {
            b.OnRemove();
        }
        _buffs.Clear();
    }
    public void RefundAction(int i)
    {
        if (i < declaredTurn.Count && i >= 0)
        {
           
            SimpleAction action = declaredTurn.ElementAt(i);
            declaredTurn.RemoveAt(i);
            OnRemoveAction.Invoke(action);
            ghost.RestoreToLast();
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
            default: ret = new SaveAction(this); break;
        }
        return ret;
    }

    public override IEnumerable<SimpleAction> GetAvailableActions()
    {
        List<SimpleAction> actions = new List<SimpleAction>();
        return actions;
    }
    public void SendTurnToDM()
    {
        List<SimpleAction> sentTurn = new List<SimpleAction>();
        foreach (SimpleAction a in declaredTurn)
        {
            sentTurn.Add(a);
        }
        declaredTurn = new List<SimpleAction>();
        EndDeclaration(sentTurn);
        // Route through NetworkSession when networked. Offline call falls through to DuelManager directly.
        if (NetworkSession.Instance != null && NetworkSession.Instance.IsConnected)
        {
            NetworkSession.Instance.SubmitTurnLock(sentTurn, (int)DuelID);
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
        OnReactionPrompt?.Invoke(turn);
        // Debug.Log(Name + " is Reacting to " + toR.Count + " Bits.");
        toReact = toR;
        toReactTurn = turn;
        declaredReactions = new List<Reaction>();
        ghost.SetGhostActive(true);
        ghost.UpdateGhost(this);
        CurrState = PCState.Reacting;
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

    public override void Airborne()
    {
        if (toReact != null)
        {
            foreach (IHitBit hitBit in toReact)
            {
                hitBit.RemoveReaction(this);
            }
        }
    }

    public void InitializeInventory(List<IWeapon> weapons)
    {
        Inventory = new IWeapon[BagSize];
        for (int i = 0; i < Mathf.Min(BagSize, weapons.Count); i++)
        {
            Inventory[i] = weapons[i];
        }
        for (int i = 0; i < 2; i++)
        {
            IWeapon w = Inventory[i];
            w.EquipTo(this, i == 0 ? LeftHandTransform : RightHandTransform, i);
        }

        _hands = new List<IWeapon>
        {
            Inventory[0],
            Inventory[1]
        };
    }

    private void GainWeapon(IWeapon w)
    {
        for (int i = 0; i < Inventory.Length; i++)
        {
            if (Inventory[i] == null)
            {
                Inventory[i] = w;
            }
        }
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

    public void ConsumeFocus(FocusType type, int cost)
    {
        if (type == FocusType.Block) BlockFocus -= cost;
        if (type == FocusType.Dodge) DodgeFocus -= cost;
        if (type == FocusType.Parry) ParryFocus -= cost;
    }

    private Vector3 ClosestEnemyDir()
    {
        Hero closest = null;
        float minDistSq = float.MaxValue;

        foreach (Hero h in DuelManager.Instance.PlayerArray())
        {
            if (h.TeamID != TeamID)
            {
                float distSq = (h.ObjectTransform.position - this.ObjectTransform.position).sqrMagnitude;
                if (distSq < minDistSq)
                {
                    minDistSq = distSq;
                    closest = h;
                }
            }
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

    public void FaceDirection(Vector2Int direction)
    {
        Vector3 dir = BattleField.Instance.BoardToWorldDirection(direction);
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
        public Actor Actor => hero;
        public HeroStanceBreak(Hero h)
        {
            hero = h;
        }
        public IEnumerator ResolveCoroutine
        {
            get {
                hero.VFXController.stanceBreakParticles.PlayFor(5f);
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
        public Actor Actor => hero;
        public HeroStanceBreakRecovery(Hero h)
        {
            hero = h;
        }

        public IEnumerator ResolveCoroutine
        {
            get {
                hero.RestorePoise(hero.maxPoise);
                yield return new WaitForSeconds(1f);
            }   
        }
    }

    public class HeroDeath : EventOnActor
    {
        private Hero hero;
        public Actor Actor => hero;
        public HeroDeath(Hero h)
        {
            hero = h;
        }
        public IEnumerator ResolveCoroutine
        {
            get {
                hero.VFXController.Dissolve(2f);
                hero.RemoveAllBuffs();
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



public enum PCState
{
    Waiting,
    Acting,
    Reacting
}

public enum FocusType
{
    Block,
    Dodge,
    Parry
}

