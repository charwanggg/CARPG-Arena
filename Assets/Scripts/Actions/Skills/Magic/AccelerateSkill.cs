using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class AccelerateSkill : MonoBehaviour, ISkillObj
{
    [SerializeField] private AnimationClip animClip;
    [SerializeField] private GameObject buffVFXprefab;
    [SerializeField] private BuffVFX buffVFX;
    [SerializeField] private SkillData skillData;
    public SkillData Data => skillData;

    public string SkillName => skillData.DisplayName;

    public SimpleAction GetSkillAction(IWeapon weapon)
    {
        return new Accelerate(weapon, this);
    }

    private class Accelerate : BuffSkillAction<AccelerateBuff>, SingleTarget, EndsTurn
    {
        public override IChoiceCodec ChoiceCodec => SingleTargetCodec.Instance;
        private readonly AccelerateSkill skillObj;

        public override string ActionName => skillObj.SkillName;
        public override string Description => SkillData.ParseDescriptionAction(this, skillObj.skillData);
        public override GameObject Token => GeneralInfoManager.Instance.MakeSkillToken(skillObj.skillData.Icon);
        public override ResourceCost BaseCost => new ResourceCost(ac: 2, stm: 25);
        public override bool IsAttack => false;
        public override int TargetRange => Weapon.Range;
        public override Actor ActionUser { get; }
        public override List<IActionBit> Bits => new List<IActionBit>();
        public override bool isInputComplete => Target != null;

        public ITargetable Target { get; private set; }
        public TargetType TargetType => global::TargetType.Ally;

        internal Accelerate(IWeapon weapon, AccelerateSkill skillObj)
        {
            Weapon = weapon;
            Owner = weapon.Owner;
            ActionUser = weapon.Owner;
            this.skillObj = skillObj;
            SourceSkill = skillObj;
        }

        public void TargetTargetable(ITargetable target)
        {
            Target = target is Actor ally &&
                     ally != ActionUser &&
                     ally.TeamID == ActionUser.TeamID
                ? ally
                : null;
        }

        public override IEnumerator ResolveCoroutine
        {
            get
            {
                ActionUser.CharAnimator.PlayAnim(skillObj.animClip);
                ActionUser.FacePosition(Target.BoardPosition);

                yield return new WaitForSeconds(0.5f);

                if (Target is Actor ally &&
                    ally.HP > 0 &&
                    ally.TeamID == ActionUser.TeamID &&
                    BattleField.InRange(TargetRange, ActionUser.BoardPosition, ally.BoardPosition))
                {
                    DuelManager.Instance.Rally(ally);
                    BuffVFX buff = Instantiate(skillObj.buffVFX, ally.CharAnimator.Animator.transform);
                    buff.transform.localPosition = Vector3.zero;
                    Buff b = new AccelerateBuff();
                    buff.SubscribeToBuff(b);
                    ally.ReceiveBuff(b);
                }
            }
        }

        public override SimpleAction Copy()
        {
            Accelerate copy = new Accelerate(Weapon, skillObj);
            copy.TargetTargetable(Target);
            return copy;
        }

        public override IInputHandler GetInputHandler()
        {
            return new SingleTargetInput(this);
        }
    }

    private class AccelerateBuff : Buff
    {
        private const float BonusDamage = 0.3f;
        private Actor buffedCharacter;

        public AccelerateBuff()
        {
            Name = "Accelerate";
        }

        public override bool IsUnique => true;

        public override bool isType(BuffType type)
        {
            return type == BuffType.DamageBonus;
        }

        public override float getModifierOfType(BuffType type)
        {
            return type == BuffType.DamageBonus ? BonusDamage : 0f;
        }

        public override void OnApply(Actor character)
        {
            buffedCharacter = character;
            character.OnAfterAction += ConsumeOnAttack;
        }

        private void ConsumeOnAttack(SimpleAction action)
        {
            if (action.IsAttack)
            {
                buffedCharacter.RemoveBuff(this);
            }
        }

        public override void OnRemove()
        {
            if (buffedCharacter != null)
            {
                buffedCharacter.OnAfterAction -= ConsumeOnAttack;
            }
        }
    }
}
