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
        HitVFX.enabled = false;
        SlashVFX.enabled = false;
    }
    public IReaction GetSkillReaction(IWeapon weaponObj)
    {
        return new BluntEndStrike(weaponObj, SkillToken, this);
    }

    private class BluntEndStrike : IReaction
    {
        public string Name => "Blunt End Strike";
        private BluntEndStrikeSkill skillObj;
        public string name => skillObj.SkillName;
        public GameObject Token => TokenManager.Instance.ParryToken;
        public int ActionCost => 0;
        public int STMCost => 20;
        public float DMGmult => 0;
        public string ResolutionInfo => "Parried";
        public bool IsAttack => false;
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
        private Hero reactor;
        private List<IActionBit> _bits;
        private ICharacter enemyTarget;
        private int focusCost;
        private BluntEndStrikeResolvable ba;
        public void ActivateReaction(HitBit currHB, List<IAction> actions, List<HitBit> bits)
        {
            focusCost = (currHB != null && currHB.IsDeft) ? 2 : 1;
            enemyTarget = currHB.Actor;
            ba = new BluntEndStrikeResolvable(reactor, enemyTarget, weaponObj, skillObj);
            if (reactor != null && reactor.ParryFocus >= focusCost)
            {
                currHB.SetReaction(this);
                reactor.ConsumeFocus(FocusType.Parry, focusCost);
            }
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
            reactor = wObj.Owner;
            weaponObj = wObj;
            skillObj = skObj;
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
