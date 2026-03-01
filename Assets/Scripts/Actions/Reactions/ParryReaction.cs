using System;
using UnityEngine;
using System.Collections;
using System.Collections.Generic;


public class ParryReaction : IReaction
{
    public Hero Reactor {get; protected set; }
    public string Name => "Parry";
    public string ResolutionInfo => "parry";
    public int ActionCost => 0;
    public float BonusNegation => 0f;
    public FocusType ReactionType => FocusType.Parry;
    public float DMGmult => mult; private float mult;
    protected IWeapon weapon;    
    public GameObject Token => TokenManager.Instance.ParryToken;
    public ParryReaction(Hero p, IWeapon w)
    {
        Reactor = p;
        weapon = w;
        mult = 1 - w.ParryNegation;
    }

    public virtual bool ActivateReaction(IHitBit currHB, List<IAction> actions, List<IHitBit> bits)
    {
        int focusCost = (currHB != null && currHB.IsDeft) ? 2 : 1;
        if (Reactor != null && Reactor.ParryFocus >= focusCost)
        {
            currHB.SetReaction(this);
            Reactor.ConsumeFocus(ReactionType, focusCost);
            return true;
        }
        return false;
    }

    public virtual IEnumerator ReactionResolveCoroutine
    {
        get
        {
            Reactor.HandleOnParry();
            Reactor.ChangeActionCount(1);
            if (weapon.InHand == 0)
            {
                Reactor.CharAnimator.Animator.SetTrigger("Parry L");
            } else
            {
                Reactor.CharAnimator.Animator.SetTrigger("Parry R");
            }
            ReactionBangManager.Instance.CreateReactionBang(Reactor.ObjectTransform.position, this);
            DuelManager.Instance.Rally(Reactor);
            yield return null;
        }
    }
    public bool isInputComplete => true;
}