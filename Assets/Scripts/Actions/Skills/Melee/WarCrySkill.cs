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
    [SerializeField] public VFXWrapper BuffVFX;
    [SerializeField] public GameObject SkillToken;
    public string SkillName => "WarCry";
    void Awake()
    {

    }
    public SimpleAction GetSkillAction(IWeapon weaponObj)
    {
        return new WarCry(weaponObj, SkillToken, this);
    }

    private class WarCry : SimpleAction, InstantResolution
    {
        private WarCrySkill skillObj;
        public override string Name => skillObj.SkillName;
        public override GameObject Token => skillObj.SkillToken;
        public override int ActionCost => 2;
        public override int STMCost => 25;
        public override int TargetRange => 0;
        public override bool IsAttack => false;
        public override string Description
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
        public override IActor Actor { get; }
        private List<IActionBit> _bits;
        public override List<IActionBit> Bits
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

        public override IEnumerator ResolveCoroutine
        {
            get
            {
                Actor.ConsumeSTM(STMCost);
                Actor.CharAnimator.PlayAnim(CharacterAnimator.PickClip(skillObj.animData, weaponObj));
                yield return new WaitForSeconds(1f);

                skillObj.BuffVFX.Play();
                skillObj.BuffVFX.transform.position = Actor.ObjectTransform.position;

                WarCryBuff buff = new WarCryBuff();
                Actor.ReceiveBuff(buff);
                yield return new WaitForSeconds(1f);
            }
        }

        private Buff InstantResolveBuff;
        public void InstantResolve()
        {
            Debug.Log("Instant Resolve");
            WarCryBuff buff = new WarCryBuff();
            WarCryInstanceBuff wcib = new WarCryInstanceBuff();
            InstantResolveBuff = buff;
            Actor.ghost.ReceiveBuff(buff);
            Actor.ghost.ReceiveBuff(wcib);
        }
        public void Undo()
        {
            Actor.ghost.RemoveBuff(InstantResolveBuff);
            InstantResolveBuff = null;
        }

        public override SimpleAction Copy()
        {
            return new WarCry(weaponObj, Token, skillObj);
        }
        public override bool isInputComplete => true;
        public override IInputHandler GetInputHandler()
        {
            return new ConfirmInput(this);
        }
        public void HandleInput(PlayerController pc) { }
        public override void InitializeInput(PlayerController pc)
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
        private int roundsRemaining;
        private IActor buffedCharacter;
        private bool isActive = false;
        public WarCryBuff()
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
            WarCryInstanceBuff instance = new WarCryInstanceBuff();
            buffedCharacter.ghost.ReceiveBuff(instance);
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

    private class WarCryInstanceBuff : ActionAffectingBuff
    {
        public GameObject Icon { get; }
        public override bool IsBuff => true;
        public override bool isType(BuffType t)
        {
            return t == BuffType.Other;
        }
        public override float getModifierOfType(BuffType t)
        {
            if (t == BuffType.ActionCountReduction)
            {
                return 1f;
            }
            return 0f;
        }

        public override bool AffectsAction(SimpleAction a)
        {
            return a.IsAttack;
        }
        public Ghost buffedCharacterGhost;
        public WarCryInstanceBuff()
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
            Debug.Log("WOW");
        }
    }
}

