using TMPro;
using UnityEngine;

public class ActionCountContainer : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    [SerializeField] private ActionCounter[] actionCounters;
    [SerializeField] private TextMeshProUGUI actionCountText;
    private int total;
    private int active;
    private int remaining;
    private ICharacter AssignedCharacter;
    public void InitializeActionCountContainer(Hero c)
    {
        AssignedCharacter = c;
        total = 9;
        UpdateActionCount(c.ActionCount);

        actionCountText.text = c.ActionCount.ToString();
        c.OnActionCountChanged  += (b, a) => {UpdateActionCount(a); actionCountText.text = a.ToString();};
        c.ghost.OnActionCountChanged += (b, a) => UpdateHoveredActionCount(a);
    }
    public void UpdateActionCount(int a)
    {
        active = a;
        for (int i = 0; i < total; i++)
        {
            if (i < a)
            {
                actionCounters[i].SetState(1);
            }
            else
            {
                actionCounters[i].SetState(0);
            }
        }
    }

    public void UpdateHoveredActionCount(int after)
    {
        remaining = after;
        for (int i = 0; i < active; i++)
        {
            if (i >= after)
            {
                actionCounters[i].SetState(2);
            }
            else
            {
                actionCounters[i].SetState(1);
            }
        }
    }
}
