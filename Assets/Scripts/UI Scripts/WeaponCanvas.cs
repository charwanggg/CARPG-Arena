using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using Unity.VisualScripting;
using UnityEngine;

public class WeaponCanvas : MonoBehaviour, IBagService
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    private Hero AssignedCharacter;

    [Header("Prefabs")]
    [SerializeField] WeaponButtonsMenu weaponButtonMenuPrefab;
    [SerializeField] private NarrativeCanvas narrativeCanvas;
    private Dictionary<IWeapon, WeaponButtonsMenu> weaponsInBag;
    private Dictionary<IWeapon, ItemSlot2> weaponSlots;
    private PlayerController pc;
    private CanvasToggler canvasToggler;
    private bool locked = false;
    private RectTransform itemSlotContainerRect;
    private Vector2 itemSlotContainerStartPosition;
    private const float UnlockedOffset = 18f;
    private const float PositionLerpSpeed = 10f;

    private void Awake()
    {
        itemSlotContainerRect = ItemSlotContainer as RectTransform;
        if (itemSlotContainerRect != null)
        {
            itemSlotContainerStartPosition = itemSlotContainerRect.anchoredPosition;
        }
        
    }

    private void Update()
    {
        if (!locked)
        {
            pc.InputPrompts.UpdateText($"<sprite name=\"RightClick\"> Confirm  ({HandsAssigned}/{pc.AssignedCharacter.HandSize})");
            ///assignHandsText.text = $"Assign Hands ({HandsAssigned}/{pc.AssignedCharacter.HandSize})";
        }

        Vector2 offset = locked ? Vector2.zero : Vector2.up * UnlockedOffset;
        float lerpAmount = Mathf.Clamp01(Time.unscaledDeltaTime * PositionLerpSpeed);
        itemSlotContainerRect.anchoredPosition = Vector2.Lerp(
            itemSlotContainerRect.anchoredPosition,
            itemSlotContainerStartPosition + offset,
            lerpAmount);
    }

    private const int NarrativeCanvasIndex = 1;
    private Coroutine pendingNarrativeClose;
    private bool nextResolvableStartAddRepeatNumber;
    public void InitializeWeaponSelector(Hero character, PlayerController p, CanvasToggler canvasToggle)
    {
        if (AssignedCharacter?.ghost != null)
        {
            AssignedCharacter.ghost.OnWeaponsInHandChanged -= RecalibrateWeaponHandPips;
        }

        AssignedCharacter = character;
        weaponsInBag = new Dictionary<IWeapon, WeaponButtonsMenu>();
        weaponSlots = new Dictionary<IWeapon, ItemSlot2>();
        pc = p;
        canvasToggler = canvasToggle;
        InstantiateWeaponCards(pc);
        UpdateWeaponSelector(pc);
        AssignedCharacter.ghost.OnWeaponsInHandChanged += RecalibrateWeaponHandPips;
        RecalibrateWeaponHandPips();
        SetLocked(true);

        DuelManager.Instance.OnBeginResolve += () =>
        {
            CancelPendingNarrativeClose();
            canvasToggler.ShowTemporaryCanvas(NarrativeCanvasIndex);
        };

        
        DuelManager.Instance.OnResolvablePrepared += (a) =>
        {
            
            if (a is SimpleAction sa)
            {
                string descrip = $"{sa.ActionUser.Name} uses {sa.ActionName}!";
                if (descrip == narrativeCanvas.CurrText)
                {
                    nextResolvableStartAddRepeatNumber = true;
                }
                else
                {
                    narrativeCanvas.Play(descrip);
                }
            }
        };

        DuelManager.Instance.OnResolvableStart += (a) =>
        {
            if (nextResolvableStartAddRepeatNumber)
            {
                narrativeCanvas.AddRepeatNumber();
                nextResolvableStartAddRepeatNumber = false;
            }
        };

        DuelManager.Instance.OnTurnPrompted += (a) =>
        {
            CancelPendingNarrativeClose();
            canvasToggler.ShowTemporaryCanvas(NarrativeCanvasIndex);
            string descrip = $"{a.Name}'s Turn!";
            narrativeCanvas.Play(descrip);
            // Hero-specific UI objects are disabled when another controlled hero is selected.
            // Run the restore delay on the persistent controller so it still completes for
            // inactive heroes and their action canvases are ready when selected again.
            pendingNarrativeClose = pc.StartCoroutine(WaitThenCloseNarrative());
        };
    }


    private void CancelPendingNarrativeClose()
    {
        if (pendingNarrativeClose == null) return;
        pc.StopCoroutine(pendingNarrativeClose);
        pendingNarrativeClose = null;
    }

    private IEnumerator WaitThenCloseNarrative()
    {
        yield return new WaitForSeconds(0.7f);
        pendingNarrativeClose = null;
        narrativeCanvas.Clear();
        canvasToggler.RestoreSelectedCanvas();
    }
    private void OnDestroy()
    {
        if (AssignedCharacter?.ghost != null)
        {
            AssignedCharacter.ghost.OnWeaponsInHandChanged -= RecalibrateWeaponHandPips;
        }
    }

    public void InstantiateWeaponCards(PlayerController pc)
    {
        int i = 0;
        int offset = canvasToggler.NumCanvases;
        foreach (IWeapon weapon in AssignedCharacter.Inventory)
        {
            if (weapon != null)
            {
                ItemSlot2 itemSlot = Instantiate(itemSlotPrefab, ItemSlotContainer);
                pc.PlayerCanvas.HeroToUI[AssignedCharacter].MenuButtonGroup.AddButton(itemSlot);
                itemSlot.SetItem(weapon);

                WeaponButtonsMenu g = Instantiate(weaponButtonMenuPrefab, this.transform);
                BasicCanvas bc = g.GetComponent<BasicCanvas>();
                g.Initialize(weapon, pc, AssignedCharacter);

                canvasToggler.Add(bc);

                // itemSlot.SetCanvasToggler(canvasToggler, i + 1);
                int d = i + offset;
                itemSlot.OnSelectEvent.AddListener(() => {
                        canvasToggler.ToggleTo(d);
                        pc.PlayerCanvas.HeroSpecificUI.SetCurrentButtonGroup(g.actionsButtonGroup);
                    });
                itemSlot.OnPipClick +=() => ItemSlotClick(itemSlot);

                weaponsInBag[weapon] = g;
                weaponSlots[weapon] = itemSlot;
                i++;
            }
        }

        pc.PlayerCanvas.HeroToUI[AssignedCharacter].MenuButtonGroup.Select(0);
    }
    public void UpdateWeaponSelector(PlayerController pc)
    {
        int i = 0;
        foreach (KeyValuePair<IWeapon, int> weaponHands in AssignedCharacter.Hands)
        {
            if (weaponHands.Value < 1) continue;
            IWeapon weapon = weaponHands.Key;
            // weaponsInBag[weapon].transform.SetParent(i == 0 ? weapon1CanvasLayout : weapon2CanvasLayout, false);
            i++;
        }
    }

    // public void UpdateWeaponSelectorGhost()
    // {
    //     int i = 0;
    //     Debug.Log("Update");
    //     foreach (IWeapon weapon in weaponsInBag.Keys)
    //     {
    //         if (!AssignedCharacter.ghost.CurrentState.Hands.Contains(weapon))
    //         {
    //             weaponsInBag[weapon].transform.SetParent(weaponsInBagLayout);
    //         }   
    //     }

    //     foreach (IWeapon weapon in AssignedCharacter.ghost.CurrentState.Hands)
    //     {
    //         weaponsInBag[weapon].transform.SetParent(i == 0 ? weapon1CanvasLayout : weapon2CanvasLayout, false);
    //         i++;
    //     }
    // }



    [SerializeField] private Transform ItemSlotContainer;
    [SerializeField] private ItemSlot2 itemSlotPrefab;
    public void SetLocked(bool b)
    {
        locked = b;
        if (weaponSlots == null) return;

        if (b)
        {
            RecalibrateWeaponHandPips();
        }

        foreach (ItemSlot2 slot in weaponSlots.Values)
        {
            if (!b) slot.ResetHand();
            slot.SetLocked(b);
        }

        if (!b)
        {
            pc.InputPrompts.Show("");
        }
        else
        {
        
        }
    }

    private void RecalibrateWeaponHandPips()
    {
        if (weaponSlots == null) return;

        foreach (ItemSlot2 slot in weaponSlots.Values)
        {
            slot.ResetHand();
        }

        if (AssignedCharacter?.ghost.CurrentState.Hands == null) return;

        foreach (KeyValuePair<IWeapon, int> weaponInHand in AssignedCharacter.ghost.CurrentState.Hands)
        {
            if (weaponInHand.Key != null && weaponSlots.TryGetValue(weaponInHand.Key, out ItemSlot2 slot))
            {
                for (int i = 0; i < weaponInHand.Value; i++)
                {
                    slot.AddHand();
                }
            }
        }
    }

    public int HandsAssigned
    {
        get
        {
            int ret = 0;
            foreach (ItemSlot2 slot in weaponSlots.Values)
            {
                ret += slot.NumOfHands;
            }
            return ret;
        }
    }

    public void ItemSlotClick(ItemSlot2 slot)
    {
        if (!weaponSlots.TryGetValue(slot.CurrentItem, out _))
        {
            return;
        }

        if (HandsAssigned < pc.AssignedCharacter.HandSize)
        {
            slot.AddHand();
        }
        else
        {
            if (slot.NumOfHands > 0)
            {
                slot.ResetHand();
            }
        }
        

 
    }

    public Dictionary<IWeapon, int> GetWeaponHandDictionary()
    {
        Dictionary<IWeapon, int> weaponHandDictionary = new Dictionary<IWeapon, int>();
        if (weaponSlots == null) return weaponHandDictionary;

        foreach (KeyValuePair<IWeapon, ItemSlot2> weaponSlot in weaponSlots)
        {
            weaponHandDictionary.Add(weaponSlot.Key, weaponSlot.Value.NumOfHands);
        }

        return weaponHandDictionary;
    }

}
