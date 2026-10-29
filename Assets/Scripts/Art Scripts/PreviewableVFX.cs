using UnityEngine;

/// <summary>
/// Base class for VFX whose animation is driven by code.
/// Implement the three callbacks instead of Update so the same animation can
/// be evaluated both in play mode and from the custom Inspector preview.
/// </summary>
public abstract class PreviewableVFX : MonoBehaviour
{
    [SerializeField, Min(0.01f)]
    [Tooltip("How long the edit-mode preview runs, in seconds.")]
    private float previewDuration = 1f;

    private float elapsedTime;
    private bool isPlaying;

    public float PreviewDuration => previewDuration;
    public float PlaybackDuration => GetAnimationDuration();
    public float ElapsedTime => elapsedTime;
    public bool IsPlaying => isPlaying;

    /// <summary>
    /// Duration represented by normalized animation time and used to stop
    /// runtime playback. Each effect supplies its own animation duration.
    /// </summary>
    protected abstract float AnimationDuration { get; }

    /// <summary>Starts or restarts the effect.</summary>
    public virtual void Play()
    {
        if (isPlaying)
        {
            OnVFXStop();
        }

        elapsedTime = 0f;
        isPlaying = true;
        OnVFXStart();
        OnVFXUpdate(0f, 0f, 0f);
    }

    /// <summary>Stops the effect and lets it restore any previewed state.</summary>
    public virtual void Stop()
    {
        StopImmediately();
    }

    protected void StopImmediately()
    {
        if (!isPlaying)
        {
            return;
        }

        isPlaying = false;
        OnVFXStop();
    }

    /// <summary>
    /// Evaluates an absolute time during an edit-mode preview. This is public
    /// so the editor assembly can drive it; game code should normally call Play.
    /// </summary>
    public void EvaluatePreview(float time, float deltaTime)
    {
        if (!isPlaying)
        {
            return;
        }

        elapsedTime = Mathf.Clamp(time, 0f, previewDuration);
        float normalizedTime = Mathf.Clamp01(elapsedTime / GetAnimationDuration());
        OnVFXUpdate(elapsedTime, normalizedTime, Mathf.Max(0f, deltaTime));

        if (elapsedTime >= previewDuration)
        {
            OnAnimationComplete();
        }
    }

    protected virtual void Update()
    {

        if (!Application.isPlaying || !isPlaying)
        {
            return;
        }

        

        float duration = GetAnimationDuration();
        elapsedTime = Mathf.Clamp(elapsedTime + Time.deltaTime, 0f, duration);
        float normalizedTime = elapsedTime / duration;
        OnVFXUpdate(elapsedTime, normalizedTime, Time.deltaTime);

        if (elapsedTime >= duration)
        {
            OnAnimationComplete();
        }
    }

    protected virtual void OnDisable()
    {
        StopImmediately();
    }

    protected virtual void OnAnimationComplete()
    {
        Stop();
    }

    protected void HoldAtEnd()
    {
        isPlaying = false;
    }

    protected virtual void OnValidate()
    {
        previewDuration = Mathf.Max(0.01f, previewDuration);
    }

    protected abstract void OnVFXStart();

    /// <param name="time">Seconds since the effect started.</param>
    /// <param name="normalizedTime">Progress from 0 to 1.</param>
    /// <param name="deltaTime">Seconds since the previous evaluation.</param>
    protected abstract void OnVFXUpdate(float time, float normalizedTime, float deltaTime);

    protected abstract void OnVFXStop();

    private float GetAnimationDuration()
    {
        return Mathf.Max(0.01f, AnimationDuration);
    }
}
