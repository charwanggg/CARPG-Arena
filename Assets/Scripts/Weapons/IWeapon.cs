using System;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.VFX;

public interface IWeapon
{
    string WeaponName { get; }
    int BD { get; }
    Hero Owner { get; }
    WeaponData WeaponInfo { get; }
    float ScalingFactor { get; }
    Stat ScalingStat { get; }
    int AD { get; }
    int ATK { get; }
    float BlockNegation { get; }
    float ParryNegation { get; }
    VisualEffect HitVFX { get; }
    VisualEffect SlashVFX { get; }
    AnimationClip BasicAttackAnimation { get; }
    void AssignPlayer(Hero p);
    List<ISkillObj> GetSkillObjects();
    List<IReactionSkillObj> GetReactionSkillObjects();
    IAction GetAction(int i);
    IReaction GetReaction(int i);
}