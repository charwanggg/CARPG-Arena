using UnityEngine;

public class CanvasToggler : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    public SlidingCanvas mainMenu;
    public SlidingCanvas[] canvases;
    private int opened;
    
    void Start()
    {
        if (mainMenu != null)
        {
            ToggleTo(-1);
        }
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    public void ToggleTo(int ind)
    {
        opened = ind;
        if (ind == -1)
        {
            mainMenu.Open();
            for (int i = 0; i < canvases.Length; i++)
            {
                canvases[i].Close();
            }

        }
        else
        {
            mainMenu.Close();
            for (int i = 0; i < canvases.Length; i++)
            {
                if (i == ind)
                {
                    canvases[i].Open();
                }
                else
                {
                    canvases[i].Close();
                }
            }
        }
    }

    public void Hide()
    {
        foreach (SlidingCanvas sc in canvases)
        {
            sc.Close();
        }
    }
    public void Reopen()
    {
        ToggleTo(opened);
    }
}
