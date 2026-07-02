using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;

public class KatanaWaveSkill : MonoBehaviour, ISkillObj
{
    [SerializeField] public AnimationData animData;
    [SerializeField] public GameObject SkillToken;

    public string SkillName => "New Skill Name";

    public SimpleAction GetSkillAction(IWeapon weapon)
    {
        return new KatanaWave(weapon, this);
    }

    private class KatanaWave : WeaponAction, SingleTarget
    {
        private KatanaWaveSkill skillObj;

        public override string Name => skillObj.SkillName;
        public override GameObject Token => skillObj.SkillToken;
        public override int ActionCost => 1;
        public override int STMCost => 10;
        public override bool IsAttack => true;
        public override int TargetRange => Weapon.Range;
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

                IHitBit hb = new SingleTargetHit()
                {
                    ActionUser = ActionUser,
                    Damage = Weapon.ATK * 0.5f,
                    Weapon = Weapon,
                    Range = TargetRange,
                    Target = this.Target,
                };

                return _bits;
            }
        }

        private void CreateBits()
        {
            _bits = new List<IActionBit>();
            // Add hit, move, heal, status, or other action bits here.
        }

        internal KatanaWave(IWeapon weapon, KatanaWaveSkill skill)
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

                yield return new WaitForSeconds(0.25f);

                string info = "";
                foreach (IActionBit bit in Bits)
                {
                    bit.Resolve(out info);
                }
            }
        }

        public void TargetTargetable(ITargetable target)
        {
            Target = target;
            CreateBits();
        }

        public override SimpleAction Copy()
        {
            KatanaWave copy = new KatanaWave(Weapon, skillObj);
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
