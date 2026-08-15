using System.Collections;
using UnityEngine;
public class ConfirmInput : IInputHandler
{
    protected SimpleAction action;
    private PlayerController pc;
    private const string SelfIndicatorId = "Self";
    
    public ConfirmInput(SimpleAction a)
    {
        action = a;
    }

    public virtual void FirstInitialize()
    {
        pc.InputPrompts.Show("<sprite name=\"LeftClick\"> Confirm");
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
        pc.Indicators.ShowTarget(SelfIndicatorId, action.ActionUser.BoardPosition);
    }

    public virtual void HideIndicators()
    {
        pc?.Indicators.Hide(SelfIndicatorId);
    }

    public void Enter() {}
    public void Exit() {}
}
