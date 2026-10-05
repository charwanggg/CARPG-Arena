    using System.Collections;
using UnityEngine;
public class MovementInput : IInputHandler, IUndoableInput, IWorldTextProvider
{
    protected Movement movementaction;
    protected PlayerController pc;
    protected const string DotIndicatorId = "Dot";
    protected const string PathIndicatorId = "Arrow1";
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
        
        pc.Indicators.ShowPoint(DotIndicatorId, movementaction.Destination);
        pc.Indicators.ShowMovementPath(PathIndicatorId, movementaction);
    }

    protected bool leftClick = false;
    protected Space currSpace;
    public virtual void OnMouseDown(Vector2 pos)
    {
        leftClick = true;
        Space s = pc.RaycastSpace(pos);
        if (s == null) return;

         if (currSpace != s && !(s.onThisSpace is Terrain))
        {
            currSpace = s;
            Vector2Int a = ((MovementAim)movementaction).PathTo(s.boardPosition);
            pc.Indicators.ShowMovementPath(PathIndicatorId, movementaction);
        }

        if (!(s.onThisSpace is Terrain))
        {
            pc.Indicators.ShowPoint(DotIndicatorId, s.gameObject.transform.position);
        }
    }

    public virtual void OnMouseUp(Vector2 pos)
    {   
        leftClick = false;
        currSpace = null;
        Space s = pc.RaycastSpace(pos);
        if (s != null && !(s.onThisSpace is Terrain))
        {
            ((MovementAim)movementaction).PathTo(s.boardPosition);
        }

        if (movementaction.path.Count > 1)
        {
            SimpleAction action = (SimpleAction)movementaction;
            if (PathContainsObstacle(action))
            {
                Hero hero = pc.AssignedCharacter;
                pc.QueryOptionHandler.SetPrompt("You are moving through an obstacle. Confirm movement?");
                pc.QueryOptionHandler.SetQueryOptions(
                    new QueryOption
                    {
                        Name = "Yes",
                        action = () =>
                        {
                            if (object.ReferenceEquals(pc.AssignedCharacter, hero) &&
                                hero.DecisionState == DecisionState.Acting &&
                                ((Movement)action).path[0] == hero.ghost.BoardPosition)
                            {
                                pc.AddAction(action);
                            }
                        }
                    },
                    new QueryOption { Name = "No" });
                pc.QueryOptionHandler.OpenQuery();
            }
            else
            {
                pc.AddAction(action);
            }
            movementaction = (Movement) ((SimpleAction) movementaction).Copy();
            ((MovementAim)movementaction).Clear();
        }
        pc.Indicators.ShowMovementPath(PathIndicatorId, movementaction);
    }

    private bool PathContainsObstacle(SimpleAction action)
    {
        var path = ((Movement)action).path;
        for (int i = 1; i < path.Count; i++)
        {
            IBoardEntity occupant = BattleField.Instance.SpaceAt(path[i])?.onThisSpace;
            if (occupant != null && occupant.IsObstacleTo(action.ActionUser)) return true;
        }
        return false;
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
                pc.Indicators.ShowMovementPath(PathIndicatorId, movementaction);
            }
        }

        if (!(s.onThisSpace is Terrain))
        {
            pc.Indicators.ShowPoint(DotIndicatorId, s.gameObject.transform.position);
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
        pc.Indicators.ShowMovementPath(PathIndicatorId, movementaction);
        leftClick = false;
    }

    public virtual void InitializeInput()
    {
        
        
    }

    public virtual void HideIndicators()
    {
        pc?.Indicators.Hide(DotIndicatorId);
        pc?.Indicators.Hide(PathIndicatorId);
    }

    public void Enter() {}
    public void Exit() {}
}
