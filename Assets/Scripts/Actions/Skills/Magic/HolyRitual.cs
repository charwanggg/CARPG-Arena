using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Unity.VisualScripting;
using Unity.VisualScripting.Antlr3.Runtime;
using UnityEngine;
using UnityEngine.VFX;

public class HolyRitualSkill : MonoBehaviour, ISkillObj
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    [SerializeField] public AnimationData animData;
    [SerializeField] public VFXWrapper vfx;
    [SerializeField] public GameObject SkillToken;
    public string SkillName => "Holy Ritual";
    void Awake()
    {

    }
    public SimpleAction GetSkillAction(IWeapon weaponObj)
    {
        return new HolyRitual(weaponObj, SkillToken, this);
    }

    private class HolyRitual : SimpleAction, SingleTarget
    {
        private HolyRitualSkill skillObj;
        public override string Name => skillObj.SkillName;
        public override GameObject Token => skillObj.SkillToken;
        public override int ActionCost => 4;
        public override int STMCost => 30;
        public override int TargetRange => weaponObj.Range;
        public override bool IsAttack => false;
        public override string Description
        {
            get
            {
                StringBuilder desc = new StringBuilder();
                desc.AppendLine("Target yourself or an ally. Increase their damage by 50%, their Movement Speed by 50%, and their damage negation by 25%, lasting 2 rounds.");
                return desc.ToString();
            }
        }
        private IWeapon weaponObj;
        public override IActor Actor { get; }
        public ITargetable Target { get; private set; }
        private List<IActionBit> _bits;
        public override List<IActionBit> Bits
        {
            get
            {
                _bits = new List<IActionBit>();
                return _bits;
            }
        }
        internal HolyRitual(IWeapon wObj, GameObject t, HolyRitualSkill skObj)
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
               
                yield return new WaitForSeconds(2.0f);
                skillObj.vfx.Play();
                skillObj.vfx.transform.position = Target.ObjectTransform.position;

                if (BattleField.InRange(TargetRange, Actor.BoardPosition, Target.BoardPosition))
                {
                    ((IActor) Target).ReceiveBuff(new BattleReadyBuff(0.50f, 0.25f, 0.50f, 2));
                }
            }
        }

        public void TargetTargetable(ITargetable t)
        {
            if (t is IActor tc)
            {
                Target = tc;
            }
        }

        public override SimpleAction Copy()
        {
            HolyRitual ret = new HolyRitual(weaponObj, Token, skillObj);
            ret.TargetTargetable(Target);
            return ret;
        }
        public override bool isInputComplete => (Target != null);
        public override void InitializeInput(PlayerController pc)
        {
            pc.DefaultInitializeInput(this);
        }

        public override IInputHandler GetInputHandler()
        {
            SingleTargetInput sti = new SingleTargetInput(this);
            sti.SetTargetType(2);
            return sti;
        }
    }
    private class BattleReadyBuff : Buff
    {
        public float DamagePercentModifier { get; private set; }    
        public float DamageNegationModifier { get; private set; }   
        public float MoveSpeedPercentModifier { get; private set; }
        public GameObject Icon { get; }
        public override bool isType(BuffType t)
        {
            return t == BuffType.DamageBonus || t == BuffType.DamageNegation || t == BuffType.MoveSpeedPercent;
        }

        public override float getModifierOfType(BuffType t)
        {
            return t switch
            {
                BuffType.DamageBonus => DamagePercentModifier,
                BuffType.DamageNegation => DamageNegationModifier,
                BuffType.MoveSpeedPercent => MoveSpeedPercentModifier,
                _ => 0f,
            };
        }
        public override bool IsBuff => true;
        private int roundsRemaining;
        private int duration = 2; //Rounds
        private IActor buffedCharacter;
        public BattleReadyBuff(float damagePercent, float damageNegation, float moveSpeedPercent, int dur)
        {
            DamagePercentModifier = damagePercent;
            DamageNegationModifier = damageNegation;
            MoveSpeedPercentModifier = moveSpeedPercent;
            duration = dur;
            roundsRemaining = dur;
        }
        public override void OnApply(IActor c)
        {
            buffedCharacter = c;
            DuelManager.Instance.OnRoundEnd += DurationTickDown;
        }
        public override void OnRemove()
        {
            DuelManager.Instance.OnRoundEnd -= DurationTickDown;
            buffedCharacter.OnTurnStart -= OnTrigger;
        }
        private void DurationTickDown()
        {
            roundsRemaining--;
            Debug.Log("Battle Ready Round Ticks Down");
            if (roundsRemaining <= 0)
            {
                buffedCharacter.RemoveBuff(this);
            }
        }
    }
}

