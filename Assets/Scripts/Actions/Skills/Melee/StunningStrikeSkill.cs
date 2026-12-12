using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.VFX;

public class StunningStrikeSkill : MonoBehaviour, ISkillObj
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    [SerializeField] public AnimationClip animClip;
    [SerializeField] public VisualEffect SlashVFX;
    [SerializeField] public GameObject SkillToken;
    public string SkillName => "Stunning Strike";
    public SimpleAction GetSkillAction(IWeapon Weapon)
    {
        return new StunningStrike(Weapon, SkillToken, this);
    }

    private class StunningStrike : BuffSkillAction<StunningStrikeBuff>, EndsTurn
    {
        public override IChoiceCodec ChoiceCodec => NoChoiceCodec.Instance;
        private StunningStrikeSkill skillObj;
        public override string ActionName => skillObj.SkillName;
        public override GameObject Token => skillObj.SkillToken;
        public override ResourceCost BaseCost => new ResourceCost(ac: 1, stm: 20);
        public override bool IsAttack => false;
        public override int TargetRange => 0;
        public WeaponData WeaponData => Weapon.WeaponInfo;
        public override Actor ActionUser { get; }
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
        }
        internal StunningStrike(IWeapon wObj, GameObject t, StunningStrikeSkill skObj)
        {
            ActionUser = wObj.Owner;
            Weapon = wObj;
            Owner = wObj.Owner;
            skillObj = skObj;
            SourceSkill = skObj;
        }

        public override IEnumerator ResolveCoroutine
        {
            get
            {
                ActionUser.CharAnimator.PlayAnim(skillObj.animClip);

                yield return new WaitForSeconds(0.25f);
                StunningStrikeBuff b = new StunningStrikeBuff(3);
                ActionUser.ReceiveBuff(b);

                // yield return new WaitForSeconds(1f);
                // skillObj.SlashVFX.Stop();
                // skillObj.HitVFX.Stop();
            }
        }

        public override SimpleAction Copy()
        {
            StunningStrike ret = new StunningStrike(Weapon, Token, skillObj);
            return ret;
        }
        public override bool isInputComplete => true;
        public override IInputHandler GetInputHandler()
        {
            return new ConfirmInput(this);
        }
}

    private class StunningStrikeBuff : Buff
    {
        public override bool IsUnique => true;
        public GameObject Icon { get; }
        public override bool isType(BuffType t)
        {
            return false;
        }
        public override float getModifierOfType(BuffType t)
        {
            return 0f;
        }
        public override bool IsBuff => true;
        private int stunAmount;
        private Actor buffedCharacter;
        private System.Action<IHitBit, ITargetable> OnTriggerEffect;
        public StunningStrikeBuff(int stunA)
        {
            Name = "Stunning Strike";
            stunAmount = stunA;
        }

        public override void OnApply(Actor c)
        {
            buffedCharacter = c;
            OnTriggerEffect = (hit, t) => 
            {
                if (t is Hero targetHero)
                {
                    targetHero.Stun(stunAmount);
                }
                OnRemove();
            };
            c.OnHit += OnTriggerEffect;
        }

        public override void OnTrigger()
        {
            OnRemove();
        }

        public override void OnRemove()
        {
            if (buffedCharacter != null)
            {
                buffedCharacter.OnHit -= OnTriggerEffect;
            }
        }
    }
}


