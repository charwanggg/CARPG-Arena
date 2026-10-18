using UnityEngine;

public class BuffVFX : VFXWrapper
{
    private Buff trackedBuff;
    public void SubscribeToBuff(Buff buff)
    {
        trackedBuff = buff;
        buff.OnApplied +=(a) =>
        {
            Play();
        };
        buff.OnRemoved += () =>
        {
            Stop();
        };
    }
}