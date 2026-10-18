using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

public class HuntingScentSkill : MonoBehaviour, ISkillObj
{
    [SerializeField] private AnimationClip animClip;
    [SerializeField] private CylinderAuraVFX buffVFX;
    [SerializeField] private GameObject skillToken;

    public string SkillName => "Hunting Scent";

    public SimpleAction GetSkillAction(IWeapon weapon)
    {
        return new HuntingScent(weapon, this);
    }

    private class HuntingScent : WeaponAction
    {
        private readonly HuntingScentSkill skillObj;

        public override string ActionName => skillObj.SkillName;
        public override GameObject Token => skillObj.skillToken;
        public override ResourceCost BaseCost => new ResourceCost(ac: 2, stm: 25);
        public override bool IsAttack => false;
        public override int TargetRange => 0;
        public override Actor ActionUser { get; }
        public override List<IActionBit> Bits => new List<IActionBit>();
        public override bool isInputComplete => true;

        public override string Description
        {
            get
            {
                StringBuilder description = new StringBuilder();
                description.AppendLine("For 2 rounds, your attacks from Ranged Weapons gain 25% Life Steal.");
                description.AppendLine("Each successful hit grants the next hit 25% Damage Bonus, stacking until the end of the turn.");
                return description.ToString();
            }
        }

        internal HuntingScent(IWeapon weapon, HuntingScentSkill skillObj)
        {
            Weapon = weapon;
            Owner = weapon.Owner;
            ActionUser = weapon.Owner;
            this.skillObj = skillObj;
        }

        public override IEnumerator ResolveCoroutine
        {
            get
            {
                ActionUser.CharAnimator.PlayAnim(skillObj.animClip);
                yield return new WaitForSeconds(0.6f);
                ActionUser.ReceiveBuff(new HuntingScentBuff(2, skillObj.buffVFX));
                yield return new WaitForSeconds(0.3f);
            }
        }

        public override SimpleAction Copy()
        {
            return new HuntingScent(Weapon, skillObj);
        }

        public override IInputHandler GetInputHandler()
        {
            return new ConfirmInput(this);
        }
    }

    private class HuntingScentBuff : Buff
    {
        public override bool IsUnique => true;
        private const float LifeStealBonus = 0.25f;
        private const float DamageBonusPerHit = 0.25f;

        private readonly CylinderAuraVFX vfxPrefab;
        private int roundsRemaining;
        private float damageBonus;
        private Actor buffedCharacter;
        private CylinderAuraVFX activeVFX;

        private Action<IHitBit> beforeHitHandler;
        private Action<IHitBit, ITargetable> hitHandler;
        private Action turnEndHandler;

        public override bool IsBuff => true;

        public HuntingScentBuff(int duration, CylinderAuraVFX prefab)
        {
            Name = "Hunting Scent";
            roundsRemaining = duration;
            vfxPrefab = prefab;
        }

        public override float getModifierOfType(BuffType type)
        {
            return 0f;
        }

        public override void OnApply(Actor character)
        {
            buffedCharacter = character;

            if (vfxPrefab != null)
            {
                activeVFX = Instantiate(vfxPrefab);
                activeVFX.transform.SetPositionAndRotation(
                    character.CharAnimator.Animator.transform.position,
                    character.CharAnimator.Animator.transform.rotation);
                activeVFX.transform.SetParent(character.CharAnimator.Animator.transform);
                activeVFX.Play();
            }

            beforeHitHandler = ApplyRangedBonuses;
            hitHandler = OnSuccessfulHit;
            turnEndHandler = ResetDamageBonus;

            character.OnBeforeHit += beforeHitHandler;
            character.OnHit += hitHandler;
            character.OnTurnEnd += turnEndHandler;
            DuelManager.Instance.OnRoundEnd += DurationTickDown;
        }

        private void ApplyRangedBonuses(IHitBit hit)
        {
            if (hit?.Weapon?.WeaponInfo != null &&
                hit.Weapon.WeaponInfo.weaponType == WeaponType.Ranged)
            {
                return;
            }

            hit.LifeSteal += LifeStealBonus;
            hit.DamageBonus += damageBonus;
        }

        private void OnSuccessfulHit(IHitBit hit, ITargetable _)
        {
            if (hit?.Weapon?.WeaponInfo != null &&
                hit.Weapon.WeaponInfo.weaponType == WeaponType.Ranged)
            {
                return;
            }

            damageBonus += DamageBonusPerHit;
        }
        private void ResetDamageBonus()
        {
            damageBonus = 0f;
        }

        private void DurationTickDown()
        {
            roundsRemaining--;
            if (roundsRemaining <= 0)
            {
                buffedCharacter.RemoveBuff(this);
            }
        }

        public override void OnRemove()
        {
            if (activeVFX != null)
            {
                activeVFX.PlayReverse(true);
            }

            buffedCharacter.OnBeforeHit -= beforeHitHandler;
            buffedCharacter.OnHit -= hitHandler;
            buffedCharacter.OnTurnEnd -= turnEndHandler;
            DuelManager.Instance.OnRoundEnd -= DurationTickDown;
        }
    }
}
