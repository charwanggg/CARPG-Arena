using System.Collections;
using UnityEngine;
public class MovementInput : IInputHandler, IUndoableInput
{
    protected Movement movementaction;
    protected PlayerController pc;
    private DotIndicator spaceIndicator;
    protected LineIndicator pathIndicator;

    public MovementInput(Movement action)
    {
        this.movementaction = action;
    }

    public void SetController(PlayerController c)
    {
        pc = c;
        spaceIndicator = (DotIndicator) pc.im.GetIndicatorOfType("Dot", IndicatorType.Dot);
        pathIndicator = (LineIndicator) pc.im.GetIndicatorOfType("Line", IndicatorType.Line);
        spaceIndicator.Show();  
        pathIndicator.Show();
        pathIndicator.SetLineRenderer(movementaction);
    }

    protected bool leftClick = false;
    protected Vector2Int downedPos;
    protected Vector2Int confirmDestination;
    protected Space currSpace;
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
            return;
        } 
        else
        {
            if ( !(s.onThisSpace is Terrain))
            {
                Vector2Int a = ((MovementAim)movementaction).PathTo(s.boardPosition);
                pathIndicator.SetLineRenderer(movementaction);
            }
            
            // if (currSpace != s && !(s.onThisSpace is Terrain))
            // {
            //     currSpace = s;
            //     //s.PunchScale(1.6f);
            // }
        }
        currSpace = null;
    }
    public virtual void OnMouseMove(Vector2 pos)
    {
        Space s = pc.RaycastSpace(pos);
        if (s == null) return;
            
        if (leftClick)
        {   
            if (currSpace != s && !(s.onThisSpace is Terrain))
            {
                currSpace = s;
                Vector2Int a = ((MovementAim)movementaction).PathTo(s.boardPosition);
                pathIndicator.SetLineRenderer(movementaction);
                //s.PunchScale(1.6f);
            }
        }

        if (!(s.onThisSpace is Terrain))
        {
            spaceIndicator.MoveIndicator(s.gameObject.transform.position);
        }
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