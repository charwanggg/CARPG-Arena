using System.Collections;
using UnityEngine;
public class ConfirmInput : IInputHandler
{
    protected SimpleAction action;
    private PlayerController pc;
    public ConfirmInput(SimpleAction a)
    {
        action = a;
    }

    public void SetController(PlayerController c)
    {
        pc = c;
    }
    public virtual void OnMouseDown(Vector2 pos)
    {
        SimpleAction toAdd = action.Copy();
        pc.AddAction(action);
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

    public void Enter() {}
    public void Exit() {}
}