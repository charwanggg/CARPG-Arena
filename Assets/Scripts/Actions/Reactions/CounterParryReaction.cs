using System;
using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System.Linq;


public class CounterParryReaction : ParryReaction
{
    private CounterAttack ca;
    private IWeapon otherWeapon;
    public CounterParryReaction(Hero p, IWeapon w) : base(p, w) {}

    public CounterParryReaction(IActor p, IWeapon parrier, IWeapon other) : base(p, parrier)
    {
        otherWeapon = other;
    }
    public override void ApplyReactionToHits(IHitBit currHB, List<SimpleAction> actions, List<IHitBit> bits)
    {
        
        IActor enemyTarget = currHB.Actor; 
        ca = new CounterAttack(base.Reactor, enemyTarget, base.weapon, otherWeapon);
        base.ApplyReactionToHits(currHB, actions, bits);
    }

    public override IEnumerator ReactionResolveCoroutine 
    {
        get
        {
            Reactor.HandleOnParry();
            Reactor.ChangeActionCount(1);
            if (weapon.InHand == 0)
            {
                Reactor.CharAnimator.Animator.SetTrigger("Parry L");
            } else
            {
                Reactor.CharAnimator.Animator.SetTrigger("Parry R");
            }
            ReactionBangManager.Instance.CreateReactionBang(Reactor.ObjectTransform.position, this);
            DuelManager.Instance.InsertActionFront(ca);
            DuelManager.Instance.Rally(Reactor);
            yield return null;
        }
    }
    internal class CounterAttack : ICharacterResolvable
    {
        public IActor Actor {get; private set;}
        private IActor enemyTarget;
        private IWeapon primWeapon;
        private IWeapon secondaryWeapon;
        private IHitBit hb;
        public CounterAttack(IActor a, IActor e, IWeapon p, IWeapon s)
        {
            Actor = a;
            enemyTarget = e;
            primWeapon = p;
            secondaryWeapon = s;
            float counterdmg = 0.5f * primWeapon.ATK;
            if (secondaryWeapon != null) { counterdmg += 0.25f * secondaryWeapon.ATK; }
            hb = new SingleTargetHit()
            {
                Actor = Actor,
                Target = enemyTarget,
                Damage = counterdmg,
                Range = primWeapon.Range
            };
        }
        public IEnumerator ResolveCoroutine
        {
            get
            {
                Actor.CharAnimator.PlayAnim(CharacterAnimator.PickClip(primWeapon.BasicAttack.AttackAnimation, primWeapon));
                yield return new WaitForSeconds(1f);
                string info = "";
                hb.Resolve(out info);
                if (info == "hit")
                {
                    primWeapon.TriggerHitVFX(enemyTarget.ObjectTransform.position + new Vector3(0, 1.4f, 0));
                }
            }
        }
    }
}