using System.Collections.Generic;
using UnityEngine;

public class WeaponSelector : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    Hero AssignedCharacter;
    [SerializeField] CanvasToggler canvasToggler;
    [SerializeField] Transform weaponCardContainer;
    [Header("Prefabs")]
    [SerializeField] WeaponCard weaponCardPrefab;
    [SerializeField] UnderlineButton buttonPrefab;
    UnderlineButton[] weaponButtons;

    public void InitializeWeaponSelector(Hero character, PlayerController pc)
    {
        AssignedCharacter = character;
        UpdateWeaponSelector(pc);
    }
    public void UpdateWeaponSelector(PlayerController pc)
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
            WeaponCard g = Instantiate(weaponCardPrefab, weaponCardContainer);
            g.InitializeWeaponCard(pc, weapon, i + 1);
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
            WeaponCard g = Instantiate(weaponCardPrefab, weaponCardContainer);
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
    
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
