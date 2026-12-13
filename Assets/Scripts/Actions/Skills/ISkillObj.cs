using System.Collections;
using System.Collections.Generic;
using UnityEngine;


public interface ISkill
{
    // Only skills outside the playable registry can omit their data.
    SkillData Data { get; }
    string SkillName { get; }
}

public interface ISkillObj : ISkill
{
    SimpleAction GetSkillAction(IWeapon weapon);
}

public interface ISpellObj : ISkillObj
{
}

public interface IReactionSkillObj : ISkill
{
    Reaction GetSkillReaction(IWeapon weapon);
}

public interface ICustomUI
{
    // event System.Action<Camera> OnOpenUI;
    // event System.Action<Camera> OnCloseUI;
    void OnOpenUI(Camera cam);
    void OnCloseUI(Camera cam);
}
