using System.Collections;
using UnityEngine;
public class ConfirmInput : IInputHandler
{

    private PlayerController pc;
    public ConfirmInput()
    {
        
    }

    public void SetController(PlayerController c)
    {
        pc = c;
    }
    private bool confirm;
    public virtual void OnMouseDown(Vector2 pos)
    {
        confirm = true;
    }

    public virtual void OnMouseUp(Vector2 pos)
    {   
        if (confirm)
        {
            pc.PlayerLocksInHovered();
        }   
    }
    public virtual void OnMouseMove(Vector2 pos)
    {
        confirm = false;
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