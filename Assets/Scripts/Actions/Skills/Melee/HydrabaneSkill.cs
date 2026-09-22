using System.Collections;
using System.Collections.Generic;
using System.Text;
using Unity.VisualScripting.Antlr3.Runtime;
using UnityEngine;
using UnityEngine.VFX;


public class HydrabaneSkill : MonoBehaviour, ISkillObj
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    [SerializeField] public AnimationClip animClip1;
    [SerializeField] public AnimationClip animClip2;
    [SerializeField] public VisualEffect AntiHealSlash;
    [SerializeField] public VisualEffect MaxHPSlashVFX;
    [SerializeField] private SkillData skillData;
    [SerializeField] public AnimationCurve blendCurve;
    public string SkillName => skillData.DisplayName;
    public SimpleAction GetSkillAction(IWeapon Weapon)
    {
        return new Hydrabane(Weapon, this);
    }

    private class Hydrabane : WeaponAction, SingleTarget, IDamaging
    {
        private HydrabaneSkill skillObj;
        public override string ActionName => skillObj.SkillName;
        public override GameObject Token => GeneralInfoManager.Instance.MakeSkillToken(skillObj.skillData.Icon);
        public override ResourceCost BaseCost => new ResourceCost(ac: 2, stm: 20);
        public override bool IsAttack => true;
        public override int TargetRange => Weapon.Range;
        private float bonusMaxHpPercent => 0.1f;
        public float Damage(int ind = 0)
        {
            return ind switch
            {
                0 => Weapon.ATK * 0.5f,
                1 => Weapon.ATK * 0.5f + GetBonusMaxHealthDamage(),
                _ => 0f,
            };
        }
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
            IHitBit firstHit = new SingleTargetHit()
            {
                ActionUser = this.ActionUser,
                Weapon = Weapon,
                Damage = Damage(),
                Range = TargetRange,
                Target = Target,
            };

            IHitBit secondHit = new SingleTargetHit()
            {
                ActionUser = this.ActionUser,
                Weapon = Weapon,
                Damage = Damage(),
                Range = TargetRange,
                Target = Target,
            };
            _bits.Add(firstHit);
            _bits.Add(secondHit);
        }
        internal Hydrabane(IWeapon wObj, HydrabaneSkill skObj)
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
                ActionUser.CharAnimator.PlayAnim(skillObj.animClip1);
                ActionUser.FaceTransform(Target.ObjectTransform);

                //yield return new WaitForSeconds(0.5f);
                // ActionUser.CharAnimator.PlayAnim(
                //     skillObj.animClip2,
                //     1f,
                //     skillObj.blendCurve
                // );
                yield return new WaitForSeconds(0.5f);

                skillObj.AntiHealSlash.Play();
                skillObj.AntiHealSlash.transform.position = ActionUser.ObjectTransform.position + new Vector3(0, 1.4f, 0);

                string info;
                SingleTargetHit firstHit = (SingleTargetHit) Bits[0];
                firstHit.Resolve(out info);
                
                if (info == "hit")
                {
                    if (Target is Actor c && c.TeamID != ActionUser.TeamID)
                    {
                        c.ReceiveBuff(new HealingPrevention(1));
                    }
                    Weapon.TriggerHitVFX(Target.GetModelCenter());
                }

                yield return new WaitForSeconds(0.3f);

                skillObj.MaxHPSlashVFX.Play();
                skillObj.MaxHPSlashVFX.transform.position = ActionUser.ObjectTransform.position + new Vector3(0, 1.4f, 0);

                SingleTargetHit secondHit = (SingleTargetHit) Bits[1];
                secondHit.Damage = Damage(1);

                secondHit.Resolve(out info);
                if (info == "hit")
                {
                    Weapon.TriggerHitVFX(Target.GetModelCenter());
                }

                yield return new WaitForSeconds(0.2f);
            }
        }

        private float GetBonusMaxHealthDamage()
        {
            if (Target is Actor c && c.TeamID != ActionUser.TeamID)
            {
                return Mathf.Max(0f, c.MaxHP * bonusMaxHpPercent);
            }
            return 0f;
        }

        public void TargetTargetable(ITargetable target)
        {
            Target = target;
            CreateBits();
        }
        
        public override SimpleAction Copy()
        {
            Hydrabane ret = new Hydrabane(Weapon, skillObj);
            ret.TargetTargetable(Target);
            return ret;
        }
        public override bool isInputComplete => (Target != null);
        public override IInputHandler GetInputHandler()
        {
            return new SingleTargetInput(this);
        }
}

    private class HealingPrevention : Buff
    {
        public GameObject Icon { get; }
        public override bool IsBuff => false;
        private int roundsRemaining;
        private Actor afflictedCharacter;

        public HealingPrevention(int duration)
        {
            Name = "Antiheal";
            roundsRemaining = duration;
        }

        public override bool isType(BuffType t)
        {
            return t == BuffType.HealingModifier;
        }

        public override float getModifierOfType(BuffType t)
        {
            if (t == BuffType.HealingModifier)
            {
                return -10f;
            }
            return 0f;
        }

        public override void OnApply(Actor c)
        {
            afflictedCharacter = c;
            DuelManager.Instance.OnRoundEnd += DurationTickDown;
        }

        public override void OnTrigger()
        {
        }

        public override void OnRemove()
        {
            DuelManager.Instance.OnRoundEnd -= DurationTickDown;
        }

        private void DurationTickDown()
        {
            roundsRemaining--;
            if (roundsRemaining <= 0)
            {
                OnRemove();
            }
        }
    }
}


