using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.VFX;

public class SingleTargetHit : IHitBit
{
    public IActor Actor { get; set; }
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
    public SingleTargetHit(IActor a, int d)
    {
        Actor = a;
        Damage = d;
    }
    public void SetReaction(Reaction r)
    {
        OnReactionAdded?.Invoke(r);
        Reaction = r;
    }

    public Reaction GetReactionFor(IActor r)
    {
        if (ReferenceEquals(Target, r))
        {
            return Reaction;
        }
        return null;
    }

    public void RemoveReaction(IActor r)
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
        Actor.HandleOnBeforeHit(this);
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

        foreach (Buff b in Actor.Buffs)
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
    IActor Actor { get; }
    float Damage { get; set; }
    bool IsDeft { get; }
    float NegationPen { get; }
    float TrueStrike { get; }
    float DamageBonus {get; }
    IWeapon Weapon {get; }
    public event System.Action<Reaction> OnReactionAdded; //Reaction given is new reaction
    public event System.Action<Reaction> OnReactionRemoved; //Reaction is the removed;
    void SetReaction(Reaction r);
    Reaction GetReactionFor(IActor actor); 
    void RemoveReaction(IActor actor);
}

public struct HitInfo
{
    public Reaction Reaction;
    public int Damage;
    public float TrueStrike;
    public float NegationPen;
    public float DamageBonus;
}