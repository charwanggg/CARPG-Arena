using System;
using UnityEngine;
using System.Collections;
using System.Collections.Generic;


public class BlockReaction : IReaction
{
    private Hero reactor;
    public string Name => "Block";
    public string ResolutionInfo => "Block";
    public int ActionCost => 1;
    public float DMGmult => 1;
    public float BonusNegation => _neg; private float _neg;    
    public FocusType ReactionType => FocusType.Block;
    public GameObject Token => TokenManager.Instance.BlockToken;
    public BlockReaction(Hero p, IWeapon w)
    {
        reactor = p;
        _neg = w.BlockNegation;
    }

    public void ActivateReaction(HitBit currHB, List<IAction> actions, List<HitBit> bits)
    {
        int focusCost = (currHB != null && currHB.IsDeft) ? 2 : 1;
        if (reactor != null && reactor.BlockFocus >= focusCost)
        {
            currHB.SetReaction(this);
            reactor.ConsumeFocus(ReactionType, focusCost);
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