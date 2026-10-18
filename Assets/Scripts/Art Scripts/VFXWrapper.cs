using System.Collections.Generic;
using UnityEngine;
using UnityEngine.VFX;

public class VFXWrapper : MonoBehaviour
{
    public List<VisualEffect> vfx;
    public List<ParticleSystem> particles;
    public List<PreviewableVFX> previewableVFX;
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    public void Play()
    {
        foreach (VisualEffect v in vfx)
        {
            v.Play();
        }
        foreach (ParticleSystem p in particles)
        {
            p.Play();
        }
        foreach (PreviewableVFX pv in previewableVFX)
        {
            pv.Play();
        }
    }

    public void Stop()
    {
        foreach (VisualEffect v in vfx)
        {
            v.Stop();
        }
        foreach (ParticleSystem p in particles)
        {
            p.Stop();
        }
        foreach (PreviewableVFX pv in previewableVFX)
        {
            pv.Stop();
        }
    }
}
