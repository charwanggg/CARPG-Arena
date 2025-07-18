using System;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.VFX;

public interface IWeapon
{
    string Name { get; }
    int BD { get; }
    WeaponData WeaponInfo { get; }
    float ScalingFactor { get; }
    Stat ScalingStat { get; }
    int AD { get; }
    VisualEffect HitVFX { get; }
    AnimationClip BasicAttackAnimation { get; }
    void AssignPlayer(Hero p);
    List<IAction> GetActionList();
    IAction GetTargetedAction(int i, ICharacter t); 
    IAction GetRawAction(int i); 
}