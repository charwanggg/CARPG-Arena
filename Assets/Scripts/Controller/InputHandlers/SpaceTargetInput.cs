using System.Collections;
using UnityEngine;
public class SpaceTargetInput : IInputHandler
{
    protected SimpleAction action;
    private PlayerController pc;
    private SquareIndicator spaceIndicator;
    public SpaceTargetInput(SpaceTarget spaceTarget)
    {
        action = (SimpleAction) spaceTarget;
    }

    public void SetController(PlayerController c)
    {
        pc = c;
        spaceIndicator = (SquareIndicator) pc.im.GetIndicatorOfType("Square", IndicatorType.Hex);
        spaceIndicator.Show();
    }

    private Vector2Int downedPos;
    public virtual void OnMouseDown(Vector2 pos)
    {
        Space s = pc.RaycastSpace(pos);
        downedPos = s.boardPosition;
        //spaceIndicator
    }

    public virtual void OnMouseUp(Vector2 pos)
    {   
        Space s = pc.RaycastSpace(pos);
        SimpleAction toAdd = action.Copy();
        if (s == null) return;
        ((SpaceTarget)toAdd).TargetSpace(s.boardPosition);
        pc.AddAction(toAdd);
    }
    public virtual void OnMouseMove(Vector2 pos)
    {
        Space s = pc.RaycastSpace(pos);
        if (s == null) return;
        spaceIndicator.IndicateSquare(s.gameObject.transform.position, 1f);
    }

    public virtual void OnAltUp(Vector2 pos)
    {
        
    }

    public virtual void OnAltDown(Vector2 pos)
    {
        
    }
    public void Enter() {}
    public void Exit() {}
}