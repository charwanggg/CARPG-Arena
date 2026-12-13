using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.VFX;

public class RiposteSkill : MonoBehaviour, IReactionSkillObj
{
    [SerializeField] public AnimationClip animClip;
    [SerializeField] public GameObject SkillToken;
    [SerializeField] private SkillData skillData;
    public SkillData Data => skillData;
    public string SkillName => "Riposte";

    private void Awake()
    {
    }

    public Reaction GetSkillReaction(IWeapon weaponObj)
    {
        return new RiposteReaction(weaponObj.Owner, weaponObj, this);
    }

    private class RiposteReaction : Reaction, IDamaging
    {
        public override ReactionPayload? ToPayload() => BuildPayload(System.Array.Empty<byte>());
        private IWeapon weapon;
        private RiposteSkill skillObj;
        private float absorbedDamage;
        private Actor attacker;
        public override GameObject Token => GeneralInfoManager.Instance.GetToken("Block");
        public RiposteReaction(Actor reactor, IWeapon weapon, RiposteSkill skillObj)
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

        public float Damage(int ind = 0)
        {
            return ind == 0 ? absorbedDamage * 0.5f + weapon.ATK * 0.5f : 0f;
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
                Reactor.PlayAnimationTrigger("Parry");
                ReactionBangManager.Instance.CreateReactionBang(Reactor.ObjectTransform.position, this);

                DuelManager.Instance.InsertActionFront(new RiposteResolvable(Reactor, attacker, weapon, skillObj, Damage()));
                yield return null;
            }
        }
    }

    private class RiposteResolvable : IResolvable
    {
        private readonly Actor actor;
        private readonly Actor enemyTarget;
        private readonly IWeapon weapon;
        private readonly RiposteSkill skillObj;
        private readonly float damage;

        public RiposteResolvable(Actor actor, Actor enemyTarget, IWeapon weapon, RiposteSkill skillObj, float damage)
        {
            this.actor = actor;
            this.enemyTarget = enemyTarget;
            this.weapon = weapon;
            this.skillObj = skillObj;
            this.damage = damage;
        }

        public IEnumerator ResolveCoroutine
        {
            get
            {
                // AnimationClip clip = skillObj.animClip != null ? skillObj.animClip : weapon.BasicAttackAnimation;
                // actor.CharAnimator.PlayAnim(clip);
                yield return new WaitForSeconds(1f);

                IHitBit hb = new SingleTargetHit
                {
                    ActionUser = actor,
                    Target = enemyTarget,
                    Damage = damage,
                    Range = weapon.Range
                };

                string info = "";
                hb.Resolve(out info);
                yield return new WaitForSeconds(1f);
            }
        }
    }
}
