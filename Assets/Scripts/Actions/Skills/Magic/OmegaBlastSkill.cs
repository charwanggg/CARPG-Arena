using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.VFX;

public class OmegaBlastSkill : MonoBehaviour, ISkillObj
{
    public VFXWrapper StanceBreakVFX;
    public VisualEffect BeamVFX;
    public VisualEffect BeamImpactVFX;
    [SerializeField] public GameObject SkillToken;

    public string SkillName => "Omega Blast";

    public SimpleAction GetSkillAction(IWeapon weapon)
    {
        return new OmegaBlast(weapon, this);
    }

    private class OmegaBlast : SkillAction, SingleTarget, EndsTurn, IDamaging
    {
        public override IChoiceCodec ChoiceCodec => SingleTargetCodec.Instance;
        private OmegaBlastSkill skillObj;

        public override string ActionName => skillObj.SkillName;
        public override GameObject Token => skillObj.SkillToken;
        public override ResourceCost BaseCost => new ResourceCost(ac: 1, stm: 25);        
        public override bool IsAttack => true;
        public float Damage(int ind = 0)
        {
            return 1.3f * Weapon.ATK;
        }
        public override int TargetRange => Weapon.Range;
        public override Actor ActionUser { get; }
        public ITargetable Target { get; private set; }
    
        private List<IActionBit> _bits;

        public override string Description
        {
            get
            {
                StringBuilder desc = new StringBuilder();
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
                    Damage = Damage(),
                    Weapon = Weapon,
                    Range = TargetRange,
                    Target = this.Target,
                };
            _bits.Add(hb);
        }

        internal OmegaBlast(IWeapon weapon, OmegaBlastSkill skill)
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
                Transform t = Target.ObjectTransform;
                ActionUser.FaceTransform(t);
                int range = BattleField.Instance.DistanceBetween(ActionUser, Target);

                yield return new WaitForSeconds(0.2f);

                ActionUser.StanceBreakNoVisuals();
                DuelManager.Instance.TimePulse(0.2f, 0.4f, 0.1f);
                DuelManager.Instance.DispatchCoroutine(ActionUser.StanceBreakCoroutine());
                VFXWrapper sbvfx = Instantiate(skillObj.StanceBreakVFX, ActionUser.GetModelCenter(), Quaternion.identity);
                sbvfx.Play();

                yield return new WaitForSecondsRealtime(0.65f);

                SingleTargetHit hb = (SingleTargetHit) Bits.ElementAt(0);

                Vector3 pos = ActionUser.GetModelCenter();
                Vector3 dir = hb.Target.GetModelCenter() - ActionUser.GetModelCenter();
                VisualEffect vfx = Instantiate(skillObj.BeamVFX, pos, Quaternion.LookRotation(dir));
                vfx.SetFloat("Length", range * 0.7f);

                yield return new WaitForSecondsRealtime(0.1f);
                VisualEffect biVFX = Instantiate(skillObj.BeamImpactVFX, hb.Target.GetModelCenter(), Quaternion.identity);
                hb.Resolve(out string info);
                
                biVFX.transform.position = hb.Target.GetModelCenter();
                biVFX.Play();
                
                yield return new WaitForSecondsRealtime(1f);
            }
        }

        public void TargetTargetable(ITargetable target)
        {
            Target = target;
            CreateBits();
        }

        public override SimpleAction Copy()
        {
            OmegaBlast copy = new OmegaBlast(Weapon, skillObj);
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


