using System;
using UnityEngine;
using System.Collections;
using System.Collections.Generic;


public class BlockReaction : IReaction
{
    private Hero reactor;
    private float _neg;
    public string Name => "Block";
    public float DMGmult => 1 - _neg;
    public int ActionCost => 1;
    public string ResolutionInfo => "Blocked!";
    public GameObject Token => TokenManager.Instance.BlockToken;
    public BlockReaction(Hero p, IWeapon w)
    {
        reactor = p;
        _neg = w.BlockNegation + reactor.DMGnegation;
    }

    public void ActivateReaction(HitBit currHB, List<IAction> actions, List<HitBit> bits)
    {
        int focusCost = (currHB != null && currHB.IsDeft) ? 2 : 1;
        if (reactor != null && reactor.BlockFocus >= focusCost)
        {
            // reactor.BlockFocus -= focusCost;
            // reactor.ConsumeReaction(); // Clear Dazed after declaring reaction
            currHB.SetReaction(this);
            reactor.ConsumeFocus(FocusType.Block, focusCost);
        }
    }
    
    public IEnumerator ReactionResolveCoroutine
    {
        get
        {
            reactor.HandleOnBlock();
            reactor.CharAnimator.animator.SetTrigger("Block");
            ReactionBangManager.Instance.CreateReactionBang(reactor.ObjectTransform.position, this);
            yield return null;
        }
    }

}