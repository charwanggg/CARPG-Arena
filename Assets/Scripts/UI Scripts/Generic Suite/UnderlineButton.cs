using System;
using System.Collections;
using TMPro;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class UnderlineButton : MonoBehaviour,
    IPointerEnterHandler,
    IPointerExitHandler,
    IPointerClickHandler,
    ISelectHandler,
    IDeselectHandler
{
    [Header("Hover Visuals")]
    public float hoverScale = 1.1f;
    public Color hoverColor = Color.white;
    public Color disableColor = Color.gray;
    public float transitionSpeed = 10f;

    [Header("Underline")]
    public float underlineThickness = 5f;
    public float underlineYOffset = 0f;
    public float underlineAnimSpeed = 12f;
    public bool leftToRight = false;

    [Header("Click")]
    public float clickUnderlineScale = 0.9f;
    public float clickAnimDuration = 0.1f;
    public float clickTextScale = 0.9f;
    public UnityEvent OnClickEvent;
    public bool interactable = true;
    Button button;
    RectTransform buttonRect;
    TextMeshProUGUI text;

    RectTransform underline;

    Vector3 baseScale;
    Color baseColor;

    bool hovered;
    Coroutine clickRoutine;
    bool clicking;

    void Awake()
    {
        button = GetComponent<Button>();
        buttonRect = GetComponent<RectTransform>();
        text = GetComponentInChildren<TextMeshProUGUI>();

        if (!text)
        {
            Debug.LogError("UIButtonHoverEffect: No TextMeshProUGUI found in Button children.");
            enabled = false;
            return;
        }

        baseScale = buttonRect.localScale;
        baseColor = text.color;

        CreateUnderline();
    }

    public void SetText(string newText)
    {
        this.gameObject.GetComponentInChildren<TextMeshProUGUI>().text = newText;
    }

    void CreateUnderline()
    {
        if (underline != null)
            Destroy(underline.gameObject);

        if (leftToRight)
        {
            GameObject u = new GameObject("Underline");
            u.transform.SetParent(text.transform, false);

            underline = u.AddComponent<RectTransform>();
            underline.anchorMin = new Vector2(0, 0);
            underline.anchorMax = new Vector2(0, 0);
            underline.pivot = new Vector2(0, 0.5f);

            //underline.anchoredPosition = new Vector2((buttonRect.rect.width - text.preferredWidth) / 2, underlineYOffset);
            underline.sizeDelta = new Vector2(0, underlineThickness);

            Image img = u.AddComponent<Image>();
            img.color = text.color;
        } 
        else
        {
            GameObject u = new GameObject("Underline");
            u.transform.SetParent(text.transform, false);

            underline = u.AddComponent<RectTransform>();
            underline.anchorMin = new Vector2(1, 0);
            underline.anchorMax = new Vector2(1, 0);
            underline.pivot = new Vector2(1, 0.5f);
            underline.anchoredPosition = new Vector2(0, underlineYOffset);

            //underline.anchoredPosition = new Vector2(text.preferredWidth, underlineYOffset);
            underline.sizeDelta = new Vector2(0, underlineThickness);

            Image img = u.AddComponent<Image>();
            img.color = text.color;
        }
            
    }

    void Update()
    {
        Vector3 targetScale = hovered ? baseScale * hoverScale : baseScale;
        buttonRect.localScale = Vector3.Lerp(
            buttonRect.localScale,
            targetScale,
            Time.deltaTime * transitionSpeed
        );

        // --- COLOR ---


        if (!interactable)
        {
            text.color = disableColor;
        }
        else
        {
            Color targetColor;
            targetColor = hovered ? hoverColor : baseColor;
            text.color = Color.Lerp(
                text.color,
                targetColor,
                Time.deltaTime * transitionSpeed
            );
        }

       

        float targetWidth = hovered ? text.preferredWidth : 0f;
        underline.sizeDelta = new Vector2(
            Mathf.Lerp(underline.sizeDelta.x, targetWidth, Time.deltaTime * underlineAnimSpeed),
            underlineThickness
        );
    }
    // Mouse hover
    public void OnPointerEnter(PointerEventData eventData) {
         if (!interactable) return;
        hovered = true;
    }
    public void OnPointerExit(PointerEventData eventData)
    {
        if (!interactable) return;
        hovered = false;
    } 

    //Keyboard / controller navigation
    public void OnSelect(BaseEventData eventData)
    {
        if (!interactable) return;
        hovered = true;
    }
    public void OnDeselect(BaseEventData eventData)
    {
        if (!interactable) return;
        hovered = false;
    } 
    public void OnPointerClick(PointerEventData eventData)
    {
        if (!interactable) return;
        if (clickRoutine != null)
            StopCoroutine(clickRoutine);

        clickRoutine = StartCoroutine(ClickAnim());
    }
    IEnumerator DelayInvoke(float dur)
    {
        yield return new WaitForSeconds(dur);
        OnClickEvent.Invoke();
    }

    IEnumerator ClickAnim()
    {
        clicking = true;

        Vector3 startTextScale = text.transform.localScale;
        Vector2 startUnderlineSize = underline.sizeDelta;

        Vector3 clickTextTarget = text.transform.localScale * clickTextScale;
        Vector2 clickUnderlineTarget = new Vector2(
            underline.sizeDelta.x * clickUnderlineScale,
            underlineThickness
        );

        StartCoroutine(DelayInvoke(clickAnimDuration / 4f));

        float t = 0f;

        // Press in
        while (t < 1f)
        {
            t += Time.deltaTime / clickAnimDuration;

            text.transform.localScale = Vector3.Lerp(startTextScale, clickTextTarget, t);
            underline.sizeDelta = Vector2.Lerp(startUnderlineSize, clickUnderlineTarget, t);

            yield return null;
        }

        //OnClickEvent.Invoke();

        t = 0f;

        // Release back
        while (t < 1f)
        {
            t += Time.deltaTime / clickAnimDuration;

            // Return to hover or base state
            Vector3 textTarget =
                hovered ? baseScale * hoverScale : Vector3.one;

            float underlineTargetWidth =
                hovered ? text.preferredWidth : 0f;

            text.transform.localScale = Vector3.Lerp(
                clickTextTarget,
                textTarget,
                t
            );

            underline.sizeDelta = Vector2.Lerp(
                clickUnderlineTarget,
                new Vector2(underlineTargetWidth, underlineThickness),
                t
            );

            yield return null;
        }

        clicking = false;
        clickRoutine = null;
    }

    public void SetInteractable(bool value)
    {
        interactable = value;
    }
}