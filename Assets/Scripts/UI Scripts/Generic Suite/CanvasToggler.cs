using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class CanvasToggler : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    public BasicCanvas mainMenu;
    [SerializeField] private List<BasicCanvas> canvases;
    public int NumCanvases => canvases.Count;
    [SerializeField] private int opened;
    public int CurrOpenedIndex => temporaryCanvas ?? opened;
    public System.Action<int> onToggle;
    [SerializeField] private bool startHidden;

    private int? temporaryCanvas;
    private bool hasSelection;
    
    void Start()
    {
        if (startHidden)
        {
            foreach (BasicCanvas bc in canvases)
            {
                if (bc is SlidingCanvas sc)
                {
                    sc.SnapClosed();
                }
                else
                {
                    bc.Close();
                }
            }
        } 
        else if (!hasSelection)
        {
            ToggleTo(mainMenu != null ? -1 : 0);
        }
            
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    public void ShowTemporaryCanvas(int index)
    {
        if (temporaryCanvas == index) return;
        temporaryCanvas = index;
        ShowCanvas(index);
    }

    public void RestoreSelectedCanvas()
    {
        if (!temporaryCanvas.HasValue) return;
        temporaryCanvas = null;
        Reopen();
    }

    public void Add(BasicCanvas canvas)
    {
        canvas.Close();
        canvases.Add(canvas);
    }

    public void ToggleTo(int ind)
    {
        hasSelection = true;
        opened = ind;
        if (!temporaryCanvas.HasValue)
            ShowCanvas(ind);
    }

    private void ShowCanvas(int ind)
    {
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
