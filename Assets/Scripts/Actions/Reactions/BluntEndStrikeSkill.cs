using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.VFX;

public class BluntEndStrikeSkill : MonoBehaviour, IReactionSkillObj
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    [SerializeField] public AnimationClip animClip;
    [SerializeField] public VisualEffect SlashVFX;
    [SerializeField] public VisualEffect HitVFX;
    [SerializeField] public GameObject SkillToken;
    public string SkillName => "Blunt End Strike";
    public float stacks { get; private set; }
    void Awake()
    {
    }
    
    public IReaction GetSkillReaction(IWeapon weaponObj)
    {
        return new BluntEndStrike(weaponObj, SkillToken, this);
    }

    private class BluntEndStrike : IReaction
    {
        public Hero Reactor {get; private set; }
        public string Name => skillObj.SkillName;
        public string ResolutionInfo => "Parry";
        private BluntEndStrikeSkill skillObj;
        public int ActionCost => 0;
        public int STMCost => 20;
        public float DMGmult => mult; private float mult;
        public float BonusNegation => 0f;
        public FocusType ReactionType => FocusType.Parry;
        public GameObject Token => TokenManager.Instance.ParryToken;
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
        private ICharacter enemyTarget;
        private BluntEndStrikeResolvable ba;
        public bool ActivateReaction(IHitBit currHB, List<IAction> actions, List<IHitBit> bits)
        {
            int focusCost = (currHB != null && currHB.IsDeft) ? 2 : 1;
            enemyTarget = currHB.Actor;
            ba = new BluntEndStrikeResolvable(Reactor, enemyTarget, weaponObj, skillObj);
            if (Reactor != null && Reactor.ParryFocus >= focusCost)
            {
                currHB.SetReaction(this);
                Reactor.ConsumeFocus(ReactionType, focusCost);
                return true;
            }
            return false;
        }

        public IEnumerator ReactionResolveCoroutine
        {
            get
            {
                DuelManager.Instance.InsertActionFront(ba);
                yield return null;
            }
        }
        internal BluntEndStrike(IWeapon wObj, GameObject t, BluntEndStrikeSkill skObj)
        {
            Reactor = wObj.Owner;
            weaponObj = wObj;
            skillObj = skObj;
            mult = 1 - wObj.ParryNegation;
        }
    }
    
    internal class BluntEndStrikeResolvable : IResolvable
    {
        private Hero actor;
        private ICharacter enemyTarget;
        private BluntEndStrikeSkill skillObj;
        private IWeapon primWeapon;
        public BluntEndStrikeResolvable(Hero a, ICharacter e, IWeapon p, BluntEndStrikeSkill bes)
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
                actor.CharAnimator.PlayAnim(skillObj.animClip);
                yield return new WaitForSeconds(1.0f);
                if (BattleField.InRange(primWeapon.WeaponInfo.range, actor.BoardPosition, enemyTarget.BoardPosition))
                {
                    enemyTarget.TakePoiseDamage(10);
                    if (enemyTarget is Hero)
                    {
                        ((Hero)enemyTarget).ChangeActionCount(-1);
                    }
                }
                primWeapon.HitVFX.enabled = true;
                primWeapon.HitVFX.transform.position = enemyTarget.ObjectTransform.position + new Vector3(0, 1.4f, 0);
                primWeapon.HitVFX.Play();
                yield return new WaitForSeconds(1f);
                primWeapon.HitVFX.Stop();
            }
        }
    }

}
