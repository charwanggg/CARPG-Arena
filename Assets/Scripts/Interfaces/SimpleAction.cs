using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;


public abstract class SimpleAction : IHandlesInput, ICharacterResolvable
{
    public abstract string ActionName { get; }
    public abstract string Description { get; }
    public abstract ResourceCost BaseCost { get; }
    public ResourceCost Cost => modifiedCost ?? BaseCost;
    public abstract bool IsAttack { get; }
    public abstract int TargetRange {get; }
    public abstract GameObject Token { get; }
    public abstract List<IActionBit> Bits { get; }
    public abstract SimpleAction Copy();
    public abstract IInputHandler GetInputHandler();
    public abstract bool isInputComplete { get; }
    public abstract Actor ActionUser { get; }
    public abstract IEnumerator ResolveCoroutine { get; }
    // Null means this action has no network encoding yet.
    public virtual ActionPayload? ToPayload() => null;
    private ResourceCost? modifiedCost;

    public void ModifyActionCount(int amt)
    {
        modifiedCost = new ResourceCost(
            ac: Mathf.Max(0, Cost.ActionCount - amt),
            stm: Cost.Stamina,
            bf: Cost.BlockFocus,
            df: Cost.DodgeFocus,
            pf: Cost.ParryFocus);
    }
}

public abstract class WeaponAction : SimpleAction
{
    public IWeapon Weapon { get; protected set; }
    public Actor Owner {get; protected set; }
}

public abstract class SpellAction : WeaponAction, IDamaging
{
    public float SpellEffectiveness {get; protected set; }
    public abstract float Damage(int ind = 0);
    public abstract void ApplySpellChargeEffect();
}

public interface ICharacterResolvable : IResolvable
{
    Actor ActionUser { get; }
}

public interface IResolvable
{
    IEnumerator ResolveCoroutine { get; }
}

public interface EventOnActor : IResolvable
{
    Actor ActionUser {get; }
}

public interface InstantResolution
{
    void InstantResolve();
    void Undo();
}

