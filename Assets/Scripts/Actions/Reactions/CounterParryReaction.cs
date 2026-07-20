using UnityEngine;
using System.Collections;
using System.Collections.Generic;


public class CounterParryReaction : ParryReaction
{
    private CounterAttack ca;
    private IWeapon otherWeapon;
    public CounterParryReaction(Hero p, IWeapon w) : base(p, w) {}

    public CounterParryReaction(Actor p, IWeapon parrier, IWeapon other) : base(p, parrier)
    {
        otherWeapon = other;
    }
    public override void ApplyReactionToHits(IHitBit currHB, List<SimpleAction> actions, List<IHitBit> bits)
    {
        
        Actor enemyTarget = currHB.ActionUser; 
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
                Reactor.PlayAnimationTrigger("Parry L");
            } else
            {
                Reactor.PlayAnimationTrigger("Parry R");
            }
            ReactionBangManager.Instance.CreateReactionBang(Reactor.ObjectTransform.position, this);
            DuelManager.Instance.InsertActionFront(ca);
            DuelManager.Instance.Rally(Reactor);
            yield return null;
        }
    }
    internal class CounterAttack : ICharacterResolvable
    {
        public Actor ActionUser {get; private set;}
        private Actor enemyTarget;
        private IWeapon primWeapon;
        private IWeapon secondaryWeapon;
        private IHitBit hb;
        public CounterAttack(Actor a, Actor e, IWeapon p, IWeapon s)
        {
            ActionUser = a;
            enemyTarget = e;
            primWeapon = p;
            secondaryWeapon = s;
            float counterdmg = 0.5f * primWeapon.ATK;
            if (secondaryWeapon != null) { counterdmg += 0.25f * secondaryWeapon.ATK; }
            hb = new SingleTargetHit()
            {
                ActionUser = ActionUser,
                Target = enemyTarget,
                Damage = counterdmg,
                Range = primWeapon.Range
            };
        }
        public IEnumerator ResolveCoroutine
        {
            get
            {
                ActionUser.CharAnimator.PlayAnim(CharacterAnimator.PickClip(primWeapon.BasicAttack.AttackAnimation, primWeapon));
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
