using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.TextCore.Text;
using UnityEngine.VFX;

public class HitBit : IActionBit
{
    public ICharacter Actor { get; set; }
    public ICharacter Target { get; set; }
    public float Damage { get; set; }
    public Vector2Int Range { get; set; }
    public IReaction Reaction { get; private set; }
    public event System.Action<IReaction> OnReactToHit;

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
    public void Resolve(out string info)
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
                if (Reaction is BlockReaction)
                {
                    Damage *= Reaction.DMGmult;
                    info = Reaction.ResolutionInfo;
                }
                else if (Reaction is DodgeReaction)
                {
                    Damage = 0;
                    info = Reaction.ResolutionInfo;
                } 
            }
            else
            {
                info = "hit";
            }
            int postMit = Target.TakeDamage((int)Damage);
            Target.TakePoiseDamage(postMit);
            //PopUpManager.Instance.DisplayPopUp("-" + postMit, 2f, Target.ObjectTransform.position + Vector3.up * 3f);
        }
    }
}
