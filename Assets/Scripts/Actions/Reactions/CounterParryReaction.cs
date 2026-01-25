using System;
using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System.Linq;


public class CounterParryReaction : ParryReaction
{
    private CounterAttack ca;
    public CounterParryReaction(Hero p, IWeapon w) : base(p, w) {}
    public override void ActivateReaction(HitBit currHB, List<IAction> actions, List<HitBit> bits)
    {
        base.ActivateReaction(currHB, actions, bits);
        ICharacter enemyTarget = currHB.Actor; 
        ca = new CounterAttack(base.reactor, enemyTarget, base.weapon, base.reactor.Hands.ElementAt(1));
    }

    public override IEnumerator ReactionResolveCoroutine 
    {
        get
        {
            reactor.HandleOnParry();
            reactor.ChangeActionCount(1);
            reactor.CharAnimator.animator.SetTrigger("Parry");
            ReactionBangManager.Instance.CreateReactionBang(reactor.ObjectTransform.position, this);
            if (base.reactor is Hero)
            {
                DuelManager.Instance.InsertActionFront(ca);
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
                Target = enemyTarget,
                Damage = counterdmg,
                Range = primWeapon.WeaponInfo.range
            };
        }
        public IEnumerator ResolveCoroutine
        {
            get
            {
                actor.CharAnimator.PlayAnim(primWeapon.BasicAttackAnimation);
                yield return new WaitForSeconds(1f);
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