using System.Collections;
using TMPro;
using UnityEngine;

public class FocusTracking : MonoBehaviour
{
    [SerializeField] private FocusType focusType;
    [SerializeField] private TextMeshProUGUI defaultText;
    [SerializeField] private TextMeshProUGUI predictionText;
    [SerializeField] private AnimationCurve curve;
    [SerializeField] private float yScale;
    [SerializeField] private float jumpDuration = 0.2f;

    private Hero assignedCharacter;
    private DecisionState previousState;
    private int previousPredictionFocus = -1;
    private RectTransform predictionRect;
    private Vector2 predictionBasePosition;
    private Coroutine predictionJumpCoroutine;

    public void Initialize(Hero c)
    {
        if (assignedCharacter != null)
        {
            UnsubscribeFocusChanged();
        }

        assignedCharacter = c;
        previousState = assignedCharacter.DecisionState;
        previousPredictionFocus = -1;
        CachePredictionTransform();

        SubscribeFocusChanged();
        UpdateDefaultText(GetCurrentFocus());
        UpdatePredictionText(GetPredictedFocus(), false);
        UpdateTextVisibility();
    }

    private void OnDestroy()
    {
        UnsubscribeFocusChanged();
    }

    private void OnDisable()
    {
        ResetPredictionJump();
    }

    private void Update()
    {
        if (assignedCharacter == null)
        {
            return;
        }

        if (previousState != assignedCharacter.DecisionState)
        {
            previousState = assignedCharacter.DecisionState;
            UpdateTextVisibility();
        }

        if (assignedCharacter.DecisionState == DecisionState.Reacting)
        {
            int predictedFocus = GetPredictedFocus();
            if (predictedFocus != previousPredictionFocus)
            {
                UpdatePredictionText(predictedFocus, true);
            }
        }
    }

    private void SubscribeFocusChanged()
    {
        switch (focusType)
        {
            case FocusType.Block:
                assignedCharacter.OnBlockFocusChanged += UpdateDefaultText;
                break;
            case FocusType.Dodge:
                assignedCharacter.OnDodgeFocusChanged += UpdateDefaultText;
                break;
            case FocusType.Parry:
                assignedCharacter.OnParryFocusChanged += UpdateDefaultText;
                break;
        }
    }

    private void UnsubscribeFocusChanged()
    {
        if (assignedCharacter == null)
        {
            return;
        }

        switch (focusType)
        {
            case FocusType.Block:
                assignedCharacter.OnBlockFocusChanged -= UpdateDefaultText;
                break;
            case FocusType.Dodge:
                assignedCharacter.OnDodgeFocusChanged -= UpdateDefaultText;
                break;
            case FocusType.Parry:
                assignedCharacter.OnParryFocusChanged -= UpdateDefaultText;
                break;
        }
    }

    private int GetCurrentFocus()
    {
        switch (focusType)
        {
            case FocusType.Block:
                return assignedCharacter.BlockFocus;
            case FocusType.Dodge:
                return assignedCharacter.DodgeFocus;
            case FocusType.Parry:
                return assignedCharacter.ParryFocus;
            default:
                return 0;
        }
    }

    private int GetPredictedFocus()
    {
        if (assignedCharacter.ghost == null)
        {
            return GetCurrentFocus();
        }

        switch (focusType)
        {
            case FocusType.Block:
                return assignedCharacter.ghost.CurrentState.BlockFocus;
            case FocusType.Dodge:
                return assignedCharacter.ghost.CurrentState.DodgeFocus;
            case FocusType.Parry:
                return assignedCharacter.ghost.CurrentState.ParryFocus;
            default:
                return 0;
        }
    }

    private void UpdateDefaultText(int focus)
    {
        if (defaultText != null)
        {
            defaultText.text = focus.ToString();
        }
    }

    private void UpdatePredictionText(int focus, bool animate)
    {
        previousPredictionFocus = focus;

        if (predictionText != null)
        {
            predictionText.text = focus.ToString();

            if (animate)
            {
                RestartPredictionJump();
            }
        }
    }

    private void UpdateTextVisibility()
    {
        bool showPrediction = assignedCharacter.DecisionState == DecisionState.Reacting;

        if (defaultText != null)
        {
            defaultText.gameObject.SetActive(!showPrediction);
        }

        if (predictionText != null)
        {
            predictionText.gameObject.SetActive(showPrediction);
        }

        if (showPrediction)
        {
            UpdatePredictionText(GetPredictedFocus(), false);
        }
    }

    private void CachePredictionTransform()
    {
        if (predictionText == null)
        {
            predictionRect = null;
            return;
        }

        predictionRect = predictionText.GetComponent<RectTransform>();
        if (predictionRect != null)
        {
            predictionBasePosition = predictionRect.anchoredPosition;
        }
    }

    private void RestartPredictionJump()
    {
        if (predictionRect == null)
        {
            CachePredictionTransform();
        }

        if (predictionRect == null || jumpDuration <= 0f)
        {
            return;
        }

        if (predictionJumpCoroutine != null)
        {
            StopCoroutine(predictionJumpCoroutine);
            predictionJumpCoroutine = null;
        }

        predictionRect.anchoredPosition = predictionBasePosition;

        if (isActiveAndEnabled)
        {
            predictionJumpCoroutine = StartCoroutine(PredictionJump());
        }
    }

    private IEnumerator PredictionJump()
    {
        float elapsed = 0f;
        while (elapsed < jumpDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / jumpDuration);
            float curveValue = curve != null ? curve.Evaluate(t) : Mathf.Sin(t * Mathf.PI);
            float yOffset = curveValue * yScale;
            predictionRect.anchoredPosition = predictionBasePosition + new Vector2(0f, yOffset);
            yield return null;
        }

        predictionRect.anchoredPosition = predictionBasePosition;
        predictionJumpCoroutine = null;
    }

    private void ResetPredictionJump()
    {
        if (predictionJumpCoroutine != null)
        {
            StopCoroutine(predictionJumpCoroutine);
            predictionJumpCoroutine = null;
        }

        if (predictionRect != null)
        {
            predictionRect.anchoredPosition = predictionBasePosition;
        }
    }
}
