using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class SwapButton : ClassicButton,
    IPointerEnterHandler,
    IPointerExitHandler,
    IPointerDownHandler,
    IPointerUpHandler,
    IPointerClickHandler,
    ISelectHandler,
    IDeselectHandler,
    ISubmitHandler
{
    [Header("References")]
    [SerializeField] private Graphic targetGraphic;

    [Header("Colors")]
    [SerializeField] private Color defaultColor = Color.white;
    [SerializeField] private Color hoveredColor = Color.white;
    [SerializeField] private Color pressedColor = Color.gray;

    [Header("Scale")]
    [SerializeField] private float defaultScale = 1f;
    [SerializeField] private float pressedScale = 0.9f;

    [Header("Animation")]
    [SerializeField, Min(0f)] private float transitionSpeed = 12f;
    [SerializeField, Min(0.01f)] private float spinDuration = 0.3f;
    [SerializeField, Min(0f)] private float inputLockDuration = 0.15f;

    private bool hovered;
    private bool pressed;
    private Quaternion defaultRotation;
    private float currentSpinAngle;
    private float targetSpinAngle;
    private float inputLockedUntil;
    private Coroutine spinRoutine;

    private bool IsInputLocked => Time.unscaledTime < inputLockedUntil;

    private void Awake()
    {
        if (targetGraphic == null)
        {
            Debug.LogError($"{nameof(SwapButton)} on {name} requires a target graphic.", this);
            return;
        }

        defaultRotation = targetGraphic.rectTransform.localRotation;
        ApplyVisualsImmediately();
    }

    private void Update()
    {
        if (targetGraphic == null)
            return;

        Color targetColor = pressed
            ? pressedColor
            : hovered && interactable ? hoveredColor : defaultColor;
        float targetScale = pressed ? pressedScale : defaultScale;
        float t = 1f - Mathf.Exp(-transitionSpeed * Time.unscaledDeltaTime);

        targetGraphic.color = Color.Lerp(targetGraphic.color, targetColor, t);
        targetGraphic.rectTransform.localScale = Vector3.Lerp(
            targetGraphic.rectTransform.localScale,
            Vector3.one * targetScale,
            t
        );
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (interactable)
            hovered = true;
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        hovered = false;
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (interactable
            && !IsInputLocked
            && eventData.button == PointerEventData.InputButton.Left)
            pressed = true;
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        pressed = false;
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (interactable && eventData.button == PointerEventData.InputButton.Left)
            Click();
    }

    public void OnSelect(BaseEventData eventData)
    {
        if (interactable)
            hovered = true;
    }

    public void OnDeselect(BaseEventData eventData)
    {
        hovered = false;
        pressed = false;
    }

    public void OnSubmit(BaseEventData eventData)
    {
        if (interactable)
            Click();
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

    public void Click()
    {
        if (IsInputLocked)
            return;

        inputLockedUntil = Time.unscaledTime + inputLockDuration;
        OnClickEvent.Invoke();

        if (targetGraphic == null)
            return;

        targetSpinAngle += 360f;
        if (spinRoutine == null)
            spinRoutine = StartCoroutine(Spin());
    }

    private IEnumerator Spin()
    {
        while (!Mathf.Approximately(currentSpinAngle, targetSpinAngle))
        {
            float degreesPerSecond = 360f / spinDuration;
            currentSpinAngle = Mathf.MoveTowards(
                currentSpinAngle,
                targetSpinAngle,
                degreesPerSecond * Time.unscaledDeltaTime
            );
            targetGraphic.rectTransform.localRotation =
                defaultRotation * Quaternion.Euler(0f, 0f, currentSpinAngle);
            yield return null;
        }

        // Every queued turn ends at the original orientation. Reset the angle so
        // it cannot grow indefinitely after repeated clicks.
        currentSpinAngle = 0f;
        targetSpinAngle = 0f;
        inputLockedUntil = 0f;
        targetGraphic.rectTransform.localRotation = defaultRotation;
        spinRoutine = null;
    }

    private void ApplyVisualsImmediately()
    {
        targetGraphic.color = defaultColor;
        targetGraphic.rectTransform.localScale = Vector3.one * defaultScale;
    }

    private void OnDisable()
    {
        hovered = false;
        pressed = false;

        if (spinRoutine != null)
        {
            StopCoroutine(spinRoutine);
            spinRoutine = null;
        }

        currentSpinAngle = 0f;
        targetSpinAngle = 0f;

        if (targetGraphic != null)
        {
            targetGraphic.rectTransform.localRotation = defaultRotation;
            ApplyVisualsImmediately();
        }
    }
}
