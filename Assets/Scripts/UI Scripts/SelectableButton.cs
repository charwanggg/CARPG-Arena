using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class SelectableButton : MonoBehaviour, 
    IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
{
    public Image targetImage;

    public Color normalColor;
    public Color hoverColor;
    public Color pressedColor;
    public Color selectedColor;
    public UnityEvent OnClickEvent;

    private bool isSelected = false;
    private SelectableButtonGroup group;

    public void Init(SelectableButtonGroup g)
    {
        group = g;
        targetImage.color = normalColor;
    }

    public void SetSelected(bool selected)
    {
        isSelected = selected;
        OnClickEvent.Invoke();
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

    public void OnPointerClick(PointerEventData eventData)
    {
        group.Select(this);
    }

    private void UpdateVisual()
    {
        targetImage.color = isSelected ? selectedColor : normalColor;
    }
}