using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.VFX;

public class BasicAttack : WeaponAction, SingleTarget
{
    public override IChoiceCodec ChoiceCodec => SingleTargetCodec.Instance;

    public override ActionPayload? ToPayload()
    {
        if (ActionUser?.DuelID == null || ActionUser.Inventory == null || !isInputComplete)
            return null;

        int sourceIndex = Array.FindIndex(ActionUser.Inventory,
            weapon => ReferenceEquals(weapon, Weapon));
        if (sourceIndex < 0) return null;

        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        ChoiceCodec.Write(this, writer);
        writer.Flush();

        return new ActionPayload
        {
            actorDuelID = ActionUser.DuelID.Value,
            sourceIndex = sourceIndex,
            actionIndex = 0, // The weapon's basic attack is GetAction(0).
            data = stream.ToArray()
        };
    }

    public override string ActionName => $"{weaponData.DisplayName} Basic";
    public override GameObject Token { get; }
    public override ResourceCost BaseCost => new ResourceCost(ac: weaponData.baActionCount, ammo: 1);
    public override int TargetRange => Weapon.Range;
    public WeaponData weaponData { get; private set; }
    public override bool IsAttack => true;
    public override Actor ActionUser { get; }
    public ITargetable Target { get; private set; }
    private int AD;
    private WeaponAttack weaponAttack;
    private List<IActionBit> _bits;
    public override string Description
    {
        get
        {
            return "";
        }
    }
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
    public BasicAttack(IWeapon weapon, WeaponAttack wa)
    {
        ActionUser = weapon.Owner;
        Owner = weapon.Owner;
        Weapon = weapon;
        weaponData = weapon.WeaponInfo;
        AD = weapon.AD;
        Token = weapon.WeaponInfo.basicAttackToken;
        weaponAttack = wa;
    }
    private void CreateBits()
    {
        _bits = new List<IActionBit>();
        IHitBit hb = new SingleTargetHit()
        {
            ActionUser = ActionUser,
            Damage = AD,
            Weapon = Weapon,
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
        BasicAttack baCopy = new BasicAttack(Weapon, weaponAttack);
        return baCopy;
    }

    public override bool isInputComplete => (Target != null);
    public override IInputHandler GetInputHandler()
    {
        //FollowUpAttack fua = new FollowUpAttack((Hero) ActionUser, )
        Hero hero = (Hero) ActionUser;
        IWeapon otherWeapon = hero.Hands.FirstOrDefault(
            weaponHands => weaponHands.Value >= 1 && !ReferenceEquals(weaponHands.Key, Weapon)).Key;
        
        if (Weapon.WeaponInfo.weaponType == WeaponType.Melee) {
            if (otherWeapon != null)
            {
                if (otherWeapon.WeaponInfo.weaponType == WeaponType.Melee)
                {
                    FollowUpAttack fua = new FollowUpAttack(hero, otherWeapon, otherWeapon.BasicAttack, Token);
                    return new MeleeBasicInput(Owner, this, fua);
                }
            }
        }
        else if (Weapon.WeaponInfo.weaponType == WeaponType.Ranged)
        {
            ConcentratedAttack ca = new ConcentratedAttack(Weapon, Token);
            return new RangedBasicInput(this, ca);
        }
        return new SingleTargetInput(this);
    }    
}

public class MeleeBasicInput : SingleTargetInput
{
    private Actor actor;
    private BasicAttack ba;
    private FollowUpAttack fua;
    public MeleeBasicInput(Actor h, BasicAttack basicAttack, FollowUpAttack followUpAttack) : base(basicAttack)
    {
        actor = h;
        fua = followUpAttack;
        ba = basicAttack;
    }

    public override void FirstInitialize()
    {
        pc.InputPrompts.Show("<sprite name=\"LeftClick\"> Attack   <sprite name=\"RightClick\"> Follow Up");
    }
    public override void OnAltUp(Vector2 pos)
    {
        if (actor.DeclaredActions.Count > 0)
        {
            SimpleAction lastDeclared = actor.DeclaredActions[actor.DeclaredActions.Count - 1];
            Debug.Log("Last declared: " + lastDeclared);
            if (lastDeclared is WeaponAction wa && wa.Weapon == ba.Weapon)
            {
                SimpleAction toAdd = fua.Copy();
                ((SingleTarget) toAdd).TargetTargetable(currentTarget);
                pc.Indicators.SetTargetPressed(TargetIndicatorId, false);

                if (toAdd.isInputComplete) pc.AddAction(toAdd);
            }
        }
        pc.Indicators.SetTargetPressed(TargetIndicatorId, false);
       
    }

