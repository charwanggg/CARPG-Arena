using System.Collections;
using System.Collections.Generic;
using UnityEngine;


public interface ISkillObj
{
    string SkillName { get; }
    SimpleAction GetSkillAction(IWeapon weapon);
}

public interface ISpellObj : ISkillObj
{
}

public interface IReactionSkillObj
{
    string SkillName { get; }
    Reaction GetSkillReaction(IWeapon weapon);
}

public interface ICustomUI
{
    // event System.Action<Camera> OnOpenUI;
    // event System.Action<Camera> OnCloseUI;
    void OnOpenUI(Camera cam);
    void OnCloseUI(Camera cam);
}
