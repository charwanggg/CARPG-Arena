using TMPro;
using UnityEngine;

public class Ghost : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    private MoveAction currMove;
    [SerializeField] GameObject canvas;
    [SerializeField] TextMeshProUGUI stepText;
    [SerializeField] GameObject ghostObj;

    private Vector2Int currBoardPosition;
    public float HP { get; private set; }
    public int ActionCount { get; private set; }
    public int STM { get; private set; }
    public Vector2Int boardPosition { get; private set; }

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
        boardPosition = c.BoardPosition;
        ghostObj.transform.position = BattleField.BoardToWorldSpace(boardPosition);
        //ActionCount = c.Action
    }

    public void SetMoveAction(MoveAction ma)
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
    public void ClearMoveAction()
    {
        currMove = null;
        canvas.SetActive(false);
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
