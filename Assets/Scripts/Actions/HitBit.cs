using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.VFX;

public class HitBit : MonoBehaviour, IActionBit
{
    public ICharacter Actor { get; set; }
    public ICharacter Target { get; set; }
    public float Damage { get; set; }
    public Vector2Int Range { get; set; }
    public IReaction Reaction { get; private set; }
    public event System.Action<IReaction> OnReactToHit;

    public bool IsDeft { get; set; } = false;
    public float NegationPen { get; set; } = 0f;

    public bool IsTrueStrike { get; set; } = false;
    public float TrueDamagePortion { get; set; } = 0f;

    public HitBit()
    {

    }
    public HitBit(ICharacter a, int d)
    {
        Actor = a;
        Damage = d;
    }
    public void SetReaction(IReaction r)
    {
        OnReactToHit?.Invoke(r);
        Reaction = r;
    }
    public virtual void Resolve(out string info)
    {
        info = "";
        if (BattleField.Instance.DistanceBetween(Actor, Target).x > Range.x
        || BattleField.Instance.DistanceBetween(Actor, Target).y > Range.y)
        {
            info = "miss";
            DamagePopUpManager.Instance.DisplayPopUp("Miss!", 1f, Target.ObjectTransform.position + Vector3.up * 3f);
            return;
        }

        float truePortion = IsTrueStrike ? Damage * Mathf.Clamp01(TrueDamagePortion) : 0f;
        float normalPortion = Damage - truePortion;

        int appliedTrue = 0;
        int appliedNormal = 0;

        if (IsTrueStrike)
        {
            info = "hit";
            Actor.HandleOnHit();

            // Apply stun-on-hit if empowered for next attack
            if (Actor is Hero stunActorTrue)
            {
                int stunA = stunActorTrue.ConsumeNextAttackStun();
                if (stunA > 0 && Target is Hero stunTargetTrue)
                {
                    stunTargetTrue.Stun(stunA);
                }
            }

            if (truePortion > 0.001f)
            {
                appliedTrue = Target.TakeTrueDamage(Mathf.RoundToInt(truePortion));
            }

            if (Reaction != null)
            {
                DuelManager.Instance.QueueTurnEvent(Reaction.ReactionResolveCoroutine);

                if (normalPortion > 0.001f)
                {
                    appliedNormal = Target.TakeDamage(Mathf.RoundToInt(normalPortion * Reaction.DMGmult));
                }
            }
            else
            {
                if (normalPortion > 0.001f)
                {
                    appliedNormal = Target.TakeDamage(Mathf.RoundToInt(normalPortion));
                }
            }
        }
        else
        {
            if (Reaction != null)
            {
                DuelManager.Instance.QueueTurnEvent(Reaction.ReactionResolveCoroutine);
                appliedNormal = Target.TakeDamage(Mathf.RoundToInt(Damage * Reaction.DMGmult));
                info = Reaction.ResolutionInfo;
            }
            else
            {
                info = "hit";
                DuelManager.Instance.CallHitStun();
                Actor.HandleOnHit();
            }
            int postMit = Target.TakeDamage((int)Damage);
            Target.TakePoiseDamage(postMit);
            //PopUpManager.Instance.DisplayPopUp("-" + postMit, 2f, Target.ObjectTransform.position + Vector3.up * 3f);
        }
    }

    
}
