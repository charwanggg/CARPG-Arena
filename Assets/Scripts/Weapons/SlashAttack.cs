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
        ICharacter Actor = weapon.Owner;
        Transform t = ((SingleTargetHit)Bits.ElementAt(0)).Target.ObjectTransform;
        Actor.CharAnimator.PlayAnim(CharacterAnimator.PickClip(AttackAnimation, weapon));
        yield return new WaitForSeconds(windup);

        Instantiate(slashVFX, Actor.ObjectTransform);
        string info;
        SingleTargetHit hb = (SingleTargetHit) Bits.ElementAt(0);
        hb.Resolve(out info);
        if (info == "hit")
        {
            weapon.TriggerHitVFX(t.position + new Vector3(0, 1.4f, 0));
        }
    }
}