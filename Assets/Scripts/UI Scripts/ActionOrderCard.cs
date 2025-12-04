using System.Collections;
using UnityEngine;

public class ActionOrderCard : MonoBehaviour
{  
    public RectTransform rect;
    public float Height => rect.rect.height;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        rect = GetComponent<RectTransform>();
    }

    public void BeginAnimate(Vector2 target, float duration)
    {
        StartCoroutine(AnimateCoroutine(target, duration));
    }

    private IEnumerator AnimateCoroutine(Vector2 target, float duration)
    {
        Vector2 start = rect.anchoredPosition;
        float t = 0;
        while (t < 1)
        {
            t += Time.deltaTime / duration;
            rect.anchoredPosition = Vector2.Lerp(start, target, Mathf.SmoothStep(0, 1, t));
            yield return null;
        }
        rect.anchoredPosition = target;
    }
}
