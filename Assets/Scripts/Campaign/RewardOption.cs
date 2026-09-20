using System;
using System.Collections;
using UnityEngine;

[RequireComponent(typeof(CanvasGroup))]
public class RewardOption : OutlineButton
{
    public event Action<RewardOption> OnChosen;
    public float CloseDuration => Mathf.Max(animationDuration, 0.01f);

    [Header("Reward Option Params")]
    [SerializeField] private CanvasGroup cg;
    [SerializeField] private float animationDuration = 0.5f;
    [SerializeField] private float floatDistance = 50f;

    private RectTransform rectTransform;
    private Vector2 openPosition;
    private Coroutine animationCoroutine;
    private bool isChosen;

    protected override void Awake()
    {
        base.Awake();

        rectTransform = (RectTransform)transform;
        openPosition = rectTransform.anchoredPosition;

        if (cg == null)
        {
            cg = GetComponent<CanvasGroup>();
        }

        OnClickEvent.AddListener(Choose);
    }

    public void SetOpenPositionFromCurrentLayout()
    {
        openPosition = rectTransform.anchoredPosition;
    }

    public void Open()
    {
        isChosen = false;
        gameObject.SetActive(true);
        StartAnimation(OpenCoroutine());
    }

    public void Choose()
    {
        if (isChosen || !interactable)
        {
            return;
        }

        isChosen = true;
        SetInteractable(false);
        OnChosen?.Invoke(this);
        Close();
    }

    public void Close()
    {
        StartAnimation(CloseCoroutine());
    }

    private void StartAnimation(IEnumerator animation)
    {
        if (animationCoroutine != null)
        {
            StopCoroutine(animationCoroutine);
        }

        animationCoroutine = StartCoroutine(animation);
    }

    private IEnumerator OpenCoroutine()
    {
        Vector2 startPosition = openPosition - Vector2.up * floatDistance;
        float duration = Mathf.Max(animationDuration, 0.01f);
        float elapsed = 0f;

        rectTransform.anchoredPosition = startPosition;
        cg.alpha = 0f;
        cg.interactable = false;
        cg.blocksRaycasts = false;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / duration));

            rectTransform.anchoredPosition = Vector2.Lerp(startPosition, openPosition, t);
            cg.alpha = t;

            yield return null;
        }

        rectTransform.anchoredPosition = openPosition;
        cg.alpha = 1f;
        cg.interactable = true;
        cg.blocksRaycasts = true;
        SetInteractable(true);
        animationCoroutine = null;
    }

    private IEnumerator CloseCoroutine()
    {
        outline.gameObject.SetActive(false);
        Vector2 startPosition = rectTransform.anchoredPosition;
        Vector2 endPosition = openPosition - Vector2.up * floatDistance;
        float startAlpha = cg.alpha;
        float duration = Mathf.Max(animationDuration, 0.01f);
        float elapsed = 0f;

        cg.interactable = false;
        cg.blocksRaycasts = false;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / duration));

            rectTransform.anchoredPosition = Vector2.Lerp(startPosition, endPosition, t);
            cg.alpha = Mathf.Lerp(startAlpha, 0f, t);

            yield return null;
        }

        rectTransform.anchoredPosition = endPosition;
        cg.alpha = 0f;
        animationCoroutine = null;
        gameObject.SetActive(false);
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        animationCoroutine = null;
    }

    private void OnDestroy()
    {
        OnClickEvent.RemoveListener(Choose);
        OnChosen = null;
    }
}
