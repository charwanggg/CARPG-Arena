using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
[CreateAssetMenu(menuName = "WeaponAttacks/Slash")]
public class SlashAttack : WeaponAttack
{
    public GameObject slashVFX;
    public float windup = 1f;

    public override IEnumerator BasicAttackCoroutine(IWeapon weapon, List<IActionBit> Bits)
    {
        Actor ActionUser = weapon.Owner;
        Transform t = ((SingleTargetHit)Bits[0]).Target.ObjectTransform;
        ActionUser.FaceTransform(t);
        ActionUser.CharAnimator.PlayAnim(CharacterAnimator.PickClip(AttackAnimation, weapon));
        yield return new WaitForSeconds(windup);

        ((BasicWeapon)weapon).weaponTrail?.gameObject.SetActive(true);
        //Instantiate(slashVFX, ActionUser.ObjectTransform);
        string info;
        SingleTargetHit hb = (SingleTargetHit) Bits[0];
        hb.Resolve(out info);
        if (info == "hit")
        {
            weapon.TriggerHitVFX(t.position + new Vector3(0, 1.4f, 0));
        }

        yield return new WaitForSeconds(0.25f);
        ((BasicWeapon)weapon).weaponTrail?.gameObject.SetActive(false);
    }
}
