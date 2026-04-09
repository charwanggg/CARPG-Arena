using System.Collections;
using UnityEngine;
public class SpaceTargetInput : IInputHandler
{
    private SpaceTarget spaceTargetAction;
    private PlayerController pc;
    private SquareIndicator spaceIndicator;

    public SpaceTargetInput(SpaceTarget action)
    {
        this.spaceTargetAction = action;
    }

    public void SetController(PlayerController c)
    {
        pc = c;
        spaceIndicator = (SquareIndicator) pc.im.GetIndicatorOfType("Square", IndicatorType.Square);
        spaceIndicator.Show();
    }

    private bool leftClick = false;
    private Vector2Int downedPos;
    public virtual void OnMouseDown(Vector2 pos)
    {
        leftClick = true;
        Space s = pc.RaycastSpace(pos);
        downedPos = s.boardPosition;
        //spaceIndicator
    }

    public virtual void OnMouseUp(Vector2 pos)
    {   
        leftClick = false;
        Space s = pc.RaycastSpace(pos);
        if (s == null) return;
        spaceTargetAction.TargetSpace(s.boardPosition);
        pc.PlayerLocksInHovered();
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