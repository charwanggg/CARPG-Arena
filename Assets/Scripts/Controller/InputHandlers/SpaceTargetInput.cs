using System.Collections;
using UnityEngine;
public class SpaceTargetInput : IInputHandler
{
    protected SimpleAction action;
    protected PlayerController pc;
    protected HexIndicator spaceIndicator;
    public SpaceTargetInput(SpaceTarget spaceTarget)
    {
        action = (SimpleAction) spaceTarget;
    }

    public virtual void FirstInitialize()
    {
        pc.PlayerCanvas.inputInfo.Open();
        pc.PlayerCanvas.inputInfo.SetText("<sprite name=\"LeftClick\"> Select");
    }

    public virtual void SetController(PlayerController c)
    {
        pc = c;
        spaceIndicator = (HexIndicator) pc.im.GetIndicatorOfType("Hex", IndicatorType.Hex);
        spaceIndicator.Show();
    }

    private Vector2Int downedPos;
    public virtual void OnMouseDown(Vector2 pos)
    {
        Space s = pc.RaycastSpace(pos);
        downedPos = s.boardPosition;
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

    public virtual void InitializeInput()
    {
        pc.DefaultInitializeInput(action);
    }

    public virtual void HideIndicators()
    {
        pc?.im.Hide("Default");
        spaceIndicator?.Hide();
    }

    public void Enter() {}
    public void Exit() {}
}
