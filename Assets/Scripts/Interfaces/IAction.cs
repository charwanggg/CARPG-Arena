using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;


public interface Action : IHandlesInput, ICharacterResolvable
{
    string Name { get; }
    string Description { get; }
    int ActionCost { get; }
    int STMCost { get; }
    bool IsAttack { get; }
    int TargetRange {get; }
    GameObject Token { get; }
    List<IActionBit> Bits { get; }
    Action Copy(); 
}

public interface ICharacterResolvable : IResolvable
{
    IActor Actor { get; }
}

public interface IResolvable
{
    IEnumerator ResolveCoroutine { get; }
}

public interface InstantResolution
{
    void InstantResolve();
    void Undo();
}