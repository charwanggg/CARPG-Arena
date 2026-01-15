using System;
using UnityEngine;
using System.Collections;
using System.Collections.Generic;


public class ParryReaction : IReaction
{
    public string Name => "Parry";
    protected Hero reactor;
    protected IWeapon weapon;
    private float DMGneg;
    public float DMGmult => 1 - DMGneg;
    public int ActionCost => 0;
    public string ResolutionInfo => "Parry!";
    public GameObject Token => TokenManager.Instance.ParryToken;
    public ParryReaction(Hero p, IWeapon w)
    {
        reactor = p;
        weapon = w;
        DMGneg = w.ParryNegation;
    }

    public virtual void ActivateReaction(HitBit currHB, List<IAction> actions, List<HitBit> bits)
    {
        int focusCost = (currHB != null && currHB.IsDeft) ? 2 : 1;
        if (reactor != null && reactor.ParryFocus >= focusCost)
        {
            // reactor.ParryFocus -= focusCost;
            // reactor.ConsumeReaction(); // Clear Dazed after declaring reaction
            currHB.SetReaction(this);
            reactor.ConsumeFocus(FocusType.Parry, focusCost);
        }
    }

    public virtual IEnumerator ReactionResolveCoroutine
    {
        get
        {
            reactor.HandleOnParry();
            reactor.ChangeActionCount(1);
            reactor.CharAnimator.animator.SetTrigger("Parry");
            ReactionBangManager.Instance.CreateReactionBang(reactor.ObjectTransform.position, this);
            DuelManager.Instance.Rally(reactor);
            yield return null;
        }
    }
    public bool isInputComplete => true;
}