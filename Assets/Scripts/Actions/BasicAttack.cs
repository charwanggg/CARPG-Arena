using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.VFX;

public class BasicAttack : SimpleAction, SingleTarget
{
    public override string Name => "Basic Attack";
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
    public override int ActionCost => weaponData.baActionCount;
    public override int STMCost => 0;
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
    public BasicAttack(IActor a, IWeapon weapon, WeaponAttack wa, GameObject t)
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
        BasicAttack baCopy = new BasicAttack(Actor, weaponObj, weaponAttack, Token);
        baCopy.TargetTargetable(this.Target);
        return baCopy;
    }

    public override bool isInputComplete => (Target != null);
    public override IInputHandler GetInputHandler()
    {
        //FollowUpAttack fua = new FollowUpAttack((Hero) Actor, )
        Hero hero = (Hero) Actor;
        int otherHand = weaponObj.InHand == 0 ? 1 : 0;
        
        if (otherHand != -1 && hero.Hands[otherHand] != null)
        {
            IWeapon otherWeapon = hero.Hands[otherHand];
            if (otherWeapon.WeaponInfo.weaponType == WeaponType.Melee)
            {
                // if (hero.DeclaredTurn.Count > 0 && hero.DeclaredTurn[hero.DeclaredTurn.Count -1] )
                // {
                   
                // }
                FollowUpAttack fua = new FollowUpAttack(hero, otherWeapon, otherWeapon.BasicAttack, Token);
                return new MeleeBasicInput(this, fua);
            }
        }
        return new SingleTargetInput(this);
    }    
    
    public override void InitializeInput(PlayerController pc)
    {
        pc.DefaultInitializeInput(this);
    }
}

public class MeleeBasicInput : SingleTargetInput
{
    private SingleTarget followUp;
    public MeleeBasicInput(SingleTarget basicAttack, SingleTarget fua) : base(basicAttack)
    {
        followUp = fua;
    }
    public override void OnAltUp(Vector2 pos)
    {
        SimpleAction toAdd = ((SimpleAction) followUp).Copy();
        ((SingleTarget) toAdd).TargetTargetable(currentTarget);
        TargetIndicator.Up();

        pc.AddAction(toAdd);
    }


    public override void OnAltDown(Vector2 pos)
    {
        if (currentTarget != null)
        {
            TargetIndicator.Down();
        }
    }
}

