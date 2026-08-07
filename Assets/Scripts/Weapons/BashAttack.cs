using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
[CreateAssetMenu(menuName = "WeaponAttacks/Bash")]
public class BashAttack : WeaponAttack
{
    public GameObject bashVFX;
    public float windup = 1f;

    public override IEnumerator BasicAttackCoroutine(IWeapon weapon, List<IActionBit> Bits)
    {
        Actor ActionUser = weapon.Owner;
        Transform t = ((SingleTargetHit)Bits[0]).Target.ObjectTransform;
        ActionUser.FaceTransform(t);
        ActionUser.CharAnimator.PlayAnim(AttackAnimation);
        yield return new WaitForSeconds(windup);

        //((BasicWeapon)weapon).weaponTrail?.gameObject.SetActive(true);
        Instantiate(bashVFX, ActionUser.GetProjectileSpawnPoint(t.position), Quaternion.LookRotation(t.position - ActionUser.ObjectTransform.position));
        string info;
        SingleTargetHit hb = (SingleTargetHit) Bits[0];
        hb.Resolve(out info);
        if (info == "hit")
        {
            weapon.TriggerHitVFX(hb.Target.GetModelCenter());
        }

        yield return new WaitForSeconds(0.25f);
        // ((BasicWeapon)weapon).weaponTrail?.gameObject.SetActive(false);
    }
}
