using System.Collections;
using System.Collections.Generic;
using UnityEngine;


public interface ICharacterSkill
{
    string Name { get; }
    int NumberOfActions {get; }
    IAction GetSkillAction(int i, Hero a);
}