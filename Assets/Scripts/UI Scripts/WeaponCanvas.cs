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
    [SerializeField] WeaponButtonsMenu weaponButtonMenuPrefab;
    private Dictionary<IWeapon, WeaponButtonsMenu> weaponsInBag;
    private PlayerController pc;
    public void InitializeWeaponSelector(Hero character, PlayerController p)
    {
        AssignedCharacter = character;
        weaponsInBag = new Dictionary<IWeapon, WeaponButtonsMenu>();
        pc = p;
        InstantiateWeaponCards(pc);
        UpdateWeaponSelector(pc);

        character.ghost.OnWeaponsInHandChanged +=() => UpdateWeaponSelectorGhost();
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

    public void UpdateWeaponSelectorGhost()
    {
        int i = 0;
        Debug.Log("Update");
        foreach (IWeapon weapon in weaponsInBag.Keys)
        {
            if (!AssignedCharacter.ghost.CurrentState.Hands.Contains(weapon))
            {
                weaponsInBag[weapon].transform.SetParent(weaponsInBagLayout);
            }   
        }

        foreach (IWeapon weapon in AssignedCharacter.ghost.CurrentState.Hands)
        {
            weaponsInBag[weapon].transform.SetParent(i == 0 ? weapon1CanvasLayout : weapon2CanvasLayout, false);
            i++;
        }
    }
}
