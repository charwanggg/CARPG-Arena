using UnityEngine;

public class ActionCountContainer : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    private ActionCounter[] actionCounters;
    private int total;
    private int active;
    private int hovered;
    public void InitializeActionCountContainer()
    {
        total = 12;
        actionCounters = new ActionCounter[total];
        for (int i = 0; i < total; i++)
        {
            GameObject g = Instantiate(TokenManager.Instance.ActionCounter, this.transform);
            actionCounters[i] = g.GetComponent<ActionCounter>();
            actionCounters[i].SetAuraActive(false);
        }
    }
    public void UpdateActionCount(int a)
    {
        active = a;
        Debug.Log("AC" + a);
        for (int i = 0; i < total; i++)
        {
            if (i < a)
            {
                actionCounters[i].SetTokenActive(true);
            }
            else
            {
                actionCounters[i].SetTokenActive(false);
            }
        }
    }

    public void UpdateHoveredActionCount(int b, int a)
    {
        hovered = a;
        for (int i = 0; i < total; i++)
        {
            if (i >= a && i < active)
            {
                actionCounters[i].SetAuraActive(true);
            }
            else
            {
                actionCounters[i].SetAuraActive(false);
            }
        }
    }
}
