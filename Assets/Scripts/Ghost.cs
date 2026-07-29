using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;

public class Ghost : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    private Movement currMove;
    public Animator GhostAnimator;
    [SerializeField] GameObject canvas;
    [SerializeField] TextMeshProUGUI stepText;
    [SerializeField] GameObject ghostObj;
    public bool isJumped { get; set;}

    //Current State [i] should represent the Husk's State after this action ends. 
    public GhostState CurrentState;
    public Vector2Int BoardPosition => CurrentState.BoardPosition;
    public int ActionCount
    {
        get => CurrentState.ActionCount;
        private set
        {
            OnActionCountChanged?.Invoke(CurrentState.ActionCount, value);
            CurrentState.ActionCount = value;
        }
    }
    public int STM { 
        get => CurrentState.STM;
        private set
        {
            int newVal = Mathf.Clamp(value, 0, 1000);
            CurrentState.STM = newVal;
            OnSTMChanged?.Invoke(newVal - CurrentState.STM);
        }
    }

    public int FollowUpAttackStacks
    {
        get => CurrentState.FollowUpAttackStacks;
        private set
        {
            CurrentState.FollowUpAttackStacks = value;
        }
    }
    public List<Buff> Buffs => CurrentState.Buffs; 
    private Stack<GhostState> stateStack;
    public event System.Action<int> OnSTMChanged;
    public event System.Action<int, int> OnActionCountChanged;
    private Actor character;
    void Start()
    {
        canvas.SetActive(false);
    }

    // Update is called once per frame
    void Update()
    {
        if (currMove != null)
        {
            stepText.text = "" + currMove.spacesLeft;
        }
        else
        {
            stepText.text = "";
        }
    }

    public void SetGhostActive(bool b)
    {
        ghostObj.SetActive(b);
    }

    public void UpdateGhost(Actor c)
    {
        stateStack = new Stack<GhostState>();
        GhostState iniState = new GhostState()
        {
            STM = c.STM,
            ActionCount = c.ActionCount,
            BoardPosition = c.BoardPosition,
            Buffs = c.Buffs.ToList<Buff>(),
            BlockFocus = c.BlockFocus,
            ParryFocus = c.ParryFocus,
            DodgeFocus = c.DodgeFocus,
            FollowUpAttackStacks = 0,
        };
        character = c;
        // stateStack.Push(iniState);
        CurrentState = iniState;
        transform.position = BattleField.Instance.BoardToWorldSpace(BoardPosition);
        transform.rotation = c.ObjectTransform.rotation;
    }

    public void SetMovement(Movement ma)
    {
        if (ma != null)
        {
            currMove = ma;
            canvas.SetActive(true);
        }
        else
        {
            currMove = null;
            canvas.SetActive(false);
        }
    }

    public void AddFollowUpAttackStack()
    {
        FollowUpAttackStacks += 1;
    }
    public List<GhostState> GetGhostStates()
    {
        List<GhostState> ret = stateStack.ToList();
        ret.Reverse();
        ret.Add(CurrentState);
        return ret;
    }

    public bool TryPerformAction(SimpleAction hovered)
    {
        int actualActionCost = hovered.ActionCost;
        
        GhostState statePostAction = Copy(CurrentState);

        List<ActionAffectingBuff> needsTrigger = new List<ActionAffectingBuff>();
        
        for (int i = Buffs.Count - 1; i >= 0; i--)
        {
            Buff b = Buffs[i];
            if (b is ActionAffectingBuff acrb)
            {
                if (acrb.AffectsAction(hovered))
                {
                    actualActionCost = Mathf.Max(0, hovered.ActionCost - (int)b.getModifierOfType(BuffType.ActionCountReduction));
                    needsTrigger.Add(acrb);
                }
            }
        }   

        //Debug.Log
        if (actualActionCost <= ActionCount && hovered.STMCost <= STM) {
            stateStack.Push(CurrentState);
            CurrentState = statePostAction; 

            foreach (ActionAffectingBuff acrb in needsTrigger)
            {
                Debug.Log("TRY TRIGGER");
                acrb.OnTrigger();
            }
            
            STM -= hovered.STMCost;
            ActionCount -= actualActionCost;
            if (hovered is InstantResolution ir)
            {
                ir.InstantResolve();
            }
            if (hovered is Movement m)
            {
                MoveTo(m.Destination);
            }           
            
            return true;
        }
        return false;
    }

    public Reaction TryPerformReaction(Reaction r, IHitBit currReacting, List<IHitBit> bits, List<SimpleAction> actions)
    {
        int actualActionCost = r.ActionCost;
        int actualFocusCost = r.FocusCost;
        List<ReactionActionCountAffectingBuff> needsTrigger = new List<ReactionActionCountAffectingBuff>();

        GhostState statePostAction = Copy(CurrentState);
        bool dazed = false;
        for (int i = Buffs.Count - 1; i >= 0; i--)
        {
            Buff b = Buffs[i];
            if (b is ReactionActionCountAffectingBuff rb)
            {
                if (rb.AffectsReaction(r))
                {
                    actualActionCost = Mathf.Max(0, r.ActionCost - (int)b.getModifierOfType(BuffType.ActionCountReduction));
                    needsTrigger.Add(rb);
                }
            }
            if (b.isType(BuffType.Dazed) && !dazed)
            {
                dazed = true;
                actualFocusCost += 1;
            }
        }

        List<IHitBit> affectedBits = r.GetListOfAffectedBits(currReacting, actions, bits);

        foreach (IHitBit hb in affectedBits)
        {
            if (hb.IsDeft)
            {
                actualFocusCost += 1;
            }
        }

        actualFocusCost = Mathf.Min(3, actualFocusCost);
        int currFocusOfType = 0;
        switch (r.ReactionType)
        {
            case FocusType.Block: currFocusOfType = CurrentState.BlockFocus; break;
            case FocusType.Parry: currFocusOfType = CurrentState.ParryFocus; break;
            case FocusType.Dodge: currFocusOfType = CurrentState.DodgeFocus; break;
        }
        // Debug.Log("Reaction: " + r.Name);
        // Debug.Log("Actual Action Cost: " + actualActionCost + "| Current AC: " + ActionCount);
        // Debug.Log("Actual Focus Cost: " + actualFocusCost + "| Current Focus of Type: " + currFocusOfType);
        // Debug.Log("STM Cost: " + r.STMCost + "| Current STM: " + STM);

        if (actualFocusCost > currFocusOfType)
        {
            Reaction newReaction = null;
            Hero h = (Hero) r.Reactor;
            if (r is BlockReaction br)
            {
                newReaction = new StaleBlockReaction(h, br.Weapon);
            }
            else if (r is ParryReaction pr)
            {
                newReaction = new StaleParryReaction(h, pr.Weapon);
            }
            else if (r is DodgeReaction dr)
            {
                newReaction = new StaleDodgeReaction(h);
            }

            if (newReaction != null)
            {
                Debug.Log("STALE");
                return TryPerformReaction(newReaction, currReacting, bits, actions);
            }
            return null;
        }

        if (actualActionCost <= ActionCount && r.STMCost <= STM) {
            stateStack.Push(CurrentState);
            CurrentState = statePostAction; 

            foreach (ReactionActionCountAffectingBuff rb in needsTrigger)
            {
                rb.OnTrigger();
            }
            
            STM -= r.STMCost;
            ActionCount -= actualActionCost;
            switch (r.ReactionType)
            {
                case FocusType.Block: CurrentState.BlockFocus -= actualFocusCost; break;
                case FocusType.Parry: CurrentState.ParryFocus -= actualFocusCost; break;
                case FocusType.Dodge: CurrentState.DodgeFocus -= actualFocusCost; break;
            }

            r.ApplyReactionToHits(currReacting, actions, bits);
            return r;
        }
        return null;
    }

    public void ReceiveBuff(Buff b)
    {
        Buffs.Add(b);
        b.OnApplyGhost(this);
    }

    public void RemoveBuff(Buff b)
    {
        Buffs.Remove(b);
    }
    public void RestoreToLast()
    {
        // Debug.Log("stack count: " + stateStack.Count());
        // Debug.Log("Current AC: " + CurrentState.ActionCount);
        // Debug.Log("CurrentState Hash: " + CurrentState.GetHashCode());  
        // GhostState prev = stateStack.Pop();
        // Debug.Log("Prev Hash: " + prev.GetHashCode());  
        // Debug.Log("Prev AC: " + prev.ActionCount);
        // Debug.Log("Peek Hash: " + stateStack.Peek().GetHashCode());
        // Debug.Log("post pop stack count: " + stateStack.Count());
        // Debug.Log("This should also be Current AC: " + prev.ActionCount);
        // CurrentState = stateStack.Peek();
        // Debug.Log("AC before|after: " + prev.ActionCount + " | " +  CurrentState.ActionCount);
        // // STM = CurrentState.STM;
        // // ActionCount = CurrentState.ActionCount;
        // MoveTo(CurrentState.BoardPosition);

        //Debug.Log("Current State " + CurrentState.BoardPosition + " | AC: "  + CurrentState.ActionCount + " | STM: " + CurrentState.STM);
        GhostState prev = stateStack.Pop();
        CurrentState = prev;
        //Debug.Log("AC before|after: " + prev.ActionCount + " | " +  CurrentState.ActionCount);
        STM = CurrentState.STM;
        ActionCount = CurrentState.ActionCount;
        // Debug.Log(CurrentState.BoardPosition + " " + character.BoardPosition);
        // Debug.Log("Current State " + CurrentState.BoardPosition + " | AC: "  + CurrentState.ActionCount + " | STM: " + CurrentState.STM);
        MoveTo(CurrentState.BoardPosition);
    }

    public void Move(Vector2Int v)
    {
        CurrentState.BoardPosition += v;
        transform.position = BattleField.Instance.BoardToWorldSpace(BoardPosition);
    }
    public void MoveTo(Vector2Int v)
    {
        CurrentState.BoardPosition = v;
        transform.position = BattleField.Instance.BoardToWorldSpace(BoardPosition);
    }

    public static GhostState Copy(GhostState original)
    {
        GhostState copy = new GhostState()
        {
            STM = original.STM,
            ActionCount = original.ActionCount,
            BoardPosition = original.BoardPosition,
            Buffs = original.Buffs.ToList<Buff>(),
            BlockFocus = original.BlockFocus,
            DodgeFocus = original.DodgeFocus,
            ParryFocus = original.ParryFocus,
        };
        return copy;
    }
}

public struct GhostState
{
    public int ActionCount;
    public int STM;
    public Vector2Int BoardPosition;
    public List<Buff> Buffs; 
    public int BlockFocus;
    public int ParryFocus;
    public int DodgeFocus;
    public int FollowUpAttackStacks;
}

