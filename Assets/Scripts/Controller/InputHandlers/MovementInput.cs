using System.Collections;
using UnityEngine;
public class MovementInput : IInputHandler, IUndoableInput, IWorldTextProvider
{
    protected Movement movementaction;
    protected PlayerController pc;
    protected DotIndicator dotIndicator;
    protected ArrowIndicator pathIndicator;
    public DisplayableText WorldText => movementaction as DisplayableText;

    public MovementInput(Movement action)
    {
        this.movementaction = action;
    }

    public virtual void FirstInitialize()
    {
        pc.InputPrompts.Show("<sprite name=\"LeftClick\"> Move");
    }

    public virtual void SetController(PlayerController c)
    {
        pc = c;
        movementaction = (Movement) ((SimpleAction) movementaction).Copy();
        
        dotIndicator = (DotIndicator) pc.im.GetIndicatorOfType("Dot", IndicatorType.Dot);
        pathIndicator = (ArrowIndicator) pc.im.GetIndicatorOfType("Arrow1", IndicatorType.Arrow);
        dotIndicator.Show();  
        pathIndicator.Show();
       
        pathIndicator.SetMovement(movementaction);            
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
            pc.AddAction((SimpleAction) movementaction);
            movementaction = (Movement) ((SimpleAction) movementaction).Copy();
            ((MovementAim) movementaction).Clear();            
            pathIndicator.SetMovement(movementaction);
            return;
        } 
        else
        {
            if ( !(s.onThisSpace is Terrain))
            {
                Vector2Int a = ((MovementAim)movementaction).PathTo(s.boardPosition);
                pathIndicator.SetMovement(movementaction);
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
            if (currSpace != s && !(s.onThisSpace is Terrain))
            {
                currSpace = s;
                Vector2Int a = ((MovementAim)movementaction).PathTo(s.boardPosition);
                pathIndicator.SetMovement(movementaction);
                //s.PunchScale(1.6f);
            }
        }

        if (!(s.onThisSpace is Terrain))
        {
            dotIndicator.MoveIndicator(s.gameObject.transform.position);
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
        pathIndicator.SetMovement(movementaction);
        leftClick = false;
    }

    public virtual void InitializeInput()
    {
        
        
    }

    public virtual void HideIndicators()
    {
        dotIndicator?.Hide();
        pathIndicator?.Hide();
    }

    public void Enter() {}
    public void Exit() {}
}
