using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
[CreateAssetMenu(menuName = "WeaponAttacks/Wand")]
public class WandAttack : WeaponAttack
{
    public GameObject MagicBullet;
    public float StartSpeed = 2f;
    public float MaxSpeed = 20f;
    public float Acceleration = 15f; 
    public float windup = 1f;
    public override IEnumerator BasicAttackCoroutine(IWeapon weapon, List<IActionBit> Bits)
    {
        Actor ActionUser = weapon.Owner;
        ActionUser.CharAnimator.PlayAnim(AttackAnimation);

        SingleTargetHit hb = (SingleTargetHit) Bits[0];

        ActionUser.FaceTransform(hb.Target.ObjectTransform);
        yield return new WaitForSeconds(windup);

        GameObject bullet = Instantiate(MagicBullet);

        //Vector3 start = ActionUser.GetProjectileSpawnPoint(hb.Target.ObjectTransform.position);
        Vector3 start = ActionUser.GetModelCenter();
        Vector3 end = hb.Target.GetModelCenter();

        bullet.transform.position = start;

        Vector3 direction = Random.onUnitSphere;
        direction.y = Mathf.Abs(direction.y); // optional 2D-ish
        direction.x = 0.7f;
        direction = ActionUser.ObjectTransform.TransformDirection(direction);
        direction.Normalize();

        float currentSpeed = StartSpeed;
        float randomTravelTime = 0.25f;
        float maxTravelTime = 1.5f;
        float turnRate = 540f;
        float timer = 0f;
        //Random dir
        while (timer < randomTravelTime)
        {
            // Accelerate
            currentSpeed = Mathf.Min(currentSpeed + Acceleration * Time.deltaTime, MaxSpeed);

            bullet.transform.position += direction * currentSpeed * Time.deltaTime;

            timer += Time.deltaTime;
            yield return null;
        }

        //Homing
        while (Vector3.Distance(bullet.transform.position, end) > 0.2f
            && timer < maxTravelTime)
        {
            // Accelerate
            currentSpeed = Mathf.Min(currentSpeed + Acceleration * Time.deltaTime, MaxSpeed);

            Vector3 toTarget = (end - bullet.transform.position).normalized;

            // Smooth turning with angular limit
            direction = Vector3.RotateTowards(
                direction,
                toTarget,
                turnRate * Mathf.Deg2Rad * Time.deltaTime,
                0f
            );

            bullet.transform.position += direction * currentSpeed * Time.deltaTime;

            timer += Time.deltaTime;
            yield return null;
        }

        // Stop curving after 1.5 seconds so the projectile cannot orbit the target forever.
        while (Vector3.Distance(bullet.transform.position, end) > 0.2f)
        {
            currentSpeed = Mathf.Min(currentSpeed + Acceleration * Time.deltaTime, MaxSpeed);
            bullet.transform.position = Vector3.MoveTowards(
                bullet.transform.position,
                end,
                currentSpeed * Time.deltaTime
            );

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
