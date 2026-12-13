using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using Unity.VisualScripting.Antlr3.Runtime;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.VFX;

public class WarCrySkill : MonoBehaviour, ISkillObj
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    [SerializeField] public AnimationClip animClip;
    [SerializeField] public VFXWrapper BuffVFX;
    [SerializeField] public BuffVFX persistentBuff;
    [SerializeField] private SkillData skillData;
    public SkillData Data => skillData;
    public string SkillName => skillData.DisplayName;
    void Awake()
    {

    }
    public SimpleAction GetSkillAction(IWeapon Weapon)
    {
        return new WarCry(Weapon, this);
    }

    private class WarCry : BuffSkillAction<WarCryBuff>, InstantResolution
    {
        public override IChoiceCodec ChoiceCodec => NoChoiceCodec.Instance;
        private WarCrySkill skillObj;
        public override string ActionName => skillObj.SkillName;
        public override GameObject Token => GeneralInfoManager.Instance.MakeSkillToken(skillObj.skillData.Icon);
        public override ResourceCost BaseCost => new ResourceCost(ac: 2, stm: 25);
        public override bool IsAttack => false;
        public override int TargetRange => 0;
        public override Actor ActionUser { get; }
        public override string Description => SkillData.ParseDescriptionAction(this, skillObj.skillData);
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
            SourceSkill = skObj;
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

        public void InstantResolve()
        {
            Ghost ghost = ActionUser.ghost;
            // Recasting refreshes the status without granting a second discount this turn.
            if (ghost.Buffs.Any(buff => buff is WarCryBuff)) return;

            ghost.ReceiveBuff(new WarCryBuff(skillObj.persistentBuff));
            ghost.ReceiveBuff(new WarCryAttackDiscount(ActionUser));
        }

        public void Undo()
        {
            // Both preview buffs are restored with the ghost snapshot.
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
        private readonly BuffVFX vfxPrefab;
        public WarCryBuff(BuffVFX prefab)
        {
            Name = "War Cry";
            vfxPrefab = prefab;
            Duration = BattleDuration.Rounds(2);
        }
        public override void OnApply(Actor actor)
        {
            AfflictedCharacter = actor;
            actor.OnTurnStart += GrantAttackDiscount;

            BuffVFX instance = Instantiate(vfxPrefab, actor.CharAnimator.Animator.transform);
            instance.transform.localPosition = Vector3.zero;
            instance.SubscribeToBuff(this);
        }

        public override void OnRemove()
        {
            AfflictedCharacter.OnTurnStart -= GrantAttackDiscount;
        }

        private void GrantAttackDiscount()
        {
            var discount = new WarCryAttackDiscount(AfflictedCharacter);
            AfflictedCharacter.ReceiveBuff(discount);
            // StartTurn has already initialized the ghost's buff list.
            AfflictedCharacter.ghost.ReceiveBuff(discount);
        }
    }

    private class WarCryAttackDiscount : ActionAffectingBuff
    {
        public override bool IsUnique => true;
        public override bool isType(BuffType type) => type == BuffType.Other;
        public override float getModifierOfType(BuffType type) => type == BuffType.ActionCountReduction ? 1f : 0f;
        public override bool AffectsAction(SimpleAction action) => action.IsAttack;

        public WarCryAttackDiscount(Actor actor)
        {
            AfflictedCharacter = actor;
            Duration = BattleDuration.Turns(1);
        }

        public override void OnApply(Actor actor)
        {
            actor.OnDeclareTurn += ConsumeOnDeclaredTurn;
        }

        public override void OnRemove()
        {
            AfflictedCharacter.OnDeclareTurn -= ConsumeOnDeclaredTurn;
        }

        public override void OnTrigger()
        {
            AfflictedCharacter.ghost.RemoveBuff(this);
        }

        private void ConsumeOnDeclaredTurn(List<SimpleAction> actions)
        {
            if (actions.Any(AffectsAction))
            {
                AfflictedCharacter.RemoveBuff(this);
            }
        }
    }
}


