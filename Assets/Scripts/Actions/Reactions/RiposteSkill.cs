using System.Collections;
using System.Collections.Generic;

using UnityEngine;
using UnityEngine.VFX;

public class RiposteSkill : MonoBehaviour, IReactionSkillObj
{
    [SerializeField] public AnimationClip animClip;
    [SerializeField] public VisualEffect HitVFX;
    [SerializeField] public GameObject SkillToken;
    public string SkillName => "Riposte";

    private void Awake()
    {
    }

    public IReaction GetSkillReaction(IWeapon weaponObj)
    {
        return new RiposteReaction(weaponObj.Owner, weaponObj, this);
    }

    private class RiposteReaction : IReaction
    {
        private Hero reactor;
        public string Name => skillObj.SkillName;
        public string ResolutionInfo => "Block";
        public int ActionCost => 1;
        public float BonusNegation => 1f;
        public float DMGmult => 1f; 
        public FocusType ReactionType => FocusType.Block;
        private IWeapon weapon;
        private RiposteSkill skillObj;
        private float absorbedDamage;
        private ICharacter attacker;
        public RiposteReaction(Hero reactor, IWeapon weapon, RiposteSkill skillObj)
        {
            this.reactor = reactor;
            this.weapon = weapon;
            this.skillObj = skillObj;
            absorbedDamage = 0f;
            attacker = null;
        }
        public int STMCost => 15;
        public GameObject Token => TokenManager.Instance.BlockToken;

        public void ActivateReaction(HitBit currHB, List<IAction> actions, List<HitBit> bits)
        {
            int focusCost = (currHB != null && currHB.IsDeft) ? 2 : 1;
            if (reactor.BlockFocus >= focusCost)
            {
                currHB.SetReaction(this);
                reactor.ConsumeFocus(ReactionType, focusCost);
                reactor.ConsumeSTM(STMCost);

                absorbedDamage = currHB.Damage;
                attacker = currHB.Actor;
            }
        }

        public IEnumerator ReactionResolveCoroutine
        {
            get
            {
                reactor.HandleOnBlock();
                reactor.CharAnimator.animator.SetTrigger("Parry");
                ReactionBangManager.Instance.CreateReactionBang(reactor.ObjectTransform.position, this);

                DuelManager.Instance.InsertActionFront(new RiposteResolvable(reactor, attacker, weapon, skillObj, absorbedDamage * 0.5f));
                yield return null;
            }
        }
    }

    private class RiposteResolvable : IResolvable
    {
        private readonly Hero actor;
        private readonly ICharacter enemyTarget;
        private readonly IWeapon weapon;
        private readonly RiposteSkill skillObj;
        private readonly float counterDamage;

        public RiposteResolvable(Hero actor, ICharacter enemyTarget, IWeapon weapon, RiposteSkill skillObj, float counterDamage)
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
                AnimationClip clip = skillObj.animClip != null ? skillObj.animClip : weapon.BasicAttackAnimation;
                actor.CharAnimator.PlayAnim(clip);
                yield return new WaitForSeconds(1f);

                HitBit hb = new HitBit
                {
                    Actor = actor,
                    Target = enemyTarget,
                    Damage = counterDamage + weapon.ATK * 0.5f,
                    Range = weapon.WeaponInfo.range
                };

                string info = "";
                hb.Resolve(out info);
                if (info == "hit" && weapon.HitVFX != null)
                {
                    weapon.HitVFX.transform.position = enemyTarget.ObjectTransform.position + new Vector3(0, 1.4f, 0);
                    weapon.HitVFX.Play();
                }
                yield return new WaitForSeconds(1f);
            }
        }
    }
}