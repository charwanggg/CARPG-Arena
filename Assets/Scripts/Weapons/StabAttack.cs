using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
[CreateAssetMenu(menuName = "WeaponAttacks/Stab")]
public class StabAttack : WeaponAttack
{
    public GameObject StabVFX;
    public float windup = 1f;
    public float VFXDelay = 0.2f;
    public float endlag = 0.5f;

    public override IEnumerator BasicAttackCoroutine(IWeapon weapon, List<IActionBit> Bits)
    {
        Actor ActionUser = weapon.Owner;
        Transform t = ((SingleTargetHit)Bits.ElementAt(0)).Target.ObjectTransform;
        ActionUser.FaceTransform(t);
        ActionUser.CharAnimator.PlayAnim(CharacterAnimator.PickClip(AttackAnimation, weapon), 0.15f, 1f);
        
        yield return new WaitForSeconds(windup - VFXDelay);

        SingleTargetHit hb = (SingleTargetHit) Bits.ElementAt(0);

        Vector3 pos = ActionUser.ObjectTransform.position * 0.7f + t.position * 0.3f + new Vector3(0, 1.4f, 0);
        Vector3 dir = hb.Target.ObjectTransform.position - ActionUser.ObjectTransform.position;
        Instantiate(StabVFX, pos, Quaternion.LookRotation(dir));

        yield return new WaitForSeconds(VFXDelay);
        string info;
        
        hb.Resolve(out info);
        if (info == "hit")
        {
            weapon.TriggerHitVFX(t.position + new Vector3(0, 1.4f, 0));
        }
        yield return new WaitForSeconds(endlag);
    }
    
}
