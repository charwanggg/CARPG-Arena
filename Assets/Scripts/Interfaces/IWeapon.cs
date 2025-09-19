using System;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.VFX;

public interface IWeapon
{
    string Name { get; }
    int BD { get; }
    Hero Owner { get; }
    WeaponData WeaponInfo { get; }
    float ScalingFactor { get; }
    Stat ScalingStat { get; }
    int AD { get; }
    int ATK { get; }
    VisualEffect HitVFX { get; }
    AnimationClip BasicAttackAnimation { get; }
    void AssignPlayer(Hero p);
    List<IAction> GetActionList();
    List<ISkillObj> GetSkillObjects();
    IAction GetRawAction(int i); 
}