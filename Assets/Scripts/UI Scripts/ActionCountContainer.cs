using UnityEngine;

public class ActionCountContainer : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    private ActionCounter[] actionCounters;
    private int total;
    void Start()
    {

    }

    // Update is called once per frame
    void Update()
    {

    }

    public void InitializeActionCountContainer()
    {
        total = 12;
        actionCounters = new ActionCounter[total];
        for (int i = 0; i < total; i++)
        {
            GameObject g = Instantiate(TokenManager.Instance.ActionCounter, this.transform);
            actionCounters[i] = g.GetComponent<ActionCounter>();
        }
    }
    public void UpdateActionCount(int hovered, int totalActive)
    {
        for (int i = 0; i < total; i++)
        {
            if (i < totalActive)
            {
                actionCounters[i].SetTokenActive(true);
            }
            else
            {
                actionCounters[i].SetTokenActive(false);
            }
        }
        for (int i = totalActive; i > totalActive - hovered; i--)
        {
            actionCounters[i].SetAuraActive(true);
        }
    }
}
