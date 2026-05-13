using System.Collections;
using UnityEngine;

public class BasicActionsCanvas : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    public SelectableButtonGroup buttonGroup;
    private bool initialized = false;
    void Start()
    {
    }

    public void Initialize()
    {
        initialized = true;
        StartCoroutine(SelectAfterFrame());
    }

    private IEnumerator SelectAfterFrame()
    {
        yield return null; // Wait for the end of the frame
        buttonGroup.Select(0);
    } 
    // Update is called once per frame
    void Update()
    {
        
    }

    void OnEnable()
    {
        if (initialized)
        {
            Debug.Log("Initialized lollll");
            buttonGroup.Select(0);
        }
    }
}
