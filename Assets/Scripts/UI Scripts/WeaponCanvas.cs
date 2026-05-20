using System.Collections.Generic;
using UnityEngine;

public class WeaponCanvas : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    private Hero AssignedCharacter;
    [SerializeField] Transform weaponsInBagLayout;
    [SerializeField] Transform weapon1CanvasLayout;
    [SerializeField] Transform weapon2CanvasLayout;

    [Header("Prefabs")]
    [SerializeField] WeaponCard weaponCardPrefab;
    [SerializeField] WeaponButtonsMenu weaponButtonMenuPrefab;
    private Dictionary<IWeapon, WeaponButtonsMenu> weaponsInBag;

    public void InitializeWeaponSelector(Hero character, PlayerController pc)
    {
        AssignedCharacter = character;
        weaponsInBag = new Dictionary<IWeapon, WeaponButtonsMenu>();
        InstantiateWeaponCards(pc);
        UpdateWeaponSelector(pc);
    }

    public void InstantiateWeaponCards(PlayerController pc)
    {
        int i = 0;
        foreach (IWeapon weapon in AssignedCharacter.Inventory)
        {
            if (weapon != null)
            {
                WeaponButtonsMenu g = Instantiate(weaponButtonMenuPrefab, weaponsInBagLayout);
                g.Initialize(weapon, pc);
                weaponsInBag[weapon] = g;
                i++;
            }
        }
    }
    public void UpdateWeaponSelector(PlayerController pc)
    {
        int i = 0;
        foreach (IWeapon weapon in AssignedCharacter.Hands)
        {
            weaponsInBag[weapon].transform.SetParent(i == 0 ? weapon1CanvasLayout : weapon2CanvasLayout, false);
            i++;
        }
    }
}
