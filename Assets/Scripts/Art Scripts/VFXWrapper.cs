using System.Collections.Generic;
using UnityEngine;
using UnityEngine.VFX;

public class VFXWrapper : MonoBehaviour
{
    public List<VisualEffect> vfx;
    public List<ParticleSystem> particles;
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
    }
}
