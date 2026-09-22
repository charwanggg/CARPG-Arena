using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class SpellChargedAttack: WeaponAction
{
    public override string ActionName => "Spell Charged Attack";
    public override GameObject Token { get; }
    public WeaponData weaponData { get; private set; }
    public override ResourceCost BaseCost => new ResourceCost(ac: weaponData.baActionCount, stm: 10);
    public override int TargetRange => Weapon.Range;
    public override bool IsAttack => true;
    public override Actor ActionUser { get; }
    private SpellAction spell;
    private IWeapon targetWeapon;
    public override string Description
    {
        get {
            return "";
        }
    }
    private List<IActionBit> _bits;
    public override List<IActionBit> Bits
    {
        get
        {
            return new List<IActionBit>();
        }
    }
    public SpellChargedAttack(IWeapon targetW, SpellAction sp, GameObject t)
    {
        targetWeapon = targetW;
        ActionUser = targetWeapon.Owner;
        Owner = targetWeapon.Owner;
        spell = sp;
        Weapon = spell.Weapon;
        weaponData = Weapon.WeaponInfo;
        Token = t;
    }

    public override IEnumerator ResolveCoroutine
    {
        get
        {
            yield return new WaitForSeconds(0.5f);
            Owner.ReceiveBuff(new SpellChargedBuff(targetWeapon, spell));
        }
    }
    public override SimpleAction Copy()
    {
        return new SpellChargedAttack(targetWeapon, spell, Token);
    }

    public override bool isInputComplete => true;
    public override IInputHandler GetInputHandler()
    {
        return null;
    }
    
    public class SpellChargedBuff : Buff
    {
        private Actor buffReceiver;
        private IWeapon spellChargedWeapon;
        private SpellAction spell;
        public SpellChargedBuff(IWeapon targetWeapon, SpellAction sp)
        {
            Name = "Spell Charged";
            buffReceiver = targetWeapon.Owner;
            spell = sp;
            AfflictedCharacter = buffReceiver;
            spellChargedWeapon = targetWeapon;
        }

        Action<SimpleAction> buffEffectHandler;
        public override void OnApply(Actor c)
        {
            Debug.Log("On Apply called");
            AfflictedCharacter = c;
        
            buffEffectHandler = (action) =>
            {
                if (action is WeaponAction wa && wa.Weapon == spellChargedWeapon) {
                    spell.ApplySpellChargeEffect();
                    foreach (IActionBit ab in action.Bits)
                    {
                        if (ab is IHitBit hb)
                        {
                            hb.Damage += spell.Damage();
                            break;
                        }
                    }
                    AfflictedCharacter.RemoveBuff(this);
                }
            };

            buffReceiver.OnBeforeAction += buffEffectHandler;
        }

        public override void OnRemove()
        {
            Debug.Log("Remove called");
            buffReceiver.OnBeforeAction -= buffEffectHandler;
        }
    } 
}

public class SpellInput : SingleTargetInput
{
    private SpellAction spell;
    private Actor caster;
    private IWeapon TargetWeapon;
    public SpellInput(SpellAction sp) : base(sp as SingleTarget)
    {
        spell = sp;
        caster = spell.Owner; 
        TargetWeapon = caster.Hands.FirstOrDefault(
            weaponHands => weaponHands.Value >= 1 && !ReferenceEquals(weaponHands.Key, spell.Weapon)).Key;
    }

    public override void OnAltUp(Vector2 pos)
    {
        if (TargetWeapon != null)
        {
            Debug.Log("Target Weapon owner" + TargetWeapon.Owner);
            SpellChargedAttack toAdd = new SpellChargedAttack(TargetWeapon, spell, spell.Token);
            pc.AddAction(toAdd);
            pc.Indicators.SetTargetPressed(TargetIndicatorId, false);
            pc.Indicators.Hide(TargetIndicatorId);
        }
    }

    public override void OnAltDown(Vector2 pos)
    {
        pc.Indicators.ShowTarget(TargetIndicatorId, action.ActionUser.BoardPosition);
        pc.Indicators.SetTargetPressed(TargetIndicatorId, true);
    }

    public override void FirstInitialize()
    {
        if (TargetWeapon != null)
        {
            pc.InputPrompts.UpdateText("<sprite name=\"LeftClick\"> Target   <sprite name=\"RightClick\"> Spell Charge");
            pc.DefaultInitializeInput(action);
        } 
        else
        {
            pc.InputPrompts.UpdateText("<sprite name=\"LeftClick\"> Target");
            pc.DefaultInitializeInput(action);
        }
    }
}

