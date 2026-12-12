using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class FollowUpAttack : WeaponAction, SingleTarget, InstantResolution
{
    internal const int NetworkActionIndex = -3;

    public override IChoiceCodec ChoiceCodec => SingleTargetCodec.Instance;
    public override ActionPayload? ToPayload() => BuildWeaponPayload(NetworkActionIndex);

    public override string ActionName => "Follow-Up Attack";
    public override GameObject Token { get; }
    public WeaponData weaponData { get; private set; }
    public override ResourceCost BaseCost => new ResourceCost(ac: weaponData.baActionCount - 1, stm: 10);
    public override int TargetRange => Weapon.Range;
    public override bool IsAttack => true;
    private int AD;
    public override Actor ActionUser { get; }
    public ITargetable Target { get; private set; }
    private WeaponAttack weaponAttack;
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
            if (_bits == null)
            {
                CreateBits();
            }
            return _bits;
        }
    }
    public FollowUpAttack(Actor a, IWeapon weapon, WeaponAttack wa, GameObject t)
    {
        ActionUser = a;
        Weapon = weapon;
        Owner = weapon.Owner;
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
            ActionUser = ActionUser,
            Weapon = this.Weapon,
            Damage = AD,
            Range = TargetRange,
            Target = this.Target,
        };
        _bits.Add(hb);
    }

    public override IEnumerator ResolveCoroutine => weaponAttack.BasicAttackCoroutine(Weapon, Bits);
    public void TargetTargetable(ITargetable t)
    {
        Target = t;
    }

    public override SimpleAction Copy()
    {
        FollowUpAttack copy = new FollowUpAttack(Owner, Weapon, weaponAttack, Token);
        return copy;
    }

    public override bool isInputComplete => (Target != null);
    public override IInputHandler GetInputHandler()
    {
        return null;
    }    
    public void InstantResolve()
    {
        // ActionUser.ghost.AddFollowUpAttackStack();
    }
    public void Undo()
    {
        
    }
}


