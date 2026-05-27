using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Unity.Mathematics;
using UnityEngine;

public class Hero : MonoBehaviour, IActor
{
    /*
    Stats and Stat Set Up
    */

    [Header("Information")]
    [SerializeField] private string _name;
    [SerializeField] private Sprite icon;
    [SerializeField] private WorldSpaceHealthBar worldSpaceHealthBar;
    public Sprite Icon => icon;
    [SerializeField] private PlayerStats stats;
    [SerializeField] private int teamID;
    public int TeamID => teamID;
    private int _ac;
    public int ActionCount
    {
        get => _ac;
        private set
        {
            value = Mathf.Clamp(value, 0, 9);
            OnActionCountChanged?.Invoke(_ac, value);
            _ac = value;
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
    public int? DuelID { get; private set; }
    public string Name
    {
        get { return _name; }
        set { _name = value; }
    }
    public int HP
    {
        get { return currHP; }
        private set
        {
            int prevHP = currHP;
            int newVal = Mathf.Clamp(value, 0, maxHP);
            currHP = newVal;
            OnHealthChanged?.Invoke(currHP, prevHP, maxHP);
        }
    }
    public int MaxHealth => maxHP;
    public int STM
    {
        get { return currSTM; }
        private set
        {
            int newVal = Mathf.Clamp(value, 0, maxSTM);
            int change = newVal - currSTM;
            currSTM = newVal;
            OnSTMChanged?.Invoke(change);
        }
    }
    public int MaxSTM => maxSTM;
    public int Poise
    {
        get => currPoise;
        private set
        {
            int newVal = Mathf.Clamp(value, 0, maxPoise);
            currPoise = newVal;
            OnPoiseChanged?.Invoke(newVal - currPoise);
        }
    }
    [Header("Model & Animations")]
    [SerializeField] private CharacterAnimator charAnimator;
    public CharacterAnimator CharAnimator => charAnimator;
    public int MaxPoise => maxPoise;
    public int Position { get; set; }
    [SerializeField] private Transform ModelObject;
    public Transform ObjectTransform { get => ModelObject; }
    public SkinnedMeshRenderer ModelRenderer { get => modelRenderer; }
    [Header("Autofilled")]
    [SerializeField] private SkinnedMeshRenderer modelRenderer;
    [SerializeField] private Transform LeftHandTransform;
    [SerializeField] private Transform RightHandTransform;
    
    private int _df;    
    public int DodgeFocus
    {
        get => _df;
        private set
        {
            _df = Mathf.Max(0, value);
            OnDodgeFocusChanged?.Invoke(_df);
        }
    }
    private int _bf;    
    public int BlockFocus
    {
        get => _bf;
        private set
        {
            _bf = Mathf.Max(0, value);
            OnBlockFocusChanged?.Invoke(_bf);
        }
    }
    private int _pf;    
    public int ParryFocus
    {
        get => _pf;
        private set
        {
            _pf = Mathf.Max(0, value);
            OnParryFocusChanged?.Invoke(_pf);
        }
    }
    public bool canReact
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
    public bool canMove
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
    public Ghost ghost { get; private set; }
    public void Awake()
    {
        maxHP = 50 + 10 * VIT;
        currHP = maxHP;

        maxSTM = 75 + 5 * END;
        currSTM = maxSTM;

        maxPoise = 35 + 3 * RES;
        currPoise = maxPoise;

        DodgeFocus = (int)(SPD / 5);
        BlockFocus = (int)(DFS / 5);
        ParryFocus = (int)(RES / 5);

        DMGnegation = DFS * 0.01f;

        CurrState = PCState.Waiting;

        dm = DuelManager.Instance;

        _buffs = new List<Buff>();

        worldSpaceHealthBar.Initialize(this);

        LeftHandTransform = FindChildRecursive(ObjectTransform, "DEF-hand.L");
        RightHandTransform = FindChildRecursive(ObjectTransform, "DEF-hand.R");

        modelRenderer = this.GetComponentInChildren<SkinnedMeshRenderer>();
    }
    private List<Buff> _buffs;
    public IReadOnlyList<Buff> Buffs => _buffs;
    public int MoveSpeed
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
                if (b.isType(BuffType.MoveSpeedPercent) || b.isType(BuffType.MoveSpeedInt))
                {
                    b.OnTrigger();
                }
            }

            int ms = ((int) (((float)baseMS) * msPercent)) + flatMS;
            return ms;
        }
    }

    public bool IsDead {get; private set;} = false;

    public bool HasEndedRound {get; private set;} = false;
    //COSMETIC
    private StunParticles stunParticles;
    private DashParticles dashParticles;

    /*BOARD*/
    public Vector2Int BoardPosition { get; private set; }
    public bool IsObstacleTo(IBoardEntity b)
    {
        return true;
    }
    public bool IsGhosted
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
    public void Spawn(Vector2Int boardLoc)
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
            if (ActionCount == 0)
            {
                dm.PlayerEndsRound(this);
            }
        };
        
        stunParticles = Instantiate(TokenManager.Instance.StunVFX, this.ObjectTransform);
        stunParticles.transform.position = this.ObjectTransform.position + new Vector3(0, 3, 0);
        stunParticles.gameObject.SetActive(false);
        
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

        declaredTurn = new List<IAction>();
    }

    public void MoveTo(Vector2Int boardLoc, out string info)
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
    public event System.Action<int, int, int> OnHealthChanged; // (current, max)
    public event System.Action<int, int> OnActionCountChanged; // (before, after)
    public event System.Action<int> OnSTMChanged;
    public event System.Action<int> OnRoundStart;
    public event System.Action<int> OnRoundEnd;
    public event System.Action OnTurnEnd;
    public event System.Action OnTurnStart;
    public event System.Action<int> OnPoiseChanged;
    public event System.Action<ITargetable> OnHit;
    public event System.Action OnBlock; 
    public event System.Action OnDodge;
    public event System.Action OnParry;
    public event System.Action<int> OnBlockFocusChanged; //returns focus post
    public event System.Action<int> OnDodgeFocusChanged;
    public event System.Action<int> OnParryFocusChanged;

    //Player Input
    public event System.Action<List<IAction>> OnDeclareTurn;
    public event System.Action<List<IReaction>> OnDeclareReaction;
    public event System.Action OnTurnPrompt;
    public event System.Action<List<IAction>> OnReactionPrompt;
    public event System.Action<IAction> OnAddAction;
    public event System.Action<IAction> OnRemoveAction;
    public event System.Action<IAction> OnHoverAction;
    public event System.Action<int> OnTakeDamage;
    public void StartTurn()
    {
        OnTurnStart?.Invoke();
    }
    public void EndTurn()
    {
        OnTurnEnd?.Invoke();
    }
    public void EndDeclaration(List<IAction> l)
    {
        OnDeclareTurn?.Invoke(l);
        CurrState = PCState.Waiting; 
    }
    public void EndReactionDeclaration()
    {
        OnDeclareReaction?.Invoke(null);
        CurrState = PCState.Waiting;
        if (ActionCount == 0 && !HasEndedRound)
        {
            dm.PlayerEndsRound(this);
        }
        ghost.SetGhostActive(false);
    }
    public void StartRound(int roundNum)
    {
        HasEndedRound = false;
        OnRoundStart?.Invoke(roundNum);
    }

    public void EndRound(int roundNum)
    {
        OnRoundEnd?.Invoke(roundNum);
    }

    public void Exhaust()
    {
        HasEndedRound = true;
    }

    public void ReceiveHealing(int healAmount)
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

    public void RestorePoise(int p)
    {
        Poise += p;
    }
    
    public int HandleGetsHit(HitInfo hit)
    {
        float DMGMult;
        float TrueDamage = hit.Damage * hit.TrueStrike;
        float NormalDamage = hit.Damage * (1 - hit.TrueStrike);
        if (hit.Reaction != null && hit.Reaction.DMGmult != 1) 
        {
            DMGMult = (hit.Reaction != null) ? hit.Reaction.DMGmult : 1f;
        } 
        else
        {
            DMGMult = Mathf.Clamp(1 - ((hit.Reaction != null) ? hit.Reaction.BonusNegation : 0f) - DMGnegation, 0f, 1f);
        }
        
        float actualDMGMult = DMGMult * (1 - hit.NegationPen);
        int finalDamage = (int) (NormalDamage * actualDMGMult + TrueDamage);

        TakePoiseDamage(finalDamage);
        TakeDamage(finalDamage);

        float percentMaxHPTaken = (float) finalDamage / MaxHealth;
        if (hit.Reaction == null)
        {
            if (finalDamage > 0.25f)
            {
                charAnimator.Animator.SetTrigger("HitLight");
            } 
            else if (finalDamage > 0.01f)
            {
                charAnimator.Animator.SetTrigger("HitHeavy");
            }
        }
        return finalDamage;
    }

    public int TakeDamage(int damage)
    {
        HP -= damage;
        DamagePopUpManager.Instance.DisplayPopUp("" + (int)damage, 2f, ObjectTransform.position + Vector3.up * 3f);
        OnTakeDamage?.Invoke(damage);
        if (HP <= 0 && !IsDead)
        {
            IsDead = true;
            DuelManager.Instance.InsertActionEnd(new HeroDeath(this));
        }
        return damage;
    }

    public int TakeDamageMitigated(int damage)
    {
        float fdmg = damage;
        float postMit = fdmg * (1 - DMGnegation);
        TakeDamage((int)postMit);
        return (int)postMit;
    }

    public int TakePoiseDamage(int postMit)
    {
        Poise -= (int)postMit;
        return postMit;
    }
    public int ConsumeSTM(int amount)
    {
        STM -= amount;
        return STM;
    }

    /*ACTIONS*/
    public PCState CurrState { get; private set; }
    private List<IHitBit> toReact;
    private List<IAction> toReactTurn;
    private List<IAction> declaredTurn;
    public IReadOnlyList<IAction> DeclaredTurn => declaredTurn;
    private int currReacting;
    public IAction HoveredAction {get; private set;}
    public void PromptTurn()
    {
        OnTurnPrompt?.Invoke();
        CurrState = PCState.Acting;
        declaredTurn = new List<IAction>();
        ghost.SetGhostActive(true);
        ghost.UpdateGhost(this);
        
        Debug.Log(Name + " is Acting");
        StartTurn();
    }
    public IAction HoverAction(IAction a)
    {
        int i = DeclaredTurn.Count - 1;
        if (i >= 0)
        {
            if (DeclaredTurn.ElementAt(DeclaredTurn.Count - 1) is EndsTurn)
            {
                Debug.Log("Previous Action forces Turn End");
                return null;
            }
            if (DeclaredTurn.ElementAt(DeclaredTurn.Count - 1) is JumpAction)
            {
                Debug.Log("PREV IS JUMP");
                if (a is MoveAction) {
                    RefundAction(i); 
                    return HoverAction(new JumpMoveAction(this));
                }
                if (a is SprintAction) {RefundAction(i); return HoverAction(new JumpSprintAction(this));}
                // if (ID == 0) {RefundAction(i); return HoverAction(3);}
                // if (ID == 1) {RefundAction(i); return HoverAction(4);}   
            }   
        }
        
        if (a is Movement ma) 
        {
            ghost.SetMovement(ma);
        }
        HoveredAction = a;
        OnHoverAction?.Invoke(a);
        return HoveredAction;
    }

    public void CancelHoverAction()
    {
        HoveredAction = null;
    }
    public void LockInHoveredAction()
    {
        if (CurrState == PCState.Acting)
        {
            bool success = ghost.TryPerformAction(HoveredAction);

            if (success)
            {
                OnAddAction?.Invoke(HoveredAction);
                declaredTurn.Add(HoveredAction);
                HoverAction(HoveredAction.Copy());
                // if (HoveredAction is Movement m)
                // {
                //     foreach (Vector2Int v in m.path)
                //     {
                //         Debug.Log("NEW ACTION path: " + v); 
                //     }
                // }
            } 
            else
            {
                Debug.Log("Action Count or STM insufficient");
            }
        }
        else
        {
            Debug.Log("Not your turn");
        }
    }

    public void ReceiveBuff(Buff b)
    {
        _buffs.Add(b);
        b.OnApply(this);
    }

    public void RemoveBuff(Buff b)
    {
        if (b.isRemoveable)
        {
            _buffs.Remove(b);
            b.OnRemove();
        }
    }
    public void RefundAction(int i)
    {
        if (i < declaredTurn.Count && i >= 0)
        {
           
            IAction action = declaredTurn.ElementAt(i);
            declaredTurn.RemoveAt(i);
            OnRemoveAction.Invoke(action);
            ghost.RestoreToLast();
            Debug.Log("REFUND CALLED " + declaredTurn.Count + " actions remain.");
            
        }
        else
        {
            // Debug.Log("Action out of bounds.");
        }
    }

    public IAction GetCharacterSkillAction(int ID)
    {
        return CharacterSkill.GetSkillAction(ID, this);
    }

    public IReaction GetReactionByID(int ID)
    {
        int skillID = ID % 10;
        int wID = ID / 10 - 1;
        IWeapon weapon = Inventory[wID];
        return weapon.GetReaction(skillID);
    }
    public IAction GetBasicAction(int ID)
    {
        IAction ret;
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

    public IEnumerable<IAction> GetAvailableActions()
    {
        List<IAction> actions = new List<IAction>();
        return actions;
    }
    public void SendTurnToDM()
    {
        List<IAction> sentTurn = new List<IAction>();
        foreach (IAction a in declaredTurn)
        {
            sentTurn.Add(a);
        }
        declaredTurn = new List<IAction>();
        EndDeclaration(sentTurn);
        // Route through NetworkSession when networked. Offline call falls through to DuelManager directly.
        if (NetworkSession.Instance != null && NetworkSession.Instance.IsConnected)
        {
            NetworkSession.Instance.SubmitTurnLock(sentTurn, (int)DuelID);
        }
        else
        {
            dm.LockInTurn(sentTurn, (int)DuelID);
        }
        ghost.SetGhostActive(false);
    }

    //REACTIONS
    public void PromptReaction(List<IHitBit> toR, List<IAction> turn)
    {
        OnReactionPrompt?.Invoke(turn);
        // Debug.Log(Name + " is Reacting to " + toR.Count + " Bits.");
        toReact = toR;
        toReactTurn = turn;
        ghost.SetGhostActive(true);
        ghost.UpdateGhost(this);
        currReacting = 0;
        CurrState = PCState.Reacting;
    }
    public void ChangeCurrReacting(int delta)
    {
        currReacting += delta;
    }

    public IReaction DeclareReaction(IHitBit currHB, IReaction reaction)
    {
        bool success = reaction.ActivateReaction(currHB, toReactTurn, toReact);
        if (success)
        {
            ghost.ActionCount -= reaction.ActionCost;
            if (currReacting < toReact.Count)
            {
                currReacting++;
            }
            return reaction;
        }
        else
        {
            Debug.Log($"Could not declare {reaction.GetType().Name} (insufficient Focus)");
            return null;
        }
    }
    public IReaction DeclareReaction(IHitBit currHB, int ID)
    {
        IReaction ret = GetReactionByID(ID);
        bool success = ret.ActivateReaction(currHB, toReactTurn, toReact);
        if (success)
        {
            ghost.ActionCount -= ret.ActionCost;
            if (currReacting < toReact.Count)
            {
                currReacting++;
            }
            return ret;
        }
        else
        {
            Debug.Log($"Could not declare {ret.GetType().Name} (insufficient Focus)");
            return null;
        }
    }
    
    public IReaction DeclareReaction(int ID)
    {
        IReaction ret = GetReactionByID(ID);
        
        IHitBit currHB = toReact.ElementAt(currReacting);
        bool success = ret.ActivateReaction(currHB, toReactTurn, toReact);

        if (success)
        {
            ghost.ActionCount -= ret.ActionCost;
            if (currReacting < toReact.Count)
            {
                currReacting++;
            }
            return ret;
        }
        else
        {
            Debug.Log($"Could not declare {ret.GetType().Name} (insufficient Focus)");
            return null;
        }
    }

    public int GetReactionFocusCost(IHitBit currHB)
    {
        int focusCost = (currHB != null && currHB.IsDeft) ? 2 : 1;
        return focusCost;
    }

    public void RemoveAllDeclaredReactions()
    {
        // if (toReact != null)
        //     toReact = null;
        // if (toReactTurn != null)
        //     toReactTurn = null;
        // currReacting = 0;
        // isReacting = false;
        // OnDeclareReaction?.Invoke(new List<IReaction>());
        foreach (IHitBit hb in toReact)
        {
            
        }
    }

    public void Airborne()
    {
        if (toReact != null)
        {
            foreach (IHitBit hitBit in toReact)
            {
                hitBit.SetReaction(null);
            }
        }
        
        RemoveAllDeclaredReactions();
        EndReactionDeclaration();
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

    public void ChangeActionCount(int a)
    {
        if (HasEndedRound) return;
        ActionCount += a;
        if (ActionCount == 0)
        {
            dm.PlayerEndsRound(this);
        }
    }

    public void Stun(int a) { 
        stunParticles.PlayFor(a);
        ChangeActionCount(-a);
    }
    
    public void ResetActionCount()
    {
        ActionCount = Mathf.Clamp(savedAC + 6, 0, 9);
        ghost.UpdateGhost(this);
    }

    public void SaveActionCount()
    {
        savedAC = Mathf.Clamp(ActionCount, 0, 3);
        ActionCount = 0;
        ghost.UpdateGhost(this);
    }
    public void AssignDuelID(int id)
    {
        DuelID = id;
    }
    public void HandleOnHit(ITargetable target)
    {
        OnHit?.Invoke(target);
    }
    public void ConsumeFocus(FocusType type, int cost)
    {
        if (type == FocusType.Block) BlockFocus -= cost;
        if (type == FocusType.Dodge) DodgeFocus -= cost;
        if (type == FocusType.Parry) ParryFocus -= cost;
    }

    public void HandleOnBlock()
    {
        OnBlock?.Invoke();
    }

    public void HandleOnDodge()
    {
        OnDodge?.Invoke();
    }

    public void HandleOnParry()
    {
        OnParry?.Invoke();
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

    public void FaceTransform(Transform t)
    {
        Vector3 dir = t.position - ObjectTransform.position;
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

    internal class HeroDeath : IResolvable
    {
        private Hero hero;
        private float dissolveRate = 0.0125f;
        private float dissolveInterval = 0.025f;
        private Material[] materials;
        public HeroDeath(Hero h)
        {
            hero = h;
            materials = h.ModelRenderer.materials;
        }
        public IEnumerator ResolveCoroutine
        {
            get {
                float currAmount = 0f;
                if (materials.Length > 0)
                {
                    while (currAmount < 1f) {
                        currAmount += dissolveRate;
                        foreach (Material mat in materials)
                        {
                            mat.SetFloat("_DissolveAmount", currAmount);
                        }
                        currAmount += dissolveRate;
                        yield return new WaitForSeconds(dissolveInterval);
                    }
                }
                DuelManager.Instance.RemoveCharacterFromPlay(hero);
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