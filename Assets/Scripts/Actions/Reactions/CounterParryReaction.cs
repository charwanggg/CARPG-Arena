using System;
using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System.Linq;


public class CounterParryReaction : ParryReaction
{
    private CounterAttack ca;
    public CounterParryReaction(Hero p, IWeapon w) : base(p, w) {}
    public override bool ActivateReaction(IHitBit currHB, List<IAction> actions, List<IHitBit> bits)
    {
        
        ICharacter enemyTarget = currHB.Actor; 
        ca = new CounterAttack(base.Reactor, enemyTarget, base.weapon, base.Reactor.Hands.ElementAt(1));
        return base.ActivateReaction(currHB, actions, bits);
    }

    public override IEnumerator ReactionResolveCoroutine 
    {
        get
        {
            Reactor.HandleOnParry();
            Reactor.ChangeActionCount(1);
            Reactor.CharAnimator.Animator.SetTrigger("Parry");
            ReactionBangManager.Instance.CreateReactionBang(Reactor.ObjectTransform.position, this);
            DuelManager.Instance.InsertActionFront(ca);
            yield return null;
        }
    }
    internal class CounterAttack : IResolvable
    {
        private Hero actor;
        private ICharacter enemyTarget;
        private IWeapon primWeapon;
        private IWeapon secondaryWeapon;
        private IHitBit hb;
        public CounterAttack(Hero a, ICharacter e, IWeapon p, IWeapon s)
        {
            actor = a;
            enemyTarget = e;
            primWeapon = p;
            secondaryWeapon = s;
            float counterdmg = 0.5f * primWeapon.ATK;
            if (secondaryWeapon != null) { counterdmg += 0.25f * secondaryWeapon.ATK; }
            hb = new SingleTargetHit()
            {
                Actor = actor,
                Target = enemyTarget,
                Damage = counterdmg,
                Range = new Vector2Int(primWeapon.WeaponInfo.Range, primWeapon.WeaponInfo.Range)
            };
        }
        public IEnumerator ResolveCoroutine
        {
            get
            {
                actor.CharAnimator.PlayAnim(primWeapon.BasicAttack.AttackAnimation);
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