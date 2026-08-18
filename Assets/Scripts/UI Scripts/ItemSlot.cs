using UnityEngine;
using UnityEngine.EventSystems;

public class ItemSlot : MonoBehaviour, IDropHandler
{
    public WeaponItem CurrentItem { get; private set; }
    
    public bool IsLocked { get; private set; }

    public void SetLocked(bool locked)
    {
        IsLocked = locked;
    }

    private void Awake()
    {
        WeaponItem childItem = GetComponentInChildren<WeaponItem>(true);
        if (childItem != null)
        {
            SetItemOLD(childItem);
        }
    }

    public void OnDrop(PointerEventData eventData)
    {
        if (IsLocked) return;

        WeaponItem draggedItem = eventData.pointerDrag?.GetComponent<WeaponItem>();
        if (draggedItem == null)
        {
            return;
        }

        ItemSlot sourceSlot = draggedItem.StartingSlot;
        if (sourceSlot != null && sourceSlot.IsLocked) return;

        if (sourceSlot == this)
        {
            SetItemOLD(draggedItem);
            draggedItem.MarkDropped();
            return;
        }

        WeaponItem displacedItem = CurrentItem;

        if (sourceSlot != null)
        {
            sourceSlot.ClearItem(draggedItem);
        }

        SetItemOLD(draggedItem);

        if (displacedItem != null && sourceSlot != null)
        {
            sourceSlot.SetItemOLD(displacedItem);
        }

        draggedItem.MarkDropped();
    }

    public void SetItem(IWeapon weapon)
    {
        
    }
    public void SetItemOLD(WeaponItem item)
    {
        CurrentItem = item;
        item.SetSlot(this);
        item.transform.SetParent(transform, false);

        RectTransform itemRect = item.GetComponent<RectTransform>();
        itemRect.anchoredPosition = Vector2.zero;
    }

    private void ClearItem(WeaponItem item)
    {
        if (CurrentItem == item)
        {
            CurrentItem = null;
        }
    }
}
