using System.Collections;
using System.Collections.Generic;
using UnityEngine;


public interface ICharacterSkill
{
    string Name { get; }
    int NumberOfActions {get; }
    SimpleAction GetSkillAction(int i, Hero a);
}
