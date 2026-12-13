using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.VFX;

public class AOEHit : IHitBit
{
    public Actor ActionUser { get; set; }
    public float Damage { get; set; }
    public Vector2Int Range { get; set; }
    public event System.Action<Reaction> OnReactionAdded;
    public event System.Action<Reaction> OnReactionRemoved;
    public bool HitsAllies {get; set;} = false;
    public bool IsDeft { get; set; } = false;
    public float DamageBonus {get; set; } = 0f;
    public float NegationPen { get; set; } = 0f;
    public float TrueStrike { get; set; } = 0f;
    public float LifeSteal {get; set; } = 0f;
    public IWeapon Weapon { get; set; }
    public IReadOnlyList<Vector2Int> TargetSpaces => _targetSpaces;
    private List<Vector2Int> _targetSpaces;
    private Dictionary<Actor, Reaction> Reactions;
    public AOEHit()
    {
        Reactions = new Dictionary<Actor, Reaction>();
        _targetSpaces = new List<Vector2Int>();
    }

    public bool Threatens(ITargetable t)
    {
        return _targetSpaces.Contains(t.BoardPosition);
    }

    public List<ITargetable> GetAllThreatenedTargets()
    {
        List<ITargetable> ret = new List<ITargetable>();
        foreach (Vector2Int coord in TargetSpaces)
        {
            IBoardEntity be = BattleField.Instance.SpaceAt(coord).onThisSpace;
            if (be is ITargetable t)
            {
                if (t is Actor a && a.TeamID == ActionUser.TeamID)
                {
                    
                }
                else
                {
                    ret.Add(t);
                }
            }
        }
        return ret;
    } 

    public void AddSpaces(List<Vector2Int> space)
    {
        foreach (Vector2Int s in space)
        {
            if (!_targetSpaces.Contains(s))
            {
                _targetSpaces.Add(s);
            }
        }
    }

    public void AddSpace(Vector2Int s)
    {
        if (!_targetSpaces.Contains(s))
        {
            _targetSpaces.Add(s);
        }
    }

    public Reaction GetReactionFor(Hero h)
    {
        return Reactions[h];
    }
    public void SetReaction(Reaction r)
    {
        OnReactionAdded?.Invoke(r);
        Reactions[r.Reactor] = r;
    }
    public Reaction GetReactionFor(Actor r)
    {
        Reaction outReaction;
        if (Reactions.TryGetValue(r, out outReaction))
        {
            return outReaction;
        } 
        else
        {
            return null;
        }
    }
    public void RemoveReaction(Actor reactor)
    {
        if (!Reactions.TryGetValue(reactor, out Reaction reaction) || reaction == null)
        {
            return;
        }

        OnReactionRemoved?.Invoke(reaction);
        Reactions.Remove(reactor);
    }

    public void HitOn(Vector2Int coord, out string info, bool HandleBeforeHit = true)
    {
        if (HandleBeforeHit) ActionUser.HandleOnBeforeHit(this);
        Space space = BattleField.Instance.SpaceAt(coord);
        space.DangerFlash();
        IBoardEntity be = space.onThisSpace;
        // Debug.Log(be);
        if (be is ITargetable target)
        {
            if (target is Actor c && c.TeamID == ActionUser.TeamID && !HitsAllies)
            {
                info = "same team";
                return;
            }
            if (target is Summon s && s.Owner.TeamID == ActionUser.TeamID && !HitsAllies)
            {
                info = "same team";
                return;
            }

            Reaction reaction = null;
            if (be is Hero h && Reactions.ContainsKey(h))
            {
                reaction = Reactions[h];
            } 

            if (TrueStrike > 0f)
            {
                info = "hit"; 
                if (HitVFXEnabled)
                {
                    Weapon?.TriggerHitVFX(target.GetModelCenter());
                }
                
                DuelManager.Instance.DispatchCoroutine(reaction.ReactionResolveCoroutine);
                target.HandleGetsHit(MakeHitInfo(reaction));
                ActionUser.HandleOnHit(this, target);
                return;
            }
            else
            {
                target.HandleGetsHit(MakeHitInfo(reaction));
                if (reaction != null)
                {
                    info = reaction.ResolutionInfo;
                    DuelManager.Instance.DispatchCoroutine(reaction.ReactionResolveCoroutine);
                    ActionUser.HandleOnHitFailed(this);
                }
                else
                {
                    info = "hit";
                    if (HitVFXEnabled)
                    {
                        Weapon?.TriggerHitVFX(target.GetModelCenter());
                    }
                   
                    ActionUser.HandleOnHit(this, target);
                }
                return;
            }

        }   
        info = "no target";
    }
    public virtual void Resolve(out string info)
    {
        ActionUser.HandleOnBeforeHit(this);
        foreach (Vector2Int coord in TargetSpaces)
        {
            info = "";
            HitOn(coord, out info, false);           
        }
        info = "hmm";
    }

    public HitInfo MakeHitInfo(Reaction r)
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
            if (b.isType(BuffType.DamageMultiplier) || b.isType(BuffType.DamageMultiplier))
            {
                b.OnTrigger();
            }
        }
        float preMitDamage = UniqueMultiplier * HitDamageBonus * Damage;
        return new HitInfo
        {
            Source = ActionUser,
            Reaction = r,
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

