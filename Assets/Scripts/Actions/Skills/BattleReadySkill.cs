using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Unity.VisualScripting;
using Unity.VisualScripting.Antlr3.Runtime;
using UnityEngine;
using UnityEngine.VFX;

public class BattleReadySkill : MonoBehaviour, ISkillObj
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    [SerializeField] public AnimationClip animClip;
    [SerializeField] public VisualEffect SlashVFX;
    [SerializeField] public VisualEffect HitVFX;
    [SerializeField] public GameObject SkillToken;
    public string SkillName => "Battle Ready";
    void Awake()
    {

    }
    public IAction GetSkillAction(IWeapon weaponObj)
    {
        return new BattleReady(weaponObj, SkillToken, this);
    }

    private class BattleReady : IAction, SingleTarget
    {
        private BattleReadySkill skillObj;
        public string Name => skillObj.SkillName;
        public GameObject Token => skillObj.SkillToken;
        public int STMCost => 30;
        public bool IsAttack => false;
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
        public int ActionCost => 4;
        public ICharacter Actor { get; private set; }
        public ICharacter Target { get; private set; }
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
            HitBit hb = new HitBit()
            {
                Actor = Actor,
                Damage = 0,
                Range = WeaponData.range,
                Target = Target
            };
            _bits.Add(hb);
        }
        internal BattleReady(IWeapon wObj, GameObject t, BattleReadySkill skObj)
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

                yield return new WaitForSeconds(0.25f);

                string info = "";
                IActionBit bit = Bits.ElementAt(0);
                bit.Resolve(out info);
                if (info == "hit")
                {
                    BattleReadyBuff b = new BattleReadyBuff(0.5f, 0.25f, 0.25f, 2);
                    b.OnApply(Target);
                    Actor.HandleOnHit();
                }

                yield return new WaitForSeconds(1f);
            }
        }

        public void TargetCharacter(ICharacter character)
        {
            Target = character;
            CreateBits();
        }

        public IAction Copy()
        {
            BattleReady ret = new BattleReady(weaponObj, Token, skillObj);
            ret.TargetCharacter(Target);
            return ret;
        }
        public bool isInputComplete => (Target != null);
        public void HandleInput(PlayerController pc)
        {
            pc.HandleSingleTarget(this);
        }
    }
    private class BattleReadyBuff : IBuff, ITriggeredEvent
    {

        public float DamagePercentModifier { get; private set; }    
        public float DamageNegationModifier { get; private set; }   
        public float MoveSpeedPercentModifier { get; private set; }
        public GameObject Icon { get; }
        
        public BuffType buffType => BuffType.DamagePercent;

        public bool IsBuff => true;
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
        public void OnApply(ICharacter c)
        {
            buffedCharacter = c;
            c.ReceiveBuff(this);
            c.OnTurnStart += OnTrigger;
            DuelManager.Instance.OnRoundEnd += DurationTickDown;
            Debug.Log("Battle Ready Rounds Remaining: " + roundsRemaining);
        }
        public void Remove()
        {
            DuelManager.Instance.OnRoundEnd -= DurationTickDown;
            buffedCharacter.OnTurnStart -= OnTrigger;
            buffedCharacter.RemoveBuff(this);
        }

        public void OnTrigger()
        {
            //DuelManager.Instance.QueueTurnEvent(EventCoroutine);
        }
        private void DurationTickDown()
        {
            roundsRemaining--;
            Debug.Log("Battle Ready Round Ticks Down");
            if (roundsRemaining <= 0)
            {
                Remove();
                Debug.Log("Battle Ready Removed");
            }
        }
        
        public IEnumerator EventCoroutine
        {
            get
            {
                yield return new WaitForSeconds(0.5f);
                Debug.Log("EVENT: Battle Ready");
                //apply buffs to buffedCharacter.
                yield return new WaitForSeconds(0.5f);
            }
        }

        public float Modifier => throw new System.NotImplementedException();
    }
}
