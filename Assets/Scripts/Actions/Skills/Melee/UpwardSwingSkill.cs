using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.VFX;

public class UpwardSwingSkill : MonoBehaviour, ISkillObj
{
    [SerializeField] public AnimationData animData;
    [SerializeField] public GameObject SkillToken;
    public VisualEffect SlashVFX;

    public string SkillName => "Upward Swing";

    public SimpleAction GetSkillAction(IWeapon weapon)
    {
        return new UpwardSwing(weapon, this);
    }

    public class UpwardSwing : WeaponAction, SingleTarget
    {
        private UpwardSwingSkill skillObj;

        public override string Name => skillObj.SkillName;
        public override GameObject Token => skillObj.SkillToken;
        public override int ActionCost => 1;
        public override int STMCost => 25;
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
                return _bits;
            }
        }

        private void CreateBits()
        {
            _bits = new List<IActionBit>();
            IHitBit hb = new SingleTargetHit()
            {
                ActionUser = ActionUser,
                Damage = 0.7f * Weapon.ATK,
                Weapon = Weapon,
                Range = TargetRange,
                Target = this.Target,
            };
            _bits.Add(hb);
        }

        internal UpwardSwing(IWeapon weapon, UpwardSwingSkill skill)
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
                
                yield return new WaitForSeconds(0.6f);

                skillObj.SlashVFX.Play();
                skillObj.SlashVFX.transform.position = ActionUser.ObjectTransform.position + new Vector3(0, 1.4f, 0);

                string info;
                Bits[0].Resolve(out info);
                if (info == "hit")
                {
                    if (Target is Actor a)
                    {
                        a.Airborne();
                    }
                    Weapon.TriggerHitVFX(Target.ObjectTransform.position + new Vector3(0, 1.4f, 0));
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
            UpwardSwing copy = new UpwardSwing(Weapon, skillObj);
            return copy;
        }

        public override bool isInputComplete => Target != null;

        public override IInputHandler GetInputHandler()
        {
            return new SingleTargetInput(this);
        }
    }
}
