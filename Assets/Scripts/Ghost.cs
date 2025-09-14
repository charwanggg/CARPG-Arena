using TMPro;
using UnityEngine;

public class Ghost : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    private MoveAction currMove;
    [SerializeField] GameObject canvas;
    [SerializeField] TextMeshProUGUI stepText;

    private Vector2Int currBoardPosition;
    private float HP;
    private int ActionCount;
    private int STM;
    
    void Start()
    {
        canvas.SetActive(false);
    }

    // Update is called once per frame
    void Update()
    {
        if (currMove != null)
        {
            stepText.text = "" + currMove.metersLeft;
        }
        else
        {
            stepText.text = "";
        }
    }

    void UpdateGhost(ICharacter c)
    {
        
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
}
