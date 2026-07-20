using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Unity.VisualScripting.Antlr3.Runtime;
using UnityEngine;
using UnityEngine.VFX;

public class GashingSteelSkill : MonoBehaviour, ISkillObj
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    [SerializeField] public AnimationData animData;
    [SerializeField] public VisualEffect SlashVFX;
    [SerializeField] public GameObject SkillToken;
    public string SkillName => "Gashing Steel";
    public float stacks { get; private set; }
    void Awake()
    {
    }
    public SimpleAction GetSkillAction(IWeapon Weapon)
    {
        return new GashingSteel(Weapon, SkillToken, this);
    }

    private class GashingSteel : WeaponAction, SingleTarget
    {
        private GashingSteelSkill skillObj;
        public override string Name => skillObj.SkillName;
        public override GameObject Token => skillObj.SkillToken;
        public override int ActionCost => 3;
        public override int STMCost => 20;
        public override bool IsAttack => true;
        public override int TargetRange => Weapon.Range;
        private float damage => Weapon.ATK * 1.5f;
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
        internal GashingSteel(IWeapon wObj, GameObject t, GashingSteelSkill skObj)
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
                ActionUser.FaceTransform(Target.ObjectTransform);
                yield return new WaitForSeconds(1.0f);
                skillObj.SlashVFX.enabled = true;
                skillObj.SlashVFX.Play();
                skillObj.SlashVFX.transform.position = ActionUser.ObjectTransform.position + new Vector3(0, 1.4f, 0);
                
                string info = "";
                IActionBit bit = Bits.ElementAt(0);
                bit.Resolve(out info);
                if (info == "hit")
                {
                    Bleed b = new Bleed(0.05f, 2);
                    if (Target is Actor c)
                    {
                        c.ReceiveBuff(b);
                    }
                    Weapon.TriggerHitVFX(Target.ObjectTransform.position + new Vector3(0, 1.4f, 0));
                    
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
            GashingSteel ret = new GashingSteel(Weapon, Token, skillObj);
            ret.TargetTargetable(Target);
            return ret;
        }
        public override bool isInputComplete => (Target != null);
        public override IInputHandler GetInputHandler()
        {
            return new SingleTargetInput(this);
        }
}
    private class Bleed : Buff, EventOnActor
    {
        public GameObject Icon { get; }
        public override bool isType(BuffType t)
        {
            return false;
        }
        public override float getModifierOfType(BuffType t)
        {
            return 0f;
        }
        public override bool IsBuff => false;
        private int roundsRemaining;
        private float maxHPdamage;
        private int duration;
        public Actor ActionUser {get; private set; }

        Action durationHandler;
        Action triggerHandler;
        public Bleed(float d, int dur)
        {
            Name = "Bleed";
            maxHPdamage = d;
            duration = dur;
            roundsRemaining = duration;
        }
        public override void OnApply(Actor c)
        {
            AfflictedCharacter = c;
            ActionUser = c;

            durationHandler = () =>
            {
                roundsRemaining--;
                if (roundsRemaining <= 0)
                {
                    AfflictedCharacter.RemoveBuff(this);
                }
            };

            triggerHandler = () =>
            {
                DuelManager.Instance.AddTurnStartResolvable(this);
            };

            AfflictedCharacter.OnTurnStart += triggerHandler;
            DuelManager.Instance.OnRoundEnd += durationHandler;
        }
        public override void OnRemove()
        {
            DuelManager.Instance.OnRoundEnd -= durationHandler;
            AfflictedCharacter.OnTurnStart -= triggerHandler;
        }
        public IEnumerator ResolveCoroutine
        {
            get
            {
                yield return new WaitForSeconds(0.5f);
                Debug.Log("Triggered Bleed");
                AfflictedCharacter.TakeFinalDamage((int)(maxHPdamage * AfflictedCharacter.MaxHP));
                yield return new WaitForSeconds(1f);
            }
        }

        
    }
}


