using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Unity.VisualScripting.Antlr3.Runtime;
using UnityEngine;
using UnityEngine.VFX;

public class DollsPinSkill : MonoBehaviour, ISkillObj
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    [SerializeField] public AnimationData animData;
    [SerializeField] public VisualEffect SlashVFX;
    [SerializeField] public GameObject SkillToken;
    public string SkillName => "Shot Volley";
    void Awake()
    {

    }
    public SimpleAction GetSkillAction(IWeapon Weapon)
    {
        return new DollsPin(Weapon, SkillToken, this);
    }

    private class DollsPin : WeaponAction, SingleTarget
    {
        private DollsPinSkill skillObj;
        public override string Name => skillObj.SkillName;
        public override GameObject Token => skillObj.SkillToken;
        public override int ActionCost => 3;
        public override int STMCost => 15;
        public override bool IsAttack => true;
        public override int TargetRange => Weapon.Range;
        public WeaponData WeaponData => Weapon.WeaponInfo;
        private float damage => Weapon.AD * 1.25f;
        public override Actor ActionUser { get; }
        public ITargetable Target { get; private set; }
        private List<IActionBit> _bits;
        public override string Description
        {
            get
            {
                StringBuilder desc = new StringBuilder();
                desc.AppendLine("");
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
                Weapon = Weapon,
                Damage = damage,
                Range = TargetRange,
                Target = Target
            };
            _bits.Add(hb);
            
        }
        internal DollsPin(IWeapon wObj, GameObject t, DollsPinSkill skObj)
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
                ActionUser.ConsumeSTM(STMCost);
                ActionUser.CharAnimator.PlayAnim(CharacterAnimator.PickClip(skillObj.animData, Weapon));
                
                yield return new WaitForSeconds(0.25f);

                foreach (IActionBit bit in Bits)
                {
                    string info;
                    bit.Resolve(out info);
                    if (info == "hit")
                    {
                        Weapon.TriggerHitVFX(Target.ObjectTransform.position + new Vector3(0, 1.4f, 0));
                        // Apply the immobilize debuff if the target is a character
                        if (Target is Actor character)
                        {
                            character.ReceiveBuff(new RoundImmobilize(1));
                        }
                    }
                    yield return new WaitForSeconds(0.25f);
                }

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
            DollsPin ret = new DollsPin(Weapon, Token, skillObj);
            ret.TargetTargetable(Target);
            return ret;
        }
        public override bool isInputComplete => (Target != null);
        public override IInputHandler GetInputHandler()
        {
            return new SingleTargetInput(this);
        }
}

    private class RoundImmobilize : Buff
    {
        public GameObject Icon { get; }
        public override bool isType(BuffType t)
        {
            return t == BuffType.Immobilize;
        }
        public override float getModifierOfType(BuffType t)
        {
            return 0f;
        }
        public override bool IsBuff => false;
        private int roundsRemaining;
        private Actor appliedChar;
        public RoundImmobilize(int roundDur)
        {
            Name = "Immobilize";
            roundsRemaining = 1;
        }
        public override void OnApply(Actor c)
        {
            appliedChar = c;
            DuelManager.Instance.OnRoundEnd += DurationTickDown;
        }
        public override void OnRemove()
        {
            DuelManager.Instance.OnRoundEnd -= DurationTickDown;
            appliedChar.RemoveBuff(this);
        }

        public override void OnTrigger()
        {
            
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


