using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.VFX;

public class StunningStrikeSkill : MonoBehaviour, ISkillObj
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    [SerializeField] public AnimationData animData;
    [SerializeField] public VisualEffect SlashVFX;
    [SerializeField] public GameObject SkillToken;
    public string SkillName => "Stunning Strike";
    public SimpleAction GetSkillAction(IWeapon weaponObj)
    {
        return new StunningStrike(weaponObj, SkillToken, this);
    }

    private class StunningStrike : SimpleAction, EndsTurn
    {
        private StunningStrikeSkill skillObj;
        public override string Name => skillObj.SkillName;
        public override GameObject Token => skillObj.SkillToken;
        public override int ActionCost => 1;
        public override int STMCost => 20;
        public override int TargetRange => 0;
        public override bool IsAttack => false;
        public override string Description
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
        public override IActor Actor { get; }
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
        }
        internal StunningStrike(IWeapon wObj, GameObject t, StunningStrikeSkill skObj)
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
                Actor.CharAnimator.PlayAnim(CharacterAnimator.PickClip(skillObj.animData, weaponObj));

                yield return new WaitForSeconds(0.25f);
                StunningStrikeBuff b = new StunningStrikeBuff(3);
                Actor.ReceiveBuff(b);

                // yield return new WaitForSeconds(1f);
                // skillObj.SlashVFX.Stop();
                // skillObj.HitVFX.Stop();
            }
        }

        public override SimpleAction Copy()
        {
            StunningStrike ret = new StunningStrike(weaponObj, Token, skillObj);
            return ret;
        }
        public override bool isInputComplete => true;
        public override IInputHandler GetInputHandler()
        {
            return new ConfirmInput(this);
        }
        public override void InitializeInput(PlayerController pc)
        {
            pc.DefaultInitializeInput(this);
        }
    }

    private class StunningStrikeBuff : Buff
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
        public override bool IsBuff => true;
        private int stunAmount;
        private IActor buffedCharacter;
        private System.Action<ITargetable> OnTriggerEffect;
        public StunningStrikeBuff(int stunA)
        {
            stunAmount = stunA;
        }

        public override void OnApply(IActor c)
        {
            buffedCharacter = c;
            OnTriggerEffect = (t) => 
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
                buffedCharacter.RemoveBuff(this);
            }
        }
    }
}

