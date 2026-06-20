using System;
using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System.Linq;


public class ParryReaction : Reaction
{
    protected IWeapon weapon;    
    public IWeapon Weapon => weapon;
    public override GameObject Token => TokenManager.Instance.ParryToken;
    public ParryReaction(Actor p, IWeapon w)
    {
        Reactor = p;
        weapon = w;

        Name = "Parry";
        ResolutionInfo = "parry";
        ActionCost = 0;
        FlatReduction = weapon.WeaponInfo.parryRed;
        if (Reactor is Hero hero)
        {
            FlatReduction += hero.RES;
        }
        ReactionType = FocusType.Parry;

    }

    public override List<IHitBit> GetListOfAffectedBits(IHitBit currHB, List<SimpleAction> actions, List<IHitBit> bits)
    {
        return new IHitBit[] { currHB }.ToList();
    }

    public override IEnumerator ReactionResolveCoroutine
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
            Reactor.FaceTransform(AffectedHitBits[0].Actor.ObjectTransform);
            ReactionBangManager.Instance.CreateReactionBang(Reactor.ObjectTransform.position, this);
            DuelManager.Instance.Rally(Reactor);
            yield return null;
        }
    }
    public bool isInputComplete => true;
}

public class StaleParryReaction : Reaction
{
    protected IWeapon weapon;    
    public IWeapon Weapon => weapon;
    public override GameObject Token => TokenManager.Instance.ParryToken;
    public StaleParryReaction(Actor p, IWeapon w)
    {
        Reactor = p;
        weapon = w;
        Name = "Parry";
        ResolutionInfo = "parry";
        ActionCost = 0;
        STMCost = 25;
        FocusCost = 0;
        FlatReduction = weapon.WeaponInfo.parryRed;
        if (Reactor is Hero hero)
        {
            FlatReduction += hero.RES;
        }
        ReactionType = FocusType.Parry;
    }

    public override List<IHitBit> GetListOfAffectedBits(IHitBit currHB, List<SimpleAction> actions, List<IHitBit> bits)
    {
        return new IHitBit[] { currHB }.ToList();
    }

    public override IEnumerator ReactionResolveCoroutine
    {
        get
        {
            Reactor.HandleOnParry();
            if (weapon.InHand == 0)
            {
                Reactor.CharAnimator.Animator.SetTrigger("Parry L");
            } else
            {
                Reactor.CharAnimator.Animator.SetTrigger("Parry R");
            }
            Reactor.FaceTransform(AffectedHitBits[0].Actor.ObjectTransform);
            ReactionBangManager.Instance.CreateReactionBang(Reactor.ObjectTransform.position, this); 
            yield return null;
        }
    }
    public bool isInputComplete => true;
}
