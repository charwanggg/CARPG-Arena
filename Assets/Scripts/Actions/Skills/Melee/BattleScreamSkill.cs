using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Unity.VisualScripting;
using Unity.VisualScripting.Antlr3.Runtime;
using UnityEngine;
using UnityEngine.VFX;

public class BattleScreamSKill : MonoBehaviour, ISkillObj
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    [SerializeField] public AnimationClip animClip;
    [SerializeField] public VisualEffect SlashVFX;
    [SerializeField] public VisualEffect HitVFX;
    [SerializeField] public GameObject SkillToken;
    public string SkillName => "Battle Scream";
    void Awake() { }
    public IAction GetSkillAction(IWeapon weaponObj)
    {
        return new BattleScream(weaponObj, SkillToken, this);
    }

    private class BattleScream : IAction
    {
        private BattleScreamSKill skillObj;
        public string Name => skillObj.SkillName;
        public GameObject Token => skillObj.SkillToken;
        public int STMCost => 25;
        public bool IsAttack => false;
        public string Description
        {
            get
            {
                StringBuilder desc = new StringBuilder();
                desc.AppendLine("Let out a mighty battle scream to bolster an ally.");
                desc.AppendLine("For the next 2 rounds, their first attack each turn deals +6 flat damage on hit.");
                return desc.ToString();
            }
        }
        private IWeapon weaponObj;
        public WeaponData WeaponData => weaponObj.WeaponInfo;
        public int ActionCost => 1;
        public ICharacter Actor { get; private set; }
        private ICharacter buffTarget => Actor;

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
                Target = buffTarget
            };
            _bits.Add(hb);
        }

        internal BattleScream(IWeapon wObj, GameObject t, BattleScreamSKill skObj)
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

                // apply buff
                BattleScreamBuff buff = new BattleScreamBuff();
                buff.OnApply(Actor);

                yield return new WaitForSeconds(1f);
            }
        }

        public IAction Copy()
        {
            return new BattleScream(weaponObj, Token, skillObj);
        }
        public bool isInputComplete => true;
        public void HandleInput(PlayerController pc) { }
    }

    private class BattleScreamBuff : IBuff
    {
        public GameObject Icon { get; }
        public bool IsBuff => true;
        public BuffType buffType => BuffType.MoveSpeedInt;
        
        public bool isType(BuffType t)
        {
            return t == BuffType.MoveSpeedInt;
        }
        
        private float modifier;
        public float getModifierOfType(BuffType t)
        {
            if (t == BuffType.MoveSpeedInt && isActive)
            {
                return modifier;
            }
            return 0f;
        }

        private int duration = 2; //Rounds
        private int roundsRemaining;        
        private ICharacter buffedCharacter;


        private bool isActive = false;
        private IAction buffedAction;
        private Action<IAction> addHandler;
        private Action<IAction> removeHandler;
        public BattleScreamBuff()
        {
            this.roundsRemaining = this.duration;
        }

        public void OnApply(ICharacter c) //WHat is the character that this is being applied to?
        {
            buffedCharacter = c;
            // make sure character's buff list contains this
            c.ReceiveBuff(this);

            // on each turn start, re-enable the first-move bonus
            buffedCharacter.OnTurnStart += ActivateThisTurn;

            // hook hero add/remove action to detect when a MoveAction is chosen
            addHandler = (a) => OnAddAction(a);
            removeHandler = (a) => OnRemoveAction(a);
            ((Hero)buffedCharacter).OnAddAction += addHandler;
            ((Hero)buffedCharacter).OnRemoveAction += removeHandler;

            DuelManager.Instance.OnRoundEnd += DurationTickDown;
            Debug.Log("Battle Scream applied. Rounds: " + roundsRemaining);
        }
        public void Remove()
        {
            DuelManager.Instance.OnRoundEnd -= DurationTickDown;
            if (buffedCharacter != null)
            {
                buffedCharacter.OnTurnStart -= ActivateThisTurn;
                ((Hero)buffedCharacter).OnAddAction -= addHandler;
                ((Hero)buffedCharacter).OnRemoveAction -= removeHandler;
                buffedCharacter.RemoveBuff(this);
            }
            Debug.Log("Battle Scream removed.");
        }
        private void ActivateThisTurn()
        {
            isActive = true;
            buffedAction = null;
        }

        private void OnAddAction(IAction a)
        {
            // If the added action is a movement action and the buff is active, consume it.
            if (!isActive) return;
            if (a is MoveAction)
            {
                // consume the buff for this action
                isActive = false;
                buffedAction = a;
            }
        }

        private void OnRemoveAction(IAction a)
        {
            // if the buffed action was removed from the turn, re-enable
            if (a == buffedAction)
            {
                isActive = true;
                buffedAction = null;
            }
        }

        private void DurationTickDown()
        {
            roundsRemaining--;
            Debug.Log("Battle Scream tick down. Remaining: " + roundsRemaining);
            if (roundsRemaining <= 0)
            {
                Remove();
            }
        }

        public void OnTrigger() { }

    }
}