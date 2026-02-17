using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.VFX;

public class HeavyBallisticsSkill : MonoBehaviour, ISkillObj
{
    [SerializeField] public AnimationClip animClip;
    [SerializeField] public VisualEffect SlashVFX;
    [SerializeField] public VisualEffect HitVFX;
    [SerializeField] public GameObject SkillToken;
    public string SkillName => "Heavy Ballistics";

    void Awake()
    {
        
    }

    public IAction GetSkillAction(IWeapon weaponObj)
    {
        return new HeavyBallistics(weaponObj, SkillToken, this);
    }

    private class HeavyBallistics : IAction, SingleTarget
    {
        private HeavyBallisticsSkill skillObj;
        public string Name => skillObj.SkillName;
        public GameObject Token => skillObj.SkillToken;
        public int ActionCost => 2;
        public int STMCost => 25;
        public int TargetRange => weaponObj.WeaponInfo.Range;
        public bool IsAttack => true;
        public string Description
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
        public ICharacter Actor { get; private set; }
        public ITargetable Target { get; private set; }
        private List<IActionBit> _bits;
        public HeavyBallistics(IWeapon wObj, GameObject t, HeavyBallisticsSkill skObj)
        {
            Actor = wObj.Owner;
            weaponObj = wObj;
            skillObj = skObj;
        }

        public List<IActionBit> Bits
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
                Range = new Vector2Int(TargetRange, TargetRange),
                Target = Target,
                NegationPen = 0.5f
            };
            _bits.Add(hb);
        }

        public IEnumerator ResolveCoroutine
        {
            get
            {
                Actor.ConsumeSTM(STMCost);
                Actor.CharAnimator.PlayAnim(skillObj.animClip);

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
                        skillObj.HitVFX.enabled = true;
                        skillObj.HitVFX.Play();
                        skillObj.HitVFX.transform.position = ((SingleTargetHit)bit).Target.ObjectTransform.position + new Vector3(0, 1.4f, 0);
                    }
                    yield return new WaitForSeconds(0.1f);
                }

                yield return new WaitForSeconds(1f);
                skillObj.SlashVFX.Stop();
                skillObj.HitVFX.Stop();
            }
        }

        public void HandleInput(PlayerController pc)
        {
            pc.HandleSingleTarget(this);
        }
        public void InitializeInput(PlayerController pc)
        {
            pc.DefaultInitializeInput(this);
        }

        public IAction Copy()
        {
            return new HeavyBallistics(weaponObj, Token, skillObj);
        }

        public void TargetCharacter(ITargetable target)
        {
            Target = target;
            CreateBits();
        }

        public bool isInputComplete => true;
    }
}