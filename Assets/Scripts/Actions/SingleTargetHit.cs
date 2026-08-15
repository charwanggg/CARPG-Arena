using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.VFX;

public class SingleTargetHit : IHitBit
{
    public Actor ActionUser { get; set; }
    public ITargetable Target { get; set; }
    public float Damage { get; set; }    
    public bool IsDeft { get; set; } = false;
    public float NegationPen { get; set; } = 0f;
    public float TrueStrike { get; set; } = 0f;
    public float DamageBonus {get; set; } = 0f;
    public IWeapon Weapon {get; set; }
    public int Range { get; set; }
    public Reaction Reaction { get; private set; }
    public event System.Action<Reaction> OnReactionAdded;
    public event System.Action<Reaction> OnReactionRemoved;

    public SingleTargetHit()
    {

    }
    public SingleTargetHit(Actor a, int d)
    {
        ActionUser = a;
        Damage = d;
    }
    public void SetReaction(Reaction r)
    {
        OnReactionAdded?.Invoke(r);
        Reaction = r;
    }

    public Reaction GetReactionFor(Actor r)
    {
        if (ReferenceEquals(Target, r))
        {
            return Reaction;
        }
        return null;
    }

    public void RemoveReaction(Actor r)
    {
        if (ReferenceEquals(Target, r))
        {
            OnReactionRemoved?.Invoke(Reaction);
            Reaction = null;
        }
    }
    public virtual void Resolve(out string info)
    {
        info = "";
        ActionUser.HandleOnBeforeHit(this);
        if (!BattleField.InRange(Range, ActionUser.BoardPosition, Target.BoardPosition))
        {
            info = "miss";
            DuelManager.Instance.ReportDamageFeedback(
                Target,
                "Miss!",
                DamageFeedbackType.Miss);
            return;
        }

        Target.HandleGetsHit(MakeHitInfo());
        if (TrueStrike > 0f)
        {
            info = "hit"; 
            ActionUser.HandleOnHit(Target);
            if (Reaction != null)
            {
                DuelManager.Instance.DispatchCoroutine(Reaction.ReactionResolveCoroutine);
            }
        }
        else
        {
            if (Reaction != null)
            {
                info = Reaction.ResolutionInfo;
                DuelManager.Instance.DispatchCoroutine(Reaction.ReactionResolveCoroutine);
            }
            else
            {
                info = "hit";
                ActionUser.HandleOnHit(Target);
            }
        }
    }
    public HitInfo MakeHitInfo()
    {
        float UniqueMultiplier = 1f;
        float HitDamageBonus = 1f + this.DamageBonus;

        foreach (Buff b in ActionUser.Buffs)
        {
            HitDamageBonus += b.getModifierOfType(BuffType.DamageBonus);
            
            if (b.isType(BuffType.DamageMultiplier))
            {
                UniqueMultiplier *= b.getModifierOfType(BuffType.DamageMultiplier);
            }
        }
        Debug.Log("Damage bonus " + HitDamageBonus);
        float preMitDamage = UniqueMultiplier * HitDamageBonus * Damage;
        return new HitInfo
        {
            Reaction = this.Reaction,
            DamageOrigin = ActionUser.ObjectTransform.position,
            Damage = (int) preMitDamage,
            TrueStrike = this.TrueStrike,
            NegationPen = this.NegationPen,
            DamageBonus = this.DamageBonus,
        };
    }
}

public interface IHitBit : IActionBit
{
    Actor ActionUser { get; }
    float Damage { get; set; }
    bool IsDeft { get; }
    float NegationPen { get; }
    float TrueStrike { get; }
    float DamageBonus {get; }
    IWeapon Weapon {get; }
    public event System.Action<Reaction> OnReactionAdded; //Reaction given is new reaction
    public event System.Action<Reaction> OnReactionRemoved; //Reaction is the removed;
    void SetReaction(Reaction r);
    Reaction GetReactionFor(Actor actor); 
    void RemoveReaction(Actor actor);
}

public struct HitInfo
{
    public Reaction Reaction;
    public Vector3 DamageOrigin;
    public int Damage;
    public float TrueStrike;
    public float NegationPen;
    public float DamageBonus;
}
