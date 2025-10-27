using System.Collections;
using System.Collections.Generic;
using UnityEngine;


public interface ISkillObj
{
    string SkillName { get; }
    IAction GetSkillAction(IWeapon weapon);
}

public interface IReactionSkillObj
{
    string SkillName { get; }
    IReaction GetSkillReaction(IWeapon weapon);
}
