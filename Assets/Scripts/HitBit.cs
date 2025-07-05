using System;
using UnityEngine;
using UnityEngine.TextCore.Text;
using UnityEngine.VFX;

public class HitBit : IActionBit
{
    private ICharacter actor;
    private ICharacter target;
    private float damage;
    private IReaction reaction;
    private float _dur;
    private VisualEffect vfx;
    public HitBit(ICharacter a, ICharacter t, int d, IReaction r)
    {
        actor = a;
        target = t;
        damage = d;
        reaction = r;
    }
    public HitBit(ICharacter a, int d)
    {
        actor = a;
        damage = d;
    }

    public float dur
    {
        get
        {
            if (_dur < 0.1f)
            {
                return 0.25f;
            }
            else return _dur;
        }
    }

    public void SetDur(float d)
    {
        _dur = d;
    }

    public void SetTarget(ICharacter t)
    {
        target = t;
    }
    public ICharacter GetTarget()
    {
        return target;
    }

    public void SetReaction(IReaction r)
    {
        reaction = r;
    }
    public void Resolve(out string info)
    {
        if (reaction != null && reaction.isSuccessful)
        {
            damage *= reaction.DMGmult;
            info = reaction.resolutionInfo;
        }
        else
        {
            info = "Hit!";
        }
        target.TakeDamage((int)damage);
    }

    public void SetVFX(VisualEffect v)
    {
        vfx = v;
    }
    public VisualEffect GetVFX()
    {
        return vfx;
    }
}
