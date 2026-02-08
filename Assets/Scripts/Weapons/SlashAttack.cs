using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
[CreateAssetMenu(menuName = "WeaponAttacks/Slash")]
public class SlashAttack : WeaponAttack
{
    public GameObject slashVFX;
    public GameObject hitVFX;
    public float windup = 1f;

    public override IEnumerator BasicAttackCoroutine(IWeapon weapon, List<IActionBit> Bits)
    {
        ICharacter Actor = weapon.Owner;
        Actor.CharAnimator.PlayAnim(AttackAnimation);
        yield return new WaitForSeconds(windup);

        Instantiate(slashVFX, Actor.ObjectTransform);
        string info;
        SingleTargetHit hb = (SingleTargetHit) Bits.ElementAt(0);
        hb.Resolve(out info);
        if (info == "hit")
        {
            Vector3 pos = hb.Target.ObjectTransform.position + new Vector3(0, 1.4f, 0);
            Instantiate(hitVFX, pos, Quaternion.identity);
        }
    }
}