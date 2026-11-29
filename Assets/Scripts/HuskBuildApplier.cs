using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

public static class HuskBuildApplier
{
    /// <summary>Applies a finalized starting build after the hero's ActorData has been assigned.</summary>
    public static void Apply(Hero hero, HuskBuild build, WeaponRegistry weaponRegistry, SkillRegistry skillRegistry, ActorData definition = null)
    {
        if (hero == null) throw new ArgumentNullException(nameof(hero));
        if (build == null) throw new ArgumentNullException(nameof(build));
        if (weaponRegistry == null) throw new ArgumentNullException(nameof(weaponRegistry));
        if (skillRegistry == null) throw new ArgumentNullException(nameof(skillRegistry));
        definition = definition != null ? definition : hero.ActorData;
        if (definition == null) throw new InvalidOperationException("A build needs an actor definition.");
        var resolved = ResolveEquipment(hero, build, weaponRegistry, skillRegistry, out var startingHands);

        // Keep clones inactive until their authored skills are installed, including bagged weapons.
        var staging = new GameObject("Husk build equipment");
        staging.SetActive(false);
        var inventory = new List<IWeapon>(resolved.Count);
        try
        {
            foreach (var item in resolved)
            {
                var weapon = Object.Instantiate(item.prefab, staging.transform);
                weapon.UsesBuildSkills = true;
                weapon.AssignPlayer(hero);
                weapon.gameObject.SetActive(false);
                foreach (var prefab in item.skills)
                    weapon.AddSkill(Object.Instantiate(prefab, weapon.transform));
                inventory.Add(weapon);
            }

            if (build.baseStats != null) hero.ApplyStartingStats(build.baseStats);
            hero.AssignActorData(definition, build);
            foreach (var oldWeapon in hero.Hands.Keys)
            {
                oldWeapon.Unequip();
                Object.Destroy(((BasicWeapon)oldWeapon).gameObject);
            }
            while (staging.transform.childCount > 0)
                staging.transform.GetChild(0).SetParent(hero.transform, false);
            hero.InitializeInventory(inventory, startingHands);
        }
        finally
        {
            Object.Destroy(staging);
        }
    }

    internal static void Validate(Hero prefab, HuskBuild build, WeaponRegistry weapons, SkillRegistry skills)
    {
        if (build?.baseStats == null || build.weapons == null)
            throw new ArgumentException("A finalized hero roster entry needs stats and a weapon list.");
        ResolveEquipment(prefab, build, weapons, skills, out _);
    }

    private static List<(BasicWeapon prefab, List<GameObject> skills)> ResolveEquipment(Hero hero,
        HuskBuild build, WeaponRegistry weaponRegistry, SkillRegistry skillRegistry, out List<int> startingHands)
    {
        if (build.schemaVersion != 1) throw new ArgumentException($"Unsupported build version {build.schemaVersion}.");

        if (build.baseStats != null) ValidateStartingStats(build.baseStats);
        int capacity = hero.HandSize + (build.baseStats?.HeroBagSize ?? hero.BagSize);
        if (build.weapons != null && build.weapons.Count > capacity)
            throw new ArgumentException($"Build has more weapons than the hero's {capacity} inventory slots.");
        startingHands = new List<int>();
        long totalHands = 0;
        bool compatibleHands = true;
        var resolved = new List<(BasicWeapon prefab, List<GameObject> skills)>();
        foreach (var entry in build.weapons ?? new List<HuskWeaponBuild>())
        {
            if (entry == null || !weaponRegistry.TryGetPrefab(entry.weaponID, out var prefab))
                throw new ArgumentException($"Unknown or missing weapon ID {entry?.weaponID}.");
            int hands = entry.startingHandsOn;
            startingHands.Add(hands);
            totalHands += hands;
            if (hands != 0 && (hands < prefab.RequiredHands || hands > prefab.MaxHands))
                compatibleHands = false;
            resolved.Add((prefab, ResolveSkills(entry, prefab, skillRegistry)));
        }

        if (!compatibleHands || totalHands != hero.HandSize) startingHands = null;
        return resolved;
    }

    private static void ValidateStartingStats(ActorStats stats)
    {
        foreach (Stat stat in Enum.GetValues(typeof(Stat)))
            if (stats.Get(stat) < 0) throw new ArgumentException($"{stat} cannot be negative.");
        if (80L + 8L * stats.VIT > int.MaxValue || 75L + 5L * stats.END > int.MaxValue ||
            50L + 2L * stats.RES > int.MaxValue)
            throw new ArgumentException("Starting stats exceed the supported resource range.");
    }

    private static List<GameObject> ResolveSkills(HuskWeaponBuild entry, BasicWeapon weapon, SkillRegistry registry)
    {
        var skills = new List<GameObject>();
        int spells = 0, regular = 0;
        if (entry.socketSkillIDs == null) return skills;
        if (entry.socketSkillIDs.Count > weapon.MaxSkillsKnown + weapon.SpellSlots)
            throw new ArgumentException($"Too many sockets for weapon {entry.weaponID}.");
        foreach (int id in entry.socketSkillIDs)
        {
            if (id == -1) continue;
            var prefab = registry.GetBuildSkill(id, weapon.WeaponInfo.weaponType);
            if (prefab == null)
                throw new ArgumentException($"Weapon {entry.weaponID} cannot resolve skill {id} for its weapon type.");
            if (prefab.TryGetComponent<ISpellObj>(out _)) spells++;
            else if (prefab.TryGetComponent<ISkillObj>(out _) || prefab.TryGetComponent<IReactionSkillObj>(out _)) regular++;
            else throw new ArgumentException($"Prefab for skill {id} has no skill component.");
            if (spells > weapon.SpellSlots || regular > weapon.MaxSkillsKnown)
                throw new ArgumentException($"Skill {id} exceeds the capacity of weapon {entry.weaponID}.");
            skills.Add(prefab);
        }
        return skills;
    }
}
