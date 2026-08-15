using System;
using System.Collections;
using TMPro;
using UnityEngine;

public class InputInfo : BasicCanvas, IInputPromptService
{
    [SerializeField] private TextMeshProUGUI description;
    [SerializeField] private CanvasGroup cg;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    private Vector2 start;
    private Coroutine currCoroutine;
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    public void SetText(String text)
    {
        description.text = text;
    }

    public void Show(string message)
    {
        SetText(message);
        Open();
    }

    public void UpdateText(string message)
    {
        SetText(message);
    }

    public void Hide()
    {
        Close();
    }

    public override void Open()
    {
        if (currCoroutine != null)
        {
            StopCoroutine(currCoroutine);
            ((RectTransform)transform).anchoredPosition = start;
        }
        this.gameObject.SetActive(true);
        currCoroutine = StartCoroutine(OpenCoroutine());
    }

    private IEnumerator OpenCoroutine()
    {
        RectTransform rt = (RectTransform)transform;

        start = rt.anchoredPosition;
        Vector2 startPos = start + Vector2.down * 50f;

        float duration = 0.25f;
        float time = 0f;

        rt.anchoredPosition = startPos;
        cg.alpha = 0f;

        while (time < duration)
        {
            time += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, time / duration);

            rt.anchoredPosition = Vector2.Lerp(startPos, start, t);
            cg.alpha = Mathf.Lerp(0f, 1f, t);

            yield return null;
        }

        rt.anchoredPosition = start;
        cg.alpha = 1f;
    }
}
