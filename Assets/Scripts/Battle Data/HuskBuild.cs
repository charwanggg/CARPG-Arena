using System;
using System.Collections.Generic;

/// <summary>A portable starting loadout for one husk. IDs refer to shared game definitions.</summary>
[System.Serializable]
public sealed class HuskBuild
{
    public int schemaVersion = 1;
    public string huskDefinitionID;
    public string displayName;
    // Zero-based indices into ActorData.ColorVariations and ActorData.Icon.
    public int skinID;
    public int iconID;
    public ActorStats baseStats; // Omitted stats preserve the hero's starting values.
    public List<HuskWeaponBuild> weapons = new List<HuskWeaponBuild>();

    internal HuskBuild Copy()
    {
        var copy = (HuskBuild)MemberwiseClone();
        copy.weapons = weapons?.ConvertAll(w => w == null ? null : new HuskWeaponBuild {
            weaponID = w.weaponID, startingHandsOn = w.startingHandsOn,
            socketSkillIDs = w.socketSkillIDs == null ? null : new List<int>(w.socketSkillIDs)
        });
        return copy;
    }

    public static HuskBuild FromJson(string json)
    {
        if (string.IsNullOrWhiteSpace(json) || !json.TrimStart().StartsWith("{", StringComparison.Ordinal))
            throw new ArgumentException("Expected a JSON object.");

        var build = new HuskBuild();
        UnityEngine.JsonUtility.FromJsonOverwrite(json, build);
        if (build.schemaVersion != 1)
            throw new ArgumentException($"Unsupported husk build version {build.schemaVersion}.");
        return build;
    }
}

/// <summary>One weapon copy in a build. Copies of the same weapon can have different orbs.</summary>
[Serializable]
public sealed class HuskWeaponBuild
{
    public int weaponID; // WeaponData.id

    // 0 = bagged, 1 = one hand, 2 = both hands. List order is inventory order.
    public int startingHandsOn;

    // Indexed by socket. Each entry is a SkillData.SkillID, or -1 for an empty socket.
    public List<int> socketSkillIDs = new List<int>();
}
