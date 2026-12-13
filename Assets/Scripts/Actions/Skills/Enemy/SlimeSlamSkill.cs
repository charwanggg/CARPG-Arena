using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.VFX;

public class SlimeSlamSkill : MonoBehaviour, ISkillObj
{
    [SerializeField] public AnimationClip animClip;
    [SerializeField] public GameObject SkillToken;
    [SerializeField] public VisualEffect slamParticles;

    [SerializeField] private SkillData skillData;
    public SkillData Data => skillData;
    public string SkillName => "Slime Slam";

    public SimpleAction GetSkillAction(IWeapon weapon)
    {
        return new SlimeSlam(weapon, this);
    }

    private class SlimeSlam : SkillAction, SingleTarget, IDamaging
    {
        public override IChoiceCodec ChoiceCodec => SingleTargetCodec.Instance;
        private SlimeSlamSkill skillObj;
        public override string ActionName => skillObj.SkillName;
        public override GameObject Token => skillObj.SkillToken;
        public override ResourceCost BaseCost => new ResourceCost(ac: 2, stm: 25);
        public override bool IsAttack => true;
        public float Damage(int ind = 0) => ind == 0 ? 1.2f * Weapon.ATK : 0f;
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
            AOEHit hb = new AOEHit()
            {
                ActionUser = ActionUser,
                Damage = Damage(),
                Weapon = Weapon,
                IsDeft = false,
            };

            List<Vector2Int> affecting = BattleField.Instance.GetAreaOfEffect(1);
            foreach (Vector2Int boardSpace in affecting)
            {
                hb.AddSpace(boardSpace + ActionUser.ghost.BoardPosition);
            }
            
            _bits.Add(hb);
        }

        internal SlimeSlam(IWeapon weapon, SlimeSlamSkill skill)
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
                ActionUser.CharAnimator.PlayAnim(skillObj.animClip);
                ActionUser.FaceTransform(Target.ObjectTransform);

                yield return new WaitForSeconds(1.1f);

                skillObj.slamParticles.Play();
                skillObj.slamParticles.transform.position = BattleField.Instance.BoardToWorldSpace(ActionUser.BoardPosition) + Vector3.up * 0.2f;

                string info;
                AOEHit hb = (AOEHit) Bits.ElementAt(0);
                foreach (Vector2Int s in hb.TargetSpaces)
                {
                    hb.HitOn(s, out info);
                }

                yield return new WaitForSeconds(0.2f);
            }
        }

        public void TargetTargetable(ITargetable target)
        {
            Target = target;
            CreateBits();
        }

        public override SimpleAction Copy()
        {
            SlimeSlam copy = new SlimeSlam(Weapon, skillObj);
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


