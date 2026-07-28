using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

[CreateAssetMenu(menuName = "WeaponAttacks/Gunshot")]
public class ProjectileAttack : WeaponAttack
{
    public GameObject Bullet;
    public float BulletSpeed;
    public float windup = 1f;
    public override IEnumerator BasicAttackCoroutine(IWeapon weapon, List<IActionBit> Bits)
    {
        Actor ActionUser = weapon.Owner;
        Transform t = ((SingleTargetHit)Bits[0]).Target.ObjectTransform;
        ActionUser.FaceTransform(t);
        //ActionUser.CharAnimator.PlayAnim(AttackAnimation, 0.05f, 1f);
        ActionUser.CharAnimator.PlayAnim(AttackAnimation);
        yield return new WaitForSeconds(windup);

        GameObject bullet = Instantiate(Bullet, ActionUser.ObjectTransform);

        SingleTargetHit hb = (SingleTargetHit) Bits.ElementAt(0);

        Vector3 start = ActionUser.GetProjectileSpawnPoint(t.position);
        Vector3 end = t.position;
        end.y = start.y;

        bullet.transform.position = start;

        Vector3 direction = (end - start).normalized;
        bullet.transform.forward = direction;
        
        float distance = Vector3.Distance(start, end);
        float traveled = 0f;

        while (traveled < distance)
        {
            float step = BulletSpeed * Time.deltaTime;
            bullet.transform.position += direction * step;
            traveled += step;

            yield return null;
        }
        bullet.transform.position = end;

        string info;
        hb.Resolve(out info);
        if (info == "hit")
        {
            weapon.TriggerHitVFX(hb.Target.GetModelCenter());
        }
        Destroy(bullet);

        yield return new WaitForSeconds(0.2f);
    }
}
