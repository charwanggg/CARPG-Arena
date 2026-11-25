using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class SceneTransitionManager : MonoBehaviour
{
    public static SceneTransitionManager Instance;

    [SerializeField, Min(0.01f)] private float closeDuration;
    [SerializeField, Min(0.01f)] private float openDuration;
    [SerializeField] private GameObject canvasGameObject;
    [SerializeField] private AnimationCurve openCloseCurve = AnimationCurve.Linear(0f, 0f, 1f, 1f);
    //[SerializeField] private BannerElement bannerElement;
    [SerializeField] private CanvasGroup fadeGroup;
    [SerializeField] private Image fadeEye;
    [SerializeField] private TextMeshProUGUI toolTipTitle;
    [SerializeField] private TextMeshProUGUI toolTipDescription;
    private bool transitioning;
    private static readonly int EyeOpenControllerId = Shader.PropertyToID("_EyeOpenController");
    private Material eyeMaterial;
    private Material originalEyeMaterial;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
        if (fadeEye != null && fadeEye.material != null)
        {
            originalEyeMaterial = fadeEye.material;
            eyeMaterial = new Material(originalEyeMaterial);
            fadeEye.material = eyeMaterial;
            SetEyeOpenController(1f);
        }
        if (fadeGroup != null)
        {
            fadeGroup.alpha = 0f;
            fadeGroup.blocksRaycasts = false;
        }


        //CreateFadeOverlay();
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (transitioning)
                return;

            if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == "Main Menu")
            {
                Application.Quit();
            }
            else
            {
                TransitionToScene("Main Menu");
            }
        }
    }

    private void OnDestroy()
    {
        if (eyeMaterial != null)
        {
            if (fadeEye != null)
                fadeEye.material = originalEyeMaterial;
            Destroy(eyeMaterial);
        }
        if (Instance == this)
            Instance = null;
    }

    public void TransitionToScene(string sceneName)
    {
        if (transitioning)
            return;

        if (fadeGroup == null || eyeMaterial == null || !eyeMaterial.HasProperty(EyeOpenControllerId))
        {
            Debug.LogError("SceneTransitionManager: Assign fadeGroup and a fadeEye Image with the EyeTransition material.", this);
            return;
        }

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
        fadeGroup.alpha = 1f;
        SetEyeOpenController(1f);

        canvasGameObject.SetActive(true);

        yield return AnimateEyeTo(0f, closeDuration);
        var previousPriority = Application.backgroundLoadingPriority;
        Application.backgroundLoadingPriority = UnityEngine.ThreadPriority.Low;
        try
        {
            yield return UnityEngine.SceneManagement.SceneManager.LoadSceneAsync(sceneName);
        }
        finally
        {
            Application.backgroundLoadingPriority = previousPriority;
        }


        // bannerElement.SetText(bannerText);
        // bannerElement.Play();

        yield return new WaitForSecondsRealtime(0.2f);
        yield return AnimateEyeTo(1f, openDuration);

        canvasGameObject.SetActive(false);


        fadeGroup.alpha = 0f;
        fadeGroup.blocksRaycasts = false;
        transitioning = false;
    }

    private void SetEyeOpenController(float value)
    {
        value = Mathf.Clamp01(value);
        eyeMaterial.SetFloat(EyeOpenControllerId, value);
        // UI masks can render with a separate stencil material.
        fadeEye.materialForRendering.SetFloat(EyeOpenControllerId, value);
    }

    private IEnumerator AnimateEyeTo(float target, float duration)
    {
        float start = eyeMaterial.GetFloat(EyeOpenControllerId);
        float elapsed = 0f;
        bool opening = target >= start;
        bool hasCurve = openCloseCurve != null && openCloseCurve.length > 0;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            // Reverse time on closing so it retraces the opening curve.
            float progress = hasCurve
                ? (opening ? openCloseCurve.Evaluate(t) : 1f - openCloseCurve.Evaluate(1f - t))
                : t;
            SetEyeOpenController(Mathf.Lerp(start, target, progress));
            yield return null;
        }

        SetEyeOpenController(target);
    }

    private int currentProgress;
    public void BeginCampaign() {}
}
