// using System.Collections;
// using System.Collections.Generic;
// using System.Linq;
// using UnityEngine;
// [CreateAssetMenu(menuName = "WeaponAttacks/Wand")]
// ublic class ProjectileAttack : WeaponAttack
// {
//     public GameObject MagicBullet;
//     public float BulletSpeed;
//     public float windup = 1f;
//     public override IEnumerator BasicAttackCoroutine(IWeapon weapon, List<IActionBit> Bits)
//     {
//         ICharacter Actor = weapon.Owner;
//         Actor.CharAnimator.PlayAnim(CharacterAnimator.PickClip(AttackAnimation, weapon));
//         yield return new WaitForSeconds(windup);

//         GameObject bullet = Instantiate(Bullet, Actor.ObjectTransform);

//         SingleTargetHit hb = (SingleTargetHit) Bits.ElementAt(0);

//         Vector3 start = weapon.ObjectTransform.position - new Vector3(0, 0.45f, 0);
//         Vector3 end = hb.Target.ObjectTransform.position;
//         end.y = start.y;

//         bullet.transform.position = start;

//         Vector3 direction = (end - start).normalized;
//         bullet.transform.forward = direction;
        
//         float distance = Vector3.Distance(start, end);
//         float traveled = 0f;

//         while (traveled < distance)
//         {
//             float step = BulletSpeed * Time.deltaTime;
//             bullet.transform.position += direction * step;
//             traveled += step;

//             yield return null;
//         }
//         bullet.transform.position = end;

//         string info;
//         hb.Resolve(out info);
//         if (info == "hit")
//         {
//             weapon.TriggerHitVFX(end + new Vector3(0, 1.4f, 0));
//         }
//         Destroy(bullet);

//         yield return new WaitForSeconds(0.5f);
//     }
// }