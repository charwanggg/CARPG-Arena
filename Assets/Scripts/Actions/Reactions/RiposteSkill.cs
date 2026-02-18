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
        public Hero Reactor {get; private set; }
        public string Name => skillObj.SkillName;
        public string ResolutionInfo => "block";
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
            this.Reactor = reactor;
            this.weapon = weapon;
            this.skillObj = skillObj;
            absorbedDamage = 0f;
            attacker = null;
        }
        public int STMCost => 15;
        public GameObject Token => TokenManager.Instance.BlockToken;

        public bool ActivateReaction(IHitBit currHB, List<IAction> actions, List<IHitBit> bits)
        {
            int focusCost = (currHB != null && currHB.IsDeft) ? 2 : 1;
            if (Reactor.BlockFocus >= focusCost 
            && Reactor.ghost.ActionCount >= ActionCost
            && Reactor.ghost.STM >=  STMCost)
            {
                currHB.SetReaction(this);
                Reactor.ConsumeFocus(ReactionType, focusCost);
                Reactor.ConsumeSTM(STMCost);

                absorbedDamage = currHB.Damage;
                attacker = currHB.Actor;
                return true;
            }
            return false;
        }

        public IEnumerator ReactionResolveCoroutine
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
                // AnimationClip clip = skillObj.animClip != null ? skillObj.animClip : weapon.BasicAttackAnimation;
                // actor.CharAnimator.PlayAnim(clip);
                yield return new WaitForSeconds(1f);

                IHitBit hb = new SingleTargetHit
                {
                    Actor = actor,
                    Target = enemyTarget,
                    Damage = counterDamage + weapon.ATK * 0.5f,
                    Range = new Vector2Int(weapon.WeaponInfo.Range, weapon.WeaponInfo.Range)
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