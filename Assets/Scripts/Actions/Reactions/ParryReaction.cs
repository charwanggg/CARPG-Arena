using System;
using UnityEngine;
using System.Collections;
using System.Collections.Generic;


public class ParryReaction : IReaction
{
    protected Hero reactor;
    public string Name => "Parry";
    public string ResolutionInfo => "Parry";
    public int ActionCost => 0;
    public float BonusNegation => 0f;
    public FocusType ReactionType => FocusType.Parry;
    public float DMGmult => mult; private float mult;
    protected IWeapon weapon;    
    public GameObject Token => TokenManager.Instance.ParryToken;
    public ParryReaction(Hero p, IWeapon w)
    {
        reactor = p;
        weapon = w;
        mult = 1 - w.ParryNegation;
    }

    public virtual void ActivateReaction(HitBit currHB, List<IAction> actions, List<HitBit> bits)
    {
        int focusCost = (currHB != null && currHB.IsDeft) ? 2 : 1;
        if (reactor != null && reactor.ParryFocus >= focusCost)
        {
            currHB.SetReaction(this);
            reactor.ConsumeFocus(ReactionType, focusCost);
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