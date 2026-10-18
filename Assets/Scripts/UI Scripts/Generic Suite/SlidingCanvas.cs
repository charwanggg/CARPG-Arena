using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(CanvasGroup))]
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
    private Vector3 openScaleV;
    private Vector3 closeScaleV;
    private bool initialized;
    public event System.Action OnOpen; 
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Awake()
    {
        EnsureInitialized();
    }

    private void EnsureInitialized()
    {
        if (initialized)
        {
            return;
        }

        rect = GetComponent<RectTransform>();
        cg = GetComponent<CanvasGroup>();

        openPosition = rect.anchoredPosition;
        openScaleV = rect.localScale;
        isOpen = true;

        closePosition = openPosition + closeDeltaPos;
        closeScaleV = new Vector3(closeScale, closeScale, 1f);
        initialized = true;
    }

    public void SetCloseDeltaPos(Vector2 newDelta)
    {
        EnsureInitialized();
        closeDeltaPos = newDelta;
        closePosition = openPosition + closeDeltaPos;
    }

    public void SetCloseScale(float newCloseScale)
    {
        EnsureInitialized();
        closeScale = newCloseScale;
        closeScaleV = new Vector3(closeScale, closeScale, 1f);
    }

    void Update()
    {
        int dir = isOpen ? 1 : -1;

        if (animDuration <= 0f)
        {
            t = isOpen ? 1f : 0f;
        }
        else
        {
            t += dir * Time.deltaTime / animDuration;
        }
        t = Mathf.Clamp(t, 0, 1);
        ApplyVisualState();

        if (!isOpen && t <= 0f)
        {
            gameObject.SetActive(false);
        }
    }

    private void ApplyVisualState()
    {
        float actualT = animCurve != null && animCurve.length > 0
            ? animCurve.Evaluate(t)
            : t;

        rect.anchoredPosition = Vector2.LerpUnclamped(closePosition, openPosition, actualT);
        rect.localScale = Vector3.LerpUnclamped(closeScaleV, openScaleV, actualT);
        cg.alpha = Mathf.Clamp01(actualT);
    }

    public override void Open()
    {
        EnsureInitialized();
        gameObject.SetActive(true);
        cg.blocksRaycasts = true;
        isOpen = true;
        OnOpen?.Invoke();
    }

    public override void Close()
    {
        EnsureInitialized();
        cg.blocksRaycasts = false;
        isOpen = false;
    }

    public void SnapClosed()
    {
        EnsureInitialized();
        isOpen = false;
        t = 0f;
        cg.blocksRaycasts = false;
        ApplyVisualState();
    }
}
