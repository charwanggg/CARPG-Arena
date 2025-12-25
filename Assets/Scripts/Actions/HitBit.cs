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
        }
        else
        {
            if (Reaction != null)
            {
                DuelManager.Instance.QueueTurnEvent(Reaction.ReactionResolveCoroutine);
                Damage *= Reaction.DMGmult;
                info = Reaction.ResolutionInfo;
            }
            else
            {
                info = "hit";
                DuelManager.Instance.CallHitStun();
                Actor.HandleOnHit();
            }
            int postMit = Target.TakeDamage((int)Damage, NegationPen);
            Target.TakePoiseDamage(postMit);

            if (info == "hit")
            {
                if ((float) postMit / (float) Target.MaxHealth >= 0.25f)
                {
                    Target.CharAnimator.animator.SetTrigger("HitHeavy");
                }
                else
                {
                    Target.CharAnimator.animator.SetTrigger("HitLight");
                }
            }
            
            //PopUpManager.Instance.DisplayPopUp("-" + postMit, 2f, Target.ObjectTransform.position + Vector3.up * 3f);
        }
    }

    
}
