using System;
using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System.Linq;


public class BlockReaction : Reaction
{
    public override GameObject Token => TokenManager.Instance.BlockToken;
    public IWeapon Weapon => weapon;
    private IWeapon weapon;
    public BlockReaction(Hero p, IWeapon w)
    {
        Name = "Block";
        ResolutionInfo = "block";
        ActionCost = 1;
        BonusNegation = w.BlockNegation;
        ReactionType = FocusType.Block;

        Reactor = p;
        weapon = w;
    }

    public override List<IHitBit> GetListOfAffectedBits(IHitBit currHB, List<SimpleAction> actions, List<IHitBit> bits)
    {
        return new IHitBit[] { currHB }.ToList();
    }
    
    public override IEnumerator ReactionResolveCoroutine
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
            Actor attacker = AffectedHitBits[0].Actor;
            Reactor.FaceTransform(attacker.ObjectTransform);
            ((Hero)Reactor).VFXController.PlayBlockVFX(Reactor, attacker);
            yield return null;
            //ReactionBangManager.Instance.CreateReactionBang(Reactor.ObjectTransform.position, this);
            
        }
    }
}

public class StaleBlockReaction : Reaction
{
    public override GameObject Token => TokenManager.Instance.BlockToken;
    private IWeapon weapon;
    public StaleBlockReaction(Hero p, IWeapon w)
    {
        Name = "Stale Block";
        ResolutionInfo = "block";
        ActionCost = 1;
        STMCost = 10;
        BonusNegation = w.BlockNegation * 0.5f;
        ReactionType = FocusType.Block;
        FocusCost = 0;

        Reactor = p;
        weapon = w;
    }

    public override List<IHitBit> GetListOfAffectedBits(IHitBit currHB, List<SimpleAction> actions, List<IHitBit> bits)
    {
        return new IHitBit[] { currHB }.ToList();
    }
    
    public override IEnumerator ReactionResolveCoroutine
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
            Reactor.FaceTransform(AffectedHitBits[0].Actor.ObjectTransform);
            yield return null;
            
        }
    }
}