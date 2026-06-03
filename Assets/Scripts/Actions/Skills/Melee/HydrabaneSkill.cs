using System.Collections;
using System.Collections.Generic;
using System.Text;
using Unity.VisualScripting.Antlr3.Runtime;
using UnityEngine;
using UnityEngine.VFX;


public class HydrabaneSkill : MonoBehaviour, ISkillObj
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    [SerializeField] public AnimationData animData1;
    [SerializeField] public AnimationData animData2;
    [SerializeField] public VisualEffect AntiHealSlash;
    [SerializeField] public VisualEffect MaxHPSlashVFX;
    [SerializeField] public GameObject SkillToken;
    [SerializeField] public AnimationCurve blendCurve;
    public string SkillName => "Hydrabane";
    public SimpleAction GetSkillAction(IWeapon weaponObj)
    {
        return new Hydrabane(weaponObj, this);
    }

    private class Hydrabane : SimpleAction, SingleTarget
    {
        private HydrabaneSkill skillObj;
        public override string Name => skillObj.SkillName;
        public override GameObject Token => skillObj.SkillToken;
        public override int ActionCost => 2;
        public override int STMCost => 20;
        public override int TargetRange => weaponObj.Range;
        public override bool IsAttack => true;
        public override string Description
        {
            get
            {
                StringBuilder desc = new StringBuilder();
                desc.AppendLine("");
                return desc.ToString();
            }
        }
        private float damage => weaponObj.ATK * 0.5f;
        private float bonusMaxHpPercent => 0.10f;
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
            IHitBit firstHit = new SingleTargetHit()
            {
                Actor = this.Actor,
                Damage = damage,
                Range = TargetRange,
                Target = Target,
            };

            IHitBit secondHit = new SingleTargetHit()
            {
                Actor = this.Actor,
                Damage = damage,
                Range = TargetRange,
                Target = Target,
            };
            _bits.Add(firstHit);
            _bits.Add(secondHit);
        }
        internal Hydrabane(IWeapon wObj, HydrabaneSkill skObj)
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
                Actor.CharAnimator.PlayAnim(CharacterAnimator.PickClip(skillObj.animData1, weaponObj));
                Actor.FaceTransform(Target.ObjectTransform);
                Debug.Log(Target + " " + Target.ObjectTransform.position);
                yield return new WaitForSeconds(0.7f);
                Actor.CharAnimator.PlayAnim(CharacterAnimator.PickClip(skillObj.animData2, weaponObj), 1f, skillObj.blendCurve);
                yield return new WaitForSeconds(0.3f);

                skillObj.AntiHealSlash.Play();
                skillObj.AntiHealSlash.transform.position = Actor.ObjectTransform.position + new Vector3(0, 1.4f, 0);

                string info;
                SingleTargetHit firstHit = (SingleTargetHit) Bits[0];
                Vector3 targetPos = firstHit.Target.ObjectTransform.position;
                firstHit.Resolve(out info);
                
                if (info == "hit")
                {
                    if (Target is IActor c && c.TeamID != Actor.TeamID)
                    {
                        c.ReceiveBuff(new HealingPrevention(1));
                    }
                    weaponObj.TriggerHitVFX(Target.ObjectTransform.position + new Vector3(0, 1.4f, 0));
                }

                // yield return new WaitForSeconds(0.0f);

                yield return new WaitForSeconds(0.7f);

                skillObj.MaxHPSlashVFX.Play();
                skillObj.MaxHPSlashVFX.transform.position = Actor.ObjectTransform.position + new Vector3(0, 1.4f, 0);

                float secondHitDamage = damage + GetBonusMaxHealthDamage();
                SingleTargetHit secondHit = (SingleTargetHit) Bits[1];
                secondHit.Damage = secondHitDamage;

                secondHit.Resolve(out info);
                if (info == "hit")
                {
                    weaponObj.TriggerHitVFX(Target.ObjectTransform.position + new Vector3(0, 1.4f, 0));
                }
            }
        }

        private float GetBonusMaxHealthDamage()
        {
            if (Target is IActor c && c.TeamID != Actor.TeamID)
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
            Hydrabane ret = new Hydrabane(weaponObj, skillObj);
            ret.TargetTargetable(Target);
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

    private class HealingPrevention : Buff
    {
        public GameObject Icon { get; }
        public override bool IsBuff => false;
        private int roundsRemaining;
        private IActor afflictedCharacter;

        public HealingPrevention(int duration)
        {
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

        public override void OnApply(IActor c)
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

