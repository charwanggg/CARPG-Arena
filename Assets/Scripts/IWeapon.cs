using System;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;

public interface IWeapon
{
    string Name { get; }
    int BD { get; }
    float ScalingFactor { get; }
    Stat ScalingStat { get; }
    int AD { get; }
    void AssignPlayer(Hero p);
    List<IAction> GetActionList();
    IAction GetTargetedAction(int i, ICharacter t); 
    IAction GetRawAction(int i); 
}