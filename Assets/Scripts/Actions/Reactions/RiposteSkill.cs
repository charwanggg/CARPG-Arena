using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.VFX;

public class RiposteSkill : MonoBehaviour, IReactionSkillObj
{
    [SerializeField] public AnimationData animData;
    [SerializeField] public GameObject SkillToken;
    public string SkillName => "Riposte";

    private void Awake()
    {
    }

    public Reaction GetSkillReaction(IWeapon weaponObj)
    {
        return new RiposteReaction(weaponObj.Owner, weaponObj, this);
    }

    private class RiposteReaction : Reaction
    {
        private IWeapon weapon;
        private RiposteSkill skillObj;
        private float absorbedDamage;
        private IActor attacker;
        public override GameObject Token => TokenManager.Instance.BlockToken;
        public RiposteReaction(Hero reactor, IWeapon weapon, RiposteSkill skillObj)
        {
            this.Reactor = reactor;
            this.weapon = weapon;
            this.skillObj = skillObj;
            absorbedDamage = 0f;
            attacker = null;


            Name = skillObj.SkillName;
            ResolutionInfo = "block";
            ActionCost = 1;
            STMCost = 15;
            BonusNegation = 1f;
            ReactionType = FocusType.Block;
        }
        
        
        public override List<IHitBit> GetListOfAffectedBits(IHitBit currHB, List<SimpleAction> actions, List<IHitBit> bits)
        {
            return new IHitBit[] { currHB }.ToList();
        }

        public override IEnumerator ReactionResolveCoroutine
        {
            get
            {
                Reactor.HandleOnBlock();
                Reactor.CharAnimator.Animator.SetTrigger("Parry");
                ReactionBangManager.Instance.CreateReactionBang(Reactor.ObjectTransform.position, this);

                DuelManager.Instance.InsertActionFront(new RiposteResolvable(Reactor, attacker, weapon, skillObj, absorbedDamage * 0.5f));
                yield return null;
            }
        }
    }

    private class RiposteResolvable : IResolvable
    {
        private readonly IActor actor;
        private readonly IActor enemyTarget;
        private readonly IWeapon weapon;
        private readonly RiposteSkill skillObj;
        private readonly float counterDamage;

        public RiposteResolvable(IActor actor, IActor enemyTarget, IWeapon weapon, RiposteSkill skillObj, float counterDamage)
        {
            this.actor = actor;
            this.enemyTarget = enemyTarget;
            this.weapon = weapon;
            this.skillObj = skillObj;
            this.counterDamage = counterDamage;
        }

        public IEnumerator ResolveCoroutine
        {
            get
            {
                // AnimationClip clip = skillObj.animData != null ? skillObj.animData : weapon.BasicAttackAnimation;
                // actor.CharAnimator.PlayAnim(clip);
                yield return new WaitForSeconds(1f);

                IHitBit hb = new SingleTargetHit
                {
                    Actor = actor,
                    Target = enemyTarget,
                    Damage = counterDamage + weapon.ATK * 0.5f,
                    Range = weapon.Range
                };

                string info = "";
                hb.Resolve(out info);
                if (info == "hit")
                {
                    weapon.TriggerHitVFX(enemyTarget.ObjectTransform.position + new Vector3(0, 1.4f, 0));
                }
                yield return new WaitForSeconds(1f);
            }
        }
    }
}