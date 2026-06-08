using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Unity.Mathematics;
using UnityEngine;

public class Hero : MonoBehaviour, ICharacter, IFocusReactor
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
    public ResourceField AcField { get; private set; }
    public int ActionCount
    {
        get => AcField.Value;
        private set => AcField.Set(value);
    }
    private int savedAC;
    [Header("Details")]
    public ResourceField HpField { get; private set; }
    public ResourceField StmField { get; private set; }
    public ResourceField PoiseField { get; private set; }
    public float DMGnegation;
    public int BagSize => END / 5 + 2;
    [Header("Gameplay References")]
    [SerializeField] private GameObject _charSkill;
    public ICharacterSkill CharacterSkill;
    [SerializeField] private Transform LeftHandTransform;
    [SerializeField] private Transform RightHandTransform;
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
        get => HpField.Value;
        private set => HpField.Set(value);
    }
    public int MaxHP => HpField.Max;
    public int STM
    {
        get => StmField.Value;
        private set => StmField.Set(value);
    }
    public int MaxSTM => StmField.Max;
    public int Poise
    {
        get => PoiseField.Value;
        private set => PoiseField.Set(value);
    }
    [SerializeField] private CharacterAnimator charAnimator;
    public CharacterAnimator CharAnimator => charAnimator;
    public int MaxPoise => PoiseField.Max;
    public int Position { get; set; }
    [SerializeField] private Transform ModelObject;
    public Transform ObjectTransform { get => ModelObject; }
    public ResourceField DodgeFocusField { get; private set; }
    public int DodgeFocus
    {
        get => DodgeFocusField.Value;
        private set => DodgeFocusField.Set(value);
    }
    public ResourceField BlockFocusField { get; private set; }
    public int BlockFocus
    {
        get => BlockFocusField.Value;
        private set => BlockFocusField.Set(value);
    }
    public ResourceField ParryFocusField { get; private set; }
    public int ParryFocus
    {
        get => ParryFocusField.Value;
        private set => ParryFocusField.Set(value);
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
    // Phase 6 authority gate. true on host for all 4 heroes; false on guest for all 4.
    // NetworkSession sets this at match-ready. Default true so offline / single-player
    // play is unaffected.
    public bool IsAuthoritative { get; set; } = true;
    private System.Func<bool> AuthGate => () => IsAuthoritative;

    public void Awake()
    {
        int maxHP = 100 + 5 * VIT;
        int maxSTM = 75 + 5 * END;
        int maxPoise = 35 + 3 * RES;

        HpField = new ResourceField(maxHP, 0, maxHP) { IsAuthoritative = AuthGate };
        StmField = new ResourceField(maxSTM, 0, maxSTM) { IsAuthoritative = AuthGate };
        PoiseField = new ResourceField(maxPoise, 0, maxPoise) { IsAuthoritative = AuthGate };
        AcField = new ResourceField(0, 0, 12) { IsAuthoritative = AuthGate };
        DodgeFocusField = new ResourceField(SPD / 5) { IsAuthoritative = AuthGate };
        BlockFocusField = new ResourceField(DFS / 5) { IsAuthoritative = AuthGate };
        ParryFocusField = new ResourceField(RES / 5) { IsAuthoritative = AuthGate };

        // Adapt the unified ResourceField.OnChanged surface back to the existing
        // per-stat events so subscribers (UI, ghost, network listeners) keep their
        // current contracts. The deepening is internal; the external event API
        // is unchanged.
        HpField.OnChanged += (prev, curr) =>
        {
            OnHealthChanged?.Invoke(curr, prev, HpField.Max);
            if (curr <= 0) Die();
        };
        StmField.OnChanged += (prev, curr) => OnSTMChanged?.Invoke(curr - prev);
        PoiseField.OnChanged += (prev, curr) => OnPoiseChanged?.Invoke(curr - prev);
        AcField.OnChanged += (prev, curr) => OnActionCountChanged?.Invoke(prev, curr);
        BlockFocusField.OnChanged += (prev, curr) => OnBlockFocusChanged?.Invoke(curr);
        DodgeFocusField.OnChanged += (prev, curr) => OnDodgeFocusChanged?.Invoke(curr);
        ParryFocusField.OnChanged += (prev, curr) => OnParryFocusChanged?.Invoke(curr);

        DMGnegation = DFS * 0.01f;

        CurrState = PCState.Waiting;

        dm = DuelManager.Instance;

        _buffs = new List<Buff>();

        worldSpaceHealthBar.Initialize(this);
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
        if (BoardPosition != null)
        {
            BattleField.Instance.Board[BoardPosition.x, BoardPosition.y].onThisSpace = null;
        }
        BoardPosition = boardLoc;
        BattleField.Instance.Board[BoardPosition.x, BoardPosition.y].onThisSpace = this;
        ObjectTransform.transform.position = BattleField.BoardToWorldSpace(boardLoc);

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
    }

    public void MoveTo(Vector2Int boardLoc, out string info)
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
    }

    private void WritePosition(Vector2Int boardLoc)
    {
        if (BattleField.Instance.Board[BoardPosition.x, BoardPosition.y].onThisSpace == this)
        {
            BattleField.Instance.Board[BoardPosition.x, BoardPosition.y].onThisSpace = null;
        }
        BoardPosition = boardLoc;
        if (BattleField.Instance.Board[BoardPosition.x, BoardPosition.y].onThisSpace == null)
        {
            BattleField.Instance.Board[BoardPosition.x, BoardPosition.y].onThisSpace = this;
        }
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
        if (ActionCount == 0)
        {
            dm.PlayerEndsRound(this);
        }
        ghost.SetGhostActive(false);
    }
    public void StartRound(int roundNum)
    {
        OnRoundStart?.Invoke(roundNum);
    }

    public void EndRound(int roundNum)
    {
        OnRoundEnd?.Invoke(roundNum);
    }

    public void ReceiveHealing(int healAmount)
    {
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

        float percentMaxHPTaken = (float) finalDamage / MaxHP;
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
        // Death is triggered by HpField.OnChanged when curr <= 0 so both authoritative
        // damage and incoming NetStateDelta(HP=0) on guest converge to the same path.
        return damage;
    }

    public int TakeDamageMitigated(int damage)
    {
        float fdmg = damage;
        float postMit = fdmg * (1 - DMGnegation);
        TakeDamage((int)postMit);
        return (int)postMit;
    }

    private bool isDead;
    public void Die()
    {
        if (isDead) return;
        isDead = true;
        Destroy(this.gameObject);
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
    public bool isReacting { get; private set; }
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
    public IAction HoverAction(int ID)
    {
        // IAction a = GetActionByID(ID);
        // int i = DeclaredTurn.Count - 1;
        // if (i >= 0)
        // {
        //     if (DeclaredTurn.ElementAt(DeclaredTurn.Count - 1) is EndsTurn)
        //     {
        //         Debug.Log("Previous Action forces Turn End");
        //         return null;
        //     }
        //     if (DeclaredTurn.ElementAt(DeclaredTurn.Count - 1) is JumpAction)
        //     {
        //         if (ID == 0) {RefundAction(i); return HoverAction(3);}
        //         if (ID == 1) {RefundAction(i); return HoverAction(4);}   
        //     }   
        // }
        
        // if (a is Movement ma) 
        // {
        //     ghost.SetMovement(ma);
        // }
        // HoveredAction = a;
        // lastHoveredActionID = ID;
        // return HoveredAction;
        return null;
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
                if (HoveredAction is Movement m)
                {
                    foreach (Vector2Int v in m.path)
                    {
                        Debug.Log("NEW ACTION path: " + v); 
                    }
                }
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
        if (!IsAuthoritative) return;  // Guest receives buffs via NetBuffEvent → ApplyAuthoritativeBuffApply.
        ApplyBuffInternal(b);
        BroadcastBuffIfHost(b, isApply: true);
    }

    public void RemoveBuff(Buff b)
    {
        if (!IsAuthoritative) return;
        if (b.isRemoveable)
        {
            RemoveBuffInternal(b);
            BroadcastBuffIfHost(b, isApply: false);
        }
    }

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
        for (int i = 0; i < _buffs.Count; i++)
        {
            if (_buffs[i].GetType() == t)
            {
                RemoveBuffInternal(_buffs[i]);
                return;
            }
        }
    }

    private void ApplyBuffInternal(Buff b)
    {
        _buffs.Add(b);
        b.OnApply(this);
    }

    private void RemoveBuffInternal(Buff b)
    {
        _buffs.Remove(b);
        b.OnRemove();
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

        // Route through NetworkSession when networked. Offline call falls through to DuelManager directly.
        if (NetworkSession.Instance != null && NetworkSession.Instance.IsConnected)
        {
            NetworkSession.Instance.SubmitTurnLock(sentTurn, (int)DuelID);
        }
        else
        {
            dm.LockInTurn(sentTurn, (int)DuelID);
        }

        EndDeclaration(sentTurn);

        ghost.SetGhostActive(false);
    }

    //REACTIONS
    public void PromptReaction(List<IHitBit> toR, List<IAction> turn)
    {
        OnReactionPrompt?.Invoke(turn);
        // Debug.Log(Name + " is Reacting to " + toR.Count + " Bits.");
        toReact = toR;
        toReactTurn = turn;
        isReacting = true;
        ghost.SetGhostActive(true);
        ghost.UpdateGhost(this);
        currReacting = 0;
        CurrState = PCState.Reacting;
    }
    public void ChangeCurrReacting(int delta)
    {
        currReacting += delta;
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

    public int GetReactionFocusCost(IHitBit currHB) => FocusEconomy.CostOf(currHB);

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

    // private void UpdateInventory()
    // {
    //     int maxInventorySpace = 2 + END / 5;
    //     // if (gameObjectInventory.Length > maxInventorySpace)
    //     // {
    //     //     GameObject[] newWeaponGameObjects = new GameObject[maxInventorySpace];
    //     //     Array.Copy(gameObjectInventory, newWeaponGameObjects, maxInventorySpace);
    //     //     gameObjectInventory = newWeaponGameObjects;
    //     // }
    //     Inventory = new IWeapon[maxInventorySpace];
    //     for (int i = 0; i < Mathf.Min(maxInventorySpace, GameObjectInventory.Length); i++)
    //     {
    //         IWeapon w = GameObjectInventory[i].GetComponent<IWeapon>();
    //         w.AssignPlayer(this);
    //         Inventory[i] = w;
    //     }
    //     for (int i = 0; i < 2; i++)
    //     {
    //         IWeapon w = GameObjectInventory[i].GetComponent<IWeapon>();
    //         w.EquipTo(this, i == 0 ? RightHandTransform : LeftHandTransform);
    //     }
    // }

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

    public void HandleOnBeforeHit(IHitBit hb)
    {
        OnBeforeHit?.Invoke(hb);
    }

    public void HandleBeforeAction(SimpleAction action)
    {
        OnBeforeAction?.Invoke(action);
    }

    public void HandleAfterAction(SimpleAction action)
    {
        OnAfterAction?.Invoke(action);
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
    public void PlayAnimationTrigger(string triggerName)
    {
        if (string.IsNullOrEmpty(triggerName)) return;
        if (charAnimator != null && charAnimator.Animator != null)
            charAnimator.Animator.SetTrigger(triggerName);
        if (NetworkSession.Instance != null && NetworkSession.Instance.IsHost && DuelID.HasValue)
            NetworkSession.Instance.BroadcastAnimationTrigger((int)DuelID, triggerName);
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