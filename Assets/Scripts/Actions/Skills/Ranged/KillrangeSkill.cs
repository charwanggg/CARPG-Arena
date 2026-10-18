using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

public class KillrangeSkill : MonoBehaviour, ISkillObj
{
    [SerializeField] public AnimationClip animClip;
    [SerializeField] public CylinderAuraVFX buffVFX;
    [SerializeField] public GameObject SkillToken;

    public string SkillName => "Killrange";

    public SimpleAction GetSkillAction(IWeapon weapon)
    {
        return new Killrange(weapon, this);
    }

    private class Killrange : WeaponAction
    {
        private readonly KillrangeSkill skillObj;

        public override string ActionName => skillObj.SkillName;
        public override GameObject Token => skillObj.SkillToken;
        public override ResourceCost BaseCost => new ResourceCost(ac: 2, stm: 25);
        public override bool IsAttack => false;
        public override int TargetRange => 0;
        public override Actor ActionUser { get; }

        public override string Description
        {
            get
            {
                StringBuilder desc = new StringBuilder();
                desc.AppendLine("For 2 rounds, your single target attacks with this weapon against targets at Max Range gain 40% Damage Bonus and 20% True Strike.");
                return desc.ToString();
            }
        }

        public override List<IActionBit> Bits => new List<IActionBit>();

        internal Killrange(IWeapon weapon, KillrangeSkill skillObj)
        {
            ActionUser = weapon.Owner;
            Weapon = weapon;
            Owner = weapon.Owner;
            this.skillObj = skillObj;
        }

        public override IEnumerator ResolveCoroutine
        {
            get
            {
                ActionUser.CharAnimator.PlayAnim(skillObj.animClip);

                yield return new WaitForSeconds(0.45f);
                ActionUser.ReceiveBuff(new KillrangeBuff(Weapon, 2, skillObj.buffVFX));
                yield return new WaitForSeconds(0.3f);
            }
        }

        public override SimpleAction Copy()
        {
            return new Killrange(Weapon, skillObj);
        }

        public override bool isInputComplete => true;

        public override IInputHandler GetInputHandler()
        {
            return new ConfirmInput(this);
        }
    }

    private class KillrangeBuff : Buff
    {
        public override bool IsUnique => true;
        private const float DamageBonus = 0.5f;
        private const float TrueStrike = 0.2f;

        private readonly IWeapon buffedWeapon;
        private readonly CylinderAuraVFX vfxPrefab;
        private int roundsRemaining;
        private Actor buffedCharacter;
        private CylinderAuraVFX activeVFX;
        private Action<IHitBit> beforeHitHandler;

        public override bool IsBuff => true;

        public KillrangeBuff(IWeapon weapon, int duration, CylinderAuraVFX prefab)
        {
            Name = "Killrange";
            buffedWeapon = weapon;
            roundsRemaining = duration;
            vfxPrefab = prefab;
        }

        public override void OnApply(Actor character)
        {
            buffedCharacter = character;

            if (vfxPrefab != null)
            {
                activeVFX = Instantiate(vfxPrefab);
                activeVFX.transform.position = character.CharAnimator.Animator.transform.position;
                activeVFX.transform.rotation = character.CharAnimator.Animator.transform.rotation;
                activeVFX.transform.SetParent(character.CharAnimator.Animator.transform);
                activeVFX.Play();
            }

            beforeHitHandler = ApplyMaxRangeBonuses;
            character.OnBeforeHit += beforeHitHandler;
            DuelManager.Instance.OnRoundEnd += DurationTickDown;
        }

        private void ApplyMaxRangeBonuses(IHitBit hit)
        {
            if (hit is not SingleTargetHit singleTargetHit
                || !ReferenceEquals(hit.Weapon, buffedWeapon)
                || singleTargetHit.Target == null
                || BattleField.Distance(singleTargetHit.ActionUser.BoardPosition,
                    singleTargetHit.Target.BoardPosition) != buffedWeapon.Range)
            {
                return;
            }

            singleTargetHit.DamageBonus += DamageBonus;
            singleTargetHit.TrueStrike += TrueStrike;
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
            DuelManager.Instance.OnRoundEnd -= DurationTickDown;
        }
    }
}
