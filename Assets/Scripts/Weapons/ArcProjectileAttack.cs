using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

[CreateAssetMenu(menuName = "WeaponAttacks/ArcShot")]
public class ArcProjectileAttack : WeaponAttack
{
    public GameObject ArrowPrefab;
    public float WindUp;
    public float BulletTimePerTile;
    public float ArcHeight;
    
    public override IEnumerator BasicAttackCoroutine(IWeapon weapon, List<IActionBit> Bits)
    {
        
        Actor ActionUser = weapon.Owner;
        ITargetable t = ((SingleTargetHit)Bits[0]).Target;
        ActionUser.FaceTransform(t.ObjectTransform);
        ActionUser.CharAnimator.PlayAnim(AttackAnimation);
        
        yield return new WaitForSeconds(WindUp);

        GameObject arrowObj = Instantiate(ArrowPrefab);
        Transform arrow = arrowObj.transform;
        int dist = BattleField.Instance.DistanceBetween(ActionUser, t);
        Vector3 start = ActionUser.GetProjectileSpawnPoint(t.GetModelCenter());
        Vector3 end = t.GetModelCenter();
        float totalTime = dist * BulletTimePerTile;
        arrow.position = start;

        float gravity = -8f * ArcHeight / (totalTime * totalTime);
        float initialVelocityY = (end.y - start.y) / totalTime
            - 0.5f * gravity * totalTime;
        Vector3 horizontalDisplacement = new Vector3(end.x - start.x, 0f, end.z - start.z);
        Vector3 horizontalVelocity = horizontalDisplacement / totalTime;
        Vector3 velocity = new Vector3(
            horizontalVelocity.x,
            initialVelocityY,
            horizontalVelocity.z);
        float elapsed = 0f;

        while (elapsed < totalTime)
        {
            float deltaTime = Time.deltaTime;
            elapsed += deltaTime;
            velocity.y += gravity * deltaTime;
            arrow.position += velocity * deltaTime;

            if (velocity.sqrMagnitude > 0.0001f)
            {
                arrow.rotation = Quaternion.LookRotation(velocity.normalized);
            }

            yield return null;
        }

        arrow.position = end;
        string info;
        Bits[0].Resolve(out info);
       
        if (info == "hit")
        {
            weapon.TriggerHitVFX(t.GetModelCenter());
        }

        Destroy(arrowObj);
    }
}
