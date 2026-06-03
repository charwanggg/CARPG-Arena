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
    [SerializeField] public AnimationData animData;
    [SerializeField] public VisualEffect SlashVFX;
    [SerializeField] public GameObject SkillToken;
    public string SkillName => "Battle Scream";
    void Awake() { }
    public SimpleAction GetSkillAction(IWeapon weaponObj)
    {
        return new BattleScream(weaponObj, SkillToken, this);
    }

    private class BattleScream : SimpleAction, InstantResolution
    {
        private BattleScreamSKill skillObj;
        public override string Name => skillObj.SkillName;
        public override GameObject Token => skillObj.SkillToken;
        public override int ActionCost => 1;
        public override int STMCost => 25;
        public override int TargetRange => 0;
        public override bool IsAttack => false;
        public override string Description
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
        public override IActor Actor { get; }
        private IActor buffTarget => Actor;
        private List<IActionBit> _bits;
        public override List<IActionBit> Bits
        {
            get
            {
                _bits = new List<IActionBit>();
                return _bits;
            }
        }
        internal BattleScream(IWeapon wObj, GameObject t, BattleScreamSKill skObj)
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

                // apply buff
                BattleScreamBuff buff = new BattleScreamBuff();
                Actor.ReceiveBuff(buff);

                yield return new WaitForSeconds(1f);
            }
        }
        
        private Buff InstantResolveBuff;
        public void InstantResolve()
        {
            Debug.Log("Instant Resolve");
            BattleScreamBuff buff = new BattleScreamBuff();
            BattleScreamInstanceBuff wcib = new BattleScreamInstanceBuff();
            InstantResolveBuff = buff;
            Actor.ghost.ReceiveBuff(buff);
            Actor.ghost.ReceiveBuff(wcib);
        }
        public override SimpleAction Copy()
        {
            return new BattleScream(weaponObj, Token, skillObj);
        }
        public override bool isInputComplete => true;

        public override IInputHandler GetInputHandler()
        {
            return null;
        }

        public void Undo()
        {
            Actor.ghost.RemoveBuff(InstantResolveBuff);
            InstantResolveBuff = null;
        }
        public void HandleInput(PlayerController pc) { }
        public override void InitializeInput(PlayerController pc)
        {
            pc.DefaultInitializeInput(this);
        }
    }

    private class BattleScreamBuff : Buff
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
        private int roundsRemaining;
        private IActor buffedCharacter;
        private bool isActive = false;
        public BattleScreamBuff()
        {
            roundsRemaining = 2;
        }
        public override void OnApply(IActor c)
        {
            buffedCharacter = c;
            c.OnTurnStart += activateBuff;

            DuelManager.Instance.OnRoundEnd += DurationTickDown;
        }
        public override void OnRemove()
        {
            buffedCharacter.RemoveBuff(this);
            DuelManager.Instance.OnRoundEnd -= DurationTickDown;
            buffedCharacter.OnTurnStart -= activateBuff;
        }

        private void activateBuff()
        {
            // WarCryInstanceBuff instance = new WarCryInstanceBuff();
            // buffedCharacter.ghost.ReceiveBuff(instance);
        }
        private void DurationTickDown()
        {
            roundsRemaining--;
            Debug.Log("War Cry ticks down");
            if (roundsRemaining <= 0)
            {
                buffedCharacter.RemoveBuff(this);
            }
        }
    }

    private class BattleScreamInstanceBuff : ActionAffectingBuff
    {
        public GameObject Icon { get; }
        public override bool IsBuff => true;
        public override bool isType(BuffType t)
        {
            return t == BuffType.MoveSpeedInt;
        }
        public override float getModifierOfType(BuffType t)
        {
            if (t == BuffType.MoveSpeedInt)
            {
                return 3f;
            }
            return 0f;
        }

        public override bool AffectsAction(SimpleAction a)
        {
            return a is MoveAction || a is SprintAction 
            || a is JumpMoveAction || a is JumpSprintAction;
        }
        public Ghost buffedCharacterGhost;
        public BattleScreamInstanceBuff()
        {
            
        }
        public override void OnApplyGhost(Ghost g)
        {
            buffedCharacterGhost = g;
        }
        public override void OnRemove()
        {
            
        }

        public override void OnTrigger()
        {
            buffedCharacterGhost.RemoveBuff(this);
        }
    }
}

