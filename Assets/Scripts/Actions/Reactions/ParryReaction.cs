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
            //reactor.ParryFocus = Mathf.Max(0, reactor.ParryFocus - focusCost);
            currHB.SetReaction(this);
        }
        else
        {
            // insufficient focus -> cannot set parry
        }
    }

    public virtual IEnumerator ReactionResolveCoroutine
    {
        get
        {
            //reactor.OnParry?.Invoke();
            reactor.ChangeActionCount(1);
            yield return null;
        }
    }
    public bool isInputComplete => true;
}