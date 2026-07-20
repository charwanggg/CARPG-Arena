using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Unity.VisualScripting.Antlr3.Runtime;
using UnityEngine;
using UnityEngine.VFX;

public class SparklingFireworkSkill : MonoBehaviour, ISkillObj
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    [SerializeField] public AnimationData animData;
    [SerializeField] public VisualEffect SlashVFX;
    [SerializeField] public GameObject SkillToken;
    public string SkillName => "Sparking Firework";
    public SimpleAction GetSkillAction(IWeapon Weapon)
    {
        return new SparklingFirework(Weapon, SkillToken, this);
    }

    private class SparklingFirework : WeaponAction, SingleTarget
    {
        private SparklingFireworkSkill skillObj;
        public override string Name => skillObj.SkillName;
        public override GameObject Token => skillObj.SkillToken;
        public override int ActionCost => 2;
        public override int STMCost => 15;
        public override bool IsAttack => true;
        public override int TargetRange => Weapon.Range;
        public WeaponData WeaponData => Weapon.WeaponInfo;
        private float damage => Weapon.ATK;
        public override Actor ActionUser { get; }
        public ITargetable Target { get; private set; }
        public override string Description
        {
            get
            {
                StringBuilder desc = new StringBuilder();
                desc.AppendLine("");
                return desc.ToString();
            }
        }
        private List<IActionBit> _bits;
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
                Weapon = Weapon,
                Damage = damage,
                Range = TargetRange,
                Target = Target
            };
            _bits.Add(hb);
        }
        internal SparklingFirework(IWeapon wObj, GameObject t, SparklingFireworkSkill skObj)
        {
            ActionUser = wObj.Owner;
            Weapon = wObj;
            Owner = wObj.Owner;
            skillObj = skObj;
        }

        public override IEnumerator ResolveCoroutine
        {
            get
            {
                ActionUser.ConsumeSTM(STMCost);
                ActionUser.CharAnimator.PlayAnim(CharacterAnimator.PickClip(skillObj.animData, Weapon));

                skillObj.SlashVFX.enabled = true;
                skillObj.SlashVFX.Play();
                skillObj.SlashVFX.transform.position = ActionUser.ObjectTransform.position + new Vector3(0, 1.4f, 0);

                yield return new WaitForSeconds(0.25f);

                string info = "";
                IActionBit bit = Bits.ElementAt(0);
                bit.Resolve(out info);
                if (info == "hit")
                {
                    Weapon.TriggerHitVFX(Target.ObjectTransform.position + new Vector3(0, 1.4f, 0));

                    if (Target is Hero heroTarget) {
                        heroTarget.Airborne();
                        heroTarget.Stun(1);
                    }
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
            SparklingFirework ret = new SparklingFirework(Weapon, Token, skillObj);
            ret.TargetTargetable(Target);
            return ret;
        }
        public override bool isInputComplete => (Target != null);

        public override IInputHandler GetInputHandler()
        {
            return new SingleTargetInput(this);
        }
}
}


