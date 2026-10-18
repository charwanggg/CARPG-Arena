using UnityEngine;

[RequireComponent(typeof(CanvasGroup))]
public abstract class WorldPopUp : MonoBehaviour
{
    [SerializeField] private CanvasGroup cg;
    [SerializeField] private AnimationCurve opacityCurve = AnimationCurve.Linear(0, 1, 1, 0);
    [SerializeField] private AnimationCurve yCurve = AnimationCurve.Linear(0, 0, 1, 1);
    [SerializeField] private AnimationCurve scaleCurve = AnimationCurve.Linear(0, 1, 1, 1);
    [SerializeField] private bool animateScale;
    [SerializeField] private float Duration = 1f;
    [SerializeField] private float yScale = 100f;

    private RectTransform rectTransform;
    private RectTransform container;
    private Camera worldCamera;
    private Camera canvasCamera;
    private Vector3 worldAnchor;
    private Vector2 screenOffset;
    private float scaleMultiplier = 1f;
    private float elapsed;
    private bool active;

    protected void Initialize(Vector3 anchor, Camera camera, Canvas canvas, float duration = -1f,
        float scale = 1f, Vector2 offset = default)
    {
        rectTransform = (RectTransform)transform;
        container = (RectTransform)rectTransform.parent;
        worldCamera = camera;
        canvasCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        worldAnchor = anchor;
        screenOffset = offset;
        scaleMultiplier = scale;
        if (duration > 0f) Duration = duration;
        elapsed = 0f;
        if (cg == null) cg = GetComponent<CanvasGroup>();
        cg.alpha = 0f;
        cg.blocksRaycasts = false;
        active = true;
        UpdatePresentation(0f);
    }

    private void LateUpdate()
    {
        if (!active) return;

        elapsed += Time.unscaledDeltaTime;
        float progress = Mathf.Clamp01(elapsed / Mathf.Max(Duration, 0.001f));
        UpdatePresentation(progress);
        if (elapsed >= Duration) Destroy(gameObject);
    }

    private void UpdatePresentation(float progress)
    {
        Vector3 screenPoint = worldCamera.WorldToScreenPoint(worldAnchor);
        bool inFront = screenPoint.z > 0f;
        if (inFront && RectTransformUtility.ScreenPointToLocalPointInRectangle(
                container, screenPoint, canvasCamera, out Vector2 canvasPoint))
        {
            rectTransform.anchoredPosition = canvasPoint + screenOffset +
                Vector2.up * (yCurve.Evaluate(progress) * yScale);
        }

        cg.alpha = inFront ? opacityCurve.Evaluate(progress) : 0f;
        rectTransform.localScale = Vector3.one * scaleMultiplier *
            (animateScale ? scaleCurve.Evaluate(progress) : 1f);
    }
}
