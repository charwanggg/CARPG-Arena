using System;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.VFX;

public interface IWeapon
{
    string WeaponName { get; }
    int BD { get; }
    Actor Owner { get; }
    WeaponData WeaponInfo { get; }
    WeaponAttack BasicAttack {get; }
    float ScalingFactor { get; }
    Stat ScalingStat { get; }
    int AD { get; }
    int ATK { get; }
    int Range {get; }
    int MaxHands {get; }
    int RequiredHands {get;}
    int xA { get; }
    float BlockNegation { get; }
    int ParryReduction { get; }
    int MaxSkillsKnown { get; }
    void TriggerHitVFX(Vector3 pos);
    Transform ObjectTransform {get; }
    void AssignPlayer(Actor a);
    void EquipToHero(Hero p, Transform Hand, int handID);
    void EquipTo(Actor a);
    void Unequip();
    IReadOnlyList<ISkillObj> SkillObjs { get; }
    IReadOnlyList<IReactionSkillObj> ReactionSkillObjs {get; }
    public void AddSkill(GameObject g);
    SimpleAction GetAction(int i);
    List<SimpleAction> GetAllActions();
    Reaction GetReaction(int i);
}
