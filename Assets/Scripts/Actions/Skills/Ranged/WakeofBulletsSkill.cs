using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;

public class NewSkillNameSkill : MonoBehaviour, ISkillObj
{
    [SerializeField] public AnimationClip animClip;
    [SerializeField] public GameObject SkillToken;
    

    public string SkillName => "Wake of Bullets";

    public SimpleAction GetSkillAction(IWeapon weapon)
    {
        return new WakeofBullets(weapon, this);
    }

    private class WakeofBullets : WeaponAction, SingleTarget
    {
        private NewSkillNameSkill skillObj;

        public override string Name => skillObj.SkillName;
        public override GameObject Token => skillObj.SkillToken;
        public override int ActionCost => 1;
        public override int STMCost => 25;
        public override bool IsAttack => true;
        private float damage => 1f * Weapon.ATK;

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
                    Damage = damage,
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

        internal WakeofBullets(IWeapon weapon, NewSkillNameSkill skill)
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
                ActionUser.CharAnimator.PlayAnim(skillObj.animClip);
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
            WakeofBullets copy = new WakeofBullets(Weapon, skillObj);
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
