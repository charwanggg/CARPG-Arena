using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

public class SlidingCanvas : BasicCanvas
{
    private Vector2 openPosition;
    private Vector2 closePosition;
    public Vector2 closeDeltaPos = new Vector2(300, 0);
    private CanvasGroup cg;
    public float closeScale = 0.8f;
    public float animDuration = 0.2f;
    public AnimationCurve animCurve;
    public bool IsOpen => isOpen;   
    private bool isOpen;
    private RectTransform rect;
    private float t = 1;
    private Vector3 closeScaleV; 
    private float lastOpenTime;
    public event System.Action OnOpen; 
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Awake()
    {
        rect = GetComponent<RectTransform>();
        cg = GetComponent<CanvasGroup>();

        openPosition = rect.anchoredPosition;
        isOpen = true;

        closePosition = openPosition + closeDeltaPos;
        closeScaleV = new Vector3(closeScale, closeScale, 1f);
    }

    public void SetCloseDeltaPos(Vector2 newDelta)
    {
        closeDeltaPos = newDelta;
        closePosition = openPosition + closeDeltaPos;
    }

    public void SetCloseScale(float newCloseScale)
    {
        closeScale = newCloseScale;
        closeScaleV = new Vector3(closeScale, closeScale, 1f);
    }

    void Update()
    {
        int dir = isOpen ? 1 : -1;

        t += dir * Time.deltaTime / animDuration;
        t = Mathf.Clamp(t, 0, 1);
        float actualT = animCurve.Evaluate(t);

        rect.anchoredPosition = Vector2.Lerp(closePosition, openPosition, actualT);
        rect.localScale = Vector3.Lerp(closeScaleV, rect.localScale, actualT);
        cg.alpha = actualT;

        // Disable only AFTER fully closed
        if (!isOpen && t < 0.00001 && Time.time > lastOpenTime + 1f)
        {
            rect.anchoredPosition = closePosition; // snap cleanly
            gameObject.SetActive(false);
        }
    }

    public override void Open()
    {
        gameObject.SetActive(true);
        cg.blocksRaycasts = true;
        isOpen = true;
        OnOpen?.Invoke();
    }

    public override void Close()
    {
        lastOpenTime = Time.time;
        cg.blocksRaycasts = false;
        isOpen = false;
    }
}
