using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "Weapon Registry", menuName = "CARPG/Weapons/Weapon Registry")]
public class WeaponRegistry : ScriptableObject
{
    [SerializeField] private List<WeaponData> weapons = new();
    [SerializeField] private List<BasicWeapon> prefabs = new();

    private Dictionary<int, WeaponData> weaponsByID;
    private Dictionary<int, BasicWeapon> prefabsByID;

    public IReadOnlyList<WeaponData> Weapons => weapons;
    public IReadOnlyList<BasicWeapon> Prefabs => prefabs;

    public bool Contains(int weaponID)
    {
        return TryGet(weaponID, out _);
    }

    public WeaponData GetByID(int weaponID)
    {
        TryGet(weaponID, out WeaponData weapon);
        return weapon;
    }

    public bool TryGet(int weaponID, out WeaponData weapon)
    {
        EnsureLookupIsBuilt();
        return weaponsByID.TryGetValue(weaponID, out weapon);
    }

    public BasicWeapon GetPrefabByID(int weaponID)
    {
        TryGetPrefab(weaponID, out BasicWeapon prefab);
        return prefab;
    }

    public bool TryGetPrefab(int weaponID, out BasicWeapon prefab)
    {
        EnsureLookupIsBuilt();
        return prefabsByID.TryGetValue(weaponID, out prefab);
    }

    private void OnEnable()
    {
        RebuildLookup();
    }

    private void OnValidate()
    {
        RebuildLookup();
    }

    private void EnsureLookupIsBuilt()
    {
        if (weaponsByID == null || prefabsByID == null)
        {
            RebuildLookup();
        }
    }

    private void RebuildLookup()
    {
        weaponsByID = new Dictionary<int, WeaponData>();
        prefabsByID = new Dictionary<int, BasicWeapon>();

        if (weapons == null)
        {
            weapons = new List<WeaponData>();
        }

        for (int i = 0; i < weapons.Count; i++)
        {
            WeaponData weapon = weapons[i];
            if (weapon == null)
            {
                Debug.LogWarning($"{name} contains a null weapon at index {i}.", this);
                continue;
            }

            if (!weaponsByID.TryAdd(weapon.id, weapon))
            {
                Debug.LogError($"Weapon ID {weapon.id} appears more than once in {name}.", this);
            }
        }

        if (prefabs == null)
        {
            prefabs = new List<BasicWeapon>();
        }

        for (int i = 0; i < prefabs.Count; i++)
        {
            BasicWeapon prefab = prefabs[i];
            if (prefab == null)
            {
                Debug.LogWarning($"{name} contains a null weapon prefab at index {i}.", this);
                continue;
            }

            WeaponData weaponData = prefab.WeaponInfo;
            if (weaponData == null)
            {
                Debug.LogError($"Weapon prefab '{prefab.name}' has no WeaponData reference.", prefab);
                continue;
            }

            if (!weapons.Contains(weaponData))
            {
                Debug.LogError($"Weapon prefab '{prefab.name}' references '{weaponData.name}', which is not in {name}.", prefab);
                continue;
            }

            if (!prefabsByID.TryAdd(weaponData.id, prefab))
            {
                Debug.LogError($"More than one weapon prefab uses ID {weaponData.id} in {name}.", this);
            }
        }
    }
}
