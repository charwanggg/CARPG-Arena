using System;
using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System.Linq;


public class BlockReaction : Reaction
{
    public override GameObject Token => TokenManager.Instance.BlockToken;
    private IWeapon weapon;
    private IActor attacker;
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
            Reactor.FaceTransform(attacker.ObjectTransform);
            yield return null;
            ReactionBangManager.Instance.CreateReactionBang(Reactor.ObjectTransform.position, this);
            
        }
    }

}