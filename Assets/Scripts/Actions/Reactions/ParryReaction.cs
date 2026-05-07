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
        if (!FocusEconomy.TryChargeForHit(Reactor, ReactionType, currHB)) return false;
        currHB.SetReaction(this);
        return true;
    }

    // Shared parry presentation: handle-on-parry hook, +1 AC, animation trigger
    // by hand, reaction-bang VFX. Subclasses (CounterParryReaction, future variants)
    // call this and add their own post-effects without copying the animation block.
    protected void RunParryPresentation()
    {
        Reactor.HandleOnParry();
        Reactor.ChangeActionCount(1);
        string trigger = weapon.InHand == 0 ? "Parry L" : "Parry R";
        Reactor.CharAnimator.Animator.SetTrigger(trigger);
        ReactionBangManager.Instance.CreateReactionBang(Reactor.ObjectTransform.position, this);
    }

    public virtual IEnumerator ReactionResolveCoroutine
    {
        get
        {
            RunParryPresentation();
            DuelManager.Instance.Rally(Reactor);
            yield return null;
        }
    }
    public bool isInputComplete => true;
}