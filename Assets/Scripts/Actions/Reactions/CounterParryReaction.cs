using System;
using UnityEngine;
using UnityEngine.TextCore.Text;
using System.Collections;
using System.Collections.Generic;


public class CounterParryReaction : ParryReaction
{
    
    public CounterParryReaction(Hero p, IWeapon w) : base(p, w)
    {

    }

    public override IEnumerator ReactionResolveCoroutine 
    {
        get
        {
            base.reactor.ChangeActionCount(1);
            if (base.reactor is Hero)
            {
                // CounterAttack ca = new CounterAttack((Hero)base.reactor, );
                // DuelManager.Instance.InsertActionEnd();
            }
            yield return null;
        }
    }
    internal class CounterAttack : IResolvable
    {
        private Hero actor;
        private ICharacter enemyTarget;
        private IWeapon primWeapon;
        private IWeapon secondaryWeapon;
        private HitBit hb;
        public CounterAttack(Hero a, ICharacter e, IWeapon p, IWeapon s)
        {
            actor = a;
            enemyTarget = e;
            primWeapon = p;
            secondaryWeapon = s;
            float counterdmg = 0.5f * primWeapon.ATK;
            if (secondaryWeapon != null) { counterdmg += 0.25f * secondaryWeapon.ATK; }
            hb = new HitBit()
            {
                Actor = actor,
                Damage = counterdmg,
                Range = primWeapon.WeaponInfo.range,
            };
        }
        
         public IEnumerator ResolveCoroutine
        {
            get
            {
                actor.Animator.PlayAnim(primWeapon.BasicAttackAnimation);
                yield return new WaitForSeconds(0.5f);
                string info = "";
                hb.Resolve(out info);
                if (info == "hit")
                {
                    primWeapon.HitVFX.enabled = true;
                    primWeapon.HitVFX.transform.position = enemyTarget.ObjectTransform.position + new Vector3(0, 1.4f, 0);
                    primWeapon.HitVFX.Play();
                }
                yield return new WaitForSeconds(1f);
                primWeapon.HitVFX.Stop();
            }
        }
    }
}