using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.VFX;

public class FollowUpAttack : SimpleAction, SingleTarget, InstantResolution
{
    public override string Name => "Follow-Up Attack";
    public override GameObject Token { get; }
    public WeaponData weaponData { get; private set; }
    public override string Description
    {
        get
        {
            // StringBuilder desc = new StringBuilder();
            // desc.AppendLine(actor.Name + " " + name + " | " + ActionCost + "A | " + AD + " DMG");
            return "";
        }
    }
    public override int ActionCost => weaponData.baActionCount - 1;
    public override int STMCost => 10;
    public override int TargetRange => weaponObj.Range;
    public override bool IsAttack => true;
    public override IActor Actor { get; }
    public ITargetable Target { get; private set; }
    private int AD;
    private WeaponAttack weaponAttack;
    private List<IActionBit> _bits;
    private IWeapon weaponObj;
    public override List<IActionBit> Bits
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
    public FollowUpAttack(Hero a, IWeapon weapon, WeaponAttack wa, GameObject t)
    {
        Actor = a;
        weaponObj = weapon;
        weaponData = weapon.WeaponInfo;
        AD = weapon.AD;
        Token = t;
        weaponAttack = wa;
    }
    private void CreateBits()
    {
        _bits = new List<IActionBit>();
        IHitBit hb = new SingleTargetHit()
        {
            Actor = Actor,
            Damage = AD,
            Range = TargetRange,
            Target = this.Target,
        };
        _bits.Add(hb);
    }

    public override IEnumerator ResolveCoroutine => weaponAttack.BasicAttackCoroutine(weaponObj, Bits);
    public void TargetTargetable(ITargetable t)
    {
        Target = t;
    }

    public override SimpleAction Copy()
    {
        FollowUpAttack baCopy = new FollowUpAttack((Hero)Actor, weaponObj, weaponAttack, Token);
        baCopy.TargetTargetable(this.Target);
        return baCopy;
    }

    public override bool isInputComplete => (Target != null);
    public override IInputHandler GetInputHandler()
    {
        return null;
    }    
    public override void InitializeInput(PlayerController pc)
    {
        
    }

    public void InstantResolve()
    {
        Actor.ghost.AddFollowUpAttackStack();
    }
    public void Undo()
    {
        
    }
}

