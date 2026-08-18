using System.Collections.Generic;
using UnityEngine;

public class CanvasToggler : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    public BasicCanvas mainMenu;
    [SerializeField] private List<BasicCanvas> canvases;
    [SerializeField] private int opened;
    public System.Action<int> onToggle;
    
    void Start()
    {
        if (mainMenu != null)
        {
            ToggleTo(-1);
        } 
        else
        {
            ToggleTo(0);
        }
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    public void Add(BasicCanvas canvas)
    {
        canvas.Close();
        canvases.Add(canvas);
    }

    public void ToggleTo(int ind)
    {
        opened = ind;
        if (ind == -1)
        {
            for (int i = 0; i < canvases.Count; i++)
            {
                canvases[i].Close();
            }
            mainMenu?.Open();
        }
        else
        {
            mainMenu?.Close();
            for (int i = 0; i < canvases.Count; i++)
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
        onToggle?.Invoke(ind);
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
