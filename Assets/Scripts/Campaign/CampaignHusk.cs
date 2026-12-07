

using System.Collections.Generic;

public sealed class CampaignHusk
{
    public string instanceID;       // Which individual husk the player owns.
    public string displayName;
    public int skinID;
    public int iconID;
    public ActorStats stats = new();
    private readonly List<CarriedWeapon> carriedWeapons = new();
    public IReadOnlyList<CarriedWeapon> CarriedWeapons => carriedWeapons;
    internal void AddCarriedWeapon(OwnedWeapon weapon)
    {
        carriedWeapons.Add(new CarriedWeapon(weapon));
    }

    internal bool RemoveCarriedWeapon(string weaponIstaneID)
    {
        return carriedWeapons.RemoveAll(a => a.weapon.instanceID == weaponIstaneID) >= 1;

    }

    public HuskBuild ToBuild()
    {
        var build = new HuskBuild
        {
            displayName = displayName,
            skinID = skinID,
            iconID = iconID,
            stats = stats.Copy(),
            useExplicitEquipment = true
        };

        foreach (var carried in carriedWeapons)
            build.weapons.Add(carried.weapon.ToBuildEntry(carried.startingHandsOn));

        return build;
    }

    public bool GrantBonusStats(Stat stat, int bonus)
    {
        return stats.Add(stat, bonus);
    }


}

[System.Serializable]
public sealed class OwnedWeapon
{
    public string instanceID;
    public int weaponID;
    public List<int> socketSkillIDs = new();  // -1 means an empty socket.

    public HuskWeaponBuild ToBuildEntry(int startingHandsOn)
    {
        return new HuskWeaponBuild
        {
            weaponID = weaponID,
            startingHandsOn = startingHandsOn,
            socketSkillIDs = socketSkillIDs == null ? new List<int>() : new List<int>(socketSkillIDs)
        };
    }
}
public sealed class CarriedWeapon
{
    public readonly OwnedWeapon weapon;
    public int startingHandsOn;     // 0 = bagged, 1 = one hand, 2 = both hands.

    public CarriedWeapon(OwnedWeapon weapon)
    {
        this.weapon = weapon;
    }
}
