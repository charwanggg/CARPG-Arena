using System;
using UnityEngine;
using System.Collections;
using System.Collections.Generic;


public class DodgeReaction : IReaction, IHandlesInput
{
    private Hero reactor;
    public string Name => "Dodge";
    public float DMGmult => 0;
    public int ActionCost => 3;
    public string ResolutionInfo => "Dodge!";
    public GameObject Token => TokenManager.Instance.DodgeToken;
    private MoveAction dodgeMove;
    private bool moveQueued;
    public DodgeReaction(Hero p)
    {
        reactor = p;
        dodgeMove = new MoveAction(p);
        moveQueued = false;
    }

    public IEnumerator ReactionResolveCoroutine
    {
        get
        {
            // reactor.OnDodge?.Invoke();
            if (!moveQueued) { DuelManager.Instance.InsertActionEnd(dodgeMove); moveQueued = true; }
            yield return null;
        }
    }

    public void ActivateReaction(HitBit currHB, List<IAction> actions, List<HitBit> bits)
    {
        int focusCost = (currHB != null && currHB.IsDeft) ? 2 : 1;
        if (reactor != null && reactor.DodgeFocus >= focusCost)
        {
            //reactor.DodgeFocus = Mathf.Max(0, reactor.DodgeFocus - focusCost);
            foreach (HitBit hb in bits)
            {
                hb.SetReaction(this);
            }
        }
        else
        {
            // insufficient focus -> cannot set dodge reaction
        }
    }
    public bool isInputComplete => true;
    public void HandleInput(PlayerController pc)
    {
        pc.HandleMovementInput(dodgeMove);
    }

}