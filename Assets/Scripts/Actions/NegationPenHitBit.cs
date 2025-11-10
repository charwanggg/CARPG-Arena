using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.VFX;

public class NegationPenHitBit : HitBit
{
    private float negationPenetration; // 0.5 = 50% negation penetration

    public NegationPenHitBit(float negationPenetration)
    {
        this.negationPenetration = negationPenetration;
    }

    public override void Resolve(out string info)
    {
        info = "";

        if (BattleField.Instance.DistanceBetween(Actor, Target).x > Range.x
         || BattleField.Instance.DistanceBetween(Actor, Target).y > Range.y)
        {
            info = "miss";
            DamagePopUpManager.Instance.DisplayPopUp("Miss!", 1f, Target.ObjectTransform.position + Vector3.up * 3f);
            return;
        }

        if (Reaction != null)
        {
            DuelManager.Instance.QueueTurnEvent(Reaction.ReactionResolveCoroutine);
            Damage *= Reaction.DMGmult;
            info = Reaction.ResolutionInfo;
        }
        else
        {
            info = "hit";
            Actor.HandleOnHit();
        }

        // Call the new TakeDamage overload
        int postMit = Target.TakeDamage((int)Damage, negationPenetration);
        Target.TakePoiseDamage(postMit);
    }
}