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
        if (build.weapons != null)
        {
            foreach (var weapon in build.weapons)
                LegacySkillIDs.UpgradeSockets(weapon?.socketSkillIDs);
        }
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

    // Indexed by socket. Each entry is a SkillData ID, or -1 for an empty socket.
    public List<int> socketSkillIDs = new List<int>();
}

// Early builds and campaign inventories used explicit IDs before these skills had data assets.
internal static class LegacySkillIDs
{
    public static void UpgradeSockets(List<int> sockets)
    {
        if (sockets == null) return;
        for (int i = 0; i < sockets.Count; i++)
            sockets[i] = Resolve(sockets[i]);
    }

    public static int Resolve(int id) => id switch
    {
        1000 => 22, // Almighty Shove
        1001 => 17, // Anger Issues
        1002 => 28, // Blunt End Strike
        1003 => 19, // Massive Clonker
        1004 => 101, // Rogue Step
        1005 => 16, // Warcry
        1006 => 33, // Bullet Lance
        1007 => 31, // Crosscourt
        1008 => 40, // Doll's Pin
        1009 => 102, // Grand Arc
        1010 => 103, // Heavy Ballistics
        1011 => 104, // Jacks
        1012 => 35, // Kinetic Salvo
        1013 => 38, // Obsidian Rain
        1014 => 32, // Shot Volley
        1015 => 41, // Sparkling Firework
        1016 => 39, // The Missile
        1017 => 34, // Wake of Bullets
        1018 => 36, // Wild Barrage
        1019 => 105, // Killrange
        1020 => 47, // Hunting Scent
        1021 => 99, // Coldball
        1022 => 88, // Galestep
        1023 => 79, // Holy Ritual
        1024 => 72, // Ignition
        1025 => 95, // Monsoon
        1026 => 85, // Nature's Light
        1027 => 71, // Wild Blaze
        1028 => 87, // Wyrmwind
        1029 => 73, // Inner Flame
        1030 => 76, // Accelerate
        1031 => 75, // The Storm
        1032 => 78, // Reflecting Refractor
        1033 => 92, // Omega Blast
        1034 => 74, // Bouncing Jolt
        1035 => 66, // Concuss
        1036 => 60, // Inferno
        1037 => 62, // Plasma
        1038 => 80, // Iron Bastion
        _ => id
    };
}
