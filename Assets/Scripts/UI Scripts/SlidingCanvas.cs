using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

public class SlidingCanvas : MonoBehaviour
{
    private Vector2 openPosition;
    private Vector2 closePosition;
    public Vector2 closeDeltaPos = new Vector2(300, 0);
    public float closeScale = 0.8f;
    public float animDuration = 0.2f;
    public AnimationCurve animCurve;
    private bool isOpen;
    private RectTransform rect;
    private float t = 1;
    private Vector3 closeScaleV; 
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Awake()
    {
        rect = GetComponent<RectTransform>();

        openPosition = rect.anchoredPosition;
        isOpen = true;

        closePosition = openPosition + closeDeltaPos;
        closeScaleV = new Vector3(closeScale, closeScale, 1f);
    }

    void Update()
    {
        int dir = isOpen ? 1 : -1;

        t += dir * Time.deltaTime / animDuration;
        t = Mathf.Clamp(t, 0, 1);
        float actualT = animCurve.Evaluate(t);

        rect.anchoredPosition = Vector2.Lerp(closePosition, openPosition, actualT);
        rect.localScale = Vector3.Lerp(closeScaleV, Vector3.one, actualT);

        // Disable only AFTER fully closed
        if (!isOpen && t < 0.00001)
        {
            rect.anchoredPosition = closePosition; // snap cleanly
            gameObject.SetActive(false);
        }
    }

    public void Open()
    {
        gameObject.SetActive(true);
        isOpen = true;
    }

    public void Close()
    {
        isOpen = false;
    }
}
