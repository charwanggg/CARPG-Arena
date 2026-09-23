using System.Collections;
using TMPro;
using UnityEngine;

public class BannerElement : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI text;
    [SerializeField] private CanvasGroup cg;
    [SerializeField] private float duration = 1.5f;
    [SerializeField] private float fadeTime = 0.3f;
    [SerializeField] private float startX = -1000f;
    [SerializeField] private float endX = 1000f;
    [SerializeField] private AnimationCurve animCurve;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }
    public void Initialize()
    {
        DuelManager.Instance.OnRoundStart += (_) =>
        {
            int roundnum = DuelManager.Instance.RoundNumber;
            text.text = $"ROUND {roundnum}";
            Play();
        };

        this.gameObject.SetActive(false);
    }
    private Coroutine bannerRoutine;
    public void Play()
    {
        this.gameObject.SetActive(true);
        if (bannerRoutine != null) StopCoroutine(bannerRoutine);

        bannerRoutine = StartCoroutine(BannerCoroutine());
    }


    public void SetText(string t)
    {
        text.text = t;
    }
    private IEnumerator BannerCoroutine()
    {
        RectTransform rt = GetComponent<RectTransform>();

        float t = 0f;
        Vector2 pos = rt.anchoredPosition;

        cg.alpha = 0f;

        while (t < duration)
        {
            float normalized = t / duration;

            // Position controlled entirely by the animation curve
            pos.x = Mathf.Lerp(startX, endX, animCurve.Evaluate(normalized));
            rt.anchoredPosition = pos;

            // Fade in / fade out independent of movement
            if (t < fadeTime)
            {
                cg.alpha = t / fadeTime;
            }
            else if (t > duration - fadeTime)
            {
                cg.alpha = (duration - t) / fadeTime;
            }
            else
            {
                cg.alpha = 1f;
            }

            t += Time.deltaTime;
            yield return null;
        }

        pos.x = endX;
        rt.anchoredPosition = pos;
        cg.alpha = 0f;

        gameObject.SetActive(false);
    }
}
