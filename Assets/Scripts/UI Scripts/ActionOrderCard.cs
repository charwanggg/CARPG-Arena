using System.Collections;
using UnityEngine;
using TMPro;
using UnityEngine.UI;

public class ActionOrderCard : MonoBehaviour
{  
    public RectTransform rect;
    public UnityEngine.UI.Image image;
    public TextMeshProUGUI actionCountText;
    public CanvasGroup canvasGroup;
    public float Height => rect.rect.height;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    
    private TurnEvent turn;
    void Start()
    {
        rect = GetComponent<RectTransform>();
    }

    public void Initialize(TurnEvent t)
    {
        turn = t;
        if (t is CharacterTurn ct)
        {
            image.sprite = ct.character.Icon;
            if (ct.character is Hero)
            {
                actionCountText.text = ((Hero) ct.character).ActionCount.ToString();
            }
        }
    }

    public void UpdateActionCount()
    {
        if (turn is CharacterTurn ct)
        {
            image.sprite = ct.character.Icon;
            if (ct.character is Hero)
            {
                actionCountText.text = ((Hero) ct.character).ActionCount.ToString();
            }
        }
    }

    public void BeginRemove(float duration)
    {
        if (!gameObject.activeInHierarchy) return;
        StartCoroutine(RemoveCoroutine(duration));
    }
    private IEnumerator RemoveCoroutine(float duration)
    {
        Vector2 start = rect.anchoredPosition;
        Vector2 target = rect.anchoredPosition + new Vector2(-120, 0);
        float startAlpha = canvasGroup.alpha;
        float t = 0;
        while (t < 1)
        {
            t += Time.unscaledDeltaTime / duration; 
            rect.anchoredPosition = Vector2.Lerp(start, target, Mathf.SmoothStep(0, 1, t)); 
            canvasGroup.alpha = Mathf.Lerp(startAlpha, 0, t / duration);
            yield return null;
        }
        Destroy(gameObject);
    }
    public void BeginAnimate(Vector2 target, Vector3 targetScale, float duration)
    {
        if (!gameObject.activeInHierarchy) return;
        StartCoroutine(AnimateCoroutine(target, targetScale, duration));
    }

    private IEnumerator AnimateCoroutine(Vector2 target, Vector3 targetScale, float duration)
    {
        Vector2 start = rect.anchoredPosition;
        Vector3 startScale = rect.localScale;
        //Debug.Log(((CharacterTurn)turn).character.Name + " startScale: " + startScale + " to " + targetScale);
        float t = 0;
        while (t < 1)
        {
            t += Time.unscaledDeltaTime / duration;
            rect.anchoredPosition = Vector2.Lerp(start, target, Mathf.SmoothStep(0, 1, t));
            rect.localScale = Vector3.Lerp(startScale, targetScale, Mathf.SmoothStep(0, 1, t));
            yield return null;
        }
        rect.anchoredPosition = target;
        rect.localScale = targetScale;
    }
}
