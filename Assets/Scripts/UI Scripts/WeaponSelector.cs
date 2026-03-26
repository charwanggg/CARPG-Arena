using System.Collections.Generic;
using UnityEngine;

public class WeaponSelector : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    Hero AssignedCharacter;
    [SerializeField] CanvasToggler canvasToggler;
    [SerializeField] Transform weaponsInBagLayout;
    [SerializeField] Transform weapon1CanvasLayout;
    [SerializeField] Transform weapon2CanvasLayout;

    [Header("Prefabs")]
    [SerializeField] WeaponCard weaponCardPrefab;
    [SerializeField] UnderlineButton buttonPrefab;
    UnderlineButton[] weaponButtons;
    private Dictionary<IWeapon, WeaponCard> weaponsInBag;

    public void InitializeWeaponSelector(Hero character, PlayerController pc)
    {
        AssignedCharacter = character;
        weaponsInBag = new Dictionary<IWeapon, WeaponCard>();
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
                WeaponCard g = Instantiate(weaponCardPrefab, weaponsInBagLayout);
                g.InitializeWeaponCard(pc, weapon, i + 1);
                weaponsInBag[weapon] = g;
                i++;
            }
        }
    }
    public void UpdateWeaponSelector(PlayerController pc)
    {
        int i = 0;
        // for (i = transform.childCount - 1; i >= 0; i--)
        // {
        //     Destroy(transform.GetChild(i).gameObject);
        // }

        // i = 0;
        // // canvasToggler.canvases = new SlidingCanvas[AssignedCharacter.Hands.Count];
        // // weaponButtons = new UnderlineButton[AssignedCharacter.Hands.Count];

        foreach (IWeapon weapon in AssignedCharacter.Hands)
        {
            weaponsInBag[weapon].transform.SetParent(i == 0 ? weapon1CanvasLayout : weapon2CanvasLayout);
            i++;
        }
    }

    public void InitializeWeaponSelectorForReactions(Hero character, PlayerController pc)
    {
        AssignedCharacter = character;
        UpdateWeaponSelectorForReactions(pc);
    }
    public void UpdateWeaponSelectorForReactions(PlayerController pc)
    {
        int i = 0;
        for (i = transform.childCount - 1; i >= 0; i--)
        {
            Destroy(transform.GetChild(i).gameObject);
        }

        i = 0;
        canvasToggler.canvases = new SlidingCanvas[AssignedCharacter.Hands.Count];
        weaponButtons = new UnderlineButton[AssignedCharacter.Hands.Count];
        foreach (IWeapon weapon in AssignedCharacter.Hands)
        {
            WeaponCard g = Instantiate(weaponCardPrefab, weaponsInBagLayout);
            g.InitializeWeaponCardForReactions(pc, weapon, i + 1);
            UnderlineButton newButton = Instantiate(buttonPrefab, this.transform);

            canvasToggler.canvases[i] = g.GetComponent<SlidingCanvas>();
            canvasToggler.canvases[i].SetCloseDeltaPos(new Vector2(0, -300));
            canvasToggler.canvases[i].SetCloseScale(1f);
            weaponButtons[i] = newButton; 

            newButton.SetText(weapon.WeaponInfo.name);
            int d = i;
            newButton.OnClickEvent.AddListener(() => {
                canvasToggler.ToggleTo(d);
            });
            
            i++;
        }
        canvasToggler.mainMenu = canvasToggler.canvases[0];
        canvasToggler.ToggleTo(0);
    }
}
