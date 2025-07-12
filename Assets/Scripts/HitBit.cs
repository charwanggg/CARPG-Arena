using System;
using System.Collections;
using UnityEngine;
using UnityEngine.TextCore.Text;
using UnityEngine.VFX;

public class HitBit : IActionBit
{
    private ICharacter actor;
    public ICharacter target;
    private float damage;
    private IReaction reaction;
    public float dur { get; private set; }
    private VisualEffect vfx;
    public HitBit(ICharacter a, ICharacter t, int d, IReaction r)
    {
        actor = a;
        target = t;
        damage = d;
        reaction = r;
        dur = 0.5f;
    }
    public HitBit(ICharacter a, int d)
    {
        actor = a;
        damage = d;
        dur = 0.5f;
    }

    public IEnumerator AnimationCoroutine
    {
        get
        {
            vfx.enabled = true;
            vfx.transform.position = target.ObjectTransform.position + new Vector3(0, 1.4f, 0);
            vfx.Play();
            yield return new WaitForSeconds(dur);
            vfx.enabled = false;
        }
    }

    public void SetReaction(IReaction r)
    {
        reaction = r;
    }
    public void Resolve(out string info)
    {
        if (reaction != null)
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
}
