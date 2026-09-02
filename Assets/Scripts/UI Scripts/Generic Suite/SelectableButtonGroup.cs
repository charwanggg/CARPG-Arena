using UnityEngine;
using System.Collections.Generic;
using UnityEngine.Events;

public class SelectableButtonGroup : MonoBehaviour
{
    public List<SelectableButton> buttons;
    private SelectableButton current;
    void Awake()
    {
        if (buttons == null)
        {
            buttons = new List<SelectableButton>();
            return;
        }
        foreach (var btn in buttons)
        {
            btn.Init(this);
        }
    }

    public void AddButton(SelectableButton button)
    {
        if (!buttons.Contains(button))
        {
            buttons.Add(button);
            button.Init(this);
        }
    }
    public void Clear()
    {
        buttons = new List<SelectableButton>();
        current = null;
    }

    public void Select(int index)
    {
        if (index < 0 || index >= buttons.Count)
            return;

        Select(buttons[index]);
    }

    public void Select(SelectableButton button)
    {
        // if (current == button)
        //     return;

        // if (current != null)
        //     current.SetSelected(false);

        // current = button;
        // current.SetSelected(true);
        foreach (var btn in buttons)
        {
            bool isSelected = (btn == button);
            btn.SetSelected(isSelected);
        }

        current = button;
    }
}

public abstract class SelectableButton : MonoBehaviour
{
    protected SelectableButtonGroup group;

    public UnityEvent OnSelectEvent;
    public bool interactable = true;
    public virtual void Init(SelectableButtonGroup group)
    {
        this.group = group;
    }

    public void OnClick()
    {
        group.Select(this);
    }

    public abstract void SetSelected(bool selected);

    public virtual void SetInteractable(bool value)
    {
        interactable = value;
    }
}
