using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.VFX;
[CreateAssetMenu(menuName = "WeaponAttacks/Beam")]
public class BeamAttack : WeaponAttack
{
    public VisualEffect beamVFX;
    public float windup = 0.5f;
    public float TimeBeforeHit = 0.2f;

    public float endLag = 0.2f;
    public override IEnumerator BasicAttackCoroutine(IWeapon weapon, List<IActionBit> Bits)
    {
        Actor ActionUser = weapon.Owner;
        ITargetable target = ((SingleTargetHit)Bits.ElementAt(0)).Target;
        Transform t = target.ObjectTransform;
        ActionUser.FaceTransform(t);
        ActionUser.CharAnimator.PlayAnim(AttackAnimation, 0.15f);

        int range = BattleField.Instance.DistanceBetween(ActionUser, target);
        
        yield return new WaitForSeconds(windup);

        SingleTargetHit hb = (SingleTargetHit) Bits.ElementAt(0);

        Vector3 pos = ActionUser.GetProjectileSpawnPoint(t.position); 
        Vector3 dir = hb.Target.ObjectTransform.position - ActionUser.ObjectTransform.position;
        VisualEffect vfx = Instantiate(beamVFX, pos, Quaternion.LookRotation(dir));
        vfx.SetFloat("Length", range * 0.5f);

        yield return new WaitForSeconds(TimeBeforeHit);
        string info;
        
        hb.Resolve(out info);
        if (info == "hit")
        {
            weapon.TriggerHitVFX(hb.Target.GetModelCenter());
        }
        yield return new WaitForSeconds(endLag);
    }
    
}
