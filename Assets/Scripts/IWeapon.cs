using System;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;

public interface IWeapon
{
    string name { get; }
    int BD { get; }
    float scalingFactor { get; }
    Stat scalingStat { get; }
    int AD { get; }
    int range { get; }
    void AssignPlayer(Hero p);
    List<IAction> GetActionList();
    IAction GetTargetedAction(int i, ICharacter t); 
    IAction GetRawAction(int i); 
}