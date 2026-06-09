using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;


public abstract class SimpleAction : IHandlesInput, ICharacterResolvable
{
    public abstract string Name { get; }
    public abstract string Description { get; }
    public abstract int ActionCost { get; }
    public abstract int STMCost { get; }
    public abstract bool IsAttack { get; }
    public abstract int TargetRange {get; }
    public abstract GameObject Token { get; }
    public abstract List<IActionBit> Bits { get; }
    public abstract SimpleAction Copy();
    public abstract IInputHandler GetInputHandler();
    public abstract bool isInputComplete { get; }
    public abstract IActor Actor { get; }
    public abstract IEnumerator ResolveCoroutine { get; }
}

public abstract class WeaponAction : SimpleAction
{
    public IWeapon Weapon { get; protected set; }
    public Hero Owner {get; protected set; }
}

public abstract class SpellAction : WeaponAction
{
    public float SpellEffectiveness {get; protected set; }
    public virtual int Damage {get;}
    public abstract void ApplySpellChargeEffect();
}

public interface ICharacterResolvable : IResolvable
{
    IActor Actor { get; }
}

public interface IResolvable
{
    IEnumerator ResolveCoroutine { get; }
}

public interface ConditionTrigger : IResolvable
{
    IActor Actor {get; }
}

public interface InstantResolution
{
    void InstantResolve();
    void Undo();
}
