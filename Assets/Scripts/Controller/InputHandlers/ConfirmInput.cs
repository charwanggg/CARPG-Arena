using System.Collections;
using UnityEngine;
public class ConfirmInput : IInputHandler
{
    protected SimpleAction action;
    private PlayerController pc;
    private RingIndicator selfIndicator;
    public ConfirmInput(SimpleAction a)
    {
        action = a;
    }

    public virtual void FirstInitialize()
    {
        pc.PlayerCanvas.inputInfo.Open();
        pc.PlayerCanvas.inputInfo.SetText("<sprite name=\"LeftClick\"> Confirm");
    }

    public void SetController(PlayerController c)
    {
        pc = c;
    }
    public virtual void OnMouseDown(Vector2 pos)
    {
        SimpleAction toAdd = action.Copy();
        pc.AddAction(toAdd);
    }

    public virtual void OnMouseUp(Vector2 pos)
    {   
        //pc.PlayerLocksInHovered();
    }
    public virtual void OnMouseMove(Vector2 pos)
    {
        
    }

    public virtual void OnAltUp(Vector2 pos)
    {
        
    }

    public virtual void OnAltDown(Vector2 pos)
    {
        
    }

    public virtual void InitializeInput()
    {
        selfIndicator = (RingIndicator) pc.im.GetIndicatorOfType("Self", IndicatorType.Ring);
        selfIndicator.MoveIndicator(action.ActionUser.BoardPosition);
    }

    public virtual void HideIndicators()
    {
        selfIndicator?.Hide();
    }

    public void Enter() {}
    public void Exit() {}
}
