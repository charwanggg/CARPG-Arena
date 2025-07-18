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
    public float ResolveDuration { get; set; }
    public Vector2Int Range { get; set; }
    public AnimationClip Animation { get; set; }
    public VisualEffect HitVFX { get; set; }

    private IReaction reaction;
    
    public HitBit()
    {

    }
    public HitBit(ICharacter a, int d)
    {
        Actor = a;
        Damage = d;
        ResolveDuration = 0.5f;
    }


    public void SetReaction(IReaction r)
    {
        reaction = r;
    }
    public void Resolve(out string info)
    {
        if (BattleField.Instance.DistanceBetween(Actor, Target).x > Range.x
        || BattleField.Instance.DistanceBetween(Actor, Target).y > Range.y)
        {
            info = "Miss!";
            PopUpManager.Instance.DisplayPopUp("Miss!", 1f, Target.ObjectTransform.position + Vector3.up * 3f);
        }
        else
        {
            if (reaction != null)
            {
                Damage *= reaction.DMGmult;
                info = reaction.ResolutionInfo;
            }
            else
            {
                info = "Hit!";
            }
            int postMit = Target.TakeDamage((int)Damage);
            PopUpManager.Instance.DisplayPopUp("-" + postMit, 1f, Target.ObjectTransform.position + Vector3.up * 3f);
        }
    }

    public IEnumerator ResolveCoroutine
    {
        get
        {
            Actor.Animator.PlayAnim(Animation);
            yield return new WaitForSeconds(0.5f);
            if (BattleField.Instance.DistanceBetween(Actor, Target).x > Range.x
            || BattleField.Instance.DistanceBetween(Actor, Target).y > Range.y)
            {
                PopUpManager.Instance.DisplayPopUp("Miss!", 1f, Target.ObjectTransform.position + Vector3.up * 3f);
            }
            else
            {
                if (reaction != null)
                {
                    Damage *= reaction.DMGmult;
                }
                else
                {
                    //info = "Hit!";
                }
                int postMit = Target.TakeDamage((int)Damage);
                PopUpManager.Instance.DisplayPopUp("-" + postMit, 1f, Target.ObjectTransform.position + Vector3.up * 3f);
            }

            HitVFX.enabled = true;
            HitVFX.transform.position = Target.ObjectTransform.position + new Vector3(0, 1.4f, 0);
            HitVFX.Play();

            yield return new WaitForSeconds(ResolveDuration);
            HitVFX.Stop();
        }
    }
}
