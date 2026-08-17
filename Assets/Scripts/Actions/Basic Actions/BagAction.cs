using UnityEngine;
using System.Collections;
using System.Collections.Generic;


public class BagAction : SimpleAction, InstantResolution
{
    public override string Name => "Bag";
    public override string Description { get; }
    public override int ActionCost => 1;
    public override int STMCost => 0;
    public override int TargetRange => 0;
    public override bool IsAttack => false;
    public override Actor ActionUser { get; }
    public override GameObject Token => TokenManager.Instance.MoveToken;

    public BagAction(Actor a)
    {
        ActionUser = a;
    }

    public override List<IActionBit> Bits
    {
        get
        {
            List<IActionBit> ret = new List<IActionBit>();
            return ret;
        }
    }

    public override SimpleAction Copy()
    {
        return new SaveAction(ActionUser);
    }

    private List<IWeapon> newInHand;
    private List<IWeapon> newInBag;
    public void SetFinalBagSetUp(List<IWeapon> newHand, List<IWeapon> newBag)
    {
        newInHand = newHand;
        newInBag = newBag;
    }

    public override bool isInputComplete => true;

    public override IInputHandler GetInputHandler()
    {
        return new BagInput(this);
    }
    public void InstantResolve()
    {
        ActionUser.ghost.RearrangeBag(newInHand);
    }
    public void Undo()
    {
        
    }
    public override IEnumerator ResolveCoroutine
    {
        get
        {
            yield return new WaitForSeconds(0.5f);
            (ActionUser as Hero).RearrangeBag(newInHand, newInBag);
            yield return new WaitForSeconds(0.75f);
        }
    }

}


public class BagInput : IInputHandler
{
    protected BagAction action;
    private IBagService bagService;
    private PlayerController pc;
    private const string SelfIndicatorId = "Self";
    
    public BagInput(BagAction a)
    {
        action = a;
    }

    public virtual void FirstInitialize()
    {
        pc.InputPrompts.Show("<sprite name=\"RightClick\"> Confirm");
    }

    public void SetController(PlayerController c)
    {
        pc = c;
        bagService = pc.BagService;
        pc.BagService.SetLocked(false);
    }
    public virtual void OnMouseDown(Vector2 pos)
    {
        
    }

    public virtual void OnMouseUp(Vector2 pos)
    {   
        
    }
    public virtual void OnMouseMove(Vector2 pos)
    {
        
    }

    public virtual void OnAltUp(Vector2 pos)
    {
        action.SetFinalBagSetUp(bagService.GetHands(), bagService.GetBag());

        pc.AddAction(action);
        pc.HandleFinishAction();
        pc.BagService.SetLocked(true);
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