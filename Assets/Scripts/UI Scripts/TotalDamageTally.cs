using System.Collections;
using TMPro;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.UI;

public class TotalDamageTally : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private TextMeshProUGUI damageNumberText;
    [SerializeField] private SlidingCanvas slidingCanvas;
    [SerializeField] private GameObject flame;
    [SerializeField] private GameObject blackFlame;
    [SerializeField] private RectTransform scaleTarget;
    private RectTransform shakeTarget;
    [Header("Shake Settings")]
    [SerializeField] private float baseShakeDuration = 0.25f;
    [SerializeField] private float shakeStrength = 8f;
    [SerializeField] private float shakeSpeed = 60f;
    [Header("Stacking")]
    [SerializeField] private float maxShakeDuration = 1.5f;
    private Vector2 originalAnchoredPos;
    private Coroutine shakeRoutine;
    private float remainingShakeTime;
    
    private Material mat;
    private Material blackMat;

    void Awake()
    {
        if (shakeTarget == null)
            shakeTarget = damageNumberText.GetComponent<RectTransform>();
        originalAnchoredPos = shakeTarget.anchoredPosition;
        Reset();

        Image img = flame.GetComponent<Image>(); 
        Material matInstance = new Material(img.material);
        img.material = matInstance;
        mat = img.material;

        blackMat = blackFlame.GetComponent<Image>().material;
        Material blackMatInstance = new Material(blackMat); 
        blackFlame.GetComponent<Image>().material = blackMatInstance;
        blackMat = blackFlame.GetComponent<Image>().material;
    }

    void Start()
    {
        slidingCanvas.Close(); 
    }

    private bool startPopAfterCoroutine;
    public void Initialize()
    {
        DuelManager.Instance.OnCharacterTakeDamage += (c, b) =>
        {
            if (c.TeamID != DuelManager.Instance.CurrentActiveCharacter.TeamID)
            {
                AddDamage(b);
                if (!slidingCanvas.IsOpen)
                    slidingCanvas.Open();
            }
        };

        DuelManager.Instance.OnResolutionEnded += (a) =>
        {
            if (shakeRoutine != null)
            {
                startPopAfterCoroutine = true;
            }
            else if (this.isActiveAndEnabled)
            {
                StartCoroutine(PopScale());
            }
        };
    }
    private int currDamage;
    public void AddDamage(int damage)
    {
        currDamage += damage;
        damageNumberText.text = currDamage.ToString();
        Shake();
    }
    public void Reset()
    {
        currDamage = 0;
        damageNumberText.text = "";
    }
    private void Shake()
    {
        // Add more shake time
        remainingShakeTime += baseShakeDuration;

        // Clamp max duration
        remainingShakeTime = Mathf.Min(remainingShakeTime, maxShakeDuration);

        // Start routine only once
        if (shakeRoutine == null && this.gameObject.activeSelf)
            shakeRoutine = StartCoroutine(ShakeRoutine());
    }

    private IEnumerator ShakeRoutine()
    {
        Vector2 originalManualOffset = mat.GetVector("_ManualOffset");
        float velocity = 2f;
        float accum = originalManualOffset.x;

        while (remainingShakeTime > 0f)
        {
            remainingShakeTime -= Time.unscaledDeltaTime;

            // Normalized intensity based on remaining time
            float intensity = Mathf.Clamp01(remainingShakeTime / baseShakeDuration);

            float x =
                Mathf.Sin(Time.unscaledTime * shakeSpeed)
                * shakeStrength
                * intensity;

            float y =
                Random.Range(-1f, 1f)
                * shakeStrength
                * 0.35f
                * intensity;

            shakeTarget.anchoredPosition =
                originalAnchoredPos + new Vector2(x, y);

            float p = remainingShakeTime / baseShakeDuration;

            velocity = Mathf.Lerp(0.0f, 5.0f, p);
            accum += velocity * Time.deltaTime;

            // mat.SetVector("_ManualOffset", new Vector2(accum, originalManualOffset.y));
            // blackMat.SetVector("_ManualOffset", new Vector2(accum, originalManualOffset.y));
            yield return null;
        }
        shakeTarget.anchoredPosition = originalAnchoredPos;

        if (startPopAfterCoroutine)
        {
            startPopAfterCoroutine = false;
            StartCoroutine(PopScale());
        }
        shakeRoutine = null;
        remainingShakeTime = 0f;
    }

    public IEnumerator PopScale(
        float scaleMultiplier = 1.3f,
        float scaleUpTime = 0.15f,
        float holdTime = 1.2f,
        float scaleDownTime = 0.1f)
    {
        yield return new WaitForSeconds(0.3f);
        RectTransform rt = scaleTarget;
        Vector3 originalScale = rt.localScale;
        Vector3 targetScale = originalScale * scaleMultiplier;
        slidingCanvas.enabled = false;

        // Scale up
        float t = 0f;
        while (t < scaleUpTime)
        {
            t += Time.unscaledDeltaTime;

            float lerp = Mathf.Clamp01(t / scaleUpTime);

            // Smooth easing
            lerp = Mathf.SmoothStep(0f, 1f, lerp);

            rt.localScale = Vector3.LerpUnclamped(
                originalScale,
                targetScale,
                lerp);

            yield return null;
        }

        rt.localScale = targetScale;
        // Hold
        yield return new WaitForSeconds(holdTime);
        slidingCanvas.enabled = true;   
        slidingCanvas.Close();
        Reset();

        // // Scale back down
        t = 0f;
        while (t < scaleDownTime)
        {
            t += Time.unscaledDeltaTime;

            float lerp = Mathf.Clamp01(t / scaleDownTime);

            lerp = Mathf.SmoothStep(0f, 1f, lerp);

            rt.localScale = Vector3.LerpUnclamped(
                targetScale,
                originalScale,
                lerp);

            yield return null;
        }

        rt.localScale = originalScale;
    }
}
