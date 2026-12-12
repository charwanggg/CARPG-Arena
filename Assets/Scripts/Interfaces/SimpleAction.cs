using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;


public abstract class SimpleAction : IHandlesInput, ICharacterResolvable
{
    public abstract string ActionName { get; }
    public abstract string Description { get; }
    public abstract ResourceCost BaseCost { get; }
    public ResourceCost Cost => modifiedCost ?? BaseCost;
    public abstract bool IsAttack { get; }
    public abstract int TargetRange {get; }
    public abstract GameObject Token { get; }
    public abstract List<IActionBit> Bits { get; }
    public abstract SimpleAction Copy();
    public abstract IInputHandler GetInputHandler();
    public abstract bool isInputComplete { get; }
    public abstract Actor ActionUser { get; }
    public abstract IEnumerator ResolveCoroutine { get; }
    // Null until this action has a codec for all of its selected choices.
    public virtual IChoiceCodec ChoiceCodec => null;
    // Null means this action has no network encoding yet.
    public virtual ActionPayload? ToPayload() => null;
    private ResourceCost? modifiedCost;

    public void ModifyActionCount(int amt)
    {
        ResourceCost cost = Cost;
        cost.ActionCount = Mathf.Max(0, cost.ActionCount - amt);
        modifiedCost = cost;
    }
}

public abstract class WeaponAction : SimpleAction
{
    public IWeapon Weapon { get; protected set; }
    public Actor Owner {get; protected set; }

    protected ActionPayload? BuildWeaponPayload(int actionIndex)
    {
        IChoiceCodec codec = ChoiceCodec;
        if (ActionUser?.DuelID == null || ActionUser.Inventory == null || codec == null || !isInputComplete)
            return null;

        int sourceIndex = Array.FindIndex(ActionUser.Inventory,
            weapon => ReferenceEquals(weapon, Weapon));
        if (sourceIndex < 0) return null;

        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        codec.Write(this, writer);
        writer.Flush();

        return new ActionPayload
        {
            actorDuelID = ActionUser.DuelID.Value,
            sourceIndex = sourceIndex,
            actionIndex = actionIndex,
            data = stream.ToArray()
        };
    }
}

public abstract class SkillAction : WeaponAction
{
    public ISkillObj SourceSkill { get; protected set; }

    public override ActionPayload? ToPayload()
    {
        IChoiceCodec codec = ChoiceCodec;
        if (ActionUser?.DuelID == null || codec == null || !isInputComplete)
            return null;

        GetSourceAndActionIndex(out int sourceIndex, out int actionIndex);

        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        codec.Write(this, writer);
        writer.Flush();

        return new ActionPayload
        {
            actorDuelID = ActionUser.DuelID.Value,
            sourceIndex = sourceIndex,
            actionIndex = actionIndex,
            data = stream.ToArray()
        };
    }

    public void GetSourceAndActionIndex(out int sourceIndex, out int actionIndex)
    {
        if (Weapon == null || SourceSkill == null || ActionUser?.Inventory == null)
            throw new InvalidOperationException("Skill action has no weapon, source skill, or actor inventory");

        sourceIndex = Array.FindIndex(ActionUser.Inventory,
            weapon => ReferenceEquals(weapon, Weapon));
        if (sourceIndex < 0)
            throw new InvalidOperationException("Skill action weapon is not in the actor's inventory");

        for (int skillIndex = 0; skillIndex < Weapon.SkillObjs.Count; skillIndex++)
        {
            if (ReferenceEquals(Weapon.SkillObjs[skillIndex], SourceSkill))
            {
                actionIndex = skillIndex + 1; // GetAction(0) is the basic attack.
                return;
            }
        }

        throw new InvalidOperationException("Skill action source skill is not on its weapon");
    }
}

public abstract class SpellAction : SkillAction, IDamaging
{
    public float SpellEffectiveness {get; protected set; }
    public abstract float Damage(int ind = 0);
    public abstract void ApplySpellChargeEffect();
}

public interface ICharacterResolvable : IResolvable
{
    Actor ActionUser { get; }
}

public interface IResolvable
{
    IEnumerator ResolveCoroutine { get; }
}

public interface EventOnActor : IResolvable
{
    Actor ActionUser {get; }
}

public interface InstantResolution
{
    void InstantResolve();
    void Undo();
}

