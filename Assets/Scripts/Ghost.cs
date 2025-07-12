using TMPro;
using UnityEngine;

public class Ghost : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    private MoveAction currMove;
    [SerializeField] GameObject canvas;
    [SerializeField] TextMeshProUGUI stepText;
    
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

    public void SetMoveAction(MoveAction ma)
    {
        currMove = ma;
        canvas.SetActive(true);
    }
    public void ClearMoveAction()
    {
        currMove = null;
        canvas.SetActive(false);
    }
}
