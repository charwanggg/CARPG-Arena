using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.VFX;

public class HitBit : MonoBehaviour, IActionBit
{
    public ICharacter Actor { get; set; }
    public ITargetable Target { get; set; }
    public float Damage { get; set; }
    public Vector2Int Range { get; set; }
    public IReaction Reaction { get; private set; }
    public event System.Action<IReaction> OnReactToHit;

    public bool IsDeft { get; set; } = false;
    public float NegationPen { get; set; } = 0f;

    public bool IsTrueStrike { get; set; } = false;
    public float TrueStrike { get; set; } = 0f;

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

        float truePortion = IsTrueStrike ? Damage * Mathf.Clamp01(TrueStrike) : 0f;
        float normalPortion = Damage - truePortion;

        int appliedTrue = 0;
        int appliedNormal = 0;

        if (TrueStrike > 0f)
        {
            info = "hit"; 
            Target.HandleGetsHit(this);
            Actor.HandleOnHit(Target);
        }
        else
        {
            Target.HandleGetsHit(this);
            if (Reaction != null)
            {
                info = Reaction.ResolutionInfo;
                DuelManager.Instance.QueueTurnEvent(Reaction.ReactionResolveCoroutine);
            }
            else
            {
                info = "hit";
                Actor.HandleOnHit(Target);
            }
        }
    }

    
}