    public override void OnAltDown(Vector2 pos)
    {
        if (currentTarget != null)
        {
            pc.Indicators.SetTargetPressed(TargetIndicatorId, true);
        }
    }
}

public class RangedBasicInput : SingleTargetInput, IUndoableInput, IWorldTextProvider
{
    private readonly IWeapon weapon;
    protected ConcentratedAttack currConcentratedAttack;
    private int mode; //Mode 0 = Attack/Start Concentrate. Mode 1 = Confirm/Add Concentration

    public override DisplayableText WorldText => currConcentratedAttack;
    
    public RangedBasicInput(BasicAttack ba, ConcentratedAttack ca) : base(ba)
    {
        weapon = ba.Weapon;
        currConcentratedAttack = ca;
    }

    public override void FirstInitialize()
    {
        pc.InputPrompts.Show(AttackModePrompt);
    }

    private bool ShouldReload => ReloadAction.IsMagazineEmpty(weapon, action.ActionUser.ghost);

    private string AttackModePrompt =>
        $"<sprite name=\"LeftClick\"> {(ShouldReload ? "Reload" : "Attack")}   <sprite name=\"RightClick\"> Concentrate";

    private void ChangeModeTo(int i)
    {
        if (i != 0 && i != 1) return;
        mode = i;

        if (mode == 0) 
        {
            pc.InputPrompts.UpdateText(AttackModePrompt);
            pc.DefaultInitializeInput(action);
            currConcentratedAttack.SetStack(0);
        } 
        else if (mode == 1)
        {
            pc.InputPrompts.UpdateText("<sprite name=\"LeftClick\"> Confirm   <sprite name=\"RightClick\"> Add Concentration");
            pc.Indicators.Hide("Default");
            pc.Indicators.ShowTarget(TargetIndicatorId, action.ActionUser.BoardPosition);
            currConcentratedAttack.SetStack(1);
        }

    }
    public override void SetController(PlayerController c)
    {
        pc = c;
        ChangeModeTo(0);
        currentTarget = TargetBasedOnMode(pc.mousePosAction.ReadValue<Vector2>());
        if (currentTarget != null)
        {
            pc.Indicators.ShowTarget(TargetIndicatorId, currentTarget.BoardPosition);
        } 
        else
        {
            pc.Indicators.Hide(TargetIndicatorId);
        }
    }

    public override void OnMouseDown(Vector2 pos)
    {
        if (mode == 0)
        {
            base.OnMouseDown(pos);
        }
        else
        {
            pc.Indicators.SetTargetPressed(TargetIndicatorId, true);
        }
        
    }

    public override void OnMouseUp(Vector2 pos)
    {   
        if (mode == 0)
        {
            if (ShouldReload)
            {
                pc.Indicators.SetTargetPressed(TargetIndicatorId, false);
                pc.AddAction(new ReloadAction(weapon));
            }
            else if (currentTarget != null)
            {
                ((SingleTarget) action).TargetTargetable(currentTarget);
                pc.Indicators.SetTargetPressed(TargetIndicatorId, false);
                pc.AddAction(action);
            }
            base.OnMouseUp(pos);
            pc.InputPrompts.UpdateText(AttackModePrompt);
        } 
        else
        {
            pc.AddAction(currConcentratedAttack);
            currConcentratedAttack = (ConcentratedAttack) currConcentratedAttack.Copy();
            ChangeModeTo(0);
        }
        
    }
    public override void OnMouseMove(Vector2 pos)
    {
        if (mode == 0)
        {
            base.OnMouseMove(pos);
        }
    }

    public override void OnAltDown(Vector2 pos)
    {
        if (mode == 1) {
            pc.Indicators.SetTargetPressed(TargetIndicatorId, true);
        }
    }
    public override void OnAltUp(Vector2 pos)
    {
        if (mode == 0)
        {
            ChangeModeTo(1);
        }
        else
        {
            currConcentratedAttack.SetStack(currConcentratedAttack.Stacks + 1);
            pc.Indicators.SetTargetPressed(TargetIndicatorId, false);
        }
    }

    public bool canUndo => mode == 1;
    public void Undo()
    {
        ChangeModeTo(0);
    }
}

