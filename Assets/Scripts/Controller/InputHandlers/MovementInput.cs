using System.Collections;
using UnityEngine;
public class MovementInput : IInputHandler, IUndoableInput
{
    private Movement movementaction;
    private PlayerController pc;
    private int TargetType = 0; //0 - Anything, 1 - Enemy, 2 - Ally
    private SquareIndicator spaceIndicator;
    private LineIndicator pathIndicator;

    public MovementInput(Movement action)
    {
        this.movementaction = action;
    }

    public void SetController(PlayerController c)
    {
        pc = c;
        spaceIndicator = (SquareIndicator) pc.im.GetIndicatorOfType("Square", IndicatorType.Square);
        pathIndicator = (LineIndicator) pc.im.GetIndicatorOfType("Line", IndicatorType.Line);
        spaceIndicator.Show();  
        pathIndicator.Show();
        pathIndicator.SetLineRenderer(movementaction);
    }

    private bool leftClick = false;
    private Vector2Int downedPos;
    private Vector2Int confirmDestination;
    private Space currSpace;
    public virtual void OnMouseDown(Vector2 pos)
    {
        leftClick = true;
        Space s = pc.RaycastSpace(pos);
        if (s != null) { downedPos = s.boardPosition;}

        confirmDestination = movementaction.Destination;
        // if (s == null) return;
        // Vector2Int a = ((MovementAim)movementaction).PathTo(s.boardPosition);
    }

    public virtual void OnMouseUp(Vector2 pos)
    {   
        leftClick = false;
        Space s = pc.RaycastSpace(pos); 
        if (s == null) return;
        if (s.boardPosition == downedPos && movementaction.path.Count > 1 && s.boardPosition == confirmDestination)
        {
            pc.PlayerLocksInHovered();
            spaceIndicator.Hide();
            pathIndicator.Hide();
            return;
        } 
        else
        {
            Vector2Int a = ((MovementAim)movementaction).PathTo(s.boardPosition);
            pathIndicator.SetLineRenderer(movementaction);
            if (currSpace != s)
            {
                currSpace = s;
                s.PunchScale(1.6f);
                
            }
        }
        currSpace = null;
    }
    public virtual void OnMouseMove(Vector2 pos)
    {
        Space s = pc.RaycastSpace(pos);
        if (s == null) return;
            
        if (leftClick)
        {
            Vector2Int a = ((MovementAim)movementaction).PathTo(s.boardPosition);
            if (currSpace != s)
            {
                currSpace = s;
                s.PunchScale(1.6f);
            }
            pathIndicator.SetLineRenderer(movementaction);
            
        }

        spaceIndicator.IndicateSquare(s.gameObject.transform.position, 1f);
    }

    public virtual void OnAltUp(Vector2 pos)
    {
        
    }

    public virtual void OnAltDown(Vector2 pos)
    {
        // Space s = pc.RaycastSpace(pos);
        // if (s == null) return;
        // Vector2Int a = ((MovementAim)movementaction).PathTo(s.boardPosition);
    }
    public bool canUndo
    {
        get
        {
            foreach (Vector2Int v in movementaction.path)
            {
                Debug.Log(v); 
            }
            return movementaction.path.Count > 1;
        }
    }
    public virtual void Undo()
    {
        ((MovementAim)movementaction).Clear();
        downedPos = new Vector2Int(-1, -1);
        pathIndicator.SetLineRenderer(movementaction);
    }

    public void Enter() {}
    public void Exit() {}
}