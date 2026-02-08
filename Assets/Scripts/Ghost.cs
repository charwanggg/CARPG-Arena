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
    public int ActionCount
    {
        get => CurrentState.ActionCount;
        set
        {
            OnActionCountChanged?.Invoke(CurrentState.ActionCount, value);
            CurrentState.ActionCount = value;
        }
    }
    public int STM { get => CurrentState.STM;
        set
        {
            int newVal = Mathf.Clamp(value, 0, 1000);
            CurrentState.STM = newVal;
            OnSTMChanged?.Invoke(newVal - CurrentState.STM);
        }
    }
    private Stack<GhostState> stateStack;
    public GhostState CurrentState;


    public Vector2Int BoardPosition => CurrentState.BoardPosition;
    public List<IBuff> Buffs => CurrentState.Buffs; 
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
            Buffs = c.Buffs.ToList<IBuff>(),
        };

        GhostState firstActionState = new GhostState()
        {
            STM = c.STM,
            ActionCount = ((Hero)c).ActionCount,
            BoardPosition = c.BoardPosition,
            Buffs = c.Buffs.ToList<IBuff>(),
        };
        
        character = c;
        CurrentState = firstActionState;
        stateStack.Push(iniState);
        stateStack.Push(firstActionState);
        ghostObj.transform.position = BattleField.BoardToWorldSpace(BoardPosition);
        ghostObj.transform.rotation = c.ObjectTransform.rotation;
        // positionStack = new Stack<Vector2Int>();
        // positionStack.Push(boardPosition);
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
        if (hovered.IsAttack)
        {
            foreach (IBuff b in Buffs)
            {
                if (b.isType(BuffType.AttackActionReduction))
                {
                    actualActionCost = Mathf.Max(0, actualActionCost - (int)b.getModifierOfType(BuffType.AttackActionReduction));
                    b.OnTrigger();
                }
            }   
        }   

        //Debug.Log
        if (hovered.ActionCost <= ActionCount && hovered.STMCost <= STM) {
            STM -= hovered.STMCost;
            ActionCount -= hovered.ActionCost;
            //DO SOMETHING WITH BUFFS
            return true;
        }
        return false;
    }
    public void EndAction() //Creates a new state for the next action. Replaces current State.
    {
        currMove = null;
        canvas.SetActive(false);
        GhostState state = new GhostState()
        {
            STM = CurrentState.STM,
            ActionCount = CurrentState.ActionCount,
            BoardPosition = CurrentState.BoardPosition,
            Buffs = CurrentState.Buffs.ToList(),
        };
        CurrentState = state;
        stateStack.Push(state);
    }
    public void RestoreToLast()
    {
        stateStack.Pop();
        MoveTo(stateStack.Peek().BoardPosition);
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
}

public struct GhostState
{
    public int ActionCount;
    public int STM;
    public Vector2Int BoardPosition;
    public List<IBuff> Buffs; 
}
