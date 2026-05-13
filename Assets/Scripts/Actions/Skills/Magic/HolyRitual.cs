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
    public string SkillName => "Battle Ready";
    void Awake()
    {

    }
    public IAction GetSkillAction(IWeapon weaponObj)
    {
        return new HolyRitual(weaponObj, SkillToken, this);
    }

    private class HolyRitual : IAction, SingleTarget
    {
        private HolyRitualSkill skillObj;
        public string Name => skillObj.SkillName;
        public GameObject Token => skillObj.SkillToken;
        public int ActionCost => 4;
        public int STMCost => 30;
        public int TargetRange => weaponObj.Range;
        public bool IsAttack => false;
        public string Description
        {
            get
            {
                StringBuilder desc = new StringBuilder();
                desc.AppendLine("Target yourself or an ally. Increase their damage by 50%, their Movement Speed by 50%, and their damage negation by 25%, lasting 2 rounds.");
                return desc.ToString();
            }
        }
        private IWeapon weaponObj;
        public ICharacter Actor { get; private set; }
        public ITargetable Target { get; private set; }
        private List<IActionBit> _bits;
        public List<IActionBit> Bits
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

        public IEnumerator ResolveCoroutine
        {
            get
            {
                Actor.ConsumeSTM(STMCost);
                Actor.CharAnimator.PlayAnim(CharacterAnimator.PickClip(skillObj.animData, weaponObj));
               
                yield return new WaitForSeconds(2.0f);
                skillObj.vfx.Play();
                skillObj.vfx.transform.position = Target.ObjectTransform.position + new Vector3(0, 0.6f, 0);

                if (BattleField.InRange(TargetRange, Actor.BoardPosition, Target.BoardPosition))
                {
                    ((ICharacter) Target).ReceiveBuff(new BattleReadyBuff(0.50f, 0.25f, 0.50f, 2));
                }
            }
        }

        public void TargetTargetable(ITargetable t)
        {
            if (t is ICharacter tc)
            {
                Target = tc;
            }
        }

        public IAction Copy()
        {
            HolyRitual ret = new HolyRitual(weaponObj, Token, skillObj);
            ret.TargetTargetable(Target);
            return ret;
        }
        public bool isInputComplete => (Target != null);
        public void InitializeInput(PlayerController pc)
        {
            pc.DefaultInitializeInput(this);
        }

        public IInputHandler GetInputHandler()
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
        private ICharacter buffedCharacter;
        public BattleReadyBuff(float damagePercent, float damageNegation, float moveSpeedPercent, int dur)
        {
            DamagePercentModifier = damagePercent;
            DamageNegationModifier = damageNegation;
            MoveSpeedPercentModifier = moveSpeedPercent;
            duration = dur;
            roundsRemaining = dur;
        }
        public override void OnApply(ICharacter c)
        {
            buffedCharacter = c;
            DuelManager.Instance.OnRoundEnd += DurationTickDown;
        }
        public override void OnRemove()
        {
            DuelManager.Instance.OnRoundEnd -= DurationTickDown;
            buffedCharacter.OnTurnStart -= OnTrigger;
            buffedCharacter.RemoveBuff(this);
        }
        private void DurationTickDown()
        {
            roundsRemaining--;
            Debug.Log("Battle Ready Round Ticks Down");
            if (roundsRemaining <= 0)
            {
                OnRemove();
                Debug.Log("Battle Ready Removed");
            }
        }
    }
}
