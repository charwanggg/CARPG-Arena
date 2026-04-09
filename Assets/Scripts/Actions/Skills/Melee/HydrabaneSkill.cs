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
    public IAction GetSkillAction(IWeapon weaponObj)
    {
        return new Hydrabane(weaponObj, this);
    }

    private class Hydrabane : IAction, SingleTarget
    {
        private HydrabaneSkill skillObj;
        public string Name => skillObj.SkillName;
        public GameObject Token => skillObj.SkillToken;
        public int ActionCost => 2;
        public int STMCost => 20;
        public int TargetRange => weaponObj.Range;
        public bool IsAttack => true;
        public string Description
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
            IHitBit firstHit = new SingleTargetHit()
            {
                Actor = this.Actor,
                Damage = damage,
                Range = new Vector2Int(TargetRange, TargetRange),
                Target = Target,
            };

            IHitBit secondHit = new SingleTargetHit()
            {
                Actor = this.Actor,
                Damage = damage,
                Range = new Vector2Int(TargetRange, TargetRange),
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

        public IEnumerator ResolveCoroutine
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
                    if (Target is ICharacter c && c.TeamID != Actor.TeamID)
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
            if (Target is ICharacter c && c.TeamID != Actor.TeamID)
            {
                return Mathf.Max(0f, c.MaxHealth * bonusMaxHpPercent);
            }
            return 0f;
        }

        public void TargetTargetable(ITargetable target)
        {
            Target = target;
            CreateBits();
        }
        
        public IAction Copy()
        {
            Hydrabane ret = new Hydrabane(weaponObj, skillObj);
            ret.TargetTargetable(Target);
            return ret;
        }
        public bool isInputComplete => (Target != null);
        public IInputHandler GetInputHandler()
        {
            return new SingleTargetInput(this);
        }
        public void HandleInput(PlayerController pc)
        {
            pc.HandleSingleTarget(this);
        }
        public void InitializeInput(PlayerController pc)
        {
            pc.DefaultInitializeInput(this);
        }
    }

    private class HealingPrevention : Buff
    {
        public GameObject Icon { get; }
        public override bool IsBuff => false;
        private int roundsRemaining;
        private ICharacter afflictedCharacter;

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

        public override void OnApply(ICharacter c)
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