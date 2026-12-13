using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.VFX;

public class SingleTargetHit : IHitBit
{
    public Actor ActionUser { get; set; }
    public ITargetable Target { get; set; }
    public IWeapon Weapon {get; set; }
    public float Damage { get; set; }    
    public bool IsDeft { get; set; } = false;
    public float NegationPen { get; set; } = 0f;
    public float TrueStrike { get; set; } = 0f;
    public float DamageBonus {get; set; } = 0f;
    public float LifeSteal {get; set; } = 0f;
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
        if (!ReferenceEquals(r.Reactor, Target)) return;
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
            ActionUser.HandleOnHitFailed(this);
            return;
        }

        Target.HandleGetsHit(MakeHitInfo());

        if (TrueStrike > 0f)
        {
            info = "hit"; 
            ActionUser.HandleOnHit(this, Target);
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
                ActionUser.HandleOnHitFailed(this);
            }
            else
            {
                info = "hit";
                ActionUser.HandleOnHit(this, Target);
            }
        }
        if (info == "hit" && HitVFXEnabled)
        {
            Weapon.TriggerHitVFX(Target.GetModelCenter());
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
        float preMitDamage = UniqueMultiplier * HitDamageBonus * Damage;
        return new HitInfo
        {
            Source = ActionUser,
            Reaction = this.Reaction,
            DamageOrigin = ActionUser.ObjectTransform.position,
            Damage = (int) preMitDamage,
            TrueStrike = this.TrueStrike,
            NegationPen = this.NegationPen,
            DamageBonus = this.DamageBonus,
            LifeSteal = this.LifeSteal
        };
    }
    private bool HitVFXEnabled = true;

    public void SetEnableHitVFX(bool b)
    {
        HitVFXEnabled = b;
    }

}

public interface IHitBit : IActionBit
{
    Actor ActionUser { get; }
    float Damage { get; set; }
    bool IsDeft { get; }
    float NegationPen { get; set; }
    float TrueStrike { get; set; }
    float DamageBonus {get; set; }
    float LifeSteal {get; set; }
    IWeapon Weapon {get; }

    public event System.Action<Reaction> OnReactionAdded; //Reaction given is new reaction
    public event System.Action<Reaction> OnReactionRemoved; //Reaction is the removed;
    void SetReaction(Reaction r);
    Reaction GetReactionFor(Actor actor); 
    void RemoveReaction(Actor actor);

    void SetEnableHitVFX(bool b);

    public static int GetHitDamageOnActor(HitInfo hit, Actor target)
    {
        return HitDamageCalculator.Calculate(hit, target.BaseDamageNegation).HealthDamage;
    }

}

public readonly struct HitDamageResult
{
    public int HealthDamage { get; }
    public int PoiseDamage { get; }

    public HitDamageResult(int healthDamage, int poiseDamage)
    {
        HealthDamage = healthDamage;
        PoiseDamage = poiseDamage;
    }
}

public static class HitDamageCalculator
{
    public static HitDamageResult Calculate(HitInfo hit, float targetNegation)
    {
        float trueDamage = hit.Damage * hit.TrueStrike;
        float normalDamage = hit.Damage * (1 - hit.TrueStrike);
        float damageMultiplier = hit.Reaction?.TrueMultiplier ?? 1f;
        float bonusNegation = hit.Reaction?.BonusNegation ?? 0f;
        float flatReduction = hit.Reaction?.FlatReduction ?? 0f;

        float finalNegation = Mathf.Clamp01(
            (bonusNegation + targetNegation) * (1 - hit.NegationPen));
        float afterFlatReduction = Mathf.Max(normalDamage - flatReduction, 0);
        float afterDamageMult = afterFlatReduction * damageMultiplier;
        int healthDamage = Mathf.Max(
            (int)(afterDamageMult * (1 - finalNegation) + trueDamage), 0);
        // int poiseDamage = hit.Reaction != null &&
        //                   hit.Reaction.ReactionType == FocusType.Parry
        //     ? 0
        //     : Mathf.Max(
        //         (int)(afterDamageMult * (1 - finalNegation * 0.5f)),
        //         0);

        int poiseDamage = Mathf.Max((int)(afterDamageMult * (1 - finalNegation * 0.7f)), 0);
        poiseDamage += (int) trueDamage;

        return new HitDamageResult(healthDamage, poiseDamage);
    }
}

public struct HitInfo
{
    public Actor Source;
    public Reaction Reaction;
    public Vector3 DamageOrigin;
    public int Damage;
    public float TrueStrike;
    public float NegationPen;
    public float DamageBonus;
    public float LifeSteal;
}
