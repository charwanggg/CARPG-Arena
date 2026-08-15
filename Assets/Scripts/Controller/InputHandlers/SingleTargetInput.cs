using System.Collections;
using UnityEngine;
public class SingleTargetInput : IInputHandler, IWorldTextProvider
{
    protected SimpleAction action;
    protected PlayerController pc;
    protected int TargetType = 0; //0 - Anything, 1 - Enemy, 2 - Ally
    protected const string TargetIndicatorId = "SingleTarget";
    protected ITargetable currentTarget;
    public virtual DisplayableText WorldText => action as DisplayableText;
    public SingleTargetInput(SingleTarget action)
    {
        this.action = (SimpleAction) action;
        TargetType = 1;
    }

    public void SetTargetType(int t)
    {
        TargetType = t;
    }

    public virtual void FirstInitialize()
    {
        string targetText = TargetType switch
        {
            1 => "Target Enemy",
            2 => "Target Ally",
            _ => "Target"
        };

        pc.InputPrompts.Show($"<sprite name=\"LeftClick\"> {targetText}");
    }
    public virtual void SetController(PlayerController c)
    {
        pc = c;
        currentTarget = TargetBasedOnMode(pc.mousePosAction.ReadValue<Vector2>());
        if (currentTarget != null)
        {
            pc.Indicators.ShowTarget(TargetIndicatorId, currentTarget.BoardPosition);
        } 
        else
        {
            // Create the indicator before hiding it so a later pointer-up can
            // release its pressed state without activating a fresh instance.
            pc.Indicators.ShowTarget(TargetIndicatorId, action.ActionUser.BoardPosition);
            pc.Indicators.Hide(TargetIndicatorId);
        }
    }

    public virtual void OnMouseDown(Vector2 pos)
    {
        if (currentTarget != null)
        {
            pc.Indicators.SetTargetPressed(TargetIndicatorId, true);
        }
    }

    public virtual void OnMouseUp(Vector2 pos)
    {   
        SimpleAction added = action.Copy();
        ((SingleTarget)added).TargetTargetable(currentTarget);
        pc.Indicators.SetTargetPressed(TargetIndicatorId, false);
        if (added.isInputComplete) pc.AddAction(added);
    }
    public virtual void OnMouseMove(Vector2 pos)
    {
        //Try Hover
        currentTarget = TargetBasedOnMode(pos);
        if (currentTarget != null)
        {
            pc.Indicators.ShowTarget(TargetIndicatorId, currentTarget.BoardPosition);
        } else
        {
            pc.Indicators.Hide(TargetIndicatorId);
        }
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
        pc?.Indicators.Hide("Default");
        pc?.Indicators.Hide(TargetIndicatorId);
    }

    protected ITargetable TargetBasedOnMode(Vector2 pos)
    {
        ITargetable t = null;
        switch (TargetType) {
            case 0: t = pc.RaycastTargetable(pos); break;
            case 1: t = pc.RaycastEnemy(pos); break;
            case 2: t = pc.RaycastAlly(pos); break;
            default: t = pc.RaycastTargetable(pos); break;
        }
        return t;
    }

    public void Enter() {}
    public void Exit() {}
}
