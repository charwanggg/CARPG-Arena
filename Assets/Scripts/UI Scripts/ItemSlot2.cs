using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class ItemSlot2 : ColoredSelectableButton
{
    public IWeapon CurrentItem { get; private set; }
    
    [SerializeField] private Image weaponIcon;
    [SerializeField] private Transform handPipParent;
    [SerializeField] private GameObject handPipPrefab;

    private List<HandPip> handPips;
    public int NumOfHands {get; private set;}
    public bool IsLocked { get; private set; }

    public void SetLocked(bool locked)
    {
        IsLocked = locked;
    }

    public System.Action OnPipClick;

    public override void OnPointerClick(PointerEventData eventData)
    {
        if (IsLocked)
        {
            base.OnPointerClick(eventData);
            return;
        }

        OnPipClick?.Invoke();
    }

    public void AddHand()
    {
        if (NumOfHands == CurrentItem.MaxHands)
        {
            ResetHand();
        }
        else
        {
            NumOfHands++;
            for (int i = 0; i < handPips.Count; i++)
            {
                if (i < NumOfHands)
                {
                    handPips[i].SetCharged(true);
                }
                else
                {
                    handPips[i].SetCharged(false);
                }
            }
        }
        //Light up the first Hand Pip
    }

    public void ResetHand()
    {
        NumOfHands = 0;
        foreach (HandPip hp in handPips)
        {
            hp.SetCharged(false);
        }
    }

    public void SetItem(IWeapon weapon)
    {
        CurrentItem = weapon;
        weaponIcon.sprite = weapon.WeaponInfo.sprite;
        handPips = new List<HandPip>();

        for (int i = 0; i < weapon.MaxHands; i++)
        {
            GameObject hpg = Instantiate(handPipPrefab, handPipParent);
            HandPip hp = hpg.GetComponent<HandPip>();
            hp.SetCharged(false);
            handPips.Add(hp);
        }
    }

    // public void SetCanvasToggler(CanvasToggler ct, int i, WeaponButtonsMenu weaponButtonsMenu)
    // {
        

    //     Debug.Log("Listenner Set");
    // }

}
