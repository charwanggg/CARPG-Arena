using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[RequireComponent(typeof(CanvasGroup))]
public class WeaponItem : MonoBehaviour,
    IBeginDragHandler,
    IDragHandler,
    IEndDragHandler
{
    [SerializeField] private Image icon;
    private RectTransform rectTransform;
    private Canvas rootCanvas;
    private CanvasGroup canvasGroup;
    private ItemSlot startingSlot;
    private bool wasDropped;
    private bool isDragging;

    public IWeapon Weapon;

    public ItemSlot CurrentSlot { get; private set; }
    public ItemSlot StartingSlot => startingSlot;

    public void Initialize(IWeapon representing)
    {
        Weapon = representing;
        icon.sprite = Weapon.WeaponInfo.sprite;
    }

    private void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
        canvasGroup = GetComponent<CanvasGroup>();
        rootCanvas = GetComponentInParent<Canvas>()?.rootCanvas;

        ItemSlot parentSlot = GetComponentInParent<ItemSlot>();
        if (parentSlot != null)
        {
            parentSlot.SetItemOLD(this);
        }
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (CurrentSlot == null || CurrentSlot.IsLocked)
        {
            isDragging = false;
            return;
        }

        isDragging = true;
        startingSlot = CurrentSlot;
        wasDropped = false;
        canvasGroup.blocksRaycasts = false;

        if (rootCanvas == null)
        {
            rootCanvas = GetComponentInParent<Canvas>()?.rootCanvas;
        }

        if (rootCanvas != null)
        {
            transform.SetParent(rootCanvas.transform, true);
            transform.SetAsLastSibling();
        }
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (!isDragging) return;

        float scaleFactor = rootCanvas != null ? rootCanvas.scaleFactor : 1f;
        rectTransform.anchoredPosition += eventData.delta / scaleFactor;
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (!isDragging) return;

        isDragging = false;
        canvasGroup.blocksRaycasts = true;

        if (!wasDropped && startingSlot != null)
        {
            startingSlot.SetItemOLD(this);
        }

        startingSlot = null;
    }

    public void MarkDropped()
    {
        wasDropped = true;
    }

    public void SetSlot(ItemSlot slot)
    {
        CurrentSlot = slot;
    }
}
