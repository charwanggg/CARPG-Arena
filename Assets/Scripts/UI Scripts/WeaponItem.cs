using UnityEngine;
using UnityEngine.EventSystems;

[RequireComponent(typeof(CanvasGroup))]
public class WeaponItem : MonoBehaviour,
    IBeginDragHandler,
    IDragHandler,
    IEndDragHandler
{
    private RectTransform rectTransform;
    private Canvas rootCanvas;
    private CanvasGroup canvasGroup;
    private ItemSlot startingSlot;
    private bool wasDropped;

    public ItemSlot CurrentSlot { get; private set; }
    public ItemSlot StartingSlot => startingSlot;

    private void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
        canvasGroup = GetComponent<CanvasGroup>();
        rootCanvas = GetComponentInParent<Canvas>()?.rootCanvas;

        ItemSlot parentSlot = GetComponentInParent<ItemSlot>();
        if (parentSlot != null)
        {
            parentSlot.SetItem(this);
        }
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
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
        float scaleFactor = rootCanvas != null ? rootCanvas.scaleFactor : 1f;
        rectTransform.anchoredPosition += eventData.delta / scaleFactor;
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        canvasGroup.blocksRaycasts = true;

        if (!wasDropped && startingSlot != null)
        {
            startingSlot.SetItem(this);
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
