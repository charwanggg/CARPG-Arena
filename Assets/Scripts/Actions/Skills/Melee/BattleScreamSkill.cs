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
    public SimpleAction GetSkillAction(IWeapon Weapon)
    {
        return new BattleScream(Weapon, SkillToken, this);
    }

    private class BattleScream : WeaponAction, InstantResolution
    {
        private BattleScreamSKill skillObj;
        public override string Name => skillObj.SkillName;
        public override GameObject Token => skillObj.SkillToken;
        public override int ActionCost => 1;
        public override int STMCost => 25;
        public override bool IsAttack => false;
        public override int TargetRange => 0;
        public override Actor ActionUser { get; }
        private List<IActionBit> _bits;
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

                yield return new WaitForSeconds(0.25f);

                // apply buff
                BattleScreamBuff buff = new BattleScreamBuff();
                ActionUser.ReceiveBuff(buff);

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
            ActionUser.ghost.ReceiveBuff(buff);
            ActionUser.ghost.ReceiveBuff(wcib);
        }
        public override SimpleAction Copy()
        {
            return new BattleScream(Weapon, Token, skillObj);
        }
        public override bool isInputComplete => true;

        public override IInputHandler GetInputHandler()
        {
            return null;
        }

        public void Undo()
        {
            ActionUser.ghost.RemoveBuff(InstantResolveBuff);
            InstantResolveBuff = null;
        }
        public void HandleInput(PlayerController pc) { }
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
        private Actor buffedCharacter;
        private bool isActive = false;
        public BattleScreamBuff()
        {
            Name = "Battle Scream";
            roundsRemaining = 2;
        }
        public override void OnApply(Actor c)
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
            Name = "Battle Scream Movement";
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


