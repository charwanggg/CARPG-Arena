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
    private IReaction reaction;
    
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
        reaction = r;
    }
    public void Resolve(out string info)
    {
        if (BattleField.Instance.DistanceBetween(Actor, Target).x > Range.x
        || BattleField.Instance.DistanceBetween(Actor, Target).y > Range.y)
        {
            info = "miss";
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
                info = "hit";
            }
            int postMit = Target.TakeDamage((int)Damage);
            PopUpManager.Instance.DisplayPopUp("-" + postMit, 1f, Target.ObjectTransform.position + Vector3.up * 3f);
        }
    }
}
