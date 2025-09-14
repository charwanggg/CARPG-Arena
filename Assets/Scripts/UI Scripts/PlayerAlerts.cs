using System.Collections;
using System.Collections.Generic;
using TMPro;
using Unity.VisualScripting;
using UnityEngine;

public class PlayerAlerts : MonoBehaviour
{
    // Start is called before the first frame update
    private static readonly float fadeDuration = 1f;
    [SerializeField] private CanvasGroup canvasGroup;
    [SerializeField] private TextMeshProUGUI text;
    private bool currAlertActive;
    private float alertDuration;
    private Coroutine current;
    public void WriteAlert(string s, float dur)
    {
        canvasGroup.gameObject.SetActive(true);
        alertDuration = dur;
        if (currAlertActive)
        {
            StopCoroutine(current);
            canvasGroup.alpha = 1f;
        }
        text.text = s;
        // currAlertActive = true;
        // current = StartCoroutine(FadeOut());
    }
    public void WriteAlert(string s)
    {
        canvasGroup.gameObject.SetActive(true);
        alertDuration = 2f;
        if (currAlertActive)
        {
            StopCoroutine(current);
            canvasGroup.alpha = 1f;
        }
        text.text = s;
        // currAlertActive = true;
        //current = StartCoroutine(FadeOut());
    }

    public void WriteAlertPermanent(string s)
    {
        canvasGroup.gameObject.SetActive(true);
        currAlertActive = true;
        text.text = s;
    }
    public void ClosesAlert()
    {
        canvasGroup.gameObject.SetActive(false);
    }

    private IEnumerator FadeOut()
    {
        yield return new WaitForSeconds(alertDuration);

        float startAlpha = canvasGroup.alpha;
        float timeElapsed = 0f;

        // Fade out loop
        while (timeElapsed < fadeDuration)
        {
            timeElapsed += Time.deltaTime;
            float alpha = Mathf.Lerp(startAlpha, 0f, timeElapsed / fadeDuration);
            canvasGroup.alpha = alpha;
            yield return null;
        }

        // Ensure it fully fades out
        canvasGroup.alpha = 0f;
        canvasGroup.gameObject.SetActive(false);
        currAlertActive = false;
    }
}