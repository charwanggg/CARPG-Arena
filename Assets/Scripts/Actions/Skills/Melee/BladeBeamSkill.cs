using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Unity.VisualScripting.Antlr3.Runtime;
using UnityEngine;
using UnityEngine.VFX;

public class BladeBeamSkill : MonoBehaviour, ISkillObj
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    [SerializeField] public AnimationClip animClip;
    [SerializeField] public VisualEffect SlashVFX;
    [SerializeField] public VisualEffect HitVFX;
    [SerializeField] public GameObject SkillToken;
    public string SkillName => "Blade Beam";
    void Awake()
    {

    }
    public IAction GetSkillAction(IWeapon weaponObj)
    {
        return new BladeBeam(weaponObj, SkillToken, this);
    }

    private class BladeBeam : IAction, SingleTarget
    {
        private BladeBeamSkill skillObj;
        public string Name => skillObj.SkillName;
        public GameObject Token => skillObj.SkillToken;
        public int ActionCost => 5;
        public int STMCost => 25;
        private float damagePerHit => weaponObj.AD * 0.7f;
        public int TargetRange => 9;
        public bool IsAttack => true;
        public string Description
        {
            get
            {
                StringBuilder desc = new StringBuilder();
                return desc.ToString();
            }
        }
        private IWeapon weaponObj;
        public ICharacter Actor { get; private set; }
        public ITargetable Target { get; private set; }
        private List<IActionBit> _bits;
        public List<IActionBit> Bits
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
            for (int i = 0; i < 4; i++) {
                IHitBit hb = new SingleTargetHit()
                {
                    Actor = Actor,
                    Damage = damagePerHit,
                    Range = new Vector2Int(9, 9),
                    Target = Target
                };
                _bits.Add(hb);
            }
            
        }
        internal BladeBeam(IWeapon wObj, GameObject t, BladeBeamSkill skObj)
        {
            Actor = wObj.Owner;
            weaponObj = wObj;
            skillObj = skObj;
        }

        public IEnumerator ResolveCoroutine
        {
            get
            {
                Actor.ConsumeSTM(STMCost);
                Actor.CharAnimator.PlayAnim(skillObj.animClip);

                skillObj.SlashVFX.Play();
                skillObj.SlashVFX.transform.position = Actor.ObjectTransform.position + new Vector3(0, 1.4f, 0);

                yield return new WaitForSeconds(0.25f);

                foreach (IActionBit bit in Bits)
                {
                    string info;
                    bit.Resolve(out info);
                    if (info == "hit")
                    {
                        skillObj.HitVFX.Play();
                        skillObj.HitVFX.transform.position = ((SingleTargetHit)bit).Target.ObjectTransform.position + new Vector3(0, 1.4f, 0);
                    }
                    yield return new WaitForSeconds(0.25f);
                }
            }
        }

        public void TargetCharacter(ITargetable target)
        {
            Target = target;
            CreateBits();
        }
        
        public IAction Copy()
        {
            BladeBeam ret = new BladeBeam(weaponObj, Token, skillObj);
            ret.TargetCharacter(Target);
            return ret;
        }

        public bool isInputComplete => (Target != null);
        public void HandleInput(PlayerController pc)
        {
            pc.HandleSingleTarget(this);
        }
        public void InitializeInput(PlayerController pc)
        {
            pc.DefaultInitializeInput(this);
        }
    }
}
