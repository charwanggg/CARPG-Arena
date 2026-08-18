using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class ColoredSelectableButton : SelectableButton, 
    IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
{
    public Image targetImage;

    public Color normalColor;
    public Color hoverColor;
    public Color pressedColor;
    public Color selectedColor;
    private bool isSelected = false;
    public override void Init(SelectableButtonGroup g)
    {
        group = g;
        targetImage.color = normalColor;
    }

    public override void SetSelected(bool selected)
    {
        isSelected = selected;
        if (isSelected)
        {
            OnSelectEvent.Invoke();
        }
        UpdateVisual();
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (!isSelected)
            targetImage.color = hoverColor;
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (!isSelected)
            targetImage.color = normalColor;
    }

    public virtual void OnPointerClick(PointerEventData eventData)
    {
        group.Select(this);
    }

    private void UpdateVisual()
    {
        targetImage.color = isSelected ? selectedColor : normalColor;
    }
}
