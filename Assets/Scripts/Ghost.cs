using System.Collections.Generic;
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
    private Vector2Int currBoardPosition;
    public float HP { get; set; }
    public int _ac;
    public int ActionCount
    {
        get => _ac;
        set
        {
            OnActionCountChanged?.Invoke(_ac, value);
            _ac = value;
        }
    }
    private int _stm;
    public int STM { get => _stm;
        set
        {
            int newVal = Mathf.Clamp(value, 0, 1000);
            _stm = newVal;
            OnSTMChanged?.Invoke(newVal - _stm);
        }
    }

    public event System.Action<int> OnSTMChanged;
    public event System.Action<int, int> OnActionCountChanged;
    public Vector2Int boardPosition { get; private set; }
    private Stack<Vector2Int> positionStack;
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
        HP = c.HP;
        STM = c.STM;
        ActionCount = ((Hero)c).ActionCount;
        boardPosition = c.BoardPosition;
        character = c;

        ghostObj.transform.position = BattleField.BoardToWorldSpace(boardPosition);
        positionStack = new Stack<Vector2Int>();
        positionStack.Push(boardPosition);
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
    public void EndAction()
    {
        currMove = null;
        canvas.SetActive(false);
        positionStack.Push(boardPosition);
    }
    public void RestoreToLast()
    {
        positionStack.Pop();
        MoveTo(positionStack.Peek());
    }

    public void Move(Vector2Int v)
    {
        boardPosition += v;
        ghostObj.transform.position = BattleField.BoardToWorldSpace(boardPosition);
    }
    public void MoveTo(Vector2Int v)
    {
        boardPosition = v;
        ghostObj.transform.position = BattleField.BoardToWorldSpace(boardPosition);
    }
    public void HoverOn(Vector2Int v)
    {
        ghostObj.transform.position = BattleField.BoardToWorldSpace(v);
    }
}
