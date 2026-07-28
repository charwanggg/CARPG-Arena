
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class HeroVFX : MonoBehaviour
{
    [SerializeField] private SkinnedMeshRenderer modelRenderer;
    [SerializeField] private GameObject parent;
    [SerializeField] private MeshRenderer baseRenderer;
    [SerializeField] private ParticleSystem deathParticles;
    [SerializeField] private BlockVFX blockVFX;
    public DashParticles dashParticles;
    public StunParticles stanceBreakParticles;
    private float dissolveRate;
    private float dissolveInterval = 0.025f;
    //private Material[] materials;
    private List<SkinnedMeshRenderer> skinRenderers;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        //materials = modelRenderer.materials;
        var shaper = deathParticles.shape;
        shaper.shapeType = ParticleSystemShapeType.SkinnedMeshRenderer;
        shaper.skinnedMeshRenderer = modelRenderer;
        skinRenderers = parent.GetComponentsInChildren<SkinnedMeshRenderer>().ToList();
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    public void PlayBlockVFX(Actor assignedChar, Actor attacker)
    {
        BlockVFX bvfx = Instantiate(blockVFX);
        bvfx.transform.position = assignedChar.ObjectTransform.position + Vector3.up * 1.5f;
        Vector3 face = attacker.ObjectTransform.position - assignedChar.ObjectTransform.position;
        bvfx.transform.forward = face;
        bvfx.Play();
    }

    public void Dissolve(float duration)
    {
        StartCoroutine(DissolveCoroutine(duration));    
    }

    public IEnumerator DissolveCoroutine(float duration)
    {
        dissolveRate = 1 / (duration / dissolveInterval);
        deathParticles.Play();
        float currAmount = 0f;

        while (currAmount < 1f) {
            currAmount += dissolveRate;
            
            Material[] mats = baseRenderer.materials;
            foreach (Material mat in mats)
            {
                mat.SetFloat("_DissolveAmount", currAmount);
            }

            foreach (SkinnedMeshRenderer skr in skinRenderers)
            {
                mats = skr.materials;
                foreach (Material mat in mats)
                {
                    mat.SetFloat("_DissolveAmount", currAmount);
                }
            }
            
            yield return new WaitForSeconds(dissolveInterval);
        }
        // if (materials.Length > 0)
        // {
            
        // }
    }
}
