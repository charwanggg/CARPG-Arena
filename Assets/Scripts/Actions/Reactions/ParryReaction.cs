using System;
using UnityEngine;
using UnityEngine.TextCore.Text;
using System.Collections;
using System.Collections.Generic;


public class ParryReaction : IReaction 
{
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

    public void ActivateReaction(HitBit currHB, List<IAction> actions, List<HitBit> bits)
    {
        currHB.SetReaction(this);
    }

    public virtual IEnumerator ReactionResolveCoroutine
    {
        get
        {
            reactor.ChangeActionCount(1);
            yield return null;
        }
    }
    public bool isInputComplete => true;
}