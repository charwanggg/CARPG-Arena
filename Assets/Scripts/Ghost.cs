using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;

public class Ghost : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    private Movement currMove;
    [SerializeField] GameObject canvas;
    [SerializeField] TextMeshProUGUI stepText;
    [SerializeField] GameObject ghostObj;
    public bool isJumped { get; set;}

    //Current State [i] should represent the Husk's State after this action ends. 
    public GhostState CurrentState;
    public Vector2Int BoardPosition => CurrentState.BoardPosition;
    private int _ac;
    public int ActionCount
    {
        get => CurrentState.ActionCount;
        set
        {
            OnActionCountChanged?.Invoke(CurrentState.ActionCount, value);
            CurrentState.ActionCount = value;
        }
    }
    private int _stm;
    public int STM { 
        get => CurrentState.STM;
        set
        {
            int newVal = Mathf.Clamp(value, 0, 1000);
            CurrentState.STM = newVal;
            OnSTMChanged?.Invoke(newVal - CurrentState.STM);
        }
    }
    public List<Buff> Buffs => CurrentState.Buffs; 
    private Stack<GhostState> stateStack;
    public event System.Action<int> OnSTMChanged;
    public event System.Action<int, int> OnActionCountChanged;
    private ICharacter character;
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

    public void UpdateGhost(ICharacter c)
    {
        stateStack = new Stack<GhostState>();
        GhostState iniState = new GhostState()
        {
            STM = c.STM,
            ActionCount = ((Hero)c).ActionCount,
            BoardPosition = c.BoardPosition,
            Buffs = c.Buffs.ToList<Buff>(),
        };
        character = c;
        // stateStack.Push(iniState);
        CurrentState = iniState;
        ghostObj.transform.position = BattleField.BoardToWorldSpace(BoardPosition);
        ghostObj.transform.rotation = c.ObjectTransform.rotation;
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

    public bool TryPerformAction(IAction hovered)
    {
        int actualActionCost = hovered.ActionCost;
        
        GhostState statePostAction = Copy(CurrentState);
        
        for (int i = Buffs.Count - 1; i >= 0; i--)
        {
            Buff b = Buffs[i];
            if (b is ActionCountReductionBuff acrb)
            {
                if (acrb.AffectsAction(hovered))
                {
                    actualActionCost = Mathf.Max(0, hovered.ActionCost - (int)b.getModifierOfType(BuffType.ActionCountReduction));
                    acrb.OnTrigger();
                }
            }
        }   

        //Debug.Log
        if (actualActionCost <= ActionCount && hovered.STMCost <= STM) {
            stateStack.Push(CurrentState);
            CurrentState = statePostAction; 
            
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
        ghostObj.transform.position = BattleField.BoardToWorldSpace(BoardPosition);
    }
    public void MoveTo(Vector2Int v)
    {
        CurrentState.BoardPosition = v;
        ghostObj.transform.position = BattleField.BoardToWorldSpace(BoardPosition);
    }

    public static GhostState Copy(GhostState original)
    {
        GhostState copy = new GhostState()
        {
            STM = original.STM,
            ActionCount = original.ActionCount,
            BoardPosition = original.BoardPosition,
            Buffs = original.Buffs.ToList<Buff>(),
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
}
