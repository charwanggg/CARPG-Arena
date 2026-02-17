using System.Collections;
using System.Collections.Generic;
using System.Text;
using Unity.VisualScripting.Antlr3.Runtime;
using UnityEngine;
using UnityEngine.VFX;

public class HydrabaneSkill : MonoBehaviour, ISkillObj
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    [SerializeField] public AnimationClip animClip;
    [SerializeField] public VisualEffect SlashVFX;
    [SerializeField] public VisualEffect HitVFX;
    [SerializeField] public GameObject SkillToken;
    public string SkillName => "Hydrabane";
    void Awake()
    {
        //SlashVFX.enabled = false;
        //HitVFX.enabled = false;
    }
    public IAction GetSkillAction(IWeapon weaponObj)
    {
        return new Hydrabane(weaponObj, SkillToken, this);
    }

    private class Hydrabane : IAction, SingleTarget
    {
        private HydrabaneSkill skillObj;
        public string Name => skillObj.SkillName;
        public GameObject Token => skillObj.SkillToken;
        public int ActionCost => weaponObj.WeaponInfo.baActionCount;
        public int STMCost => 20;
        public int TargetRange => weaponObj.WeaponInfo.Range;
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
        private float damage => weaponObj.AD * 0.5f;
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
            _bits.Add(BuildHit(damage));
        }

        private SingleTargetHit BuildHit(float hitDamage)
        {
            return new SingleTargetHit()
            {
                Actor = this.Actor,
                Damage = hitDamage,
                Range = new Vector2Int(TargetRange, TargetRange),
                Target = Target,
                TrueStrike = 0.5f
            };
        }
        internal Hydrabane(IWeapon wObj, GameObject t, HydrabaneSkill skObj)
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
                
                yield return new WaitForSeconds(1f);

                skillObj.SlashVFX.enabled = true;
                skillObj.SlashVFX.Play();
                skillObj.SlashVFX.transform.position = Actor.ObjectTransform.position + new Vector3(0, 1.4f, 0);

                string info;
                IActionBit bit = Bits[0];
                bit.Resolve(out info);
                if (info == "hit")
                {
                    ApplyHealingPrevention();
                    PlayHitVfx(((SingleTargetHit)bit).Target.ObjectTransform.position);
                }

                yield return new WaitForSeconds(0.1f);

                float secondHitDamage = damage + GetBonusMaxHealthDamage();
                SingleTargetHit secondHit = BuildHit(secondHitDamage);
                secondHit.Resolve(out info);
                if (info == "hit")
                {
                    PlayHitVfx(secondHit.Target.ObjectTransform.position);
                }

                yield return new WaitForSeconds(1f);
                skillObj.SlashVFX.Stop();
                skillObj.HitVFX.Stop();
            }
        }

        private void ApplyHealingPrevention()
        {
            if (Target is ICharacter c && c.TeamID != Actor.TeamID)
            {
                c.ReceiveBuff(new HealingPrevention(1));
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

        private void PlayHitVfx(Vector3 targetPos)
        {
            skillObj.HitVFX.enabled = true;
            skillObj.HitVFX.Play();
            skillObj.HitVFX.transform.position = targetPos + new Vector3(0, 1.4f, 0);
        }

        public void TargetCharacter(ITargetable target)
        {
            Target = target;
            CreateBits();
        }
        
        public IAction Copy()
        {
            Hydrabane ret = new Hydrabane(weaponObj, Token, skillObj);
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

    private class HealingPrevention : IBuff
    {
        public GameObject Icon { get; }
        public bool IsBuff => false;
        private int roundsRemaining;
        private ICharacter afflictedCharacter;

        public HealingPrevention(int duration)
        {
            roundsRemaining = duration;
        }

        public bool isType(BuffType t)
        {
            return t == BuffType.HealingModifier;
        }

        public float getModifierOfType(BuffType t)
        {
            if (t == BuffType.HealingModifier)
            {
                return -10f;
            }
            return 0f;
        }

        public void OnApply(ICharacter c)
        {
            afflictedCharacter = c;
            DuelManager.Instance.OnRoundEnd += DurationTickDown;
        }

        public void OnTrigger()
        {
        }

        public void Remove()
        {
            DuelManager.Instance.OnRoundEnd -= DurationTickDown;
            afflictedCharacter.RemoveBuff(this);
        }

        private void DurationTickDown()
        {
            roundsRemaining--;
            if (roundsRemaining <= 0)
            {
                Remove();
            }
        }
    }
}