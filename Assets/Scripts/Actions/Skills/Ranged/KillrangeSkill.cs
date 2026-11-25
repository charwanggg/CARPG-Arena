using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

public class KillrangeSkill : MonoBehaviour, ISkillObj
{
    [SerializeField] public AnimationClip animClip;
    [SerializeField] public BuffVFX buffVFX;
    [SerializeField] public GameObject SkillToken;

    public string SkillName => "Killrange";

    public SimpleAction GetSkillAction(IWeapon weapon)
    {
        return new Killrange(weapon, this);
    }

    private class Killrange : SkillAction
    {
        public override IChoiceCodec ChoiceCodec => NoChoiceCodec.Instance;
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
            SourceSkill = skillObj;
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
        private readonly BuffVFX vfxPrefab;
        private Actor buffedCharacter;
        private Action<IHitBit> beforeHitHandler;

        public override bool IsBuff => true;

        public KillrangeBuff(IWeapon weapon, int duration, BuffVFX prefab)
        {
            Name = "Killrange";
            buffedWeapon = weapon;
            Duration = BattleDuration.Rounds(duration);
            vfxPrefab = prefab;
        }

        public override void OnApply(Actor character)
        {
            buffedCharacter = character;

            if (vfxPrefab != null)
            {
                BuffVFX instance = Instantiate(vfxPrefab, character.CharAnimator.Animator.transform);
                instance.transform.localPosition = Vector3.zero;
                instance.SubscribeToBuff(this);
            }

            beforeHitHandler = ApplyMaxRangeBonuses;
            character.OnBeforeHit += beforeHitHandler;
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

        public override void OnRemove()
        {
            buffedCharacter.OnBeforeHit -= beforeHitHandler;
        }
    }
}
