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

    public IEnumerator ReactionResolveCoroutine
    {
        get
        {
            base.reactor.ChangeActionCount(1);
            if (base.reactor is Hero)
            {

                foreach (IWeapon w in ((Hero)base.reactor).Hands)
                {
                    if (w == weapon)
                    {

                    }
                }
            }
            yield return null;
        }
    }
    
    public IEnumerator CounterCoroutine
    {
        get
        {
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
        public CounterAttack(int damage)
        {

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