using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Events;
using UnityEngine.UI;

public class OutlineButton : ClassicButton,
    IPointerEnterHandler,
    IPointerExitHandler,
    IPointerDownHandler,
    IPointerUpHandler,
    IPointerClickHandler,
    ISelectHandler,
    IDeselectHandler
{
    [Header("References")]
    [SerializeField] protected Image outline;
    [SerializeField] private Graphic mainGraphic;

    [Header("Hover")]
    [SerializeField] private float outlineAnimationSpeed = 12f;

    [Header("Click")]
    [SerializeField] private Color defaultColor = Color.white;
    [SerializeField] private Color clickedColor = Color.gray;
    [SerializeField] private Color disabledColor = Color.gray;
    [SerializeField] private float colorAnimationSpeed = 12f;
    private bool hovered;
    private bool pressed;

    protected virtual void Awake()
    {
        OnClickEvent ??= new UnityEvent();
        outline.fillAmount = 0f;
        mainGraphic.color = interactable ? defaultColor : disabledColor;
    }

    protected virtual void Update()
    {
        float targetFill = interactable && hovered ? 1f : 0f;
        outline.fillAmount = Mathf.Lerp(
            outline.fillAmount,
            targetFill,
            Time.deltaTime * outlineAnimationSpeed
        );

        Color targetColor = !interactable
            ? disabledColor
            : pressed ? clickedColor : defaultColor;
        mainGraphic.color = Color.Lerp(
            mainGraphic.color,
            targetColor,
            Time.deltaTime * colorAnimationSpeed
        );
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (!interactable)
            return;

        hovered = true;
    }

    public void OnPointerExit(PointerEventData eventData) => hovered = false;

    public void OnSelect(BaseEventData eventData)
    {
        if (!interactable)
            return;

        hovered = true;
    }

    public void OnDeselect(BaseEventData eventData) => hovered = false;

    public void OnPointerDown(PointerEventData eventData)
    {
        if (!interactable)
            return;

        pressed = true;
    }

    public void OnPointerUp(PointerEventData eventData) => pressed = false;

    public void OnPointerClick(PointerEventData eventData)
    {
        if (!interactable)
            return;

        OnClickEvent.Invoke();
    }

    public override void SetInteractable(bool value)
    {
        base.SetInteractable(value);

        if (!interactable)
        {
            hovered = false;
            pressed = false;
        }
    }

    protected virtual void OnDisable()
    {
        hovered = false;
        pressed = false;
    }
}


public abstract class ClassicButton : MonoBehaviour
{
    public UnityEvent OnClickEvent;
    public bool interactable = true;
    public virtual void SetInteractable(bool value)
    {
        interactable = value;
    }
}
