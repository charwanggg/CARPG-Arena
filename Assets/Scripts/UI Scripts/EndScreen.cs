using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class EndScreen : MonoBehaviour
{
    [Header("Victory")]
    [SerializeField] private GameObject VictoryText;
    [SerializeField] private TextMeshProUGUI victoryWideText;
    [Header("Defeat")]
    [SerializeField] private GameObject DefeatText;
    [SerializeField] private TextMeshProUGUI defeatWideText;
    [Header("Coroutine Stuff")]
    [SerializeField] private float duration;
    [SerializeField] private float darkenBeginTime;
    [SerializeField] private AnimationCurve scaleCurve;
    [SerializeField] private AnimationCurve characterSpacingCurve;
    [SerializeField] private float maxSpacing;
    [SerializeField] private AnimationCurve backgroundAlphaCurve;
    [SerializeField] private float maxAlpha;
    [SerializeField] private GameObject button;


    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        this.gameObject.SetActive(false);   
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    public void Play(bool isVictory)
    {
        this.gameObject.SetActive(true);
        GameObject gameObject = isVictory ? VictoryText : DefeatText;
        TextMeshProUGUI wideText = isVictory ? victoryWideText : defeatWideText;
        button.GetComponent<ClassicButton>().OnClickEvent.AddListener(() => {DuelManager.Instance.GoToNextScene(isVictory);});
        StartCoroutine(TextCoroutine(gameObject, wideText));
    }

    private IEnumerator TextCoroutine(GameObject textGameObject, TextMeshProUGUI wideText)
    {
        textGameObject.SetActive(true);
        float elapsed = 0; 
        StartCoroutine(DarkenCoroutine());
        StartCoroutine(WideTextCoroutine(wideText));
        StartCoroutine(ButtonFloatIn());

        while (elapsed < duration)
        {
            float t = elapsed / duration;
            float scale = scaleCurve.Evaluate(t);
            textGameObject.transform.localScale = scale * Vector3.one;
            yield return null;
            elapsed += Time.deltaTime;
        }
    }

    private IEnumerator WideTextCoroutine(TextMeshProUGUI wideText)
    {
        float elapsed = 0; 
        StartCoroutine(DarkenCoroutine());
        float dur = 1f;
        float maxAlpha = wideText.color.a;
        while (elapsed < dur)
        {
            float t = elapsed / dur;
            float characterSpace = characterSpacingCurve.Evaluate(t);
            wideText.characterSpacing = characterSpace * maxSpacing;

            Color c = wideText.color;
            c.a = (1 - t) * maxAlpha;
            wideText.color = c;


            yield return null;
            elapsed += Time.deltaTime;
        }


    }

    private IEnumerator DarkenCoroutine()
    {
        Image img = this.GetComponent<Image>();
        float elapsed = 0; 
        float duration = 0.6f;
    
        while (elapsed < duration)
        {
            float t = elapsed / duration;
            float alpha = backgroundAlphaCurve.Evaluate(t);

            Color c = img.color;
            c.a = alpha * maxAlpha;
            img.color = c;
            yield return null;
            elapsed += Time.deltaTime;
        }
    }

    private IEnumerator ButtonFloatIn()
    {
        button.SetActive(false);
        RectTransform rt = button.GetComponent<RectTransform>();
        CanvasGroup cg = button.GetComponent<CanvasGroup>();
        Vector2 start = rt.anchoredPosition;
        Vector2 startPos = start + Vector2.down * 50f;
        yield return new WaitForSeconds(1f);
        button.SetActive(true);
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
