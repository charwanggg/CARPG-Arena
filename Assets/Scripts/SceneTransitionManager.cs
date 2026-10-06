using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class SceneTransitionManager : MonoBehaviour
{
    public static SceneTransitionManager Instance;

    [SerializeField, Min(0.01f)] private float fadeDuration = 0.35f;
    //[SerializeField] private BannerElement bannerElement;
    [SerializeField] private CanvasGroup fadeGroup;
    [SerializeField] private TextMeshProUGUI toolTipTitle;
    [SerializeField] private TextMeshProUGUI toolTipDescription;
    private bool transitioning;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
        //CreateFadeOverlay();
    }

    public void TransitionToScene(string sceneName)
    {
        if (transitioning)
            return;

        if (string.IsNullOrWhiteSpace(sceneName) || !Application.CanStreamedLevelBeLoaded(sceneName))
        {
            Debug.LogError($"SceneTransitionManager: Scene '{sceneName}' is not in Build Settings.");
            return;
        }

        StartCoroutine(Transition(sceneName));
    }

    public void SetToolTip(string title, string description)
    {
        toolTipTitle.text = title;
        toolTipDescription.text = description;
    }

    private IEnumerator Transition(string sceneName)
    {

        string bannerText = "";
        switch (sceneName)
        {
            case ("Rest Scene"): bannerText = "Rest"; break;
            case ("Reward"): bannerText = "Reward"; break;
        }
        transitioning = true;
        fadeGroup.blocksRaycasts = true;
        
        yield return FadeTo(1f, fadeDuration);
        yield return UnityEngine.SceneManagement.SceneManager.LoadSceneAsync(sceneName);
        // bannerElement.SetText(bannerText);
        // bannerElement.Play();
        yield return new WaitForSeconds(1.3f);
        yield return FadeTo(0f, fadeDuration);

        fadeGroup.blocksRaycasts = false;
        transitioning = false;
    }

    private IEnumerator FadeTo(float targetAlpha, float fadeDur)
    {
        float startAlpha = fadeGroup.alpha;
        float elapsed = 0f;

        while (elapsed < fadeDur)
        {
            elapsed += Time.unscaledDeltaTime;
            fadeGroup.alpha = Mathf.Lerp(startAlpha, targetAlpha, elapsed / fadeDur);
            yield return null;
        }

        fadeGroup.alpha = targetAlpha;
    }
}
