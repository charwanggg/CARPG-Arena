using UnityEngine;
using System.Collections.Generic;

public class SelectableButtonGroup : MonoBehaviour
{
    public List<SelectableButton> buttons;

    private SelectableButton current;

    void Awake()
    {
        foreach (var btn in buttons)
        {
            btn.Init(this);
        }
    }

    public void Select(SelectableButton button)
    {
        if (current == button)
            return;

        if (current != null)
            current.SetSelected(false);

        current = button;
        current.SetSelected(true);
    }
}