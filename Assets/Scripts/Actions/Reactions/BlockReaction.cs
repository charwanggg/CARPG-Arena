using System;
using UnityEngine;
using System.Collections;
using System.Collections.Generic;


public class BlockReaction : IReaction
{
    public Hero Reactor {get; private set; }
    public string Name => "Block";
    public string ResolutionInfo => "block";
    public int ActionCost => 1;
    public float DMGmult => 1;
    public float BonusNegation => _neg; private float _neg;    
    public FocusType ReactionType => FocusType.Block;
    public GameObject Token => TokenManager.Instance.BlockToken;
    private IWeapon weapon;
    private IActor attacker;
    public BlockReaction(Hero p, IWeapon w)
    {
        Reactor = p;
        weapon = w;
        _neg = w.BlockNegation;
    }

    public bool ActivateReaction(IHitBit currHB, List<IAction> actions, List<IHitBit> bits)
    {
        int focusCost = (currHB != null && currHB.IsDeft) ? 2 : 1;
        if (Reactor != null && Reactor.BlockFocus >= focusCost)
        {
            currHB.SetReaction(this);
            Reactor.ConsumeFocus(ReactionType, focusCost);
            attacker = currHB.Actor;
            return true;
        }
        return false;
    }
    
    public IEnumerator ReactionResolveCoroutine
    {
        get
        {
            Reactor.HandleOnBlock();

            if (weapon.InHand == 0)
            {
                Reactor.CharAnimator.Animator.SetTrigger("Block L");
            } else
            {
                Reactor.CharAnimator.Animator.SetTrigger("Block R");
            }
            Reactor.FaceTransform(attacker.ObjectTransform);
            yield return null;
            ReactionBangManager.Instance.CreateReactionBang(Reactor.ObjectTransform.position, this);
            
        }
    }

}