using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class OutlineSelectButton : SelectableButton,
    IPointerEnterHandler,
    IPointerExitHandler,
    IPointerDownHandler,
    IPointerUpHandler,
    IPointerClickHandler
{
    private static readonly int LerpValueId = Shader.PropertyToID("_LerpValue");

    [Header("References")]
    [SerializeField] private Image outline;
    [SerializeField] private Graphic mainGraphic;

    [Header("Outline")]
    [SerializeField] private float outlineAnimationSpeed = 12f;

    [Header("Colors")]
    [SerializeField] private Color defaultColor = Color.white;
    [SerializeField] private Color hoverColor = Color.white;
    [SerializeField] private Color clickedColor = Color.gray;
    [SerializeField] private Color disabledColor = Color.gray;
    [SerializeField] private float colorAnimationSpeed = 12f;

    public bool IsSelected { get; private set; }

    private Material outlineMaterial;
    private bool hovered;
    private bool pressed;
    private bool preselect;

    private void Awake()
    {
        outlineMaterial = new Material(outline.material);
        outline.material = outlineMaterial;

        outline.fillAmount = 0f;
        mainGraphic.color = interactable ? defaultColor : disabledColor;
        SetLerpValue(0f);
    }

    private void Update()
    {
        float targetFill = interactable && IsSelected ? 1f : 0f;
        outline.fillAmount = Mathf.Lerp(
            outline.fillAmount,
            targetFill,
            Time.deltaTime * outlineAnimationSpeed
        );

        SetLerpValue(IsSelected ? 0.4f : 0f);

        Color targetColor = !interactable
            ? disabledColor
            : pressed
                ? clickedColor
                : hovered ? hoverColor : defaultColor;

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

    public void OnPointerExit(PointerEventData eventData)
    {
        hovered = false;
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (!interactable)
            return;

        pressed = true;
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        pressed = false;
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (!interactable)
            return;

        group.Select(this);
    }

    public override void SetSelected(bool selected)
    {
        if (!interactable && selected)
        {
            PreSelect();
            return;
        }

        if (selected)
            OnSelectEvent.Invoke();

        IsSelected = selected;
    }

    public void PreSelect()
    {
        preselect = true;
    }

    public override void SetInteractable(bool value)
    {
        interactable = value;

        if (!interactable)
        {
            hovered = false;
            pressed = false;
            return;
        }

        if (preselect)
        {
            preselect = false;
            SetSelected(true);
        }
    }

    private void SetLerpValue(float value)
    {
        if (outlineMaterial.HasProperty(LerpValueId))
            outlineMaterial.SetFloat(LerpValueId, value);
    }

    private void OnDisable()
    {
        hovered = false;
        pressed = false;
        outline.fillAmount = 0f;
    }

    private void OnDestroy()
    {
        if (outlineMaterial != null)
            Destroy(outlineMaterial);
    }
}
