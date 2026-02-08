using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using TMPro;
using System.Collections;

public class FramedButton : MonoBehaviour,
    IPointerEnterHandler,
    IPointerExitHandler,
    IPointerClickHandler,
    ISelectHandler,
    IDeselectHandler
{
    [SerializeField] private bool isTopLeftBotRight;
    [Header("References")]
    public RectTransform cornerTL;
    public RectTransform cornerBR;
    public TextMeshProUGUI text;

    [Header("Hover")]
    public float cornerHoverOffset = 12f;
    public float hoverTextScale = 1.15f;

    [Header("Click")]
    public float cornerClickInset = 10f;
    public float clickTextScale = 0.85f;
    public float clickAnimTime = 0.1f;
    public UnityEvent OnClickEvent;

    [Header("Animation")]
    public float moveSpeed = 12f;

    Vector2 tlBasePos;
    Vector2 brBasePos;
    Vector3 textBaseScale;

    bool hovered;
    Coroutine clickRoutine;

    void Awake()
    {
        tlBasePos = cornerTL.anchoredPosition;
        brBasePos = cornerBR.anchoredPosition;
        textBaseScale = text.transform.localScale;
    }

    void Update()
    {
        if (clickRoutine != null)
            return;

        Vector2 tlTarget = tlBasePos;
        Vector2 brTarget = brBasePos;
        Vector3 textTarget = textBaseScale;

        if (hovered)
        {
            if (isTopLeftBotRight)
            {
                tlTarget += new Vector2(-cornerHoverOffset, cornerHoverOffset);
                brTarget += new Vector2(cornerHoverOffset, -cornerHoverOffset);
            } 
            else
            {
                tlTarget += new Vector2(cornerHoverOffset, cornerHoverOffset);
                brTarget += new Vector2(-cornerHoverOffset, -cornerHoverOffset);
            }       
            textTarget = textBaseScale * hoverTextScale;
        }

        cornerTL.anchoredPosition = Vector2.Lerp(
            cornerTL.anchoredPosition,
            tlTarget,
            Time.deltaTime * moveSpeed
        );

        cornerBR.anchoredPosition = Vector2.Lerp(
            cornerBR.anchoredPosition,
            brTarget,
            Time.deltaTime * moveSpeed
        );

        text.transform.localScale = Vector3.Lerp(
            text.transform.localScale,
            textTarget,
            Time.deltaTime * moveSpeed
        );
    }

    public void OnPointerEnter(PointerEventData eventData) => hovered = true;
    public void OnPointerExit(PointerEventData eventData) => hovered = false;
    public void OnSelect(BaseEventData eventData) => hovered = true;
    public void OnDeselect(BaseEventData eventData) => hovered = false;
    public void OnPointerClick(PointerEventData eventData)
    {
        if (clickRoutine != null)
            StopCoroutine(clickRoutine);

        clickRoutine = StartCoroutine(ClickAnimation());
    }

    IEnumerator ClickAnimation()
    {
        float t = 0f;

        Vector2 tlClickPos;
        Vector3 brClickPos;
        if (isTopLeftBotRight)
        {
            tlClickPos = tlBasePos + new Vector2(cornerClickInset, -cornerClickInset);
            brClickPos = brBasePos + new Vector2(-cornerClickInset, cornerClickInset);
        } 
        else
        {
            tlClickPos = tlBasePos + new Vector2(-cornerClickInset, -cornerClickInset);
            brClickPos = brBasePos + new Vector2(cornerClickInset, cornerClickInset);
        }
        
        while (t < 1f)
        {
            t += Time.deltaTime / clickAnimTime;

            cornerTL.anchoredPosition = Vector2.Lerp(cornerTL.anchoredPosition, tlClickPos, t);
            cornerBR.anchoredPosition = Vector2.Lerp(cornerBR.anchoredPosition, brClickPos, t);
            text.transform.localScale = Vector3.Lerp(
                text.transform.localScale,
                textBaseScale * clickTextScale,
                t
            );

            yield return null;
        }

        clickRoutine = null;
        OnClickEvent.Invoke();
    }
}
