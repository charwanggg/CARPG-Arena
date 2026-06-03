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

    public SimpleAction GetSkillAction(IWeapon weaponObj)
    {
        return new HeavyBallistics(weaponObj, SkillToken, this);
    }

    private class HeavyBallistics : SimpleAction, SingleTarget
    {
        private HeavyBallisticsSkill skillObj;
        public override string Name => skillObj.SkillName;
        public override GameObject Token => skillObj.SkillToken;
        public override int ActionCost => 2;
        public override int STMCost => 25;
        public override int TargetRange => weaponObj.Range;
        public override bool IsAttack => true;
        public override string Description
        {
            get
            {
                StringBuilder desc = new StringBuilder();
                desc.AppendLine(Actor.Name + " " + Name + " | " + ActionCost + "A | " + (damage * 100f).ToString("0") + "% ATK per hit");
                desc.AppendLine("You charge up to shoot a powerful shot. Gain 50% Negation Penetration for this attack. (No shuriken or cannon).");
                return desc.ToString();
            }
        }
        private IWeapon weaponObj;
        public WeaponData WeaponData => weaponObj.WeaponInfo;
        private float damage => weaponObj.AD * 1.5f;
        public override IActor Actor { get; }
        public ITargetable Target { get; private set; }
        private List<IActionBit> _bits;
        public HeavyBallistics(IWeapon wObj, GameObject t, HeavyBallisticsSkill skObj)
        {
            Actor = wObj.Owner;
            weaponObj = wObj;
            skillObj = skObj;
        }

        public override List<IActionBit> Bits
        {
            get
            {
                if (_bits == null) CreateBits();
                return _bits;
            }
        }

        private void CreateBits()
        {
            _bits = new List<IActionBit>();
            //NegationPenHitBit hb = new NegationPenHitBit(0.5f) // 50% penetration
            IHitBit hb = new SingleTargetHit()
            {
                Actor = Actor,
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
                Actor.ConsumeSTM(STMCost);
                Actor.CharAnimator.PlayAnim(CharacterAnimator.PickClip(skillObj.animData, weaponObj));

                skillObj.SlashVFX.enabled = true;
                skillObj.SlashVFX.Play();
                skillObj.SlashVFX.transform.position = Actor.ObjectTransform.position + new Vector3(0, 1.4f, 0);

                yield return new WaitForSeconds(0.25f);

                foreach (IActionBit bit in Bits)
                {
                    string info;
                    bit.Resolve(out info);
                    if (info == "hit")
                    {
                        weaponObj.TriggerHitVFX(Target.ObjectTransform.position + new Vector3(0, 1.4f, 0));
                    }
                    yield return new WaitForSeconds(0.1f);
                }
            }
        }
        public override IInputHandler GetInputHandler()
        {
            return new SingleTargetInput(this);
        }
        public override void InitializeInput(PlayerController pc)
        {
            pc.DefaultInitializeInput(this);
        }

        public override SimpleAction Copy()
        {
            return new HeavyBallistics(weaponObj, Token, skillObj);
        }

        public void TargetTargetable(ITargetable target)
        {
            Target = target;
            CreateBits();
        }
        public override bool isInputComplete => true;
    }
}

