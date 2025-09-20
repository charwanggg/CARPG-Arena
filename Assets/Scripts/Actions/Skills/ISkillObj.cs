using System.Collections;
using System.Collections.Generic;
using UnityEngine;


public interface ISkillObj
{
    string Name { get; }
    IAction GetSkillAction(IWeapon weapon);
}

public interface IReactionSkillObj
{
    string Name { get; }
    IReaction GetSkillReaction(IWeapon weapon);
}
