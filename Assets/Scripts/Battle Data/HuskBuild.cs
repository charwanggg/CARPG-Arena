using System;
using System.Collections.Generic;

/// <summary>A portable starting loadout for one husk. IDs refer to shared game definitions.</summary>
[System.Serializable]
public sealed class HuskBuild
{
    public const int CurrentSchemaVersion = 3;
    public int schemaVersion = CurrentSchemaVersion;
    public string displayName;
    // Zero-based indices into ActorData.ColorVariations and ActorData.Icon.
    public int skinID;
    public int iconID;
    public ActorStats stats = new();
    public bool useExplicitEquipment; // An empty weapon list starts the husk unarmed.
    public List<HuskWeaponBuild> weapons = new List<HuskWeaponBuild>();

    [Serializable]
    private sealed class LegacyStats
    {
        public ActorStats baseStats;
        public LegacyBonuses statBonuses;
    }

    // Version 2 JSON stored additions to five. Translate those only at import.
    [Serializable]
    private sealed class LegacyBonuses
    {
        public int _VIT, _END, _STR, _DEX, _MAG, _SPD, _DFS, _RES;

        public ActorStats ReadStats()
        {
            int Read(int bonus)
            {
                if (bonus < 0)
                    throw new ArgumentException($"Invalid legacy stat bonus {bonus}.");
                return checked(ActorStats.HuskBaseStat + bonus);
            }

            try
            {
                return new ActorStats(ActorStats.DefaultMaxLevel, Read(_VIT), Read(_END), Read(_STR), Read(_DEX),
                    Read(_MAG), Read(_SPD), Read(_DFS), Read(_RES));
            }
            catch (OverflowException e)
            {
                throw new ArgumentException("Legacy stat bonus is too large.", e);
            }
        }
    }

    internal HuskBuild Copy()
    {
        var copy = (HuskBuild)MemberwiseClone();
        copy.stats = stats?.Copy() ?? new ActorStats();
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

        var build = new HuskBuild { schemaVersion = 1 };
        UnityEngine.JsonUtility.FromJsonOverwrite(json, build);
        if (build.schemaVersion == 1 || build.schemaVersion == 2)
        {
            var legacy = new LegacyStats();
            UnityEngine.JsonUtility.FromJsonOverwrite(json, legacy);
            build.stats = legacy.statBonuses?.ReadStats() ?? legacy.baseStats ?? build.stats;
            build.schemaVersion = CurrentSchemaVersion;
        }
        if (build.schemaVersion != CurrentSchemaVersion)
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

    // Indexed by socket. Each entry is a registry build skill ID, or -1 for an empty socket.
    public List<int> socketSkillIDs = new List<int>();
}
