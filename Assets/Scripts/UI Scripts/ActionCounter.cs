using UnityEditor.MPE;
using UnityEngine;
using UnityEngine.UI;

public class ActionCounter : MonoBehaviour
{
    [SerializeField] private Image image;
    [SerializeField] private Color defaultColor;
    [SerializeField] private Color hoveredColor;
    [SerializeField] private Color emptyColor;
    int state;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {

    }

    // Update is called once per frame
    void Update()
    {

    }


    public void SetState(int state)
    {
        image.color = state switch
        {
            0 => emptyColor,
            1 => defaultColor,
            2 => hoveredColor,
            _ => defaultColor
        };
    }
}
