using System.Collections;
using UnityEngine;
public class SingleTargetInput : IInputHandler, IWorldTextProvider
{
    protected SimpleAction action;
    protected SingleTarget singleTarget;
    protected PlayerController pc;
    protected const string TargetIndicatorId = "SingleTarget";
    protected ITargetable currentTarget;
    public virtual DisplayableText WorldText => action as DisplayableText;
    public SingleTargetInput(SingleTarget action)
    {
        this.action = (SimpleAction) action;
        singleTarget = action;
    }

    public virtual void FirstInitialize()
    {
        string targetText = singleTarget.TargetType switch
        {
            global::TargetType.Enemy => "Target Enemy",
            global::TargetType.Ally => "Target Ally",
            global::TargetType.AllyAndSelf => "Target Ally or Self",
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
        return singleTarget.TargetType switch
        {
            global::TargetType.Enemy => pc.RaycastEnemy(pos),
            global::TargetType.Ally => pc.RaycastAlly(pos),
            global::TargetType.AllyAndSelf => pc.RaycastAlly(pos, true),
            _ => pc.RaycastTargetable(pos),
        };
    }

    public void Enter() {}
    public void Exit() {}
}
