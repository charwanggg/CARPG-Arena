using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.VFX;

public class BluntEndStrikeSkill : MonoBehaviour, IReactionSkillObj
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    // [SerializeField] public AnimationData animData;
    [SerializeField] public VisualEffect SlashVFX;
    [SerializeField] public GameObject SkillToken;
    public string SkillName => "Blunt End Strike";
    public float stacks { get; private set; }    
    public Reaction GetSkillReaction(IWeapon weaponObj)
    {
        return new BluntEndStrike(weaponObj, this);
    }

    private class BluntEndStrike : Reaction
    {
        private BluntEndStrikeSkill skillObj;
        public override GameObject Token => TokenManager.Instance.ParryToken;
        public string description
        {
            get
            {
                StringBuilder desc = new StringBuilder();
                desc.AppendLine("");
                return desc.ToString();
            }
        }
        private IWeapon weaponObj;
        public WeaponData WeaponData => weaponObj.WeaponInfo;
        private IActor enemyTarget;
        private BluntEndStrikeResolvable ba;
        internal BluntEndStrike(IWeapon wObj, BluntEndStrikeSkill skObj)
        {
            Reactor = wObj.Owner;
            weaponObj = wObj;
            skillObj = skObj;

            Name = skillObj.SkillName;
            ResolutionInfo = "parry";
            ActionCost = 0;
            STMCost = 20;
            FlatReduction = weaponObj.WeaponInfo.parryRed;
            if (Reactor is Hero hero)
            {
                FlatReduction += hero.RES;
            }

            ReactionType = FocusType.Parry;            
        }

        public override List<IHitBit> GetListOfAffectedBits(IHitBit currHB, List<SimpleAction> actions, List<IHitBit> bits)
        {
            return new IHitBit[] { currHB }.ToList();
        }
        public override void ApplyReactionToHits(IHitBit currHB, List<SimpleAction> actions, List<IHitBit> bits)
        {
            base.ApplyReactionToHits(currHB, actions, bits);
            enemyTarget = currHB.Actor;
            ba = new BluntEndStrikeResolvable((Hero)Reactor, enemyTarget, weaponObj, skillObj);
        }

        public override IEnumerator ReactionResolveCoroutine
        {
            get
            {
                DuelManager.Instance.InsertActionFront(ba);
                Reactor.HandleOnParry();
                if (weaponObj.InHand == 0)
                {
                    Reactor.CharAnimator.Animator.SetTrigger("Parry L");
                } else
                {
                    Reactor.CharAnimator.Animator.SetTrigger("Parry R");
                }
                ReactionBangManager.Instance.CreateReactionBang(Reactor.ObjectTransform.position, this);
                DuelManager.Instance.Rally(Reactor);
                yield return null;
            }
        }
        
    }
    
    internal class BluntEndStrikeResolvable : IResolvable
    {
        private Hero actor;
        private IActor enemyTarget;
        private BluntEndStrikeSkill skillObj;
        private IWeapon primWeapon;
        public BluntEndStrikeResolvable(Hero a, IActor e, IWeapon p, BluntEndStrikeSkill bes)
        {
            actor = a;
            enemyTarget = e;
            primWeapon = p;
            skillObj = bes;
        }
        public IEnumerator ResolveCoroutine
        {
            get
            {
                actor.CharAnimator.PlayAnim(CharacterAnimator.PickClip(primWeapon.BasicAttack.AttackAnimation, primWeapon));
                yield return new WaitForSeconds(1.0f);
                if (BattleField.InRange(primWeapon.Range, actor.BoardPosition, enemyTarget.BoardPosition))
                {
                    enemyTarget.TakePoiseDamage(10);
                    if (enemyTarget is Hero)
                    {
                        ((Hero)enemyTarget).ChangeActionCount(-1);
                    }
                }
                primWeapon.TriggerHitVFX(enemyTarget.ObjectTransform.position + new Vector3(0, 1.4f, 0));
            }
        }
    }

}
