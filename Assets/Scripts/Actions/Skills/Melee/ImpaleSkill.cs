using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;

public class ImpaleSkill : MonoBehaviour, ISkillObj
{
    [SerializeField] public AnimationClip animClip;
    [SerializeField] public GameObject impaleVFX;
    [SerializeField] private SkillData skillData;
    public SkillData Data => skillData;

    public string SkillName => skillData.DisplayName;

    public SimpleAction GetSkillAction(IWeapon weapon)
    {
        return new Impale(weapon, this);
    }

    private class Impale : SkillAction, SingleTarget, EndsTurn, IDamaging
    {
        public override IChoiceCodec ChoiceCodec => SingleTargetCodec.Instance;
        private ImpaleSkill skillObj;

        public override string ActionName => skillObj.SkillName;
        public override GameObject Token => GeneralInfoManager.Instance.MakeSkillToken(skillObj.skillData.Icon);
        public override ResourceCost BaseCost => new ResourceCost(ac: Weapon.xA, stm: 25);
        public override bool IsAttack => true;
        public override int TargetRange => 1;
        public override Actor ActionUser { get; }
        public ITargetable Target { get; private set; }
        public float Damage(int ind = 0)
        {
            if (ind != 0) return 0f;
            return Target is Actor actor && actor.IsStanceBroken
                ? Target.MaxHP * 0.3f
                : 1f;
        }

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
        }

        internal Impale(IWeapon weapon, ImpaleSkill skill)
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
                ActionUser.FaceTransform(Target.ObjectTransform); 
                yield return new WaitForSeconds(0.3f);
                ActionUser.CharAnimator.PlayAnim(skillObj.animClip);
                

                yield return new WaitForSeconds(0.5f);

               

                IHitBit hb = new SingleTargetHit()
                {
                    ActionUser = ActionUser,
                    Damage = Damage(),
                    Weapon = Weapon,
                    Range = TargetRange,
                    Target = this.Target,
                };

                if (Target is Actor a && a.IsStanceBroken)
                {
                    DuelManager.Instance.TimePulse(0.4f, 0.6f, 0.1f);
                    Instantiate(skillObj.impaleVFX, Target.GetModelCenter(), 
                        Quaternion.LookRotation(Target.ObjectTransform.position - ActionUser.ObjectTransform.position));
                    hb.Damage = Damage();
                }                
                
                hb.Resolve(out _);
                DuelManager.Instance.ExhaustPlayerImmediate(ActionUser);
                yield return new WaitForSeconds(1f);
            }
        }

        public void TargetTargetable(ITargetable target)
        {
            Target = target;
            CreateBits();
        }

        public override SimpleAction Copy()
        {
            Impale copy = new Impale(Weapon, skillObj);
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
