using UnityEngine;
using System.Collections;
using System.Collections.Generic;


public class CounterParryReaction : ParryReaction
{
    private CounterAttack ca;
    private IWeapon otherWeapon;
    public CounterParryReaction(Actor p, IWeapon w) : base(p, w) {}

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
            
            Reactor.CharAnimator.PlayAnimByName("Parry");
            Actor attacker = AffectedHitBits[0].ActionUser;
            ((Hero)Reactor).VFXController.PlayParryVFX(attacker);
            
            //Reactor.FaceTransform(AffectedHitBits[0].ActionUser.ObjectTransform);
            DuelManager.Instance.TimePulse(0.05f, 0.15f, 0.15f);
            DuelManager.Instance.Rally(Reactor);
            DuelManager.Instance.CharacterSpecialStatus(Reactor, "Parry");
            DuelManager.Instance.InsertActionFront(ca);
            
            yield return new WaitForSeconds(0.2f); 
            Reactor.ChangeActionCount(1);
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
                ActionUser.CharAnimator.PlayAnim(primWeapon.BasicAttack.AttackAnimation);
                yield return new WaitForSeconds(1f);
                string info = "";
                hb.Resolve(out info);
                if (info == "hit")
                {
                    primWeapon.TriggerHitVFX(enemyTarget.GetModelCenter());
                }
            }
        }
    }
}
