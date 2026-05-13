using UnityEngine;
using UnityEngine.EventSystems;
using TMPro;
using UnityEngine.UI;
public abstract class Hoverable : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerMoveHandler
{
    [Header("Hover")]
    public float hoverRequiredDuration = 0.5f;
    //[SerializeField] private 

    private float hoverTimer;
    private bool entered;
    private bool opened;
    private float lastMoveTime;
    private Vector2 lastMousePosition;
    void Update()
    {
        if (!entered) return;

        hoverTimer = Time.time - lastMoveTime;
        if (hoverTimer >= hoverRequiredDuration && !opened)
        {
            opened = true;
            ShowHoverInfo(lastMousePosition);
        }
    }

    public abstract void ReadyHoverInfo();
    public abstract void ShowHoverInfo(Vector2 mousePosition);
    public abstract void HideHoverInfo();

    public void OnPointerEnter(PointerEventData eventData)
    {
        entered = true;
        ReadyHoverInfo();
        hoverTimer = 0f;
    }

    public void OnPointerMove(PointerEventData eventData)
    {
        lastMoveTime = Time.time;
        if (opened)
        {
            HideHoverInfo();
            opened = false;
        }

        Vector2 localPoint;
        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
            transform.parent as RectTransform,
            eventData.position,
            eventData.pressEventCamera,
            out localPoint))
        {
            lastMousePosition = localPoint;
        }
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        entered = false;
    }
}
