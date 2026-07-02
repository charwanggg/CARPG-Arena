using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;

public class ImpaleSkill : MonoBehaviour, ISkillObj
{
    [SerializeField] public AnimationData animData;
    [SerializeField] public GameObject SkillToken;

    public string SkillName => "Impale";

    public SimpleAction GetSkillAction(IWeapon weapon)
    {
        return new Impale(weapon, this);
    }

    private class Impale : WeaponAction, SingleTarget, EndsTurn
    {
        private ImpaleSkill skillObj;

        public override string Name => skillObj.SkillName;
        public override GameObject Token => skillObj.SkillToken;
        public override int ActionCost => Weapon.xA;
        public override int STMCost => 25;
        public override bool IsAttack => true;
        public override int TargetRange => 1;
        public override Actor ActionUser { get; }
        public ITargetable Target { get; private set; }

        private List<IActionBit> _bits;

        public override string Description
        {
            get
            {
                StringBuilder desc = new StringBuilder();
                desc.AppendLine("Describe what the skill does.");
                return desc.ToString();
            }
        }

        public override List<IActionBit> Bits
        {
            get
            {
                if (_bits == null)
                {
                    CreateBits();
                }

                return _bits;
            }
        }

        private void CreateBits()
        {
            _bits = new List<IActionBit>();
        }

        internal Impale(IWeapon weapon, ImpaleSkill skill)
        {
            ActionUser = weapon.Owner;
            Weapon = weapon;
            Owner = weapon.Owner;
            skillObj = skill;
        }

        public override IEnumerator ResolveCoroutine
        {
            get
            {
                ActionUser.ConsumeSTM(STMCost);
                ActionUser.CharAnimator.PlayAnim(CharacterAnimator.PickClip(skillObj.animData, Weapon));
                ActionUser.FaceTransform(Target.ObjectTransform);

                yield return new WaitForSeconds(1f);

                IHitBit hb = new SingleTargetHit()
                {
                    ActionUser = ActionUser,
                    Damage = 1,
                    Weapon = Weapon,
                    Range = TargetRange,
                    Target = this.Target,
                };

                if (Target is Actor a && a.IsStanceBroken)
                {
                    hb.Damage = Target.MaxHP * 0.3f;
                }                
                
                hb.Resolve(out _);
                DuelManager.Instance.ExhaustPlayerImmediate(ActionUser);
                yield return new WaitForSeconds(1f);
            }
        }

        public void TargetTargetable(ITargetable target)
        {
            Target = target;
            CreateBits();
        }

        public override SimpleAction Copy()
        {
            Impale copy = new Impale(Weapon, skillObj);
            copy.TargetTargetable(Target);
            return copy;
        }

        public override bool isInputComplete => Target != null;

        public override IInputHandler GetInputHandler()
        {
            return new SingleTargetInput(this);
        }
    }
}
