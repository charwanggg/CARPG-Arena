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
    public IAction GetSkillAction(IWeapon weaponObj)
    {
        return new DollsPin(weaponObj, SkillToken, this);
    }

    private class DollsPin : IAction, SingleTarget
    {
        private DollsPinSkill skillObj;
        public string Name => skillObj.SkillName;
        public GameObject Token => skillObj.SkillToken;
        public int ActionCost => 3;
        public int STMCost => 15;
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
        private IWeapon weaponObj;
        public WeaponData WeaponData => weaponObj.WeaponInfo;
        private float damage => weaponObj.AD * 1.25f;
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
            IHitBit hb = new SingleTargetHit()
            {
                Actor = Actor,
                Damage = damage,
                Range = new Vector2Int(TargetRange, TargetRange),
                Target = Target
            };
            _bits.Add(hb);
            
        }
        internal DollsPin(IWeapon wObj, GameObject t, DollsPinSkill skObj)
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
                Actor.CharAnimator.PlayAnim(CharacterAnimator.PickClip(skillObj.animData, weaponObj));
                
                yield return new WaitForSeconds(0.25f);

                foreach (IActionBit bit in Bits)
                {
                    string info;
                    bit.Resolve(out info);
                    if (info == "hit")
                    {
                        weaponObj.TriggerHitVFX(Target.ObjectTransform.position + new Vector3(0, 1.4f, 0));
                        // Apply the immobilize debuff if the target is a character
                        if (Target is ICharacter character)
                        {
                            character.ReceiveBuff(new ActionImmobilize());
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
        
        public IAction Copy()
        {
            DollsPin ret = new DollsPin(weaponObj, Token, skillObj);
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

    private class ActionImmobilize : Buff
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
        private ICharacter appliedChar;
        public ActionImmobilize()
        {
            roundsRemaining = 1;
        }
        public override void OnApply(ICharacter c)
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