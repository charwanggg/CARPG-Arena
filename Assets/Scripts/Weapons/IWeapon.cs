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
    WeaponAttack BasicAttack {get; }
    float ScalingFactor { get; }
    Stat ScalingStat { get; }
    int AD { get; }
    int ATK { get; }
    int Range {get; }
    int InHand {get; } //0 Left, 1 Right, 2 Both, -1 Neither
    int MaxHands {get; }
    int RequiredHands {get;}
    int xA { get; }
    float BlockNegation { get; }
    int ParryReduction { get; }
    int MaxSkillsKnown { get; }
    void TriggerHitVFX(Vector3 pos);
    Transform ObjectTransform {get; }
    void AssignPlayer(Hero p);
    void EquipTo(Hero p, Transform Hand, int handID);
    void Unequip();
    IReadOnlyList<ISkillObj> SkillObjs { get; }
    IReadOnlyList<IReactionSkillObj> ReactionSkillObjs {get; }
    public void AddSkill(GameObject g);
    SimpleAction GetAction(int i);
    Reaction GetReaction(int i);
}
