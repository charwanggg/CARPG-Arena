using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class BagMenu : MonoBehaviour, IBagService
{
    [SerializeField] private List<ItemSlot> Hands;
    [SerializeField] private List<ItemSlot> Bag;
    [SerializeField] private Transform BagContainer;
    [SerializeField] private ItemSlot itemSlotPrefab;
    
    [SerializeField] private WeaponItem weaponItemPrefab;
    private bool locked;
    private readonly List<RectTransform> handSlotRects = new List<RectTransform>();
    private readonly List<Vector2> handSlotStartPositions = new List<Vector2>();
    private RectTransform bagContainerRect;
    private Vector2 bagContainerStartPosition;
    private const float UnlockedOffset = 18f;
    private const float PositionLerpSpeed = 10f;
    // Start is called once before the first execution of Update after the MonoBehaviour is created

    public List<IWeapon> GetBag()
    {
        List<IWeapon> ret = Bag.Select(i => i.CurrentItem.Weapon).ToList();
        return ret;
    }

    public List<IWeapon> GetHands()
    {
        List<IWeapon> ret = Hands.Select(i => i.CurrentItem.Weapon).ToList();
        return ret;
    }

    public void SetLocked(bool locked)
    {
        this.locked = locked;
        if (Hands != null)
        {
            foreach (ItemSlot slot in Hands)
            {
                if (slot != null) slot.SetLocked(locked);
            }
        }
        if (Bag != null)
        {
            foreach (ItemSlot slot in Bag)
            {
                if (slot != null) slot.SetLocked(locked);
            }
        }
    }
    public void Initialize(Hero a)
    {
        Bag = new List<ItemSlot>();
        for (int i = 0; i < a.BagSize; i++)
        {
            ItemSlot itSlot = Instantiate(itemSlotPrefab, BagContainer);
            itSlot.SetLocked(locked);
            Bag.Add(itSlot);
        }
        for (int i = 0; i < a.HandSize; i++)
        {
            IWeapon w = a.Hands[i];
            if (w != null)
            {
                WeaponItem wi = Instantiate(weaponItemPrefab);
                wi.Initialize(w);
                Hands[i].SetItem(wi);
            }
        }

        for (int i = 0; i < a.BagSize; i++)
        {
            IWeapon w = a.Bag[i];
            if (w != null)
            {
                WeaponItem wi = Instantiate(weaponItemPrefab);
                wi.Initialize(w);
                Bag[i].SetItem(wi);
            }
        }
    }
    void Start()
    {
        foreach (ItemSlot slot in Hands)
        {
            if (slot == null) continue;
            RectTransform slotRect = slot.GetComponent<RectTransform>();
            if (slotRect == null) continue;
            handSlotRects.Add(slotRect);
            handSlotStartPositions.Add(slotRect.anchoredPosition);
        }

        bagContainerRect = BagContainer as RectTransform;
        if (bagContainerRect != null)
        {
            bagContainerStartPosition = bagContainerRect.anchoredPosition;
        }
    }

    // Update is called once per frame
    void Update()
    {
        Vector2 offset = locked ? Vector2.zero : Vector2.up * UnlockedOffset;
        float lerpAmount = Mathf.Clamp01(Time.unscaledDeltaTime * PositionLerpSpeed);

        for (int i = 0; i < handSlotRects.Count; i++)
        {
            handSlotRects[i].anchoredPosition = Vector2.Lerp(
                handSlotRects[i].anchoredPosition,
                handSlotStartPositions[i] + offset,
                lerpAmount);
        }

        if (bagContainerRect != null)
        {
            bagContainerRect.anchoredPosition = Vector2.Lerp(
                bagContainerRect.anchoredPosition,
                bagContainerStartPosition + offset,
                lerpAmount);
        }
    }
}
