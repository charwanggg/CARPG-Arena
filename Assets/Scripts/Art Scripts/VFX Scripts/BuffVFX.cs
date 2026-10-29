using System;
using System.Collections;
using UnityEngine;

public class BuffVFX : VFXWrapper
{
    [SerializeField, Min(0f)] private float cleanupDelay = 1f;

    private Buff trackedBuff;
    private Action<Actor> appliedHandler;
    private Action removedHandler;
    private bool removing;

    public void SubscribeToBuff(Buff buff)
    {
        UnsubscribeFromBuff();
        trackedBuff = buff;
        appliedHandler = _ => Play();
        removedHandler = RemoveVFX;
        buff.OnApplied += appliedHandler;
        buff.OnRemoved += removedHandler;
    }

    private void RemoveVFX()
    {
        if (removing) return;
        removing = true;
        UnsubscribeFromBuff();

        foreach (var effect in vfx) effect.Stop();
        foreach (var particle in particles) particle.Stop();

        float delay = cleanupDelay;
        foreach (var effect in previewableVFX)
        {
            if (effect is CylinderAuraVFX cylinder)
            {
                cylinder.PlayReverse();
                delay = Mathf.Max(delay, cylinder.PlaybackDuration);
            }
            else
            {
                effect.Stop();
            }
        }

        StartCoroutine(DestroyAfter(delay));
    }

    private IEnumerator DestroyAfter(float delay)
    {
        if (delay > 0f) yield return new WaitForSeconds(delay);
        Destroy(gameObject);
    }

    private void OnDestroy()
    {
        UnsubscribeFromBuff();
    }

    private void UnsubscribeFromBuff()
    {
        if (trackedBuff == null) return;
        trackedBuff.OnApplied -= appliedHandler;
        trackedBuff.OnRemoved -= removedHandler;
        trackedBuff = null;
        appliedHandler = null;
        removedHandler = null;
    }
}
