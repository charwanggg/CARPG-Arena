using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;
using UnityEngine.Events;
using System.Collections;

public class UnderlineSelectButton : SelectableButton,
    IPointerEnterHandler,
    IPointerExitHandler,
    IPointerClickHandler
{
    [Header("Hover (Color Only)")]
    public Color hoverColor = Color.white;
    public Color disableColor = Color.gray;
    public float transitionSpeed = 10f;

    [Header("Selected (Scale Only)")]
    public float selectedScale = 1.1f;

    [Header("Underline (Select Only)")]
    public float underlineThickness = 5f;
    public float underlineYOffset = 0f;
    public float underlineAnimSpeed = 12f;
    public bool leftToRight = false;

    [Header("Click Scale")]
    public float clickScale = 0.9f;
    public float clickAnimDuration = 0.1f;
    public GameObject frame;
    public Image image;
    public Sprite selectedSprite;
    public Sprite notSelectedSprite;
    public Sprite disabledSprite;
    public UnityEvent OnDoubleClickEvent = new UnityEvent();

    //public UnityEvent OnClickEvent;

    RectTransform buttonRect;
    TextMeshProUGUI text;
    RectTransform underline;

    Color baseColor;
    Vector3 baseScale;

    bool hovered;
    public bool IsSelected;

    Coroutine clickRoutine;
    public bool interactable = true;

    void Awake()
    {
        buttonRect = GetComponent<RectTransform>();
        text = GetComponentInChildren<TextMeshProUGUI>();

        if (!text)
        {
            Debug.LogError("UnderlineSelectButton: No TMP text found.");
            enabled = false;
            return;
        }

        baseColor = text.color;
        baseScale = transform.localScale;

        CreateUnderline();
    }

    void CreateUnderline()
    {
        GameObject u = new GameObject("Underline");
        u.transform.SetParent(text.transform, false);

        underline = u.AddComponent<RectTransform>();

        if (leftToRight)
        {
            underline.anchorMin = new Vector2(0, 0);
            underline.anchorMax = new Vector2(0, 0);
            underline.pivot = new Vector2(0, 0.5f);
        }
        else
        {
            underline.anchorMin = new Vector2(1, 0);
            underline.anchorMax = new Vector2(1, 0);
            underline.pivot = new Vector2(1, 0.5f);
        }

        underline.anchoredPosition = new Vector2(0, underlineYOffset);
        underline.sizeDelta = new Vector2(0, underlineThickness);

        Image img = u.AddComponent<Image>();
        img.color = text.color;
    }

    void Update()
    {
        // --- COLOR ---
        
        if (!interactable)
        {
            text.color = disableColor;
        } else
        {
            Color targetColor;
            if (IsSelected)
            {
                targetColor = baseColor;
            }
            else
            {
                targetColor = hovered ? hoverColor : baseColor;
            }

            text.color = Color.Lerp(
                text.color,
                targetColor,
                Time.deltaTime * transitionSpeed
            );
        }    

        // --- SCALE ---
        Vector3 targetScale = IsSelected ? baseScale * selectedScale : baseScale;

        // Don't override click animation while it's running
        if (clickRoutine == null)
        {
            transform.localScale = Vector3.Lerp(
                transform.localScale,
                targetScale,
                Time.deltaTime * transitionSpeed
            );
        }

        // --- UNDERLINE ---
        float targetWidth = (IsSelected && interactable) ? text.preferredWidth : 0f;

        underline.sizeDelta = new Vector2(
            Mathf.Lerp(underline.sizeDelta.x, targetWidth, Time.deltaTime * underlineAnimSpeed),
            underlineThickness
        );
        
        //frame.SetActive(selected);
    }

    // Hover
    public void OnPointerEnter(PointerEventData eventData)
    {
        if (!interactable) return;
        hovered = true;
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (!interactable) return;
        hovered = false;
    }

    public override void SetSelected(bool selected)
    {
        if (!interactable)
        {
            if (selected)
            {
                PreSelect();
                return;
            }
        } 
        if (selected)
        {
            OnSelectEvent.Invoke();
        }

        IsSelected = selected;

        RefreshSprite();
    }

    private bool preselect;
    public void PreSelect()
    {
        preselect = true;
    }

    void RefreshSprite()
    {
        if (!interactable && disabledSprite != null)
        {
            image.sprite = disabledSprite;
        }
        else if (IsSelected && selectedSprite != null)
        {
            image.sprite = selectedSprite;
        }
        else if (notSelectedSprite != null)
        {
            image.sprite = notSelectedSprite;
        }
    }
    // Click
    public void OnPointerClick(PointerEventData eventData)
    {
        if (!interactable) return;
        group.Select(this);
        if (eventData.clickCount >= 2) OnDoubleClickEvent.Invoke();
        clickRoutine = StartCoroutine(ClickAnim());
    }

    void OnEnable()
    {
        RefreshSprite();
        // Debug.Log("OnEnable");
    }

    public void SetInteractable(bool value)
    {
        interactable = value;
        if (preselect && interactable)
        {
            preselect = false;
            SetSelected(true);
        } 
        else
        {
            RefreshSprite();
        }
        
    }

    IEnumerator ClickAnim()
    {
        Vector3 start = transform.localScale;
        Vector3 pressTarget = baseScale * clickScale;

        float t = 0f;

        // Press
        while (t < 1f)
        {
            t += Time.deltaTime / clickAnimDuration;
            transform.localScale = Vector3.Lerp(start, pressTarget, t);
            yield return null;
        }

        t = 0f;

        // Release → go to selected or normal scale
        Vector3 releaseTarget = IsSelected
            ? baseScale * selectedScale
            : baseScale;

        while (t < 1f)
        {
            t += Time.deltaTime / clickAnimDuration;
            transform.localScale = Vector3.Lerp(pressTarget, releaseTarget, t);
            yield return null;
        }

        transform.localScale = releaseTarget;
        clickRoutine = null;
    }
}
