using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using Unity.VisualScripting.Antlr3.Runtime;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.VFX;

public class WarCrySkill : MonoBehaviour, ISkillObj
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    [SerializeField] public AnimationData animData;
    [SerializeField] public VisualEffect SlashVFX;
    [SerializeField] public GameObject SkillToken;
    public string SkillName => "WarCry";
    void Awake()
    {

    }
    public IAction GetSkillAction(IWeapon weaponObj)
    {
        return new WarCry(weaponObj, SkillToken, this);
    }

    private class WarCry : IAction
    {
        private WarCrySkill skillObj;
        public string Name => skillObj.SkillName;
        public GameObject Token => skillObj.SkillToken;
        public int ActionCost => 2;
        public int STMCost => 25;
        public int TargetRange => 0;
        public bool IsAttack => false;
        public string Description
        {
            get
            {
                StringBuilder desc = new StringBuilder();
                desc.AppendLine("You roar and bolster yourself.");
                desc.AppendLine("For the next 2 rounds, your first attack every turn costs 1 less Action.");
                return desc.ToString();
            }
        }
        private IWeapon weaponObj;
        public WeaponData WeaponData => weaponObj.WeaponInfo;        
        public ICharacter Actor { get; private set; }
        private List<IActionBit> _bits;
        public List<IActionBit> Bits
        {
            get
            {
                return new List<IActionBit>();
            }
        }
        
        internal WarCry(IWeapon wObj, GameObject t, WarCrySkill skObj)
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
                yield return new WaitForSeconds(1f);

                WarCryBuff buff = new WarCryBuff();
                Actor.ReceiveBuff(buff);

                yield return new WaitForSeconds(1f);
            }
        }

        public IAction Copy()
        {
            return new WarCry(weaponObj, Token, skillObj);
        }
        public bool isInputComplete => true;
        public void HandleInput(PlayerController pc) { }
        public void InitializeInput(PlayerController pc)
        {
            pc.DefaultInitializeInput(this);
        }
    }
    private class WarCryBuff : Buff
    {
        public GameObject Icon { get; }
        public override bool IsBuff => true;
        public override bool isType(BuffType t)
        {
            return t == BuffType.Other;
        }
        public override float getModifierOfType(BuffType t)
        {
            if (isActive)
            {
                return 1f;
            }
            return 0f;
        }
        private int duration = 2; //Rounds
        private int roundsRemaining;
        private ICharacter buffedCharacter;
        private bool isActive = false;
        private IAction buffedAction;
        private Action<IAction> buffHandler;
        private Action<IAction> buffResetHandler;
        public WarCryBuff()
        {
            roundsRemaining = duration;
        }
        public override void OnApply(ICharacter c)
        {
            buffedCharacter = c;
            c.OnTurnStart += activateBuff;

            buffHandler = (a) => onBuffAction(a);
            buffResetHandler = (a) => onRemoveBuffedAction(a);

            ((Hero)c).OnAddAction += buffHandler;
            ((Hero)c).OnRemoveAction += buffResetHandler;

            DuelManager.Instance.OnRoundEnd += DurationTickDown;
            //Debug.Log("Bleed Applied");
        }
        public override void OnRemove()
        {
            buffedCharacter.RemoveBuff(this);
            DuelManager.Instance.OnRoundEnd -= DurationTickDown;
            buffedCharacter.OnTurnStart -= activateBuff;

            ((Hero)buffedCharacter).OnAddAction -= buffHandler;
            ((Hero)buffedCharacter).OnRemoveAction -= buffResetHandler;
        }

        private void activateBuff()
        {
            isActive = true;
        }
        private void onBuffAction(IAction a)
        {
            isActive = false;
            buffedAction = a;
        }

        private void onRemoveBuffedAction(IAction a)
        {
            if (a == buffedAction)
            {
                isActive = true;
                buffedAction = null;
            }
        }

        public override void OnTrigger()
        {
        }
        private void DurationTickDown()
        {
            roundsRemaining--;
            Debug.Log("War Cry ticks down");
            if (roundsRemaining <= 0)
            {
                OnRemove();
            }
        }
    }

    private class WarCryInstanceBuff : Buff
    {
        public GameObject Icon { get; }
        public override bool IsBuff => true;
        public override bool isType(BuffType t)
        {
            return t == BuffType.Other;
        }
        public override float getModifierOfType(BuffType t)
        {
            if (t == BuffType.AttackActionReduction)
            {
                return 1f;
            }
            return 0f;
        }
        private int duration = 2; //Rounds
        private ICharacter buffedCharacter;
        private bool isActive = false;
        private IAction buffedAction;
        private Action<IAction> buffHandler;
        private Action<IAction> buffResetHandler;
        public WarCryInstanceBuff()
        {
            
        }
        public override void OnApply(ICharacter c)
        {
            buffedCharacter = c;
            buffHandler = (a) => onBuffAction(a);

            ((Hero)c).OnAddAction += buffHandler;
            ((Hero)c).OnRemoveAction += buffResetHandler;

            //Debug.Log("Bleed Applied");
        }
        public override void OnRemove()
        {
            buffedCharacter.RemoveBuff(this);

            ((Hero)buffedCharacter).OnAddAction -= buffHandler;
            ((Hero)buffedCharacter).OnRemoveAction -= buffResetHandler;
        }
        private void onBuffAction(IAction a)
        {
            isActive = false;
            buffedAction = a;
            OnRemove();
        }

        public override void OnTrigger()
        {
            
        }
    }
}
