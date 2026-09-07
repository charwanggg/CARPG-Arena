using System.Collections;
using TMPro;
using UnityEngine;

public class PlayerAlerts : MonoBehaviour
{
    private const float EnterDuration = 0.15f;
    private const float HoldDuration = 2f;
    private const float ExitDuration = 0.25f;
    private const float ReplaceFadeOutDuration = 0.08f;
    private const float ReplaceFadeInDuration = 0.1f;
    private const float RepeatPulseDuration = 0.16f;
    private const float RepeatShakeDuration = 0.2f;
    private const float EnterOffset = 10f;
    private const float RepeatPulseScale = 1.04f;
    private const float RepeatShakeDistance = 5f;
    private const float RepeatShakeCycles = 3f;

    [SerializeField] private CanvasGroup canvasGroup;
    [SerializeField] private TextMeshProUGUI text;

    private RectTransform alertRect;
    private Vector2 restingPosition;
    private Vector3 restingScale;
    private Coroutine currentAnimation;
    private string currentMessage;
    private bool isVisible;

    private void Awake()
    {
        alertRect = canvasGroup.transform as RectTransform;

        if (alertRect != null)
        {
            restingPosition = alertRect.anchoredPosition;
            restingScale = alertRect.localScale;
        }

        canvasGroup.alpha = 0f;
        canvasGroup.interactable = false;
        canvasGroup.blocksRaycasts = false;
    }

    public void Show(string message)
    {
        if (string.IsNullOrWhiteSpace(message))
        {
            return;
        }

        bool isRepeat = isVisible && message == currentMessage;
        bool isReplacement = isVisible && !isRepeat;

        if (currentAnimation != null)
        {
            StopCoroutine(currentAnimation);
        }

        canvasGroup.gameObject.SetActive(true);
        currentMessage = message;
        isVisible = true;

        if (isRepeat)
        {
            text.text = message;
            currentAnimation = StartCoroutine(ShakeAndRestartLifetime());
        }
        else if (isReplacement)
        {
            currentAnimation = StartCoroutine(ReplaceMessage(message));
        }
        else
        {
            text.text = message;
            currentAnimation = StartCoroutine(EnterAndRunLifetime());
        }
    }

    private IEnumerator EnterAndRunLifetime()
    {
        SetScale(restingScale);

        float elapsed = 0f;
        while (elapsed < EnterDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float progress = Mathf.Clamp01(elapsed / EnterDuration);
            float easedProgress = Mathf.SmoothStep(0f, 1f, progress);

            canvasGroup.alpha = easedProgress;
            SetPosition(Vector2.Lerp(
                restingPosition + Vector2.down * EnterOffset,
                restingPosition,
                easedProgress));

            yield return null;
        }

        canvasGroup.alpha = 1f;
        SetPosition(restingPosition);

        yield return HoldThenFadeOut();
    }

    private IEnumerator ReplaceMessage(string message)
    {
        SetPosition(restingPosition);
        SetScale(restingScale);

        yield return Fade(canvasGroup.alpha, 0f, ReplaceFadeOutDuration);

        text.text = message;

        yield return Fade(0f, 1f, ReplaceFadeInDuration);
        yield return HoldThenFadeOut();
    }

    private IEnumerator PulseAndRestartLifetime()
    {
        canvasGroup.alpha = 1f;
        SetPosition(restingPosition);

        float elapsed = 0f;
        while (elapsed < RepeatPulseDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float progress = Mathf.Clamp01(elapsed / RepeatPulseDuration);
            float pulse = Mathf.Sin(progress * Mathf.PI);
            SetScale(restingScale * Mathf.Lerp(1f, RepeatPulseScale, pulse));
            yield return null;
        }

        SetScale(restingScale);
        yield return HoldThenFadeOut();
    }

    private IEnumerator ShakeAndRestartLifetime()
    {
        canvasGroup.alpha = 1f;
        SetScale(restingScale);

        float elapsed = 0f;
        while (elapsed < RepeatShakeDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float progress = Mathf.Clamp01(elapsed / RepeatShakeDuration);
            float damping = 1f - progress;
            float horizontalOffset = Mathf.Sin(
                progress * Mathf.PI * 2f * RepeatShakeCycles) *
                RepeatShakeDistance *
                damping;

            SetPosition(restingPosition + Vector2.right * horizontalOffset);
            yield return null;
        }

        SetPosition(restingPosition);
        yield return HoldThenFadeOut();
    }

    private IEnumerator HoldThenFadeOut()
    {
        yield return new WaitForSecondsRealtime(HoldDuration);
        yield return Fade(canvasGroup.alpha, 0f, ExitDuration);

        isVisible = false;
        currentMessage = null;
        currentAnimation = null;
        SetPosition(restingPosition);
        SetScale(restingScale);
        canvasGroup.gameObject.SetActive(false);
    }

    private IEnumerator Fade(float from, float to, float duration)
    {
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float progress = Mathf.Clamp01(elapsed / duration);
            canvasGroup.alpha = Mathf.Lerp(from, to, progress);
            yield return null;
        }

        canvasGroup.alpha = to;
    }

    private void SetPosition(Vector2 position)
    {
        if (alertRect != null)
        {
            alertRect.anchoredPosition = position;
        }
    }

    private void SetScale(Vector3 scale)
    {
        if (alertRect != null)
        {
            alertRect.localScale = scale;
        }
    }
}
