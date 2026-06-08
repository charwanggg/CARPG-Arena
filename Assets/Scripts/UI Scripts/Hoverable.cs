using UnityEngine;
using UnityEngine.EventSystems;
using TMPro;
using UnityEngine.UI;
public abstract class Hoverable : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [Header("Hover")]
    public float hoverRequiredDuration = 0.25f;
    //[SerializeField] private 

    private float hoverTimer;
    private bool entered;
    private bool opened;
    private float enteredTime;
    private Vector2 lastMousePosition;
    void Update()
    {
        if (!entered) return;

        hoverTimer = Time.time - enteredTime;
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
        enteredTime = Time.time;
        ReadyHoverInfo();
        hoverTimer = 0f;
    }

    // public void OnPointerMove(PointerEventData eventData)
    // {
    //     Vector2 localPoint;
    //     if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
    //         transform.parent as RectTransform,
    //         eventData.position,
    //         eventData.pressEventCamera,
    //         out localPoint))
    //     {
    //         lastMousePosition = localPoint;
    //     }
    // }

    public void OnPointerExit(PointerEventData eventData)
    {
        entered = false;
        if (opened)
        {
            HideHoverInfo();
            opened = false;
        }
    }
}
