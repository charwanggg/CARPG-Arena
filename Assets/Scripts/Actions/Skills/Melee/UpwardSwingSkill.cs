using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.VFX;

public class UpwardSwingSkill : MonoBehaviour, ISkillObj
{
    [SerializeField] public AnimationClip animationClip;
    [SerializeField] private SkillData skillData;
    public SkillData Data => skillData;
    public VisualEffect SlashVFX;

    public string SkillName => skillData.DisplayName;

    public SimpleAction GetSkillAction(IWeapon weapon)
    {
        return new UpwardSwing(weapon, this);
    }

    public class UpwardSwing : SkillAction, SingleTarget, IDamaging
    {
        public override IChoiceCodec ChoiceCodec => SingleTargetCodec.Instance;
        private UpwardSwingSkill skillObj;

        public override string ActionName => skillObj.SkillName;
        public override GameObject Token => GeneralInfoManager.Instance.MakeSkillToken(skillObj.skillData.Icon);
        public override ResourceCost BaseCost => new ResourceCost(ac: 1, stm: 25);
        public override bool IsAttack => true;
        public override int TargetRange => Weapon.Range;
        public float Damage(int ind = 0) => ind == 0 ? 0.7f * Weapon.ATK : 0f;
        public override Actor ActionUser { get; }
        public ITargetable Target { get; private set; }

        private List<IActionBit> _bits;

        public override string Description => SkillData.ParseDescriptionAction(this, skillObj.skillData);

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
                Damage = Damage(),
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
            SourceSkill = skill;
        }

        public override IEnumerator ResolveCoroutine
        {
            get
            {
                ActionUser.CharAnimator.PlayAnim(skillObj.animationClip);
                ActionUser.FaceTransform(Target.ObjectTransform);
                
                yield return new WaitForSeconds(0.4f);

                skillObj.SlashVFX.Play();
                skillObj.SlashVFX.transform.position = ActionUser.GetModelCenter();

                string info;
                Bits[0].Resolve(out info);
                if (info == "hit")
                {
                    if (Target is Actor a)
                    {
                        a.Airborne();
                    }
                }

                yield return new WaitForSeconds(0.6f);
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
