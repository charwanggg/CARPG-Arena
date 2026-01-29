using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.VFX;

public class SingleTargetHit : MonoBehaviour, IHitBit
{
    public ICharacter Actor { get; set; }
    public ITargetable Target { get; set; }
    public float Damage { get; set; }    
    public bool IsDeft { get; set; } = false;
    public float NegationPen { get; set; } = 0f;
    public float TrueStrike { get; set; } = 0f;
    public float DamageBonus {get; set; } = 0f;
    public Vector2Int Range { get; set; }
    public IReaction Reaction { get; private set; }
    public event System.Action<IReaction> OnReactToHit;

    public SingleTargetHit()
    {

    }
    public SingleTargetHit(ICharacter a, int d)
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
        if (!BattleField.InRange(Range, Actor.BoardPosition, Target.BoardPosition))
        {
            info = "miss";
            DamagePopUpManager.Instance.DisplayPopUp("Miss!", 1f, Target.ObjectTransform.position + Vector3.up * 3f);
            return;
        }


        Target.HandleGetsHit(MakeHitInfo());
        if (TrueStrike > 0f)
        {
            info = "hit"; 
            Actor.HandleOnHit(Target);
            if (Reaction != null)
            {
                DuelManager.Instance.QueueTurnEvent(Reaction.ReactionResolveCoroutine);
            }
        }
        else
        {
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
    public HitInfo MakeHitInfo()
    {
        float UniqueMultiplier = 1f;
        float HitDamageBonus = 1f + this.DamageBonus;

        foreach (IBuff b in Actor.Buffs)
        {
            HitDamageBonus += b.getModifierOfType(BuffType.DamageBonus);
            if (b.isType(BuffType.DamageMultiplier))
            {
                UniqueMultiplier *= b.getModifierOfType(BuffType.DamageMultiplier);
            }
        }
        float preMitDamage = UniqueMultiplier * HitDamageBonus * Damage;
        return new HitInfo
        {
            Reaction = this.Reaction,
            Damage = (int) preMitDamage,
            TrueStrike = this.TrueStrike,
            NegationPen = this.NegationPen,
            DamageBonus = this.DamageBonus,
        };
    }
}

public interface IHitBit : IActionBit
{
    ICharacter Actor { get; }
    float Damage { get; }
    bool IsDeft { get;}
    float NegationPen { get;}
    float TrueStrike { get;}
    float DamageBonus {get; }
    public event System.Action<IReaction> OnReactToHit;
    void SetReaction(IReaction r);
}

public struct HitInfo
{
    public IReaction Reaction;
    public int Damage;
    public float TrueStrike;
    public float NegationPen;
    public float DamageBonus;
}