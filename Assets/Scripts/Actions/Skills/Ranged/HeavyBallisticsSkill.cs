using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.VFX;

public class HeavyBallisticsSkill : MonoBehaviour, ISkillObj
{
    [SerializeField] public AnimationData animData;
    [SerializeField] public VisualEffect SlashVFX;
    [SerializeField] public GameObject SkillToken;
    public string SkillName => "Heavy Ballistics";

    void Awake()
    {
        
    }

    public SimpleAction GetSkillAction(IWeapon Weapon)
    {
        return new HeavyBallistics(Weapon, SkillToken, this);
    }

    private class HeavyBallistics : WeaponAction, SingleTarget
    {
        private HeavyBallisticsSkill skillObj;
        public override string Name => skillObj.SkillName;
        public override GameObject Token => skillObj.SkillToken;
        public override int ActionCost => 2;
        public override int STMCost => 25;
        public override bool IsAttack => true;
        public override int TargetRange => Weapon.Range;
        public WeaponData WeaponData => Weapon.WeaponInfo;
        private float damage => Weapon.AD * 1.5f;
        public override Actor ActionUser { get; }
        public ITargetable Target { get; private set; }
        private List<IActionBit> _bits;
        public override string Description
        {
            get
            {
                StringBuilder desc = new StringBuilder();
                desc.AppendLine(ActionUser.Name + " " + Name + " | " + ActionCost + "A | " + (damage * 100f).ToString("0") + "% ATK per hit");
                desc.AppendLine("You charge up to shoot a powerful shot. Gain 50% Negation Penetration for this attack. (No shuriken or cannon).");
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
        public HeavyBallistics(IWeapon wObj, GameObject t, HeavyBallisticsSkill skObj)
        {
            ActionUser = wObj.Owner;
            Weapon = wObj;
            Owner = wObj.Owner;
            skillObj = skObj;
        }

        private void CreateBits()
        {
            _bits = new List<IActionBit>();
            //NegationPenHitBit hb = new NegationPenHitBit(0.5f) // 50% penetration
            IHitBit hb = new SingleTargetHit()
            {
                ActionUser = ActionUser,
                Weapon = Weapon,
                Damage = damage,
                Range = TargetRange,
                Target = Target,
                NegationPen = 0.5f
            };
            _bits.Add(hb);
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

                foreach (IActionBit bit in Bits)
                {
                    string info;
                    bit.Resolve(out info);
                    if (info == "hit")
                    {
                        Weapon.TriggerHitVFX(Target.ObjectTransform.position + new Vector3(0, 1.4f, 0));
                    }
                    yield return new WaitForSeconds(0.1f);
                }
            }
        }
        public override IInputHandler GetInputHandler()
        {
            return new SingleTargetInput(this);
        }
public override SimpleAction Copy()
        {
            return new HeavyBallistics(Weapon, Token, skillObj);
        }

        public void TargetTargetable(ITargetable target)
        {
            Target = target;
            CreateBits();
        }
        public override bool isInputComplete => true;
    }
}


