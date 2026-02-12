using UnityEngine;
using UnityEngine.EventSystems;
using System.Collections;

public class WeaponSwapper : MonoBehaviour,
    IPointerEnterHandler,
    IPointerExitHandler,
    IPointerClickHandler
{
    public CanvasToggler ct;
    [Header("Scale")]
    public float baseScale = 1f;
    public float hoverScale = 1.1f;
    public float clickScale = 0.85f;

    [Header("Timings")]
    public float hoverLerpSpeed = 10f;
    public float clickDuration = 0.15f;

    private RectTransform rect;
    private Coroutine clickRoutine;
    private bool isHovering;
    private bool isClicking;
    private int curr;

    void Awake()
    {
        rect = GetComponent<RectTransform>();
        rect.localScale = Vector3.one * baseScale;
        curr = 0;
    }

    void Update()
    {
        if (isClicking) return;

        float target = isHovering ? hoverScale : baseScale;
        rect.localScale = Vector3.Lerp(
            rect.localScale,
            Vector3.one * target,
            Time.deltaTime * hoverLerpSpeed
        );
    }

    private void Toggle()
    {
        curr = curr == 0 ? 1 : 0;
        ct.ToggleTo(curr);
    }
    public void OnPointerEnter(PointerEventData eventData)
    {
        isHovering = true;
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        isHovering = false;
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (clickRoutine != null)
            StopCoroutine(clickRoutine);

        clickRoutine = StartCoroutine(ClickAnimation());
        Toggle();
    }

    private IEnumerator ClickAnimation()
    {
        isClicking = true;

        Vector3 startScale = rect.localScale;
        Vector3 squishScale = Vector3.one * clickScale;

        Quaternion startRot = rect.localRotation;
        Quaternion endRot = startRot * Quaternion.Euler(0, 0, -180f);

        float t = 0f;

        // Squish + rotate
        while (t < 1f)
        {
            t += Time.deltaTime / clickDuration;
            rect.localScale = Vector3.Lerp(startScale, squishScale, t);
            rect.localRotation = Quaternion.Slerp(startRot, endRot, t);
            yield return null;
        }

        // Return to base scale
        t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / clickDuration;
            rect.localScale = Vector3.Lerp(squishScale, Vector3.one * baseScale, t);
            yield return null;
        }

        rect.localScale = Vector3.one * baseScale;
        rect.localRotation = endRot;

        isClicking = false;
    }
}