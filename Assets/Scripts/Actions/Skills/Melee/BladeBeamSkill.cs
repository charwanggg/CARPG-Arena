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
    [SerializeField] public AnimationData animData;
    [SerializeField] public VisualEffect BeamVFX;
    [SerializeField] public GameObject SkillToken;
    public string SkillName => "Blade Beam";
    void Awake()
    {

    }
    public SimpleAction GetSkillAction(IWeapon weaponObj)
    {
        return new BladeBeam(weaponObj, this);
    }

    private class BladeBeam : SimpleAction, SingleTarget
    {
        private BladeBeamSkill skillObj;
        public override string Name => skillObj.SkillName;
        public override GameObject Token => skillObj.SkillToken;
        public override int ActionCost => 5;
        public override int STMCost => 25;
        private float damagePerHit => weaponObj.AD * 0.7f;
        public override int TargetRange => 9;
        public override bool IsAttack => true;
        public override string Description
        {
            get
            {
                StringBuilder desc = new StringBuilder();
                desc.AppendLine("You fire a beam at a target in Range 9 dealing multiple instances of damage.");
                return desc.ToString();
            }
        }
        private IWeapon weaponObj;
        public override IActor Actor { get; }
        public ITargetable Target { get; private set; }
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
            for (int i = 0; i < 4; i++) {
                IHitBit hb = new SingleTargetHit()
                {
                    Actor = Actor,
                    Damage = damagePerHit,
                    Range = TargetRange,
                    Target = Target
                };
                _bits.Add(hb);
            }
        }
        internal BladeBeam(IWeapon wObj, BladeBeamSkill skObj)
        {
            Actor = wObj.Owner;
            weaponObj = wObj;
            skillObj = skObj;
        }

        public override IEnumerator ResolveCoroutine
        {
            get
            {
                Actor.ConsumeSTM(STMCost);
                Actor.FaceTransform(Target.ObjectTransform);
                Actor.CharAnimator.PlayAnim(CharacterAnimator.PickClip(skillObj.animData, weaponObj));
                yield return new WaitForSeconds(0.6f);

                skillObj.BeamVFX.Play();
                Vector3 dir = (BattleField.Instance.BoardToWorldSpace(Target.BoardPosition) -  BattleField.Instance.BoardToWorldSpace(Actor.BoardPosition)).normalized;

                skillObj.BeamVFX.transform.rotation = Quaternion.LookRotation(dir);

                skillObj.BeamVFX.transform.position = BattleField.Instance.BoardToWorldSpace(Actor.BoardPosition) + dir.normalized * 1.75f + new Vector3(0, 1.4f, 0);
               

                foreach (IActionBit bit in Bits)
                {
                    string info;
                    bit.Resolve(out info);
                    if (info == "hit")
                    {
                        weaponObj.TriggerHitVFX(Target.ObjectTransform.position + new Vector3(0, 1.4f, 0));
                    }
                    yield return new WaitForSeconds(0.25f);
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
            BladeBeam ret = new BladeBeam(weaponObj, skillObj);
            return ret;
        }

        public override bool isInputComplete => (Target != null);

        public override IInputHandler GetInputHandler()
        {
            return new SingleTargetInput(this);
        }
        public override void InitializeInput(PlayerController pc)
        {
            pc.DefaultInitializeInput(this);
        }
    }
}

