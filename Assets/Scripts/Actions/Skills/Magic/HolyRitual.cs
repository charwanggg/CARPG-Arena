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
    [SerializeField] public AnimationClip animClip;
    [SerializeField] public VFXWrapper vfx;
    [SerializeField] public GameObject SkillToken;
    [SerializeField] public CylinderAuraVFX buffVFX;
    public string SkillName => "Holy Ritual";
    void Awake()
    {

    }
    public SimpleAction GetSkillAction(IWeapon Weapon)
    {
        return new HolyRitual(Weapon, SkillToken, this);
    }

    private class HolyRitual : WeaponAction, SingleTarget
    {
        private HolyRitualSkill skillObj;
        public override string ActionName => skillObj.SkillName;
        public override GameObject Token => skillObj.SkillToken;
        public override ResourceCost BaseCost => new ResourceCost(ac: 4, stm: 30);
        public override bool IsAttack => false;
        public override int TargetRange => Weapon.Range;
        public override Actor ActionUser { get; }
        public ITargetable Target { get; private set; }
        public TargetType TargetType => global::TargetType.AllyAndSelf;
        private List<IActionBit> _bits;
        public override string Description
        {
            get
            {
                StringBuilder desc = new StringBuilder();
                desc.AppendLine("Target yourself or an ally. Increase their damage by 50%, their Movement Speed by 50%, and their damage negation by 25%, lasting 2 rounds.");
                return desc.ToString();
            }
        }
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
            ActionUser = wObj.Owner;
            Weapon = wObj;
            Owner = wObj.Owner;
            skillObj = skObj;
        }

        public override IEnumerator ResolveCoroutine
        {
            get
            {
                ActionUser.CharAnimator.PlayAnim(skillObj.animClip);
               
                yield return new WaitForSeconds(0.75f);
                skillObj.vfx.Play();
                skillObj.vfx.transform.position = Target.ObjectTransform.position;

                if (BattleField.InRange(TargetRange, ActionUser.BoardPosition, Target.BoardPosition))
                {
                    ((Actor) Target).ReceiveBuff(new BattleReadyBuff(0.50f, 0.25f, 0.50f, 2, skillObj.buffVFX));
                }
            }
        }

        public void TargetTargetable(ITargetable t)
        {
            if (t is Actor tc)
            {
                Target = tc;
            }
        }

        public override SimpleAction Copy()
        {
            HolyRitual ret = new HolyRitual(Weapon, Token, skillObj);
            ret.TargetTargetable(Target);
            return ret;
        }
        public override bool isInputComplete => (Target != null);
public override IInputHandler GetInputHandler()
        {
            return new SingleTargetInput(this);
        }
    }
    private class BattleReadyBuff : Buff
    {
        public override bool IsUnique => true;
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
        private Actor buffedCharacter;
        private CylinderAuraVFX prefab;
        private CylinderAuraVFX buffVFX;
        public BattleReadyBuff(float damagePercent, float damageNegation, float moveSpeedPercent, int dur, CylinderAuraVFX buffVFXprefab)
        {
            Name = "Holy Ritual";
            DamagePercentModifier = damagePercent;
            DamageNegationModifier = damageNegation;
            MoveSpeedPercentModifier = moveSpeedPercent;
            duration = dur;
            roundsRemaining = dur;
            prefab = buffVFXprefab;
        }
        public override void OnApply(Actor c)
        {
            buffedCharacter = c;
            buffVFX = Instantiate(prefab);

            buffVFX.transform.SetParent(c.CharAnimator.Animator.transform);
            buffVFX.transform.position = c.ObjectTransform.position;
            buffVFX.Play();

            DuelManager.Instance.OnRoundEnd += DurationTickDown;
        }
        public override void OnRemove()
        {
            buffVFX.PlayReverse(true);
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


