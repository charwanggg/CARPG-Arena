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
    [SerializeField] public AnimationClip animClip;
    [SerializeField] public VFXWrapper BuffVFX;
    [SerializeField] public CylinderAuraVFX persistentBuff;
    [SerializeField] public GameObject SkillToken;
    public string SkillName => "War Cry";
    void Awake()
    {

    }
    public SimpleAction GetSkillAction(IWeapon Weapon)
    {
        return new WarCry(Weapon, this);
    }

    private class WarCry : WeaponAction, InstantResolution
    {
        private WarCrySkill skillObj;
        public override string ActionName => skillObj.SkillName;
        public override GameObject Token => skillObj.SkillToken;
        public override ResourceCost BaseCost => new ResourceCost(ac: 2, stm: 25);
        public override bool IsAttack => false;
        public override int TargetRange => 0;
        public override Actor ActionUser { get; }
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
        public override List<IActionBit> Bits
        {
            get
            {
                return new List<IActionBit>();
            }
        }
        public WeaponData WeaponData => Weapon.WeaponInfo;        
        internal WarCry(IWeapon wObj, WarCrySkill skObj)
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
                yield return new WaitForSeconds(1f);

                skillObj.BuffVFX.Play();
                skillObj.BuffVFX.transform.position = ActionUser.ObjectTransform.position;

                WarCryBuff buff = new WarCryBuff(skillObj.persistentBuff);
                ActionUser.ReceiveBuff(buff);
                yield return new WaitForSeconds(1f);
            }
        }

        private Buff InstantResolveBuff;
        public void InstantResolve()
        {
            Debug.Log("Instant Resolve");
            WarCryBuff buff = new WarCryBuff(skillObj.persistentBuff);
            WarCryInstanceBuff wcib = new WarCryInstanceBuff();
            InstantResolveBuff = buff;
            ActionUser.ghost.ReceiveBuff(buff);
            ActionUser.ghost.ReceiveBuff(wcib);
        }
        public void Undo()
        {
            // ActionUser.ghost.RemoveBuff(InstantResolveBuff);
            // InstantResolveBuff = null;
        }

        public override SimpleAction Copy()
        {
            return new WarCry(Weapon, skillObj);
        }
        public override bool isInputComplete => true;
        public override IInputHandler GetInputHandler()
        {
            return new ConfirmInput(this);
        }
        public void HandleInput(PlayerController pc) { }
}
    private class WarCryBuff : Buff
    {
        public override bool IsUnique => true;
        public GameObject Icon { get; }
        public override bool IsBuff => true;
        public override bool isType(BuffType t)
        {
            return t == BuffType.Other;
        }
        public override float getModifierOfType(BuffType t)
        {
            // if (isActive)
            // {
            //     return 1f;
            // }
            return 0f;
        }
        private int roundsRemaining;
        private Actor buffedCharacter;
        private CylinderAuraVFX vfxPrefab;
        private CylinderAuraVFX buffVFX;
        public WarCryBuff(CylinderAuraVFX prefab)
        {
            Name = "War Cry";
            vfxPrefab = prefab;
            roundsRemaining = 2;
        }
        public override void OnApply(Actor c)
        {
            buffedCharacter = c;
            c.OnTurnStart += activateBuff;

            buffVFX = Instantiate(vfxPrefab);
            Quaternion rot = buffVFX.transform.rotation;
           
            buffVFX.transform.position = c.CharAnimator.Animator.transform.position;
            buffVFX.transform.rotation = c.CharAnimator.Animator.transform.rotation;
            buffVFX.transform.SetParent(c.CharAnimator.Animator.transform);
            buffVFX.Play();

            DuelManager.Instance.OnRoundEnd += DurationTickDown;
        }
        public override void OnRemove()
        {
            buffVFX.PlayReverse(true);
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
        public override bool IsUnique => true;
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
            Name = "War Cry Attack Discount";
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


